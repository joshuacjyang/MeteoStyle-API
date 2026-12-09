using System.Security.Claims;

namespace prjMeteoStyle.Services.Community
{
    // 目前呼叫 API 的人是誰。社群只讀身分，不自己做登入。
    public interface ICurrentActor
    {
        long? MemberId { get; }    // 前台會員 USERS.user_id
        long? AdminId { get; }     // 後台人員 ADMINS.admin_id
    }

    // 身分來源：
    // 1. 正式：組長的會員 JWT（POST /api/members/jwt/token 發的），sub 就是會員編號（純數字）。
    //    社群的 Controller 掛了 [CommunityIdentity]，會先用 "Bearer" scheme 驗證 JWT 再建立這個物件。
    //    也認 "member:{user_id}"、"backoffice:{admin_id}" 這種有前綴的寫法（組長 dev 分支的 AuthService 格式）。
    // 2. 本機測試（README 第 13 節允許的「測試 ID 僅限本機」）：
    //    只有 Development 環境、而且設定 Community:DevIdentity:Enabled = true 時，
    //    才讀 X-Dev-Member-Id / X-Dev-Admin-Id 標頭。預設關閉；JWT 上線後整段刪掉即可。
    public class CurrentActor : ICurrentActor
    {
        private const string MemberPrefix = "member:";
        private const string BackOfficePrefix = "backoffice:";

        public long? MemberId { get; }
        public long? AdminId { get; }

        public CurrentActor(IHttpContextAccessor accessor, IWebHostEnvironment environment, IConfiguration configuration)
        {
            var http = accessor.HttpContext;
            if (http == null) return;

            // JWT 的 sub（組長設定 MapInboundClaims = false，所以名稱就是 "sub"）
            var sub = http.User.FindFirst("sub")?.Value
                      ?? http.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (http.User.Identity?.IsAuthenticated == true && sub != null)
            {
                // 純數字：組長會員 JWT 的寫法，一律當會員
                if (long.TryParse(sub, out var plainId) && plainId > 0)
                {
                    MemberId = plainId;
                    return;
                }
                MemberId = ParseId(sub, MemberPrefix);
                AdminId = ParseId(sub, BackOfficePrefix);
                return;
            }

            var devEnabled = environment.IsDevelopment()
                             && configuration.GetValue<bool>("Community:DevIdentity:Enabled");
            if (!devEnabled) return;

            if (long.TryParse(http.Request.Headers["X-Dev-Member-Id"].ToString(), out var memberId) && memberId > 0)
                MemberId = memberId;
            if (long.TryParse(http.Request.Headers["X-Dev-Admin-Id"].ToString(), out var adminId) && adminId > 0)
                AdminId = adminId;
        }

        private static long? ParseId(string sub, string prefix)
        {
            if (!sub.StartsWith(prefix, StringComparison.Ordinal)) return null;
            return long.TryParse(sub.AsSpan(prefix.Length), out var id) && id > 0 ? id : null;
        }
    }
}
