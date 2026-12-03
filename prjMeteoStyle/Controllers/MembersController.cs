//建立 LINQ 表達式，例如會員資料的轉換規則
using System.Linq.Expressions;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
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

namespace prjMeteoStyle.Controllers;

//告訴系統這是 Web API
[ApiController]
//設定 API 網址，這個 Controller 的基本網址為：/api/members(注意後面沒有斜線)
[Route("api/members")]
//只允許在開發環境使用
[DevelopmentOnly]
public sealed class MembersController(
    MeteoStyleContext context,
    IPasswordHasher<User> passwordHasher) : ControllerBase
{
    // 辨認前一版已經存入的密碼格式，讓這些會員仍可登入。
    private const string PreviousHashPrefix = "MeteoStyle | ASP.NET Core Identity PasswordHasher v1:";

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
    public async Task<ActionResult<MemberResponse>> Login(LoginMemberRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await context.Users
            .SingleOrDefaultAsync(user => user.Email == email && user.Status == "ACTIVE", cancellationToken);

        if (user is null)
        {
            return InvalidLogin();
        }

        var storedPassword = user.PasswordHash;
        // 比對資料庫存的密碼和登入表單輸入的密碼，區分大小寫
        // 完全相同時回傳 true，否則回傳 false。
        var passwordMatches = string.Equals(storedPassword, request.Password, StringComparison.Ordinal);
        if (storedPassword.Length > 128 && storedPassword.StartsWith(PreviousHashPrefix, StringComparison.Ordinal))
        {
            var previousHash = storedPassword[PreviousHashPrefix.Length..];
            passwordMatches = passwordHasher.VerifyHashedPassword(user, previousHash, request.Password)
                != PasswordVerificationResult.Failed;
        }

        if (!passwordMatches)
        {
            return InvalidLogin();
        }

        // Cookie 記住會員編號，下一次請求就能知道是哪位會員。
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString())],
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = request.Remember });

        return Ok(ToMemberResponse(user));
    }

    [Authorize]
    [HttpGet("me")]    // GET /api/members/me
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<MemberResponse>> GetMe(CancellationToken cancellationToken)
    {
        if (!long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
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

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    private UnauthorizedObjectResult InvalidLogin()
    {
        return Unauthorized(new { error = new { code = "INVALID_LOGIN", message = "電子郵件或密碼不正確" } });
    }

    [HttpGet]
    public async Task<ActionResult<List<MemberResponse>>> GetAll(CancellationToken cancellationToken)
    {
        return await context.Users
            .AsNoTracking()
            .OrderBy(user => user.UserId)
            .Select(MemberProjection)
            .ToListAsync(cancellationToken);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<MemberResponse>> GetById(long id, CancellationToken cancellationToken)
    {
        var member = await context.Users
            .AsNoTracking()
            .Where(user => user.UserId == id)
            .Select(MemberProjection)
            .SingleOrDefaultAsync(cancellationToken);

        return member is null ? MemberNotFound() : Ok(member);
    }

    [HttpPost]
    public async Task<ActionResult<MemberResponse>> Create(CreateMemberRequest request, CancellationToken cancellationToken)
    {
        var user = new User
        {
            DisplayName = request.Name.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            PasswordHash = request.Password,
        };
        context.Users.Add(user);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException { Number: 2601 or 2627 } sql &&
            sql.Message.Contains("UQ_USERS_email", StringComparison.OrdinalIgnoreCase))
        {
            return Conflict(new { error = new { code = "EMAIL_TAKEN", message = "這個電子郵件已經註冊過了", field = "email" } });
        }

        return CreatedAtAction(nameof(GetById), new { id = user.UserId }, ToMemberResponse(user));
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<MemberResponse>> Update(long id, UpdateMemberRequest request, CancellationToken cancellationToken)
    {
        var phone = Regex.Replace(request.Phone ?? "", @"[\s-]", "");
        if (phone.Length > 0 && !Regex.IsMatch(phone, @"\A09[0-9]{8}\z"))
        {
            return BadRequest(new
            {
                error = new { code = "VALIDATION", message = "手機號碼要是 09 開頭的 10 位數字", field = "phone" }
            });
        }

        var user = await context.Users.SingleOrDefaultAsync(user => user.UserId == id, cancellationToken);
        if (user is null)
        {
            return MemberNotFound();
        }

        user.DisplayName = request.Name.Trim();
        user.Phone = phone.Length == 0 ? null : phone;
        user.Gender = request.Gender is null or "" or "unsaid" ? null : request.Gender;

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return MemberNotFound();
        }

        return Ok(ToMemberResponse(user));
    }

    [HttpDelete("{id:long}")]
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
