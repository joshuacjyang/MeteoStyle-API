using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Services.Community;

namespace prjMeteoStyle.Controllers
{
    // 穿搭照片上傳與讀取。上傳後拿到的 imageUrl 再放進新增／修改貼文的 images 裡。
    //
    // 上傳的 action 刻意沒有參數：有參數的話，ASP.NET Core 會在檢查身分之前先把整個表單讀完，
    // 沒登入的人送 5 MB 也要等傳完才回 400。這裡先查身分，再自己讀表單。
    // 檢查順序：401／403 → 415（不是 multipart）→ 413（整包太大）→ 400（要剛好一個 image 欄位）→ 驗證照片。
    [CommunityIdentity]
    [ApiController]
    public class OutfitImagesController : ControllerBase
    {
        private const long MaxRequestBytes = OutfitImageStore.MaxBytes + 64 * 1024;

        private readonly ActorGuard _guard;
        private readonly OutfitImageStore _store;

        public OutfitImagesController(ActorGuard guard, OutfitImageStore store)
        {
            _guard = guard;
            _store = store;
        }

        // 會員上傳：POST /api/outfits/images，表單欄位 image
        [HttpPost("api/outfits/images")]
        [RequestSizeLimit(MaxRequestBytes)]
        public async Task<IActionResult> UploadByMember(CancellationToken cancellationToken)
        {
            var actor = await _guard.RequireActiveMemberAsync();
            if (!actor.IsSuccess) return this.ToError(actor);
            return await SaveAsync(cancellationToken);
        }

        // 後台上傳（官方貼文用）：POST /api/admin/outfits/images，表單欄位 image
        [HttpPost("api/admin/outfits/images")]
        [RequestSizeLimit(MaxRequestBytes)]
        public async Task<IActionResult> UploadByAdmin(CancellationToken cancellationToken)
        {
            var actor = await _guard.RequireActiveAdminAsync();
            if (!actor.IsSuccess) return this.ToError(actor);
            return await SaveAsync(cancellationToken);
        }

        // 讀照片：GET /api/outfits/images/{檔名}。檔名是隨機 GUID，不用登入。
        [HttpGet("api/outfits/images/{fileName}")]
        public IActionResult GetImage(string fileName)
        {
            var found = _store.Find(fileName);
            if (found == null) return NotFound();
            // 檔名不會重複、內容不會改，可以讓瀏覽器長時間快取
            Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            return PhysicalFile(found.Value.Path, found.Value.ContentType);
        }

        private async Task<IActionResult> SaveAsync(CancellationToken cancellationToken)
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

            var (url, error) = await _store.SaveAsync(files[0], cancellationToken);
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
