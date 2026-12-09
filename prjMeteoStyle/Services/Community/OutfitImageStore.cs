using System.Text.RegularExpressions;

namespace prjMeteoStyle.Services.Community
{
    // 穿搭照片的存放：寫法照組長的會員大頭貼（存在 wwwroot 底下、檔名用 GUID、由 API 端點讀出來）。
    //
    // - 對外網址：/api/outfits/images/{上傳者}-{32 位 GUID}.{jpg|png|webp}
    //   （資料庫的 OUTFIT_IMAGES.image_url 存的就是這個）
    //   上傳者是 m{會員編號} 或 a{後台編號}：資料庫沒有記上傳者的欄位，所以記在檔名，存貼文時用來檢查是不是自己上傳的
    // - 硬碟上的檔名：把網址檔名的「.」換成「_」，例如 m3-…_jpg，刻意沒有副檔名。
    //   原因：Program.cs 開了 app.UseStaticFiles()，wwwroot 底下的檔案都能用 /outfit-images/檔名 直接下載，
    //   會繞過 GetImage 的權限檢查（草稿、退回、隱藏、刪除的貼文照片也拿得到）。
    //   UseStaticFiles 只送它認得副檔名的檔案，沒有副檔名就一律 404，所以照片只能從 API 讀。
    //   注意：如果之後有人把 UseStaticFiles 設成 ServeUnknownFileTypes = true 或給 DefaultContentType，
    //   這層保護就沒了，要改成把照片搬出 wwwroot。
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

        // 網址檔名 → 硬碟檔名（m3-….jpg → m3-…_jpg）
        private static string ToDiskName(string fileName) => fileName.Replace('.', '_');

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
            var path = Path.Combine(_folder, ToDiskName(fileName));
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
            var path = Path.Combine(_folder, ToDiskName(fileName));
            if (!File.Exists(path))
            {
                // 舊版直接用網址檔名存檔；啟動時已經改名，這裡處理啟動之後才複製進來的舊檔
                if (!RenameLegacyFile(fileName)) return null;
            }
            var contentType = Path.GetExtension(fileName) switch
            {
                ".jpg" => "image/jpeg",
                ".png" => "image/png",
                _ => "image/webp"
            };
            return (path, contentType);
        }

        // 舊版（2026-12-08 以前）的照片直接用 m3-….jpg 存檔，UseStaticFiles 拿得到。
        // 啟動時全部改成沒有副檔名的硬碟檔名，回傳改了幾個。
        public int RenameLegacyFiles()
        {
            if (!Directory.Exists(_folder)) return 0;
            var renamed = 0;
            foreach (var path in Directory.EnumerateFiles(_folder))
            {
                var name = Path.GetFileName(path);
                if (FileNamePattern().IsMatch(name) && RenameLegacyFile(name)) renamed++;
            }
            return renamed;
        }

        private bool RenameLegacyFile(string fileName)
        {
            var legacy = Path.Combine(_folder, fileName);
            var target = Path.Combine(_folder, ToDiskName(fileName));
            if (!File.Exists(legacy)) return false;
            try
            {
                if (File.Exists(target))
                {
                    // 新舊檔名同時存在（例如改名後又把舊檔複製回來）：舊檔不能留在可直接下載的名字上。
                    // 內容一樣就刪掉舊檔；不一樣就改成另一個沒有副檔名的名字留著，不丟資料。
                    if (File.ReadAllBytes(legacy).AsSpan().SequenceEqual(File.ReadAllBytes(target)))
                        File.Delete(legacy);
                    else
                        File.Move(legacy, $"{target}_conflict-{Guid.NewGuid():N}");
                    return true;
                }
                File.Move(legacy, target);
                return true;
            }
            catch (IOException)
            {
                // 同時有兩個請求在改同一個檔：另一個已經改好就算成功
                return File.Exists(target);
            }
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

    // 啟動時把舊檔名的照片改名，讓它們在網站開始接請求之前就不能被 UseStaticFiles 直接下載
    public sealed class OutfitImageLegacyRename : IHostedService
    {
        private readonly OutfitImageStore _store;
        private readonly ILogger<OutfitImageLegacyRename> _logger;

        public OutfitImageLegacyRename(OutfitImageStore store, ILogger<OutfitImageLegacyRename> logger)
        {
            _store = store;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            var renamed = _store.RenameLegacyFiles();
            if (renamed > 0) _logger.LogInformation("穿搭照片：{Count} 個舊檔名已改成不能直接下載的檔名", renamed);
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
