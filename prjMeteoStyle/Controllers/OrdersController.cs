using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Services.Orders;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace prjMeteoStyle.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }
        private bool TryGetMemberId(out long memberId)
        {
            string? text = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return long.TryParse(text, out memberId);
        }
        [HttpGet]
        public async Task<IActionResult> GetOrders()
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var orders = await _orderService.GetOrdersAsync(userId);
            return Ok(orders);
        }

        [HttpGet("{orderId:long}")]
        public async Task<IActionResult> GetOrderDetail(long orderId)
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var orderdetail = await _orderService.GetOrderDetailAsync(userId, orderId);
            if (orderdetail == null)
            {
                return Problem(detail: "找不到這筆訂單", statusCode: 404);
            }
            return Ok(orderdetail);
        }
    }

}
