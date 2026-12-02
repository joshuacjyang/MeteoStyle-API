using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;

namespace prjMeteoStyle.Services.Community
{
    // 確認目前身分在資料庫裡真的存在、而且可以用（停權會員、停用的後台帳號都擋掉）
    public class ActorGuard
    {
        private readonly MeteoStyleContext _context;
        private readonly ICurrentActor _actor;

        public ActorGuard(MeteoStyleContext context, ICurrentActor actor)
        {
            _context = context;
            _actor = actor;
        }

        public long? MemberId => _actor.MemberId;
        public long? AdminId => _actor.AdminId;

        // 寫入動作用：會員要存在而且是 ACTIVE
        public async Task<CommunityResult<long>> RequireActiveMemberAsync()
        {
            if (_actor.MemberId is not long memberId)
                return CommunityResult<long>.Fail(CommunityStatus.Unauthorized, "LOGIN_REQUIRED", "請先登入會員");

            var status = await _context.Users
                .Where(u => u.UserId == memberId)
                .Select(u => u.Status)
                .SingleOrDefaultAsync();

            if (status == null)
                return CommunityResult<long>.Fail(CommunityStatus.Unauthorized, "LOGIN_REQUIRED", "找不到這個會員身分");
            if (status != "ACTIVE")
                return CommunityResult<long>.Fail(CommunityStatus.Forbidden, "MEMBER_SUSPENDED", "此會員已停權");

            return CommunityResult<long>.Ok(memberId);
        }

        // 後台動作用：管理員要存在而且 is_active
        public async Task<CommunityResult<long>> RequireActiveAdminAsync()
        {
            if (_actor.AdminId is not long adminId)
                return CommunityResult<long>.Fail(CommunityStatus.Unauthorized, "LOGIN_REQUIRED", "請先登入後台");

            var isActive = await _context.Admins
                .Where(a => a.AdminId == adminId)
                .Select(a => (bool?)a.IsActive)
                .SingleOrDefaultAsync();

            if (isActive == null)
                return CommunityResult<long>.Fail(CommunityStatus.Unauthorized, "LOGIN_REQUIRED", "找不到這個後台身分");
            if (isActive == false)
                return CommunityResult<long>.Fail(CommunityStatus.Forbidden, "ADMIN_INACTIVE", "此後台帳號已停用");

            return CommunityResult<long>.Ok(adminId);
        }
    }
}
