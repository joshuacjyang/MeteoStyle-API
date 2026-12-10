using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Members;

namespace prjMeteoStyle.Controllers;

//===============================================================================
//宣告這是一個 API Controller，設定共用路徑，並套用專案現有的開發環境限制
//===============================================================================
[ApiController]
[Route("api/members/jwt")]
[DevelopmentOnly]

public sealed class MembersJwtController(MeteoStyleContext context, IOptionsMonitor<JwtBearerOptions> jwtOptions) : ControllerBase
{
    //============================================================================
    //會員登入後，使用會員 Cookie 取得 JWT Access Token
    //============================================================================
    [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
    [HttpPost("token")]  //POST /api/members/jwt/token
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> CreateToken(CancellationToken cancellationToken)
    {
        // 從已驗證的會員 Cookie 取出會員編號。
        string? memberIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(memberIdText, out long memberId))
        {
            return Unauthorized();
        }

        // 確認會員目前仍是啟用狀態。
        bool isActiveMember = await context.Users.AnyAsync(
            user => user.UserId == memberId && user.Status == "ACTIVE",
            cancellationToken);

        if (!isActiveMember)
        {
            return Unauthorized();
        }

        // 沿用 Program.cs 裡已註冊的發行者、使用對象及金鑰。
        var validationSettings = jwtOptions.Get(JwtBearerDefaults.AuthenticationScheme).TokenValidationParameters;

        var signingKey = validationSettings.IssuerSigningKey;

        if (signingKey is null)
        {
            return Problem(
                title: "尚未設定 JWT 簽章金鑰。",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        //用目前的 UTC 時間加五分鐘，作為 JWT 的到期時間。
        DateTime expiresAtUtc = DateTime.UtcNow.AddMinutes(15);

        var tokenInformation = new SecurityTokenDescriptor
        {
            Issuer = validationSettings.ValidIssuer,  //Issuer 是發行者
            Audience = validationSettings.ValidAudience,  //Audience 是使用對象
            Expires = expiresAtUtc,  //Expires 是到期時間
            Claims = new Dictionary<string, object>  //Claims 是 JWT 的內容，Claims 裡的 sub 放會員編號
            {
                { JwtRegisteredClaimNames.Sub, memberId.ToString() }
            },
            SigningCredentials = new SigningCredentials(signingKey,SecurityAlgorithms.HmacSha256) //用哪一把金鑰，以及用哪一種演算法簽章
        };

        string accessToken = new JsonWebTokenHandler().CreateToken(tokenInformation);

        return Ok(new { accessToken, expiresAtUtc });
    }

    //============================================================================
    //驗證 JWT 後，依會員編號查詢自己的基本資料。
    //============================================================================
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [HttpGet("me")]  //Get/api/members/jwt/me
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<MemberResponse>> GetMe(CancellationToken cancellationToken)
    {
        // JWT 通過驗證後，從 JWT中的sub 欄位取得會員編號。如果找不到編號，或是這串字沒辦法轉成數字 (long)，直接踢出去（401 未授權）
        string? memberIdText = User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!long.TryParse(memberIdText, out long memberId))
        {
            return Unauthorized();
        }

        // 按照既有會員 API 的格式，挑出要回傳給前端的欄位。
        var member = await context.Users
            .AsNoTracking()
            .Where(user => user.UserId == memberId && user.Status == "ACTIVE")
            .Select(user => new MemberResponse(
                user.UserId,
                user.DisplayName,
                user.Email,
                user.Phone ?? "",
                user.Gender ?? "unsaid",
                user.AvatarUrl,
                DateTime.SpecifyKind(user.CreatedAt, DateTimeKind.Utc)))
            .SingleOrDefaultAsync(cancellationToken); //撈出這唯一一筆，並綁上「緊急停止鈕」

        // 如果資料庫裡找不到這個人（例如帳號被停權或刪掉了），一樣回傳 401
        if (member is null)
        {
            return Unauthorized();
        }

        // 全部過關！回傳 200 OK 與你的會員資訊
        return Ok(member);
    }

}