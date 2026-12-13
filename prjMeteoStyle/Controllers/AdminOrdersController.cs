using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.AdminOrders;
using prjMeteoStyle.Services.AdminOrders;

namespace prjMeteoStyle.Controllers
{
    // 員工後台：訂單管理
    //
    // 身分：專案還沒有真正的員工登入（員工後台的登入只在前端比對帳密，後端不知道是誰）。
    // 先照社群後台的做法：只有開發環境（Development）才讀 X-Dev-Admin-Id 標頭當作員工編號，
    // 其他環境一律 401。之後組長做好員工 JWT，只要改 TryGetAdminId 這一個方法。
    [Route("api/admin/orders")]
    [ApiController]
    public class AdminOrdersController : ControllerBase
    {
        private readonly IAdminOrderService _adminOrderService;
        private readonly IWebHostEnvironment _environment;

        public AdminOrdersController(IAdminOrderService adminOrderService, IWebHostEnvironment environment)
        {
            _adminOrderService = adminOrderService;
            _environment = environment;
        }

        // 讀員工編號，並確認這個員工存在、啟用中
        private async Task<long?> GetAdminIdAsync()
        {
            if (!_environment.IsDevelopment()) return null;
            if (!long.TryParse(Request.Headers["X-Dev-Admin-Id"].ToString(), out var adminId) || adminId <= 0) return null;
            return await _adminOrderService.IsActiveAdminAsync(adminId) ? adminId : null;
        }

        // GET /api/admin/orders?status=PAID&page=1&pageSize=20：訂單列表（status 不給就是全部）
        [HttpGet]
        public async Task<IActionResult> GetOrders(string? status, int page = 1, int pageSize = 20)
        {
            if (await GetAdminIdAsync() == null) return Problem(detail: "請先登入員工後台", statusCode: 401);
            return Ok(await _adminOrderService.GetOrdersAsync(status, page, pageSize));
        }

        // GET /api/admin/orders/{orderId}：訂單明細（含會員資料）
        [HttpGet("{orderId:long}")]
        public async Task<IActionResult> GetOrderDetail(long orderId)
        {
            if (await GetAdminIdAsync() == null) return Problem(detail: "請先登入員工後台", statusCode: 401);
            var detail = await _adminOrderService.GetOrderDetailAsync(orderId);
            if (detail == null) return Problem(detail: "找不到這筆訂單", statusCode: 404);
            return Ok(detail);
        }

        // POST /api/admin/orders/{orderId}/ship：出貨 { carrier, trackingNo }
        [HttpPost("{orderId:long}/ship")]
        public async Task<IActionResult> Ship(long orderId, OrderShipDto dto)
        {
            var adminId = await GetAdminIdAsync();
            if (adminId == null) return Problem(detail: "請先登入員工後台", statusCode: 401);

            var result = await _adminOrderService.ShipAsync(adminId.Value, orderId, dto);
            if (result.Result == ServiceResult.NotFound) return Problem(detail: result.Message, statusCode: 404);
            if (result.Result == ServiceResult.Conflict) return Problem(detail: result.Message, statusCode: 409);
            return Ok(result.Data);
        }

        // POST /api/admin/orders/{orderId}/deliver：標記已送達
        [HttpPost("{orderId:long}/deliver")]
        public async Task<IActionResult> Deliver(long orderId)
        {
            if (await GetAdminIdAsync() == null) return Problem(detail: "請先登入員工後台", statusCode: 401);

            var result = await _adminOrderService.DeliverAsync(orderId);
            if (result.Result == ServiceResult.NotFound) return Problem(detail: result.Message, statusCode: 404);
            if (result.Result == ServiceResult.Conflict) return Problem(detail: result.Message, statusCode: 409);
            return Ok(result.Data);
        }
    }
}
