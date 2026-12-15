//建立 LINQ 表達式，例如會員資料的轉換規則
using System.Linq.Expressions;
using System.Security.Claims;
//可以使用 CryptographicOperations.FixedTimeEquals() 比對兩份 CodeHash
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using System.Text;
//檢查手機號碼等文字格式
using System.Text.RegularExpressions;
//使用 Controller、Ok、NotFound 等功能
using Microsoft.AspNetCore.Mvc;
//在 API 執行前後進行額外檢查
using Microsoft.AspNetCore.Mvc.Filters;
//處理 SQL Server 相關錯誤
using Microsoft.Data.SqlClient;
//查詢、新增、修改及刪除資料庫資料
using Microsoft.EntityFrameworkCore;
//使用專案的 MeteoStyleContext
using prjMeteoStyle.Data;
//使用會員專用的資料傳輸物件
using prjMeteoStyle.DTOs.Members;
//使用 User 等資料庫模型
using prjMeteoStyle.Models;
//能使用 IMemoryCache 和 cache.Set(...)
using Microsoft.Extensions.Caching.Memory;
//能使用 EmailLoginCodeGenerator
using prjMeteoStyle.Services.Members;

//寄送電子郵件
using System.Net;
using System.Net.Mail;

//用到 Google 登入驗證工具
using Google.Apis.Auth;

namespace prjMeteoStyle.Controllers;

//告訴系統這是 Web API
[ApiController]
//設定 API 網址，這個 Controller 的基本網址為：/api/members(注意後面沒有斜線)
[Route("api/members")]
//只允許在開發環境使用
[DevelopmentOnly]
public sealed partial class MembersController(MeteoStyleContext context) : ControllerBase
{
    private const string DemoPasswordPlaceholder = "DEMO_ONLY_NOT_A_LOGIN_HASH";
    private const string PasswordHashPrefix = "ASP.NET Core Identity password hash (version 3):";
    private static readonly PasswordHasher<User> PasswordHasher = new();
    private static readonly object EmailLoginSendLock = new(); 

    private static readonly object EmailLoginVerifyLock = new(); //同時送來的驗證請求依序檢查快取。即使會員連按兩次確認，同一組碼也只能成功使用一次。
    private const int MaxEmailLoginCodeAttempts = 5;  //每次登入識別碼的錯誤次數上限設為五次。

    //白話：打造一張「私人、共用、而且護貝不能亂改」卡片，名字叫 MemberProjection，裡面有挑選要給前端的會員資料，
    //Func：輸入：User，輸出：MemberResponse，包一層 Expression 把裡面的步驟翻譯成「資料庫的語言（SQL）」
    private static readonly Expression<Func<User, MemberResponse>> 
        MemberProjection = user =>

        new MemberResponse(
            user.UserId, 
            user.DisplayName, 
            user.Email,
            //??：檢查是不是空的，如果是空的就給預設值(" "內的東西)
            user.Phone ?? "",
            user.Gender ?? "unsaid", 
            user.AvatarUrl, 
            DateTime.SpecifyKind(
                user.CreatedAt, 
                DateTimeKind.Utc
            )
        );

    private static readonly Func<User, MemberResponse> ToMemberResponse = MemberProjection.Compile();

    [HttpPost("login")]   //POST /api/members/login
    //要求瀏覽器和中間的快取服務不要存下這次回應，因為回應含有會員資料。
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<EmailLoginChallengeResponse>> Login(
        LoginMemberRequest request,
        [FromServices] IConfiguration configuration,
        [FromServices] IMemoryCache cache,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await context.Users
            .SingleOrDefaultAsync(user => user.Email == email && user.Status == "ACTIVE", cancellationToken);

        if (user is null)
        {
            return InvalidLogin();
        }

        // 登入和更改密碼共用相同的比對規則。
        if (!PasswordMatches(user, request.Password))
        {
            return InvalidLogin();
        }

        // 檢查這位會員是否還在寄信冷卻時間內。
        // 如果可以寄，就先登記這次的寄送資格，並回傳 null。
        var sendLimitError = ReserveEmailLoginSend(cache, user.UserId);
        // 如果收到錯誤回應，就直接回傳給前端，結束這次請求。
        if (sendLimitError is not null)
        {
            return sendLimitError;
        }

        string verificationId = EmailLoginCodeGenerator.CreateVerificationId();
        string code = EmailLoginCodeGenerator.CreateCode();

        try
        {
            await SendEmailLoginCodeAsync(
                user.Email, code, configuration, cancellationToken);
        }
        catch (Exception ex) when (ex is SmtpException
            or InvalidOperationException or FormatException)
        {
            return StatusCode(503, new
            {
                error = new
                {
                    code = "EMAIL_LOGIN_SEND_FAILED",
                    message = "目前無法寄送登入驗證碼，請稍後再試。"
                }
            });
        }

        var pendingLogin = EmailLoginCodeGenerator.CreatePendingLogin(
            user.UserId, request.Remember, verificationId, code);

        string challengeKey = $"email-login:{verificationId}";
        cache.Set(challengeKey, pendingLogin, pendingLogin.ExpiresAtUtc);

        // 找出 @ 的位置，第一個字元的位置是 0，找不到 @ 時會得到 -1。
        int atIndex = user.Email.IndexOf('@');
        // @ 前至少有兩個字元時，保留首字元和從 @ 開始的部分，例如 amy@example.com → a***@example.com。
        // 其餘情況只顯示 ***。
        string maskedEmail = atIndex > 1 ? $"{user.Email[0]}***{user.Email[atIndex..]}" : "***"; 

        return Ok(new EmailLoginChallengeResponse(
            true, verificationId, maskedEmail));
    }

    //==========================================================================

    [HttpPost("verify-login-code")]  //POST /api/members/verify-login-code
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)] //要求瀏覽器和中間的快取服務不要儲存這次 HTTP 回應，因為成功時會包含會員資料。
    public async Task<ActionResult<MemberResponse>> VerifyLoginCode(VerifyEmailLoginRequest request, [FromServices] IMemoryCache cache, CancellationToken cancellationToken)
    {
        string challengeKey = $"email-login:{request.VerificationId}";
        PendingEmailLogin? pendingLogin;

        // 查找、計次和移除要在同一段 lock 內完成。
        lock (EmailLoginVerifyLock)
        {
            if (!cache.TryGetValue(challengeKey, out pendingLogin) ||
                pendingLogin is null ||
                pendingLogin.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            {
                return InvalidEmailLoginCode();
            }

            byte[] submittedHash = EmailLoginCodeGenerator.ComputeCodeHash(
                request.VerificationId, request.Code);

            if (!CryptographicOperations.FixedTimeEquals(
                submittedHash, pendingLogin.CodeHash))
            {
                pendingLogin.FailedAttempts++;

                if (pendingLogin.FailedAttempts >= MaxEmailLoginCodeAttempts)
                {
                    cache.Remove(challengeKey);
                }

                return InvalidEmailLoginCode();
            }

            // 比對成功後立即移除，同一組驗證碼只能用一次。
            cache.Remove(challengeKey);
        }

        var user = await context.Users.SingleOrDefaultAsync(
            user => user.UserId == pendingLogin.UserId && user.Status == "ACTIVE",
            cancellationToken);

        if (user is null)
        {
            return InvalidEmailLoginCode();
        }

        await SignInMemberAsync(user, pendingLogin.Remember);
        return Ok(ToMemberResponse(user));
    }
    //==========================================================================

    [HttpPost("resend-login-code")]  //POST /api/members/resend-login-code
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ResendLoginCode(ResendEmailLoginRequest request, [FromServices] IConfiguration configuration, [FromServices] IMemoryCache cache,CancellationToken cancellationToken)
    {
        string challengeKey = $"email-login:{request.VerificationId}";

        if (!cache.TryGetValue(challengeKey, out PendingEmailLogin? pendingLogin) || pendingLogin is null || pendingLogin.ExpiresAtUtc <= DateTimeOffset.UtcNow)
        {
            return InvalidEmailLoginCode();
        }

        var user = await context.Users.SingleOrDefaultAsync(
            user => user.UserId == pendingLogin.UserId && user.Status == "ACTIVE",
            cancellationToken);

        if (user is null)
        {
            return InvalidEmailLoginCode();
        }

        var sendLimitError = ReserveEmailLoginSend(cache, user.UserId);
        if (sendLimitError is not null)
        {
            return sendLimitError;
        }

        string newCode = EmailLoginCodeGenerator.CreateCode();
        byte[] newHash = EmailLoginCodeGenerator.ComputeCodeHash(
            request.VerificationId, newCode);

        // 如果剛好抽到原本的六位數，就再抽一次。
        while (CryptographicOperations.FixedTimeEquals(newHash, pendingLogin.CodeHash))
        {
            newCode = EmailLoginCodeGenerator.CreateCode();
            newHash = EmailLoginCodeGenerator.ComputeCodeHash(
                request.VerificationId, newCode);
        }

        try
        {
            await SendEmailLoginCodeAsync(
                user.Email, newCode, configuration, cancellationToken);
        }
        catch (Exception ex) when (ex is SmtpException
            or InvalidOperationException or FormatException)
        {
            return StatusCode(503, new
            {
                error = new
                {
                    code = "EMAIL_LOGIN_SEND_FAILED",
                    message = "目前無法寄送登入驗證碼，請稍後再試。"
                }
            });
        }

        lock (EmailLoginVerifyLock)
        {
            // 寄信期間，原本的登入可能已驗證成功、到期或失效。
            if (!cache.TryGetValue(challengeKey, out PendingEmailLogin? currentLogin) ||
                currentLogin is null ||
                !ReferenceEquals(currentLogin, pendingLogin) ||
                currentLogin.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            {
                return InvalidEmailLoginCode();
            }

            var replacement = EmailLoginCodeGenerator.CreatePendingLogin(
                user.UserId, currentLogin.Remember, request.VerificationId, newCode);

            replacement.FailedAttempts = currentLogin.FailedAttempts;
            cache.Set(challengeKey, replacement, replacement.ExpiresAtUtc);
        }

        return NoContent();
    }


    // 檢查這位會員是否可以申請寄送驗證碼。
    // 可以寄時，先登記 60 秒的寄送間隔並回傳 null。
    // 寄送間隔還沒結束時，回傳 HTTP 429，請會員稍後再試。
    private ObjectResult? ReserveEmailLoginSend(IMemoryCache cache, long userId)
    {
        // 用會員編號組出快取鍵，例如會員 25 的鍵是 email-login-send:25
        string sendLimitKey = $"email-login-send:{userId}";

        // 讓請求輪流執行「查詢」和「登記」，避免兩個請求同時查到可以寄。
        lock (EmailLoginSendLock)
        {
            if (cache.TryGetValue(sendLimitKey, out _))
            {
                return StatusCode(429, new
                {
                    error = new
                    {
                        code = "EMAIL_LOGIN_SEND_LIMIT",
                        message = "請等 60 秒後再試一次。"
                    }
                });
            }

            cache.Set(sendLimitKey, true, TimeSpan.FromSeconds(60));
            return null;
        }
    }

    private BadRequestObjectResult InvalidEmailLoginCode()
    {
        return BadRequest(new
        {
            error = new
            {
                code = "INVALID_EMAIL_LOGIN_CODE",
                message = "驗證碼不正確或已失效，請確認後重試，或重新登入取得新碼。"
            }
        });
    }
    //==========================================================================

    // 用會員編號建立登入身分，並依「記住登入」選項發出 Cookie。
    private Task SignInMemberAsync(User user, bool remember)
    {
        // 把專題自己的會員編號放進登入身分。
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString())],
            CookieAuthenticationDefaults.AuthenticationScheme);

        // 讓 ASP.NET Core 在回應中發出會員登入 Cookie。
        return HttpContext.SignInAsync(
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = remember });
    }

    //==========================================================================

    [HttpPost("google-login")]   //POST /api/members/google-login
    [Consumes("application/json")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GoogleLogin( [FromBody] GoogleLoginRequest request, [FromServices] IConfiguration configuration,CancellationToken cancellationToken)
    // GoogleLoginRequest：從 Vue 送來的 JSON 取得登入證明，IConfiguration：從後端取得讀取設定的工具
    {
        // 讀出上一小步放進 User Secrets 的 Client ID。
        var clientId = configuration["Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return StatusCode(503, new { message = "API 尚未設定 Google Client ID。" });
        }

        // 要求證明是 Google 發給我們這個專題的。
        var validationSettings = new GoogleJsonWebSignature.ValidationSettings
        {
            Audience = new[] { clientId }
        };

        GoogleJsonWebSignature.Payload googleAccount;
        try
        {
            // 等套件完成驗證，再讀取證明裡的資料。
            googleAccount = await GoogleJsonWebSignature.ValidateAsync(request.Credential, validationSettings);

            if (!googleAccount.AudienceAsList.Contains(clientId))
            {
                return Unauthorized(new { message = "Google 登入證明無效。" });
            }
        }
        catch (Exception ex) when (ex is InvalidJwtException
            or FormatException
            or Newtonsoft.Json.JsonException
            or ArgumentException)
        {
            // 證明無效或格式不正確時，回 401。
            return Unauthorized(new { message = "Google 登入證明無效。" });
        }

        // Subject 就是 Google 登入證明裡的 sub。
        var googleSub = googleAccount.Subject;
        if (string.IsNullOrWhiteSpace(googleSub) || googleSub.Length > 255)
        {
            return Unauthorized(new { message = "Google 登入證明缺少有效的帳號編號。" });
        }

        // 先用 Google 帳號編號找會員，回訪時會找到同一筆。
        var member = await context.Users.SingleOrDefaultAsync(
            user => user.GoogleSub == googleSub, cancellationToken);

        if (member is null)
        {
            // 第一次登入才需要用 Google 的電子郵件建立會員。
            var email = googleAccount.Email?.Trim().ToLowerInvariant();
            if (!googleAccount.EmailVerified || string.IsNullOrWhiteSpace(email) || email.Length > 254)
            {
                return BadRequest(new { message = "Google 帳號需要提供已驗證的電子郵件。" });
            }

            // 有人使用這個信箱時，請對方用原本的方式登入。
            var emailTaken = await context.Users.AnyAsync(
                user => user.Email == email, cancellationToken);
            if (emailTaken)
            {
                return Conflict(new { message = "這個電子郵件已註冊，請用原本的方式登入。" });
            }

            var displayName = googleAccount.Name?.Trim();
            if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > 50)
            {
                displayName = "Google 會員";
            }

            member = new User
            {
                GoogleSub = googleSub,
                Email = email,
                DisplayName = displayName,
                PasswordHash = DemoPasswordPlaceholder,
                Status = "ACTIVE"
            };

            try
            {
                context.Users.Add(member);
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // 如果兩個請求幾乎同時建立會員，重新查剛剛存成功的那筆。
                context.Entry(member).State = EntityState.Detached;
                member = await context.Users.SingleOrDefaultAsync(
                    user => user.GoogleSub == googleSub, cancellationToken);

                if (member is null)
                {
                    return Conflict(new { message = "這個電子郵件已註冊，請用原本的方式登入。" });
                }
            }
        }

        // 無論是舊會員或剛建立的會員，都要確認是啟用狀態。
        if (member.Status != "ACTIVE")
        {
            return StatusCode(403, new { message = "這個會員帳號目前無法登入。" });
        }

        await SignInMemberAsync(member, remember: false);
        return Ok(ToMemberResponse(member));
    }
    //==========================================================================

    [HttpPost("forgot-password")]  //POST /api/members/forgot-password
    public async Task<IActionResult> ForgotPassword(      
        ForgotPasswordRequest request,  // 會員輸入的電子郵件
        [FromServices] IConfiguration configuration,   // 讀取 appsettings.json 或 secrets.json 的設定值
        CancellationToken cancellationToken  // 取消請求的通知，避免在等待時程過久
    )
    {
        string email = request.Email.Trim().ToLowerInvariant();

        //資料庫USERS資料表中找信箱一樣且帳號還在啟用中的人
        var registeredMember = await context.Users
            .Where(user => user.Email == email && user.Status == "ACTIVE")
            .Select(user => new{
                user.Email,
                Password = user.PasswordHash
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (registeredMember is null || registeredMember.Password == DemoPasswordPlaceholder)
        {
            return NoContent();
        }

        //從Secrets.json中拿出系統用來寄信的 Gmail 帳號；如果忘記設定(??)，就立刻跳出警報喊停！
        string senderEmail = configuration["Smtp:SenderEmail"]
            ?? throw new InvalidOperationException("請先設定寄件 Gmail。");
        //再從Secrets.json中拿出寄信專用的「應用程式密碼」；如果也沒設定(??)，一樣立刻跳出警報喊停！
        string appPassword = configuration["Smtp:AppPassword"]
            ?? throw new InvalidOperationException("請先設定 Gmail 應用程式密碼。");

        // 使用"MailMessage"後面依序填上(寄件人、收件人、信件標題、信件內容)
        using var message = new MailMessage(
            senderEmail,  //string from(寄件人)
            registeredMember.Email,  //string to(收件人)
            "MeteoStyle穿搭｜會員密碼通知",  //string? subject(信件標題)
           IsHashedPassword(registeredMember.Password)
               ? "您好，請聯絡客服協助重設您的會員密碼。"
               : $"您好，您的會員密碼為：{registeredMember.Password}"
         );


        // 使用 Gmail 的 SMTP 伺服器，連線埠號是 587，並啟用 SSL/TLS 加密
        using var smtp = new SmtpClient("smtp.gmail.com", 587);  //SmtpClient 就是專門寄信的工具人，要給(SMTP 伺服器位址(如地址), SMTP 連線埠號(如地址中的幾號窗口))
        smtp.EnableSsl = true;
        smtp.Credentials = new NetworkCredential(senderEmail, appPassword);


        // 叫郵差把信送出去，並等待郵差回報送信結果。cancellationToken 讓使用者可以在等待時按下「取消」。
        await smtp.SendMailAsync(message, cancellationToken);

        return NoContent();
    }
    //==========================================================================

    // 使用現有的 Gmail 設定寄送登入驗證碼。
    private static async Task SendEmailLoginCodeAsync(string recipientEmail, string code, IConfiguration configuration, CancellationToken cancellationToken)
    {
        string? senderEmail = configuration["Smtp:SenderEmail"];
        string? appPassword = configuration["Smtp:AppPassword"];

        if (string.IsNullOrWhiteSpace(senderEmail) ||
            string.IsNullOrWhiteSpace(appPassword))
        {
            throw new InvalidOperationException("尚未設定 Gmail 寄件帳號或應用程式密碼。");
        }

        using var message = new MailMessage(
            senderEmail,
            recipientEmail,
            "MeteoStyle 穿搭｜會員登入驗證碼",
            $"您的登入驗證碼為：{code}\n\n此驗證碼有效時間為 5 分鐘，請勿轉傳。");

        using var smtp = new SmtpClient("smtp.gmail.com", 587);
        smtp.EnableSsl = true;
        smtp.Credentials = new NetworkCredential(senderEmail, appPassword);

        await smtp.SendMailAsync(message, cancellationToken);
    }

    //==========================================================================

    [Authorize]
    [HttpGet("me")]    // GET /api/members/me
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<MemberResponse>> GetMe(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentMemberId(out var id))
        {
            return Unauthorized();
        }

        var member = await context.Users
            .AsNoTracking()
            .Where(user => user.UserId == id && user.Status == "ACTIVE")
            .Select(MemberProjection)
            .SingleOrDefaultAsync(cancellationToken);

        return member is null ? Unauthorized() : Ok(member);
    }
    //==========================================================================
    
    [Authorize]
    [HttpGet("me/body")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<MemberBodyResponse>> GetMyBody(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentMemberId(out var memberId) || !await IsActiveMemberAsync(memberId, cancellationToken))
        {
            return Unauthorized();
        }

        var body = await ReadMemberBodyAsync(memberId, cancellationToken);
        return body is null ? NoContent() : Ok(body);
    }

    private Task<MemberBodyResponse?> ReadMemberBodyAsync(long memberId, CancellationToken cancellationToken)
    {
        return context.UserStyleProfiles
            .AsNoTracking()
            .Where(profile => profile.UserId == memberId &&
                (profile.HeightCm != null || profile.WeightKg != null || profile.ColdSensitivity != null))
            .Select(profile => new MemberBodyResponse(
                profile.HeightCm,
                profile.WeightKg,
                profile.ColdSensitivity,
                DateTime.SpecifyKind(profile.UpdatedAt, DateTimeKind.Utc)))
            .SingleOrDefaultAsync(cancellationToken);
    }

    [Authorize]
    [HttpPut("me/body")]
    public async Task<ActionResult<MemberBodyResponse>> SaveMyBody(
        SaveMemberBodyRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentMemberId(out var memberId) || !await IsActiveMemberAsync(memberId, cancellationToken))
        {
            return Unauthorized();
        }

        return await SaveBodyAsync(memberId, request.Height, request.Weight, request.ColdSensitivity, cancellationToken);
    }

    private async Task<ActionResult<MemberBodyResponse>> SaveBodyAsync(
        long memberId, decimal? height, decimal? weight, int? coldSensitivity, CancellationToken cancellationToken)
    {
        // 資料庫的身高和體重各存到小數點後一位。
        if (height.HasValue)
            height = decimal.Round(height.Value, 1, MidpointRounding.AwayFromZero);
        if (weight.HasValue)
            weight = decimal.Round(weight.Value, 1, MidpointRounding.AwayFromZero);
        var updatedAt = DateTime.UtcNow;

        var updated = await UpdateBodyFieldsAsync(memberId, height, weight, coldSensitivity, updatedAt, cancellationToken);
        if (updated == 0 && (height.HasValue || weight.HasValue || coldSensitivity.HasValue))
        {
            var profile = new UserStyleProfile
            {
                UserId = memberId,
                HeightCm = height,
                WeightKg = weight,
                ColdSensitivity = coldSensitivity,
                UpdatedAt = updatedAt
            };
            context.UserStyleProfiles.Add(profile);

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // 另一個請求先建了同一個會員的資料，就改成更新該筆。
                context.Entry(profile).State = EntityState.Detached;
                await UpdateBodyFieldsAsync(memberId, height, weight, coldSensitivity, updatedAt, cancellationToken);
            }
        }

        return Ok(new MemberBodyResponse(height, weight, coldSensitivity, updatedAt));
    }

    [Authorize]
    [HttpDelete("me/body")]
    public async Task<IActionResult> ClearMyBody(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentMemberId(out var memberId) || !await IsActiveMemberAsync(memberId, cancellationToken))
        {
            return Unauthorized();
        }

        // 保留風格資料那一列，讓測驗和推薦仍能透過 profile_id 連回來。
        await UpdateBodyFieldsAsync(memberId, null, null, null, DateTime.UtcNow, cancellationToken);
        return NoContent();
    }

    private Task<bool> IsActiveMemberAsync(long memberId, CancellationToken cancellationToken)
    {
        return context.Users.AnyAsync(user => user.UserId == memberId && user.Status == "ACTIVE", cancellationToken);
    }

    private Task<int> UpdateBodyFieldsAsync(
        long memberId, decimal? height, decimal? weight, int? coldSensitivity, DateTime updatedAt,
        CancellationToken cancellationToken)
    {
        return context.UserStyleProfiles
            .Where(profile => profile.UserId == memberId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(profile => profile.HeightCm, height)
                .SetProperty(profile => profile.WeightKg, weight)
                .SetProperty(profile => profile.ColdSensitivity, coldSensitivity)
                .SetProperty(profile => profile.UpdatedAt, updatedAt), cancellationToken);
    }

    [Authorize]
    [HttpGet("me/addresses")]   // GET /api/members/me/addresses：查詢目前登入會員的地址。
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<List<MemberAddressResponse>>> GetMyAddresses(CancellationToken cancellationToken)
    {
        // 從登入身分取得會員編號。
        if (!TryGetCurrentMemberId(out var memberId))
        {
            return Unauthorized();
        }

        // 確認這個會員帳號仍然是啟用狀態。
        bool isActiveMember = await context.Users.AnyAsync(
            user => user.UserId == memberId && user.Status == "ACTIVE",
            cancellationToken);

        if (!isActiveMember)
        {
            return Unauthorized();
        }

        return Ok(await ReadMemberAddressesAsync(memberId, cancellationToken));
    }

    private Task<List<MemberAddressResponse>> ReadMemberAddressesAsync(long memberId, CancellationToken cancellationToken)
    {
        // 只查這個會員的地址，預設地址排第一筆。
        return context.UserAddresses
            .AsNoTracking()
            .Where(address => address.UserId == memberId)
            .OrderByDescending(address => address.IsDefault)
            .ThenBy(address => address.AddressId)
            .Select(address => new MemberAddressResponse(
                address.AddressId,
                address.RecipientName,
                address.Phone,
                address.CityDistrict,
                address.AddressLine,
                address.IsDefault))
            .ToListAsync(cancellationToken);
    }
    //==========================================================================
   
    [Authorize]
    [HttpPost("me/addresses")]   // POST /api/members/me/addresses：新增目前登入會員的收件地址。
    public async Task<ActionResult<MemberAddressResponse>> CreateMyAddress(SaveMemberAddressRequest request, CancellationToken cancellationToken)
    {
        // 從登入身分取得會員編號。
        if (!TryGetCurrentMemberId(out var memberId))
        {
            return Unauthorized();
        }

        bool isActiveMember = await context.Users.AnyAsync(
            user => user.UserId == memberId && user.Status == "ACTIVE",
            cancellationToken);

        if (!isActiveMember)
        {
            return Unauthorized();
        }

        return await CreateAddressAsync(memberId, request, cancellationToken);
    }

    private async Task<ActionResult<MemberAddressResponse>> CreateAddressAsync(long memberId, SaveMemberAddressRequest request, CancellationToken cancellationToken)
    {
        // 如果這位會員還沒有地址，這一筆就是預設地址。
        bool hasAddresses = await context.UserAddresses.AnyAsync(
            address => address.UserId == memberId,
            cancellationToken);

        var address = new UserAddress
        {
            UserId = memberId,
            RecipientName = request.Recipient.Trim(),
            Phone = request.Phone,
            CityDistrict = request.CityDistrict.Trim(),
            AddressLine = request.Street.Trim(),
            IsDefault = !hasAddresses
        };

        context.UserAddresses.Add(address);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException { Number: 2601 or 2627 } sql &&
            sql.Message.Contains("UX_USER_ADDRESSES_one_default", StringComparison.OrdinalIgnoreCase))
        {
            return Conflict(new
            {
                error = new
                {
                    code = "DEFAULT_ADDRESS_CONFLICT",
                    message = "預設地址剛有變動，請再按一次儲存。"
                }
            });
        }

        var response = new MemberAddressResponse(
            address.AddressId,
            address.RecipientName,
            address.Phone,
            address.CityDistrict,
            address.AddressLine,
            address.IsDefault);

        return StatusCode(StatusCodes.Status201Created, response);
    }
    //==========================================================================

    [Authorize]
    [HttpPut("me/addresses/{addressId:long}")]  // PUT /api/members/me/addresses/{addressId}：修改目前登入會員的指定地址。
    public async Task<ActionResult<MemberAddressResponse>> UpdateMyAddress( long addressId, SaveMemberAddressRequest request,CancellationToken cancellationToken)
    {
        if (!TryGetCurrentMemberId(out var memberId))
        {
            return Unauthorized();
        }

        bool isActiveMember = await context.Users.AnyAsync(
            user => user.UserId == memberId && user.Status == "ACTIVE",
            cancellationToken);

        if (!isActiveMember)
        {
            return Unauthorized();
        }

        return await UpdateAddressAsync(memberId, addressId, request, cancellationToken);
    }

    private async Task<ActionResult<MemberAddressResponse>> UpdateAddressAsync(long memberId, long addressId, SaveMemberAddressRequest request, CancellationToken cancellationToken)
    {
        // 必須同時符合地址編號和登入會員編號，才是這位會員能修改的地址。
        var address = await context.UserAddresses.SingleOrDefaultAsync(
            item => item.AddressId == addressId && item.UserId == memberId,
            cancellationToken);

        if (address is null)
        {
            return NotFound();
        }

        address.RecipientName = request.Recipient.Trim();
        address.Phone = request.Phone;
        address.CityDistrict = request.CityDistrict.Trim();
        address.AddressLine = request.Street.Trim();

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // 如果另一個請求剛好刪掉這筆地址，回傳找不到。
            return NotFound();
        }

        var response = new MemberAddressResponse(
            address.AddressId,
            address.RecipientName,
            address.Phone,
            address.CityDistrict,
            address.AddressLine,
            address.IsDefault);

        return Ok(response);
    }
    //==========================================================================

    [Authorize]
    [HttpDelete("me/addresses/{addressId:long}")]  // DELETE /api/members/me/addresses/{addressId}：刪除目前登入會員的指定地址。
    public async Task<IActionResult> DeleteMyAddress( long addressId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentMemberId(out var memberId))
        {
            return Unauthorized();
        }

        bool isActiveMember = await context.Users.AnyAsync(
            user => user.UserId == memberId && user.Status == "ACTIVE",
            cancellationToken);

        if (!isActiveMember)
        {
            return Unauthorized();
        }

        return await DeleteAddressAsync(memberId, addressId, cancellationToken);
    }

    private async Task<IActionResult> DeleteAddressAsync(long memberId, long addressId, CancellationToken cancellationToken)
    {
        // 地址編號和會員編號都要符合，才能刪除這一筆。
        var address = await context.UserAddresses.SingleOrDefaultAsync(
            item => item.AddressId == addressId && item.UserId == memberId,
            cancellationToken);

        if (address is null)
        {
            return NotFound();
        }

        context.UserAddresses.Remove(address);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // 查到地址後，如果另一個請求先刪掉了它，就回傳找不到。
            return NotFound();
        }

        return NoContent();
    }
    //==========================================================================

    
    [Authorize] 
    [HttpPut("me/addresses/{addressId:long}/default")]  // PUT /api/members/me/addresses/{addressId}/default：切換目前會員的預設地址。
    public async Task<IActionResult> SetMyDefaultAddress( long addressId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentMemberId(out var memberId))
        {
            return Unauthorized();
        }

        bool isActiveMember = await context.Users.AnyAsync(
            user => user.UserId == memberId && user.Status == "ACTIVE",
            cancellationToken);

        if (!isActiveMember)
        {
            return Unauthorized();
        }

        return await SetDefaultAddressAsync(memberId, addressId, cancellationToken);
    }

    private async Task<IActionResult> SetDefaultAddressAsync(long memberId, long addressId, CancellationToken cancellationToken)
    {
        // 後面兩次更新都只處理登入會員自己的地址。
        var memberAddresses = context.UserAddresses
            .Where(address => address.UserId == memberId);

        // 把取消舊預設和設定新預設放在同一筆交易。
        await using var transaction =
            await context.Database.BeginTransactionAsync(cancellationToken);

        await memberAddresses
            .Where(address => address.IsDefault && address.AddressId != addressId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(address => address.IsDefault, false),
                cancellationToken);

        int updatedRows = await memberAddresses
            .Where(address => address.AddressId == addressId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(address => address.IsDefault, true),
                cancellationToken);

        if (updatedRows == 0)
        {
            return NotFound();
        }

        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    //==========================================================================

    [Authorize]
    [HttpPut("me")]   // PUT /api/members/me：用登入身分找出自己的會員編號，再儲存基本資料。
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<MemberResponse>> UpdateMe(UpdateMemberRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentMemberId(out var id))
        {
            return Unauthorized();
        }

        // 會員自行儲存時，只有啟用中的帳號才可以更新。
        return await UpdateProfile(id, request, cancellationToken, onlyActiveMember: true);
    }
    //==========================================================================

    [Authorize]
    [HttpPut("me/avatar")]   //PUT /api/members/me/avatar
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateMyAvatar(IFormFile? avatar, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentMemberId(out var memberId))
        {
            return Unauthorized();
        }

        string? avatarError = avatar is null
            ? "請選擇一張大頭貼"
            : await GetAvatarValidationErrorAsync(avatar, cancellationToken);

        if (avatar is null || avatarError is not null)
        {
            return BadRequest(new
            {
                error = new
                {
                    code = "VALIDATION",
                    message = avatarError,
                    field = "avatar"
                }
            });
        }

        var environment = HttpContext.RequestServices
            .GetRequiredService<IWebHostEnvironment>();
        string avatarFolder = Path.Combine(
            environment.ContentRootPath, "wwwroot", "avatars");
        Directory.CreateDirectory(avatarFolder);

        string extension = Path.GetExtension(avatar.FileName).ToLowerInvariant();
        string fileName = $"{Guid.NewGuid():N}{extension}";
        string avatarPath = Path.Combine(avatarFolder, fileName);
        string avatarUrl = $"/api/members/avatars/{fileName}";
        bool avatarSaved = false;

        try
        {
            await using (var file = new FileStream(avatarPath, FileMode.CreateNew))
            {
                await avatar.CopyToAsync(file, cancellationToken);
            }

            int updatedCount = await context.Users
                .Where(user => user.UserId == memberId && user.Status == "ACTIVE")
                .ExecuteUpdateAsync(
                    updates => updates.SetProperty(user => user.AvatarUrl, avatarUrl),
                    cancellationToken);

            if (updatedCount == 0)
            {
                return Unauthorized();
            }

            avatarSaved = true;
            return Ok(new { avatarUrl });
        }
        finally
        {
            if (!avatarSaved)
            {
                System.IO.File.Delete(avatarPath);
            }
        }
    }
    //==========================================================================


    // PUT /api/members/me/password：後端先檢查新密碼格式及確認欄位，再比對目前密碼。
    [Authorize]
    [HttpPut("me/password")]
    public async Task<IActionResult> ChangeMyPassword(ChangeMemberPasswordRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentMemberId(out var id))
        {
            return Unauthorized();
        }

        // 同一個查詢條件用於讀取與更新，確保只處理目前登入且啟用中的會員。
        var activeMember = context.Users.Where(user => user.UserId == id && user.Status == "ACTIVE");
        var user = await activeMember.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        if (user is null)
        {
            return Unauthorized();
        }

        // 回傳 current 欄位的錯誤，讓 Vue 把訊息顯示在「目前的密碼」旁邊。
        if (!PasswordMatches(user, request.Current))
        {
            return BadRequest(new
            {
                error = new { code = "INVALID_CREDENTIALS", message = "目前的密碼不對", field = "current" }
            });
        }

        // 寫入時再確認舊密碼仍相同，避免同時更改密碼時蓋掉先完成的更新。
        var previousPassword = user.PasswordHash;
        // SQL 逐字區分大小寫，再比對位元組長度，避免尾端空白被當成相同。
        var previousPasswordBytes = previousPassword.Length * sizeof(char);
        var nextPassword = IsHashedPassword(previousPassword)
            ? PasswordHashPrefix + PasswordHasher.HashPassword(user, request.Next)
            : request.Next;
        var updated = await activeMember
            .Where(member => EF.Functions.Collate(member.PasswordHash, "Latin1_General_BIN2") == previousPassword
                && EF.Functions.DataLength(member.PasswordHash) == previousPasswordBytes)
            .ExecuteUpdateAsync(
                updates => updates.SetProperty(member => member.PasswordHash, nextPassword),
                cancellationToken);

        // 查詢條件沒有命中時，這次沒有寫入密碼，請會員重新確認。
        if (updated == 0)
        {
            return Conflict(new { error = new { code = "PASSWORD_CHANGED", message = "資料已變更，請重新確認目前的密碼" } });
        }

        return NoContent(); // HTTP 204 表示更新成功，沒有資料需要回傳。
    }
    //==========================================================================

    [Authorize]
    [HttpPost("logout")]  //POST /api/members/logout
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    private UnauthorizedObjectResult InvalidLogin()
    {
        return Unauthorized(new { error = new { code = "INVALID_LOGIN", message = "電子郵件或密碼不正確" } });
    }
    //==========================================================================

    [HttpGet]  // GET /api/members
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var members = await context.Users
            .AsNoTracking()
            .OrderBy(user => user.UserId)
            .Select(user => new
            {
                Id = user.UserId,
                Name = user.DisplayName,
                Email = user.Email,
                Phone = user.Phone ?? "",
                Gender = user.Gender ?? "unsaid",
                AvatarUrl = user.AvatarUrl,
                CreatedAt = DateTime.SpecifyKind(user.CreatedAt, DateTimeKind.Utc),
                Status = user.Status
            })
            .ToListAsync(cancellationToken);

        return Ok(members);
    }
    //==========================================================================

    [HttpPost("register")]  // Post /api/members/register
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<MemberResponse>> Register( [FromForm] CreateMemberRequest request, IFormFile? avatar, CancellationToken cancellationToken)
    {
        if (avatar is not null)
        {
            string? avatarError = await GetAvatarValidationErrorAsync(
                avatar, cancellationToken);

            if (avatarError is not null)
            {
                return BadRequest(new
                {
                    error = new
                    {
                        code = "VALIDATION",
                        message = avatarError,
                        field = "avatar"
                    }
                });
            }
        }

        return await CreateMemberAsync(request, avatar, cancellationToken);
    }

    private static async Task<string?> GetAvatarValidationErrorAsync(IFormFile avatar, CancellationToken cancellationToken)
    {
        const long maxAvatarSize = 2 * 1024 * 1024;

        if (avatar.Length == 0 || avatar.Length > maxAvatarSize)
        {
            return "請選擇一張不超過 2 MB 的圖片";
        }

        if (!await HasValidAvatarHeaderAsync(avatar, cancellationToken))
        {
            return "請選擇有效的 JPG 或 PNG 圖片";
        }

        return null;
    }

    private static async Task<bool> HasValidAvatarHeaderAsync(IFormFile avatar,CancellationToken cancellationToken)
    {
        string extension = Path.GetExtension(avatar.FileName).ToLowerInvariant();

        byte[] header = new byte[8];
        using var file = avatar.OpenReadStream();
        int bytesRead = await file.ReadAtLeastAsync(
            header, header.Length, false, cancellationToken);

        if (extension == ".jpg" || extension == ".jpeg")
        {
            return bytesRead >= 3 &&
                header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        }

        if (extension == ".png")
        {
            byte[] pngHeader = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            return bytesRead == 8 && header.SequenceEqual(pngHeader);
        }

        return false;
    }
    //==========================================================================

    [Authorize]
    [HttpGet("avatars/{fileName}")]   //GET/api/members/avatars/{fileName}
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetAvatar(string fileName, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentMemberId(out var memberId))
        {
            return Unauthorized();
        }

        if (MemberAvatarFile.GetContentType(fileName) is null)
        {
            return NotFound();
        }

        string avatarUrl = $"{MemberAvatarFile.UrlPrefix}{fileName.ToLowerInvariant()}";

        bool isMyAvatar = await context.Users.AnyAsync(
            user => user.UserId == memberId &&
                user.Status == "ACTIVE" &&
                user.AvatarUrl == avatarUrl,
            cancellationToken);

        if (!isMyAvatar)
        {
            return NotFound();
        }

        var environment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        return MemberAvatarFile.Read(environment.ContentRootPath, fileName.ToLowerInvariant());
    }
    //==========================================================================


    [HttpGet("{id:long}")] //GET/api/members/{id}
    public async Task<ActionResult<MemberResponse>> GetById(long id, CancellationToken cancellationToken)
    {
        var member = await context.Users
            .AsNoTracking()
            .Where(user => user.UserId == id)
            .Select(MemberProjection)
            .SingleOrDefaultAsync(cancellationToken);

        return member is null ? MemberNotFound() : Ok(member);
    }
    //==========================================================================

    [HttpPost] //POST/api/members
    public Task<ActionResult<MemberResponse>> Create(CreateMemberRequest request, CancellationToken cancellationToken)
    {
        return CreateMemberAsync(request, null, cancellationToken);
    }

    private async Task<ActionResult<MemberResponse>> CreateMemberAsync(CreateMemberRequest request,IFormFile? avatar,CancellationToken cancellationToken)
    {
        var phone = Regex.Replace(request.Phone ?? "", @"[\s-]", "");

        if (phone.Length > 0 && !Regex.IsMatch(phone, @"\A09[0-9]{8}\z"))
        {
            return BadRequest(new
            {
                error = new
                {
                    code = "VALIDATION",
                    message = "手機號碼要是 09 開頭的 10 位數字",
                    field = "phone"
                }
            });
        }

        var gender = request.Gender?.ToUpperInvariant();

        if (gender is "" or "UNSAID")
        {
            gender = null;
        }

        var user = new User
        {
            DisplayName = request.Name.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            Phone = phone.Length == 0 ? null : phone,
            Gender = gender,
            Status = request.Status?.ToUpperInvariant() ?? "ACTIVE",
            PasswordHash = request.Password,
        };
        string? avatarPath = null;
        bool memberSaved = false;

        try
        {
            if (avatar is not null)
            {
                var environment = HttpContext.RequestServices
                    .GetRequiredService<IWebHostEnvironment>();
                string avatarFolder = Path.Combine(
                    environment.ContentRootPath, "wwwroot", "avatars");
                Directory.CreateDirectory(avatarFolder);

                string extension = Path.GetExtension(avatar.FileName).ToLowerInvariant();
                string fileName = $"{Guid.NewGuid():N}{extension}";
                avatarPath = Path.Combine(avatarFolder, fileName);

                await using (var file = new FileStream(avatarPath, FileMode.CreateNew))
                {
                    await avatar.CopyToAsync(file, cancellationToken);
                }

                user.AvatarUrl = $"/api/members/avatars/{fileName}";
            }

            context.Users.Add(user);
            await context.SaveChangesAsync(cancellationToken);
            memberSaved = true;
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException { Number: 2601 or 2627 } sql &&
            sql.Message.Contains("UQ_USERS_email", StringComparison.OrdinalIgnoreCase))
        {
            return Conflict(new
            {
                error = new
                {
                    code = "EMAIL_TAKEN",
                    message = "這個電子郵件已經註冊過了",
                    field = "email"
                }
            });
        }
        finally
        {
            if (!memberSaved && avatarPath is not null)
            {
                System.IO.File.Delete(avatarPath);
            }
        }

        return CreatedAtAction(nameof(GetById), new { id = user.UserId }, ToMemberResponse(user));
    }
    //==========================================================================

    [HttpPut("{id:long}")]  //PUT/api/members/{id}
    public async Task<ActionResult<MemberResponse>> Update(long id, AdminUpdateMemberRequest request,
        [FromServices] IConfiguration configuration, CancellationToken cancellationToken)
    {
        if (request.NewPassword is not null)
        {
            var resetKey = configuration["AdminMemberPassword:ResetKey"];
            if (resetKey is null || !Regex.IsMatch(resetKey, @"\A[0-9a-fA-F]{64}\z"))
            {
                return StatusCode(503, new { error = new { message = "API 尚未設定後台重設金鑰" } });
            }

            if (request.ResetKey is null || !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(resetKey), Encoding.UTF8.GetBytes(request.ResetKey)))
            {
                return StatusCode(403, new { error = new { message = "後台重設金鑰不正確" } });
            }
        }

        // 後台仍可以依指定編號編輯會員，沿用相同的欄位檢查和儲存流程。
        return await UpdateProfile(id, request, cancellationToken, onlyActiveMember: false);
    }
    //==========================================================================

    [HttpPatch("{id:long}/status")]   //PATCH /api/members/{id}/status
    public async Task<IActionResult> UpdateStatus(long id, UpdateMemberStatusRequest request, CancellationToken cancellationToken)
    {
        var status = request.Status.ToUpperInvariant();

        var updatedCount = await context.Users
            .Where(user => user.UserId == id)
            .ExecuteUpdateAsync(
                updates => updates.SetProperty(user => user.Status, status),
                cancellationToken);

        if (updatedCount == 0)
        {
            return MemberNotFound();
        }

        return NoContent();
    }

    // 會員中心和原本的會員管理共用這段，讓兩邊使用同一套資料格式。
    private async Task<ActionResult<MemberResponse>> UpdateProfile(long id, UpdateMemberRequest request, CancellationToken cancellationToken, bool onlyActiveMember)
    {
        // 手機可留空。有填寫時先去掉空白和連字號，再檢查手機格式。
        var phone = Regex.Replace(request.Phone ?? "", @"[\s-]", "");

        if (phone.Length > 0 && !Regex.IsMatch(phone, @"\A09[0-9]{8}\z"))
        {
            return BadRequest(new
            {
                error = new { code = "VALIDATION", message = "手機號碼要是 09 開頭的 10 位數字", field = "phone" }
            });
        }

        var user = await context.Users.SingleOrDefaultAsync(
            user => user.UserId == id && (!onlyActiveMember || user.Status == "ACTIVE"), cancellationToken);
        if (user is null)
        {
            return onlyActiveMember ? Unauthorized() : MemberNotFound();
        }

        user.DisplayName = request.Name.Trim();
        user.Phone = phone.Length == 0 ? null : phone;
        // SQL Server 使用大寫的性別代碼，空白或未填寫則存成 NULL。
        var gender = request.Gender?.ToUpperInvariant();
        user.Gender = gender is null or "" or "UNSAID" ? null : gender;

        // 如果收到的是管理員用的修改表單，就用 adminRequest 這個名字來讀它。
        if (request is AdminUpdateMemberRequest adminRequest)
        {
            if (adminRequest.NewPassword is not null)
            {
                user.PasswordHash = PasswordHashPrefix + PasswordHasher.HashPassword(user, adminRequest.NewPassword);
            }

            // 有傳 Email，才更新會員的 Email。收到 null 就保留原本的值。
            if (adminRequest.Email is not null)
            {
                // 先去掉 Email 前後的空白，再把英文字母統一轉成小寫。
                user.Email = adminRequest.Email.Trim().ToLowerInvariant();
            }

            // 有傳會員狀態，才更新會員的狀態。收到 null 就保留原本的值。
            if (adminRequest.Status is not null)
            {
                // 把狀態的英文字母統一轉成大寫，例如 active 會變成 ACTIVE。
                user.Status = adminRequest.Status.ToUpperInvariant();
            }
        }

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // 若資料在查詢後被刪除，依會員中心或後台的操作回傳對應錯誤。
            return onlyActiveMember ? Unauthorized() : MemberNotFound();
        }
        catch (DbUpdateException ex) when (
        ex.InnerException is SqlException { Number: 2601 or 2627 } sql &&
        sql.Message.Contains("UQ_USERS_email", StringComparison.OrdinalIgnoreCase))
        {
            return Conflict(new
            {
                error = new
                {
                    code = "EMAIL_TAKEN",
                    message = "這個電子郵件已經註冊過了",
                    field = "email"
                }
            });
        }

        return Ok(ToMemberResponse(user));
    }

    // 從 Cookie 驗證後的身分取出會員編號，再把字串轉回資料庫使用的 long。
    private bool TryGetCurrentMemberId(out long id)
    {
        return long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out id);
    }

    private static bool IsHashedPassword(string storedPassword)
    {
        // 舊密碼最多 128 碼。加上標記的雜湊更長，可以分辨兩種資料。
        return storedPassword.Length > 128 && storedPassword.StartsWith(PasswordHashPrefix, StringComparison.Ordinal);
    }

    private static bool PasswordMatches(User user, string password)
    {
        var storedPassword = user.PasswordHash;
        // 資料表裡的示範標記代表這筆資料沒有可用的密碼。
        if (string.Equals(storedPassword, DemoPasswordPlaceholder, StringComparison.Ordinal))
        {
            return false;
        }

        if (IsHashedPassword(storedPassword))
        {
            var hash = storedPassword[PasswordHashPrefix.Length..];
            return PasswordHasher.VerifyHashedPassword(user, hash, password) != PasswordVerificationResult.Failed;
        }

        // 舊會員的密碼沿用原本的比對方式。
        return string.Equals(storedPassword, password, StringComparison.Ordinal);
    }
    //==========================================================================

    [HttpDelete("{id:long}")]  //DELETE/api/members/{id}
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var user = await context.Users.SingleOrDefaultAsync(user => user.UserId == id, cancellationToken);
        if (user is null)
        {
            return MemberNotFound();
        }

        context.Users.Remove(user);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return MemberNotFound();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            return Conflict(new { error = new { code = "MEMBER_IN_USE", message = "此會員已有關聯資料，無法直接刪除" } });
        }

        return NoContent();
    }

    private NotFoundObjectResult MemberNotFound()
    {
        return NotFound(new { error = new { code = "NOT_FOUND", message = "找不到會員" } });
    }
}


[AttributeUsage(AttributeTargets.Class)]
internal sealed class DevelopmentOnlyAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var environment = context.HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        if (!environment.IsDevelopment())
        {
            context.Result = new NotFoundResult();
        }
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
