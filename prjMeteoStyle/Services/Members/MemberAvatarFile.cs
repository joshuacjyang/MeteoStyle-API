using Microsoft.AspNetCore.Mvc;

namespace prjMeteoStyle.Services.Members;

internal static class MemberAvatarFile
{
    internal const string UrlPrefix = "/api/members/avatars/";

    internal static string? GetContentType(string fileName)
    {
        string extension = Path.GetExtension(fileName);
        // 頭像檔名由 32 碼 GUID 組成，不接受資料夾路徑。
        if (!Guid.TryParseExact(fileName[..^extension.Length], "N", out _))
            return null;

        return extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => null
        };
    }

    internal static IActionResult Read(string contentRootPath, string fileName)
    {
        string? contentType = GetContentType(fileName);
        if (contentType is null)
            return new NotFoundResult();

        string path = Path.Combine(contentRootPath, "wwwroot", "avatars", fileName);
        if (!File.Exists(path))
            return new NotFoundResult();

        return new PhysicalFileResult(path, contentType);
    }
}
