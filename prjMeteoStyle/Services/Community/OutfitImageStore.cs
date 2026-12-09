using System.Text.RegularExpressions;

namespace prjMeteoStyle.Services.Community
{
    // 穿搭照片的存放：寫法照組長的會員大頭貼（存在 wwwroot 底下、檔名用 GUID、由 API 端點讀出來），
    // 不依賴 UseStaticFiles，所以 Program.cs 不用改。
    //
    // - 存放位置：{ContentRoot}/wwwroot/outfit-images/{上傳者}-{32 位 GUID}.{jpg|png|webp}
    //   上傳者是 m{會員編號} 或 a{後台編號}：資料庫沒有記上傳者的欄位，所以記在檔名，存貼文時用來檢查是不是自己上傳的
    // - 對外網址：/api/outfits/images/{檔名}（資料庫的 OUTFIT_IMAGES.image_url 存的就是這個）
    // - 只看檔案開頭的位元組判斷格式，使用者給的檔名與 Content-Type 都不採用
    public partial class OutfitImageStore
    {
        public const long MaxBytes = 5 * 1024 * 1024;
        public const string UrlPrefix = "/api/outfits/images/";

        public static string MemberTag(long memberId) => $"m{memberId}";
        public static string AdminTag(long adminId) => $"a{adminId}";

        // 網址是不是這個上傳者上傳的照片
        public static bool IsOwnedBy(string url, string ownerTag) =>
            url.StartsWith(UrlPrefix + ownerTag + "-", StringComparison.Ordinal)
            && FileNamePattern().IsMatch(url[UrlPrefix.Length..]);

        private readonly string _folder;

        public OutfitImageStore(IWebHostEnvironment environment)
        {
            _folder = Path.Combine(environment.ContentRootPath, "wwwroot", "outfit-images");
        }

        // 驗證並存檔，成功回傳對外網址；失敗回傳中文錯誤訊息
        public async Task<(string? Url, string? Error)> SaveAsync(IFormFile file, string ownerTag, CancellationToken cancellationToken)
        {
            if (file.Length == 0) return (null, "照片是空的，請重新選擇");
            if (file.Length > MaxBytes) return (null, "照片不能超過 5 MB");

            var header = new byte[12];
            int read;
            await using (var stream = file.OpenReadStream())
            {
                read = await stream.ReadAtLeastAsync(header, header.Length, false, cancellationToken);
            }

            var extension = DetectExtension(header, read);
            if (extension == null) return (null, "只能上傳 JPG、PNG 或 WebP 照片");

            Directory.CreateDirectory(_folder);
            var fileName = $"{ownerTag}-{Guid.NewGuid():N}{extension}";
            var path = Path.Combine(_folder, fileName);
            var saved = false;
            try
            {
                await using (var output = new FileStream(path, FileMode.CreateNew))
                {
                    await file.CopyToAsync(output, cancellationToken);
                }
                saved = true;
                return (UrlPrefix + fileName, null);
            }
            finally
            {
                if (!saved && File.Exists(path)) File.Delete(path);
            }
        }

        // 讀檔用：檔名格式不對或檔案不存在回傳 null
        public (string Path, string ContentType)? Find(string fileName)
        {
            if (!FileNamePattern().IsMatch(fileName)) return null;
            var path = Path.Combine(_folder, fileName);
            if (!File.Exists(path)) return null;
            var contentType = Path.GetExtension(fileName) switch
            {
                ".jpg" => "image/jpeg",
                ".png" => "image/png",
                _ => "image/webp"
            };
            return (path, contentType);
        }

        private static string? DetectExtension(byte[] h, int read)
        {
            if (read >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";
            if (read >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47
                && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A) return ".png";
            // WebP：RIFF....WEBP
            if (read >= 12 && h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F'
                && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P') return ".webp";
            return null;
        }

        [GeneratedRegex(@"^[ma][1-9][0-9]{0,18}-[0-9a-f]{32}\.(jpg|png|webp)$")]
        private static partial Regex FileNamePattern();
    }
}
