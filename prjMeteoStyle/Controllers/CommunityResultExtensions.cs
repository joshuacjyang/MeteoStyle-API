using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Services.Community;

namespace prjMeteoStyle.Controllers
{
    // 把社群服務的結果轉成 HTTP 回應；錯誤格式跟 MembersController 一致：
    // { "error": { "code": "...", "message": "..." } }
    internal static class CommunityResultExtensions
    {
        public static IActionResult ToError(this ControllerBase controller, CommunityResult result)
        {
            var body = new { error = new { code = result.Code, message = result.Message } };
            return result.Status switch
            {
                CommunityStatus.Unauthorized => controller.Unauthorized(body),
                CommunityStatus.Forbidden => controller.StatusCode(StatusCodes.Status403Forbidden, body),
                CommunityStatus.NotFound => controller.NotFound(body),
                CommunityStatus.Conflict => controller.Conflict(body),
                // 跟 [ApiController] 自動驗證一樣用 400
                CommunityStatus.Invalid => controller.BadRequest(body),
                _ => controller.StatusCode(StatusCodes.Status500InternalServerError, body)
            };
        }

        public static IActionResult ToNoContent(this ControllerBase controller, CommunityResult result) =>
            result.IsSuccess ? controller.NoContent() : controller.ToError(result);

        public static IActionResult ToOk<T>(this ControllerBase controller, CommunityResult<T> result) =>
            result.IsSuccess ? controller.Ok(result.Value) : controller.ToError(result);
    }
}
