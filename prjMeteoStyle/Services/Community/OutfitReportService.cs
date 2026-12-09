using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Community;
using prjMeteoStyle.Models;
using static prjMeteoStyle.Services.Community.CommunityCodes;

namespace prjMeteoStyle.Services.Community
{
    public interface IOutfitReportService
    {
        Task<CommunityResult<OutfitReportDto>> CreateAsync(long outfitId, OutfitReportCreateDto dto);
        Task<CommunityResult<PagedResult<OutfitReportDto>>> AdminListAsync(string? status, long? outfitId, int page, int pageSize);
        Task<CommunityResult> HandleAsync(long reportId, OutfitReportHandleDto dto);
    }

    public class OutfitReportService : IOutfitReportService
    {
        private readonly MeteoStyleContext _context;
        private readonly ActorGuard _guard;

        public OutfitReportService(MeteoStyleContext context, ActorGuard guard)
        {
            _context = context;
            _guard = guard;
        }

        // 會員檢舉一篇已發布的貼文
        public async Task<CommunityResult<OutfitReportDto>> CreateAsync(long outfitId, OutfitReportCreateDto dto)
        {
            var member = await _guard.RequireActiveMemberAsync();
            if (!member.IsSuccess) return CommunityResult<OutfitReportDto>.From(member);
            var memberId = member.Value;

            var post = await _context.OutfitPosts.AsNoTracking()
                .Where(p => p.OutfitId == outfitId && p.Status == Published && p.DeletedAt == null)
                .Select(p => new { p.AuthorUserId })
                .SingleOrDefaultAsync();
            if (post == null)
                return CommunityResult<OutfitReportDto>.Fail(CommunityStatus.NotFound, "NOT_FOUND", "找不到這篇穿搭");

            if (post.AuthorUserId == memberId)
                return CommunityResult<OutfitReportDto>.Fail(CommunityStatus.Conflict, "OWN_POST", "不能檢舉自己的貼文");

            if (dto.ReasonCode == "OTHER" && string.IsNullOrWhiteSpace(dto.Detail))
                return CommunityResult<OutfitReportDto>.Fail(CommunityStatus.Invalid, "DETAIL_REQUIRED", "原因選「其他」時要填寫說明");

            // 同一個人對同一篇只能有一筆還沒處理的檢舉。資料表沒有唯一索引擋，
            // 所以用 UPDLOCK + HOLDLOCK 讀取：同時送出的第二個請求會等第一個交易結束，再看到那一筆
            await using var tx = await _context.Database.BeginTransactionAsync();
            var openCount = (await _context.Database.SqlQuery<int>(
                    $"SELECT COUNT(*) AS Value FROM OUTFIT_REPORTS WITH (UPDLOCK, HOLDLOCK) WHERE outfit_id = {outfitId} AND reporter_user_id = {memberId} AND status = {ReportOpen}")
                .ToListAsync()).Single();
            if (openCount > 0)
                return CommunityResult<OutfitReportDto>.Fail(CommunityStatus.Conflict, "ALREADY_REPORTED", "你已經檢舉過這篇，正在等待處理");

            var report = new OutfitReport
            {
                OutfitId = outfitId,
                ReporterUserId = memberId,
                ReasonCode = dto.ReasonCode,
                Detail = string.IsNullOrWhiteSpace(dto.Detail) ? null : dto.Detail.Trim(),
                Status = ReportOpen,
                CreatedAt = DateTime.UtcNow
            };
            _context.OutfitReports.Add(report);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            var created = await Project(_context.OutfitReports.Where(r => r.ReportId == report.ReportId)).SingleAsync();
            return CommunityResult<OutfitReportDto>.Ok(MarkUtc(created));
        }

        public async Task<CommunityResult<PagedResult<OutfitReportDto>>> AdminListAsync(string? status, long? outfitId, int page, int pageSize)
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return CommunityResult<PagedResult<OutfitReportDto>>.From(admin);

            page = Math.Clamp(page, 1, 100_000);
            pageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 50);

            var query = _context.OutfitReports.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(r => r.Status == status);
            if (outfitId != null) query = query.Where(r => r.OutfitId == outfitId);

            var total = await query.CountAsync();
            var items = await Project(query.OrderBy(r => r.Status == ReportOpen ? 0 : 1)
                    .ThenByDescending(r => r.CreatedAt).ThenByDescending(r => r.ReportId)
                    .Skip((page - 1) * pageSize).Take(pageSize))
                .ToListAsync();

            return CommunityResult<PagedResult<OutfitReportDto>>.Ok(new PagedResult<OutfitReportDto>
            {
                Items = items.Select(MarkUtc).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            });
        }

        // 處理檢舉：OPEN → RESOLVED / DISMISSED；RESOLVED 可以順便隱藏貼文
        public async Task<CommunityResult> HandleAsync(long reportId, OutfitReportHandleDto dto)
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return admin;

            var report = await _context.OutfitReports.AsNoTracking()
                .SingleOrDefaultAsync(r => r.ReportId == reportId);
            if (report == null)
                return CommunityResult.Fail(CommunityStatus.NotFound, "NOT_FOUND", "找不到這筆檢舉");
            if (report.Status != ReportOpen)
                return CommunityResult.Fail(CommunityStatus.Conflict, "ALREADY_HANDLED", "這筆檢舉已經處理過了");
            if (dto.HidePost && dto.Result != ReportResolved)
                return CommunityResult.Fail(CommunityStatus.Invalid, "HIDE_NEEDS_RESOLVED", "只有「檢舉成立」才能隱藏貼文");

            // 兩位管理員同時處理同一筆：條件式更新只會成功一次，後到的回 409
            await using var tx = await _context.Database.BeginTransactionAsync();
            var handled = await _context.OutfitReports
                .Where(r => r.ReportId == reportId && r.Status == ReportOpen)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.Status, dto.Result)
                    .SetProperty(r => r.HandledByAdminId, admin.Value)
                    .SetProperty(r => r.HandledAt, DateTime.UtcNow));
            if (handled != 1)
                return CommunityResult.Fail(CommunityStatus.Conflict, "ALREADY_HANDLED", "這筆檢舉已經處理過了");

            if (dto.HidePost)
            {
                await _context.OutfitPosts
                    .Where(p => p.OutfitId == report.OutfitId && p.Status == Published && p.DeletedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, Hidden));
            }
            await tx.CommitAsync();
            return CommunityResult.Ok();
        }

        private static IQueryable<OutfitReportDto> Project(IQueryable<OutfitReport> query) =>
            query.Select(r => new OutfitReportDto
            {
                ReportId = r.ReportId,
                OutfitId = r.OutfitId,
                OutfitTitle = r.Outfit.Title,
                OutfitStatus = r.Outfit.Status,
                ReporterUserId = r.ReporterUserId,
                ReporterDisplayName = r.ReporterUser.DisplayName,
                ReasonCode = r.ReasonCode,
                Detail = r.Detail,
                Status = r.Status,
                HandledByAdminId = r.HandledByAdminId,
                HandledAt = r.HandledAt,
                CreatedAt = r.CreatedAt
            });

        private static OutfitReportDto MarkUtc(OutfitReportDto dto)
        {
            dto.CreatedAt = DateTime.SpecifyKind(dto.CreatedAt, DateTimeKind.Utc);
            if (dto.HandledAt != null) dto.HandledAt = DateTime.SpecifyKind(dto.HandledAt.Value, DateTimeKind.Utc);
            return dto;
        }
    }
}
