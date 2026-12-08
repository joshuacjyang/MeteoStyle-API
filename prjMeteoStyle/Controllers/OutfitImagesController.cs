using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;
using prjMeteoStyle.Services.Community;

namespace prjMeteoStyle.Controllers
{
    // 穿搭照片上傳與讀取。上傳後拿到的 imageUrl 再放進新增／修改貼文的 images 裡。
    //
    // 上傳的 action 刻意沒有參數（連 CancellationToken 都不放，改用 HttpContext.RequestAborted）：
    // 有參數的話，ASP.NET Core 會在檢查身分之前先把整個表單讀完，
    // 沒登入的人送 5 MB 也要等傳完才回 400。這裡先查身分，再自己讀表單。
    // 檢查順序：401／403 → 415（不是 multipart）→ 413（整包太大）→ 400（要剛好一個 image 欄位）→ 驗證照片。
    [CommunityIdentity]
    [ApiController]
    public class OutfitImagesController : ControllerBase
    {
        private const long MaxRequestBytes = OutfitImageStore.MaxBytes + 64 * 1024;

        private readonly ActorGuard _guard;
        private readonly OutfitImageStore _store;
        private readonly MeteoStyleContext _context;

        public OutfitImagesController(ActorGuard guard, OutfitImageStore store, MeteoStyleContext context)
        {
            _guard = guard;
            _store = store;
            _context = context;
        }

        // 會員上傳：POST /api/outfits/images，表單欄位 image
        [HttpPost("api/outfits/images")]
        [RequestSizeLimit(MaxRequestBytes)]
        public async Task<IActionResult> UploadByMember()
        {
            var actor = await _guard.RequireActiveMemberAsync();
            if (!actor.IsSuccess) return this.ToError(actor);
            return await SaveAsync(OutfitImageStore.MemberTag(actor.Value), HttpContext.RequestAborted);
        }

        // 後台上傳（官方貼文用）：POST /api/admin/outfits/images，表單欄位 image
        [HttpPost("api/admin/outfits/images")]
        [RequestSizeLimit(MaxRequestBytes)]
        public async Task<IActionResult> UploadByAdmin()
        {
            var actor = await _guard.RequireActiveAdminAsync();
            if (!actor.IsSuccess) return this.ToError(actor);
            return await SaveAsync(OutfitImageStore.AdminTag(actor.Value), HttpContext.RequestAborted);
        }

        // 讀照片：GET /api/outfits/images/{檔名}。看得到的人跟看得到貼文的人一樣：
        // - 用在已發布、沒刪除的貼文 → 大家都看得到（快取 5 分鐘，貼文被隱藏後很快就失效）
        // - 用在其他狀態的貼文（草稿、待審、退回、隱藏、已刪除）→ 只有作者本人或後台看得到，不快取
        // - 還沒放進任何貼文的照片 → 404（發文頁預覽用瀏覽器本機的圖，不需要讀這裡）
        // 不能只靠檔名是隨機 GUID：貼文被隱藏以前網址就可能被別人存下來了。
        [HttpGet("api/outfits/images/{fileName}")]
        public async Task<IActionResult> GetImage(string fileName)
        {
            var found = _store.Find(fileName);
            if (found == null) return NotFound();

            var url = OutfitImageStore.UrlPrefix + fileName;
            var posts = await _context.OutfitImages.AsNoTracking()
                .Where(i => i.ImageUrl == url)
                .Select(i => new { i.Outfit.Status, i.Outfit.DeletedAt, i.Outfit.AuthorUserId })
                .ToListAsync();
            if (posts.Count == 0) return NotFound();

            if (posts.Any(p => p.Status == "PUBLISHED" && p.DeletedAt == null))
            {
                Response.Headers.CacheControl = "public, max-age=300";
                return PhysicalFile(found.Value.Path, found.Value.ContentType);
            }

            var isAuthor = _guard.MemberId is long memberId && posts.Any(p => p.AuthorUserId == memberId && p.DeletedAt == null);
            var isAdmin = _guard.AdminId != null && (await _guard.RequireActiveAdminAsync()).IsSuccess;
            if (!isAuthor && !isAdmin) return NotFound();

            Response.Headers.CacheControl = "private, no-store";
            return PhysicalFile(found.Value.Path, found.Value.ContentType);
        }

        private async Task<IActionResult> SaveAsync(string ownerTag, CancellationToken cancellationToken)
        {
            if (!Request.HasFormContentType || Request.ContentType?.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase) != true)
                return Error(StatusCodes.Status415UnsupportedMediaType, "UNSUPPORTED_MEDIA_TYPE", "請用 multipart/form-data 上傳照片");

            if (Request.ContentLength > MaxRequestBytes)
                return Error(StatusCodes.Status413PayloadTooLarge, "UPLOAD_TOO_LARGE", "照片不能超過 5 MB");

            IFormCollection form;
            try
            {
                form = await Request.ReadFormAsync(cancellationToken);
            }
            catch (InvalidDataException)
            {
                return Error(StatusCodes.Status413PayloadTooLarge, "UPLOAD_TOO_LARGE", "照片不能超過 5 MB");
            }

            var files = form.Files.GetFiles("image");
            if (files.Count != 1 || form.Files.Count != 1)
                return Error(StatusCodes.Status400BadRequest, "IMAGE_REQUIRED", "請一次上傳一張照片（欄位名稱 image）");

            var (url, error) = await _store.SaveAsync(files[0], ownerTag, cancellationToken);
            if (url == null)
            {
                var status = files[0].Length > OutfitImageStore.MaxBytes ? StatusCodes.Status413PayloadTooLarge : StatusCodes.Status400BadRequest;
                return Error(status, status == StatusCodes.Status413PayloadTooLarge ? "UPLOAD_TOO_LARGE" : "INVALID_IMAGE", error!);
            }

            return StatusCode(StatusCodes.Status201Created, new { imageUrl = url });
        }

        private ObjectResult Error(int status, string code, string message) =>
            StatusCode(status, new { error = new { code, message } });
    }
}
