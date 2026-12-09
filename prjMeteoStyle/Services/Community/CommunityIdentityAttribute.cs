using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Filters;

namespace prjMeteoStyle.Services.Community
{
    // 社群端點用的身分讀取：請求帶 "Authorization: Bearer ..." 時，用組長註冊的 JWT 驗證（scheme 名稱 "Bearer"）讀出會員。
    //
    // 為什麼要另外做：Program.cs 的預設驗證是會員 Cookie，而那個 Cookie 只會送到 /api/members，
    // 所以 /api/outfits 收不到 Cookie；JWT 又不是預設 scheme，不指定就不會被讀。
    // 這裡不加 [Authorize]，因為瀏覽貼文不用登入；要不要擋由各個服務自己判斷（沒身分回 401）。
    //
    // 這是授權篩選器，會在 Controller 建立之前執行，所以 CurrentActor 建立時讀到的 HttpContext.User 已經是 JWT 的身分。
    // 沒有註冊 "Bearer" scheme（例如 JWT 還沒合進來）時什麼都不做；JWT 無效或過期時也維持匿名。
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class CommunityIdentityAttribute : Attribute, IAsyncAuthorizationFilter
    {
        public const string JwtScheme = "Bearer";

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var http = context.HttpContext;
            if (http.User.Identity?.IsAuthenticated == true) return;

            var header = http.Request.Headers.Authorization.ToString();
            if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return;

            var schemes = http.RequestServices.GetRequiredService<IAuthenticationSchemeProvider>();
            if (await schemes.GetSchemeAsync(JwtScheme) == null) return;

            var result = await http.AuthenticateAsync(JwtScheme);
            if (result.Succeeded && result.Principal != null)
            {
                http.User = result.Principal;
            }
        }
    }
}
