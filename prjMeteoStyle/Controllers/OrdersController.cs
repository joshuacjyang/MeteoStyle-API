using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Orders;
using prjMeteoStyle.Services.Orders;
using prjMeteoStyle.Services.Payments;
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
        private readonly IEcpayPaymentService _ecpayService;
        public OrdersController(IOrderService orderService, IEcpayPaymentService ecpayService)
        {
            _orderService = orderService;
            _ecpayService = ecpayService;
        }
        private bool TryGetMemberId(out long memberId)
        {
            string? text = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return long.TryParse(text, out memberId);
        }
        // POST /api/orders：用購物車下單
        [HttpPost]
        public async Task<IActionResult> CreateOrder(OrderCreateDto dto)
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var result = await _orderService.CreateOrderAsync(userId, dto);

            if (result.Result == ServiceResult.BadRequest) return Problem(detail: result.Message, statusCode: 400);
            if (result.Result == ServiceResult.Conflict) return Problem(detail: result.Message, statusCode: 409);

            // 201 Created：告訴前端「新增成功」，並附上這筆訂單的網址（/api/orders/{orderId}）
            return CreatedAtAction(nameof(GetOrderDetail), new { orderId = result.Data!.OrderId }, result.Data);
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

        // POST /api/orders/{orderId}/pay：模擬付款
        [HttpPost("{orderId:long}/pay")]
        public async Task<IActionResult> PayOrder(long orderId, OrderPayDto dto)
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var result = await _orderService.PayOrderAsync(userId, orderId, dto);

            if (result.Result == ServiceResult.NotFound) return Problem(detail: result.Message, statusCode: 404);
            if (result.Result == ServiceResult.Conflict) return Problem(detail: result.Message, statusCode: 409);

            return Ok(result.Data);
        }

        // POST /api/orders/{orderId}/ecpay：綠界信用卡付款（測試環境）
        // 回傳一個表單（Action + Fields），前端把它 POST 到綠界付款頁；付款結果由綠界通知 EcpayController
        [HttpPost("{orderId:long}/ecpay")]
        public async Task<IActionResult> StartEcpay(long orderId)
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var result = await _ecpayService.CreateCheckoutAsync(userId, orderId);

            if (result.Result == ServiceResult.NotFound) return Problem(detail: result.Message, statusCode: 404);
            if (result.Result == ServiceResult.Conflict) return Problem(detail: result.Message, statusCode: 409);

            return Ok(result.Data);
        }

        [HttpPost("{orderId:long}/cancel")]
        public async Task<IActionResult> CancelOrder(long orderId) 
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var orderdetail = await _orderService.CancelOrderAsync(userId, orderId);
            if (orderdetail.Result==ServiceResult.NotFound)
            {
                return Problem(detail: orderdetail.Message, statusCode: 404);
            }
            if (orderdetail.Result==ServiceResult.Conflict)
            {
                return Problem(detail: orderdetail.Message, statusCode:409);
            }
            return Ok(orderdetail.Data);

        }

        [HttpPost("{orderId:long}/confirm-receipt")]
        public async Task<IActionResult> ConfirmReceipt(long orderId)
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var orderdetail = await _orderService.ConfirmReceiptAsync(userId, orderId);
            if (orderdetail.Result == ServiceResult.NotFound)
            {
                return Problem(detail: orderdetail.Message, statusCode: 404);
            }
            if (orderdetail.Result == ServiceResult.Conflict)
            {
                return Problem(detail: orderdetail.Message, statusCode: 409);
            }
            return Ok(orderdetail.Data);

        }
    }

}
