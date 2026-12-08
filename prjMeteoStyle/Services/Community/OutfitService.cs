using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Community;
using prjMeteoStyle.Models;
using static prjMeteoStyle.Services.Community.CommunityCodes;

namespace prjMeteoStyle.Services.Community
{
    public interface IOutfitService
    {
        // 前台
        Task<PagedResult<OutfitCardDto>> GetPublishedAsync(long? themeId, string? occasion, string? sort, int page, int pageSize, long? productId = null);
        Task<CommunityResult<OutfitDetailDto>> GetDetailAsync(long id);
        Task<CommunityResult<PagedResult<OutfitCardDto>>> GetMineAsync(string? status, int page, int pageSize);
        Task<CommunityResult<OutfitDetailDto>> CreateDraftAsync(OutfitSaveDto dto);
        Task<CommunityResult> UpdateDraftAsync(long id, OutfitSaveDto dto);
        Task<CommunityResult> SubmitAsync(long id);
        Task<CommunityResult> DeleteOwnAsync(long id);
        Task<CommunityResult<OutfitLikeStateDto>> LikeAsync(long id);
        Task<CommunityResult<OutfitLikeStateDto>> UnlikeAsync(long id);

        // 後台
        Task<CommunityResult<PagedResult<OutfitCardDto>>> AdminListAsync(string? status, string? sourceType, bool includeDeleted, int page, int pageSize);
        Task<CommunityResult<OutfitDetailDto>> AdminGetDetailAsync(long id);
        Task<CommunityResult<OutfitDetailDto>> AdminCreateOfficialAsync(OutfitSaveDto dto);
        Task<CommunityResult> ReviewAsync(long id, OutfitReviewDto dto);
        Task<CommunityResult> HideAsync(long id);
        Task<CommunityResult> RestoreAsync(long id);
        Task<CommunityResult> AdminDeleteAsync(long id);
    }

    public class OutfitLikeStateDto
    {
        public long OutfitId { get; set; }
        public bool LikedByMe { get; set; }
        public int LikeCount { get; set; }
    }

    public class OutfitService : IOutfitService
    {
        private const int DefaultPageSize = 12;
        private const int MaxPageSize = 50;

        private readonly MeteoStyleContext _context;
        private readonly ActorGuard _guard;

        public OutfitService(MeteoStyleContext context, ActorGuard guard)
        {
            _context = context;
            _guard = guard;
        }

        // ================================
        // 前台：瀏覽
        // ================================

        public async Task<PagedResult<OutfitCardDto>> GetPublishedAsync(
            long? themeId, string? occasion, string? sort, int page, int pageSize, long? productId = null)
        {
            var query = _context.OutfitPosts.AsNoTracking()
                .Where(p => p.Status == Published && p.DeletedAt == null);

            if (themeId != null) query = query.Where(p => p.ThemeId == themeId);
            if (!string.IsNullOrWhiteSpace(occasion)) query = query.Where(p => p.Occasion == occasion);
            // 商品頁「穿這件的人」：有標到這件商品的貼文
            if (productId != null) query = query.Where(p => p.OutfitItems.Any(i => i.ProductId == productId));

            query = sort == "popular"
                ? query.OrderByDescending(p => p.LikeCount).ThenByDescending(p => p.PublishedAt).ThenByDescending(p => p.OutfitId)
                : query.OrderByDescending(p => p.PublishedAt).ThenByDescending(p => p.OutfitId);

            return await PageAsync(query, page, pageSize, _guard.MemberId, includePrivate: false);
        }

        public async Task<CommunityResult<OutfitDetailDto>> GetDetailAsync(long id)
        {
            var detail = await LoadDetailAsync(id, _guard.MemberId);
            if (detail == null || detail.DeletedAt != null)
                return NotFound<OutfitDetailDto>();

            var isAuthor = _guard.MemberId != null && detail.Author.UserId == _guard.MemberId;

            // 還沒發布的貼文只有作者看得到；對其他人一律當作不存在
            if (detail.Status != Published && !isAuthor)
                return NotFound<OutfitDetailDto>();

            if (!isAuthor)
            {
                detail.RejectReason = null;
                if (!detail.ShowBodyInfo)
                {
                    detail.HeightCm = null;
                    detail.WeightKg = null;
                }
            }
            detail.DeletedAt = null;
            return CommunityResult<OutfitDetailDto>.Ok(detail);
        }

        public async Task<CommunityResult<PagedResult<OutfitCardDto>>> GetMineAsync(string? status, int page, int pageSize)
        {
            var member = await _guard.RequireActiveMemberAsync();
            if (!member.IsSuccess) return CommunityResult<PagedResult<OutfitCardDto>>.From(member);
            var memberId = member.Value;

            var query = _context.OutfitPosts.AsNoTracking()
                .Where(p => p.AuthorUserId == memberId && p.DeletedAt == null);
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(p => p.Status == status);
            query = query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.OutfitId);

            var result = await PageAsync(query, page, pageSize, memberId, includePrivate: true);
            return CommunityResult<PagedResult<OutfitCardDto>>.Ok(result);
        }

        // ================================
        // 前台：會員發文
        // ================================

        public async Task<CommunityResult<OutfitDetailDto>> CreateDraftAsync(OutfitSaveDto dto)
        {
            var member = await _guard.RequireActiveMemberAsync();
            if (!member.IsSuccess) return CommunityResult<OutfitDetailDto>.From(member);

            var invalid = await ValidateAsync(dto, requireImage: false, OutfitImageStore.MemberTag(member.Value));
            if (invalid != null) return CommunityResult<OutfitDetailDto>.From(invalid);

            var post = new OutfitPost
            {
                SourceType = SourceMember,
                AuthorUserId = member.Value,
                Status = Draft,
                CreatedAt = DateTime.UtcNow
            };
            ApplyContent(post, dto);
            _context.OutfitPosts.Add(post);
            await _context.SaveChangesAsync();

            return CommunityResult<OutfitDetailDto>.Ok((await LoadDetailAsync(post.OutfitId, member.Value))!);
        }

        // 只有草稿或被退回的貼文可以改；圖片和單品整批換掉
        public async Task<CommunityResult> UpdateDraftAsync(long id, OutfitSaveDto dto)
        {
            var member = await _guard.RequireActiveMemberAsync();
            if (!member.IsSuccess) return member;

            var post = await _context.OutfitPosts
                .Include(p => p.OutfitImages)
                .Include(p => p.OutfitItems)
                .AsSplitQuery()
                .SingleOrDefaultAsync(p => p.OutfitId == id && p.DeletedAt == null);
            if (post == null || post.AuthorUserId != member.Value) return NotFound();

            if (post.Status != Draft && post.Status != Rejected)
                return CommunityResult.Fail(CommunityStatus.Conflict, "NOT_EDITABLE", "只有草稿或被退回的貼文可以修改");

            var invalid = await ValidateAsync(dto, requireImage: false, OutfitImageStore.MemberTag(member.Value));
            if (invalid != null) return invalid;

            // 先刪單品再刪圖片（單品指向圖片），再寫入新內容；兩步包在同一個交易
            await using var tx = await _context.Database.BeginTransactionAsync();

            // 鎖住這一列並再確認一次狀態：讀取之後若已被送審、核准，就不能再改內容
            if (!await LockPostAsync(id, Draft, Rejected))
                return CommunityResult.Fail(CommunityStatus.Conflict, "NOT_EDITABLE", "只有草稿或被退回的貼文可以修改");

            _context.OutfitItems.RemoveRange(post.OutfitItems);
            _context.OutfitImages.RemoveRange(post.OutfitImages);
            await _context.SaveChangesAsync();
            post.OutfitItems.Clear();
            post.OutfitImages.Clear();

            ApplyContent(post, dto);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return CommunityResult.Ok();
        }

        // 送審：草稿或被退回 → 待審核
        public async Task<CommunityResult> SubmitAsync(long id)
        {
            var member = await _guard.RequireActiveMemberAsync();
            if (!member.IsSuccess) return member;

            var post = await _context.OutfitPosts
                .SingleOrDefaultAsync(p => p.OutfitId == id && p.DeletedAt == null);
            if (post == null || post.AuthorUserId != member.Value) return NotFound();

            await using var tx = await _context.Database.BeginTransactionAsync();
            if (!await LockPostAsync(id, Draft, Rejected))
                return CommunityResult.Fail(CommunityStatus.Conflict, "NOT_SUBMITTABLE", "只有草稿或被退回的貼文可以送審");

            if (!await _context.OutfitImages.AnyAsync(i => i.OutfitId == id))
                return CommunityResult.Fail(CommunityStatus.Invalid, "IMAGE_REQUIRED", "送審前至少要有一張照片");

            if (!await _context.StyleThemes.AnyAsync(t => t.ThemeId == post.ThemeId && t.IsActive))
                return CommunityResult.Fail(CommunityStatus.Invalid, "THEME_INACTIVE", "這個風格主題已停用，請換一個主題");

            post.Status = Pending;
            post.SubmittedAt = DateTime.UtcNow;
            post.RejectReason = null;
            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return CommunityResult.Ok();
        }

        // 作者自己刪除（軟刪除，任何狀態都可以）
        public async Task<CommunityResult> DeleteOwnAsync(long id)
        {
            var member = await _guard.RequireActiveMemberAsync();
            if (!member.IsSuccess) return member;

            var post = await _context.OutfitPosts
                .SingleOrDefaultAsync(p => p.OutfitId == id && p.DeletedAt == null);
            if (post == null || post.AuthorUserId != member.Value) return NotFound();

            post.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return CommunityResult.Ok();
        }

        // ================================
        // 前台：按讚（重複按讚、重複收回都不算錯）
        // ================================

        public async Task<CommunityResult<OutfitLikeStateDto>> LikeAsync(long id)
        {
            var member = await _guard.RequireActiveMemberAsync();
            if (!member.IsSuccess) return CommunityResult<OutfitLikeStateDto>.From(member);
            var memberId = member.Value;

            var visible = await _context.OutfitPosts
                .AnyAsync(p => p.OutfitId == id && p.Status == Published && p.DeletedAt == null);
            if (!visible) return NotFound<OutfitLikeStateDto>();

            if (!await _context.OutfitLikes.AnyAsync(l => l.OutfitId == id && l.UserId == memberId))
            {
                await using var tx = await _context.Database.BeginTransactionAsync();
                try
                {
                    _context.OutfitLikes.Add(new OutfitLike { OutfitId = id, UserId = memberId, CreatedAt = DateTime.UtcNow });
                    await _context.SaveChangesAsync();
                    await _context.OutfitPosts
                        .Where(p => p.OutfitId == id)
                        .ExecuteUpdateAsync(s => s.SetProperty(p => p.LikeCount, p => p.LikeCount + 1));
                    await tx.CommitAsync();
                }
                catch (DbUpdateException ex) when (IsUniqueViolation(ex))
                {
                    // 同一個人同時按兩次：另一個請求已經按讚成功，當作成功
                    await tx.RollbackAsync();
                    _context.ChangeTracker.Clear();
                }
            }

            return CommunityResult<OutfitLikeStateDto>.Ok(await LikeStateAsync(id, memberId));
        }

        public async Task<CommunityResult<OutfitLikeStateDto>> UnlikeAsync(long id)
        {
            var member = await _guard.RequireActiveMemberAsync();
            if (!member.IsSuccess) return CommunityResult<OutfitLikeStateDto>.From(member);
            var memberId = member.Value;

            // 跟按讚一樣只認已發布的貼文，免得用收回讚去探未發布或隱藏的貼文
            if (!await _context.OutfitPosts.AnyAsync(p => p.OutfitId == id && p.Status == Published && p.DeletedAt == null))
                return NotFound<OutfitLikeStateDto>();

            await using (var tx = await _context.Database.BeginTransactionAsync())
            {
                var removed = await _context.OutfitLikes
                    .Where(l => l.OutfitId == id && l.UserId == memberId)
                    .ExecuteDeleteAsync();
                if (removed > 0)
                {
                    await _context.OutfitPosts
                        .Where(p => p.OutfitId == id && p.LikeCount > 0)
                        .ExecuteUpdateAsync(s => s.SetProperty(p => p.LikeCount, p => p.LikeCount - 1));
                }
                await tx.CommitAsync();
            }

            return CommunityResult<OutfitLikeStateDto>.Ok(await LikeStateAsync(id, memberId));
        }

        // ================================
        // 後台
        // ================================

        public async Task<CommunityResult<PagedResult<OutfitCardDto>>> AdminListAsync(
            string? status, string? sourceType, bool includeDeleted, int page, int pageSize)
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return CommunityResult<PagedResult<OutfitCardDto>>.From(admin);

            var query = _context.OutfitPosts.AsNoTracking().AsQueryable();
            if (!includeDeleted) query = query.Where(p => p.DeletedAt == null);
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(p => p.Status == status);
            if (!string.IsNullOrWhiteSpace(sourceType)) query = query.Where(p => p.SourceType == sourceType);

            // 待審核的照送審先後排，其他的照建立時間新到舊
            query = status == Pending
                ? query.OrderBy(p => p.SubmittedAt).ThenBy(p => p.OutfitId)
                : query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.OutfitId);

            var result = await PageAsync(query, page, pageSize, memberId: null, includePrivate: true);
            return CommunityResult<PagedResult<OutfitCardDto>>.Ok(result);
        }

        public async Task<CommunityResult<OutfitDetailDto>> AdminGetDetailAsync(long id)
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return CommunityResult<OutfitDetailDto>.From(admin);

            var detail = await LoadDetailAsync(id, memberId: null);
            return detail == null ? NotFound<OutfitDetailDto>() : CommunityResult<OutfitDetailDto>.Ok(detail);
        }

        // 官方貼文：後台直接發布，不經審核
        public async Task<CommunityResult<OutfitDetailDto>> AdminCreateOfficialAsync(OutfitSaveDto dto)
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return CommunityResult<OutfitDetailDto>.From(admin);

            var invalid = await ValidateAsync(dto, requireImage: true, OutfitImageStore.AdminTag(admin.Value));
            if (invalid != null) return CommunityResult<OutfitDetailDto>.From(invalid);

            var now = DateTime.UtcNow;
            var post = new OutfitPost
            {
                SourceType = SourceOfficial,
                AuthorAdminId = admin.Value,
                Status = Published,
                CreatedAt = now,
                SubmittedAt = now,
                PublishedAt = now
            };
            ApplyContent(post, dto);
            _context.OutfitPosts.Add(post);
            await _context.SaveChangesAsync();

            return CommunityResult<OutfitDetailDto>.Ok((await LoadDetailAsync(post.OutfitId, memberId: null))!);
        }

        // 審核：待審核 → 已發布 / 已退回
        public async Task<CommunityResult> ReviewAsync(long id, OutfitReviewDto dto)
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return admin;

            var post = await _context.OutfitPosts.SingleOrDefaultAsync(p => p.OutfitId == id && p.DeletedAt == null);
            if (post == null) return NotFound();
            if (post.Status != Pending)
                return CommunityResult.Fail(CommunityStatus.Conflict, "NOT_PENDING", "只有待審核的貼文可以審核");
            if (!dto.Approve && string.IsNullOrWhiteSpace(dto.RejectReason))
                return CommunityResult.Fail(CommunityStatus.Invalid, "REJECT_REASON_REQUIRED", "退回時要填寫原因");

            // 兩位管理員同時審同一篇時，只有先鎖到的那位算數
            await using var tx = await _context.Database.BeginTransactionAsync();
            if (!await LockPostAsync(id, Pending))
                return CommunityResult.Fail(CommunityStatus.Conflict, "NOT_PENDING", "只有待審核的貼文可以審核");

            var now = DateTime.UtcNow;
            if (dto.Approve)
            {
                post.Status = Published;
                post.PublishedAt = now;
                post.RejectReason = null;
            }
            else
            {
                post.Status = Rejected;
                post.RejectReason = dto.RejectReason!.Trim();
            }
            post.ReviewedByAdminId = admin.Value;
            post.ReviewedAt = now;
            await _context.SaveChangesAsync();
            await tx.CommitAsync();
            return CommunityResult.Ok();
        }

        public Task<CommunityResult> HideAsync(long id) =>
            ChangeStatusAsync(id, from: Published, to: Hidden, "只有已發布的貼文可以隱藏");

        public Task<CommunityResult> RestoreAsync(long id) =>
            ChangeStatusAsync(id, from: Hidden, to: Published, "只有已隱藏的貼文可以恢復");

        public async Task<CommunityResult> AdminDeleteAsync(long id)
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return admin;

            var post = await _context.OutfitPosts.SingleOrDefaultAsync(p => p.OutfitId == id && p.DeletedAt == null);
            if (post == null) return NotFound();

            post.DeletedAt = DateTime.UtcNow;
            post.DeletedByAdminId = admin.Value;
            await _context.SaveChangesAsync();
            return CommunityResult.Ok();
        }

        private async Task<CommunityResult> ChangeStatusAsync(long id, string from, string to, string conflictMessage)
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return admin;

            var post = await _context.OutfitPosts.SingleOrDefaultAsync(p => p.OutfitId == id && p.DeletedAt == null);
            if (post == null) return NotFound();
            if (post.Status != from)
                return CommunityResult.Fail(CommunityStatus.Conflict, "STATUS_CONFLICT", conflictMessage);

            // 條件式更新：狀態在這中間被別人改掉就不動
            var changed = await _context.OutfitPosts
                .Where(p => p.OutfitId == id && p.DeletedAt == null && p.Status == from)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, to));
            return changed == 1
                ? CommunityResult.Ok()
                : CommunityResult.Fail(CommunityStatus.Conflict, "STATUS_CONFLICT", conflictMessage);
        }

        // 在交易裡鎖住一篇貼文的那一列，同時確認它還在指定的狀態；回 false 表示狀態已經變了。
        // 用「把 status 設成自己」的 UPDATE 取得排他鎖，鎖到交易結束。
        private async Task<bool> LockPostAsync(long id, params string[] statuses)
        {
            var rows = await _context.OutfitPosts
                .Where(p => p.OutfitId == id && p.DeletedAt == null && statuses.Contains(p.Status))
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, p => p.Status));
            return rows == 1;
        }

        // ================================
        // 共用：驗證、寫入內容、查詢投影
        // ================================

        // DataAnnotations 擋不到的規則；全部通過回 null
        // ownerTag：目前這個人上傳的照片檔名開頭（會員 m{id}、後台 a{id}），見 OutfitImageStore
        private async Task<CommunityResult?> ValidateAsync(OutfitSaveDto dto, bool requireImage, string ownerTag)
        {
            CommunityResult Invalid(string code, string message) =>
                CommunityResult.Fail(CommunityStatus.Invalid, code, message);

            if (!await _context.StyleThemes.AnyAsync(t => t.ThemeId == dto.ThemeId && t.IsActive))
                return Invalid("THEME_NOT_FOUND", "找不到這個風格主題，或主題已停用");

            if (requireImage && dto.Images.Count == 0)
                return Invalid("IMAGE_REQUIRED", "至少要有一張照片");
            if (dto.Images.Count > MaxImagesPerPost)
                return Invalid("TOO_MANY_IMAGES", $"照片最多 {MaxImagesPerPost} 張");
            if (dto.Items.Count > MaxItemsPerPost)
                return Invalid("TOO_MANY_ITEMS", $"單品最多 {MaxItemsPerPost} 件");
            if (dto.Images.Any(i => string.IsNullOrWhiteSpace(i.ImageUrl)))
                return Invalid("IMAGE_URL_REQUIRED", "照片網址不能空白");
            // 只收站內路徑（上傳端點回傳的 /api/outfits/images/...，或站內既有的 / 開頭路徑）。
            // 外部網址會讓看貼文的人去別的網站載圖（洩漏 IP），也可能讓後台帶著身分去抓別人的網址
            if (dto.Images.Any(i => !IsSitePath(i.ImageUrl.Trim())))
                return Invalid("IMAGE_URL_INVALID", "照片要用本站上傳的照片");
            // 上傳的照片只能用自己上傳的：不然別人可以把被隱藏貼文的照片網址放進自己的貼文，讓它重新公開。
            // 會員只能用自己上傳的；後台另外可以用站內既有的路徑（例如示範資料的 /assets/...）
            var isAdmin = ownerTag.StartsWith('a');
            foreach (var image in dto.Images)
            {
                var url = image.ImageUrl.Trim();
                var uploaded = url.StartsWith(OutfitImageStore.UrlPrefix, StringComparison.Ordinal);
                if (uploaded ? !OutfitImageStore.IsOwnedBy(url, ownerTag) : !isAdmin)
                    return Invalid("IMAGE_NOT_OWNED", "只能使用自己上傳的照片");
            }

            for (var n = 0; n < dto.Items.Count; n++)
            {
                var item = dto.Items[n];
                var label = $"第 {n + 1} 件單品";

                if (item.ProductId == null && string.IsNullOrWhiteSpace(item.CustomName))
                    return Invalid("ITEM_NAME_REQUIRED", $"{label}：請選站內商品，或填寫單品名稱");
                if (item.VariantId != null && item.ProductId == null)
                    return Invalid("VARIANT_WITHOUT_PRODUCT", $"{label}：指定規格時要同時指定商品");
                if (item.ImageIndex != null && (item.ImageIndex < 0 || item.ImageIndex >= dto.Images.Count))
                    return Invalid("IMAGE_INDEX_OUT_OF_RANGE", $"{label}：標記的照片不存在");
                if ((item.PosX == null) != (item.PosY == null))
                    return Invalid("POSITION_INCOMPLETE", $"{label}：標記位置要同時有 X 和 Y");
                if (item.PosX != null && item.ImageIndex == null)
                    return Invalid("POSITION_WITHOUT_IMAGE", $"{label}：有標記位置就要指定是哪一張照片");
            }

            // 商品與規格要存在，規格要屬於該商品
            var productIds = dto.Items.Where(i => i.ProductId != null).Select(i => i.ProductId!.Value).Distinct().ToList();
            if (productIds.Count > 0)
            {
                // 還沒上架（PENDING）的商品不能標，免得用標記去探未公開的商品名稱
                var found = await _context.Products
                    .Where(p => productIds.Contains(p.ProductId) && p.Status != "PENDING")
                    .Select(p => p.ProductId).ToListAsync();
                if (found.Count != productIds.Count)
                    return Invalid("PRODUCT_NOT_FOUND", "有單品指向不存在或尚未上架的商品");
            }

            var variantPairs = dto.Items.Where(i => i.VariantId != null)
                .Select(i => new { ProductId = i.ProductId!.Value, VariantId = i.VariantId!.Value })
                .Distinct().ToList();
            if (variantPairs.Count > 0)
            {
                var variantIds = variantPairs.Select(v => v.VariantId).ToList();
                var variants = await _context.ProductVariants
                    .Where(v => variantIds.Contains(v.VariantId))
                    .Select(v => new { v.ProductId, v.VariantId })
                    .ToListAsync();
                if (variantPairs.Any(pair => !variants.Contains(pair)))
                    return Invalid("VARIANT_NOT_FOUND", "有單品的規格不存在，或不屬於所選的商品");
            }

            return null;
        }

        // 把請求內容寫進貼文（圖片與單品是新增；呼叫前舊的要先清掉）
        private static void ApplyContent(OutfitPost post, OutfitSaveDto dto)
        {
            post.Title = dto.Title.Trim();
            post.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
            post.ThemeId = dto.ThemeId;
            post.Occasion = string.IsNullOrWhiteSpace(dto.Occasion) ? null : dto.Occasion;
            post.ShowBodyInfo = dto.ShowBodyInfo;
            post.PosterHeightCm = dto.HeightCm;
            post.PosterWeightKg = dto.WeightKg;

            var images = dto.Images
                .Select((img, index) => new OutfitImage { ImageUrl = img.ImageUrl.Trim(), SortOrder = index + 1 })
                .ToList();
            foreach (var image in images) post.OutfitImages.Add(image);

            for (var n = 0; n < dto.Items.Count; n++)
            {
                var item = dto.Items[n];
                post.OutfitItems.Add(new OutfitItem
                {
                    OutfitImage = item.ImageIndex == null ? null : images[item.ImageIndex.Value],
                    ProductId = item.ProductId,
                    VariantId = item.VariantId,
                    CustomBrand = Blank(item.CustomBrand),
                    CustomName = Blank(item.CustomName),
                    SizeWorn = Blank(item.SizeWorn),
                    FitNote = Blank(item.FitNote),
                    PosX = item.PosX,
                    PosY = item.PosY,
                    SortOrder = n + 1
                });
            }
        }

        private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        // 站內路徑：/ 開頭，但不是 //（那是外部網址的寫法），也不能有反斜線
        private static bool IsSitePath(string url) =>
            url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal) && !url.Contains('\\');

        private async Task<PagedResult<OutfitCardDto>> PageAsync(
            IQueryable<OutfitPost> query, int page, int pageSize, long? memberId, bool includePrivate)
        {
            // page 設上限，避免 (page - 1) * pageSize 溢位成負數
            page = Math.Clamp(page, 1, 100_000);
            pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

            var total = await query.CountAsync();
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new OutfitCardDto
                {
                    OutfitId = p.OutfitId,
                    Title = p.Title,
                    SourceType = p.SourceType,
                    Status = p.Status,
                    ThemeId = p.ThemeId,
                    ThemeName = p.Theme.ThemeName,
                    AccentColor = p.Theme.AccentColor,
                    Occasion = p.Occasion,
                    CoverImageUrl = p.OutfitImages.OrderBy(i => i.SortOrder).ThenBy(i => i.ImageId)
                        .Select(i => i.ImageUrl).FirstOrDefault(),
                    Author = new OutfitAuthorDto
                    {
                        UserId = p.AuthorUserId,
                        AdminId = p.AuthorAdminId,
                        DisplayName = p.AuthorUser != null ? p.AuthorUser.DisplayName
                            : p.AuthorAdmin != null ? p.AuthorAdmin.DisplayName : "",
                        AvatarUrl = p.AuthorUser != null ? p.AuthorUser.AvatarUrl : null
                    },
                    LikeCount = p.LikeCount,
                    LikedByMe = memberId != null && p.OutfitLikes.Any(l => l.UserId == memberId),
                    CreatedAt = p.CreatedAt,
                    PublishedAt = p.PublishedAt,
                    RejectReason = includePrivate ? p.RejectReason : null,
                    DeletedAt = includePrivate ? p.DeletedAt : null
                })
                .ToListAsync();

            foreach (var card in items) MarkUtc(card);
            return new PagedResult<OutfitCardDto> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
        }

        // 讀完整一篇（不檢查權限，由呼叫端決定能不能看、要遮哪些欄位）
        private async Task<OutfitDetailDto?> LoadDetailAsync(long id, long? memberId)
        {
            var detail = await _context.OutfitPosts.AsNoTracking()
                .Where(p => p.OutfitId == id)
                .Select(p => new OutfitDetailDto
                {
                    OutfitId = p.OutfitId,
                    Title = p.Title,
                    SourceType = p.SourceType,
                    Status = p.Status,
                    ThemeId = p.ThemeId,
                    ThemeName = p.Theme.ThemeName,
                    AccentColor = p.Theme.AccentColor,
                    Occasion = p.Occasion,
                    CoverImageUrl = p.OutfitImages.OrderBy(i => i.SortOrder).ThenBy(i => i.ImageId)
                        .Select(i => i.ImageUrl).FirstOrDefault(),
                    Author = new OutfitAuthorDto
                    {
                        UserId = p.AuthorUserId,
                        AdminId = p.AuthorAdminId,
                        DisplayName = p.AuthorUser != null ? p.AuthorUser.DisplayName
                            : p.AuthorAdmin != null ? p.AuthorAdmin.DisplayName : "",
                        AvatarUrl = p.AuthorUser != null ? p.AuthorUser.AvatarUrl : null
                    },
                    LikeCount = p.LikeCount,
                    LikedByMe = memberId != null && p.OutfitLikes.Any(l => l.UserId == memberId),
                    CreatedAt = p.CreatedAt,
                    PublishedAt = p.PublishedAt,
                    RejectReason = p.RejectReason,
                    DeletedAt = p.DeletedAt,
                    Description = p.Description,
                    ShowBodyInfo = p.ShowBodyInfo,
                    HeightCm = p.PosterHeightCm,
                    WeightKg = p.PosterWeightKg,
                    SubmittedAt = p.SubmittedAt,
                    ReviewedAt = p.ReviewedAt,
                    Images = p.OutfitImages.OrderBy(i => i.SortOrder).ThenBy(i => i.ImageId)
                        .Select(i => new OutfitImageDto { ImageId = i.ImageId, ImageUrl = i.ImageUrl, SortOrder = i.SortOrder })
                        .ToList(),
                    Items = p.OutfitItems.OrderBy(i => i.SortOrder).ThenBy(i => i.OutfitItemId)
                        .Select(i => new OutfitItemDto
                        {
                            OutfitItemId = i.OutfitItemId,
                            ImageId = i.ImageId,
                            ProductId = i.ProductId,
                            ProductName = i.Product != null ? i.Product.ProductName : null,
                            VariantId = i.VariantId,
                            VariantColor = i.ProductVariant != null ? i.ProductVariant.Color : null,
                            VariantSize = i.ProductVariant != null ? i.ProductVariant.Size : null,
                            CustomBrand = i.CustomBrand,
                            CustomName = i.CustomName,
                            SizeWorn = i.SizeWorn,
                            FitNote = i.FitNote,
                            PosX = i.PosX,
                            PosY = i.PosY,
                            SortOrder = i.SortOrder
                        })
                        .ToList()
                })
                .AsSplitQuery()
                .SingleOrDefaultAsync();

            if (detail == null) return null;
            MarkUtc(detail);
            detail.SubmittedAt = Utc(detail.SubmittedAt);
            detail.ReviewedAt = Utc(detail.ReviewedAt);
            return detail;
        }

        private async Task<OutfitLikeStateDto> LikeStateAsync(long id, long memberId)
        {
            var state = await _context.OutfitPosts.AsNoTracking()
                .Where(p => p.OutfitId == id)
                .Select(p => new OutfitLikeStateDto
                {
                    OutfitId = p.OutfitId,
                    LikeCount = p.LikeCount,
                    LikedByMe = p.OutfitLikes.Any(l => l.UserId == memberId)
                })
                .SingleAsync();
            return state;
        }

        // 資料庫存的是 UTC（預設值 sysutcdatetime），標上 Kind 讓 JSON 輸出帶 Z
        private static void MarkUtc(OutfitCardDto card)
        {
            card.CreatedAt = DateTime.SpecifyKind(card.CreatedAt, DateTimeKind.Utc);
            card.PublishedAt = Utc(card.PublishedAt);
            card.DeletedAt = Utc(card.DeletedAt);
        }

        private static DateTime? Utc(DateTime? value) =>
            value == null ? null : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);

        private static bool IsUniqueViolation(DbUpdateException ex) =>
            ex.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627);

        private static CommunityResult NotFound() =>
            CommunityResult.Fail(CommunityStatus.NotFound, "NOT_FOUND", "找不到這篇穿搭");

        private static CommunityResult<T> NotFound<T>() =>
            CommunityResult<T>.Fail(CommunityStatus.NotFound, "NOT_FOUND", "找不到這篇穿搭");
    }
}
