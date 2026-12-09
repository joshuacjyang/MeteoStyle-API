using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Carts;
using prjMeteoStyle.Services.Carts;

namespace prjMeteoStyle.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CartsController : ControllerBase
    {
        private readonly ICartService _cartService;
        public CartsController(ICartService cartService)
        {
            _cartService = cartService;
        }
        // GET /api/carts?userId=3
        // ⚠️ 暫時版：userId 從網址拿，任何人改網址就能看別人的購物車。
        //    組員的登入合併後，要改成從 Cookie 取得目前登入的會員。

        [HttpGet]
        public async Task<IActionResult> GetCart(long userId)
        {
            var cart = await _cartService.GetCartAsync(userId);
            if (cart == null)
            {
                return Problem(detail: "會員不存在", statusCode: 404);
            }
            return Ok(cart);
        }
        // POST /api/carts/items?userId=3
        // ⚠️ 暫時版：userId 從網址拿，登入合併後要改成從 Cookie 取得
        [HttpPost("items")]
        public async Task<IActionResult> AddItem(long userId, CartItemAddDto dto)
        {
            var result = await _cartService.AddItemAsync(userId, dto);

            if (result.Result == ServiceResult.NotFound) return Problem(detail: result.Message, statusCode: 404);
            if (result.Result == ServiceResult.BadRequest) return Problem(detail: result.Message, statusCode: 400);
            if (result.Result == ServiceResult.Conflict) return Problem(detail: result.Message, statusCode: 409);

            return Ok(result.Data);
        }

        [HttpPut("items/{variantId:long}")]
        public async Task<IActionResult> UpdateItem(long userId, long variantId, CartItemUpdateDto dto)
        {
            var result = await _cartService.UpdateItemAsync(userId, variantId, dto);

            if (result.Result==ServiceResult.NotFound)return Problem(detail: result.Message, statusCode: 404);
            if(result.Result==ServiceResult.BadRequest)return Problem(detail: result.Message, statusCode: 400);
            if(result.Result==ServiceResult.Conflict)return Problem(detail: result.Message, statusCode: 409);

            return Ok(result.Data);
        }

        // DELETE /api/carts/items/5?userId=3
        // ⚠️ 暫時版：userId 從網址拿，之後改成從 JWT 取得
        [HttpDelete("items/{variantId:long}")]
        public async Task<IActionResult> RemoveItem(long userId, long variantId)
        {
            var result = await _cartService.RemoveItemAsync(userId, variantId);
            if (result.Result == ServiceResult.NotFound) return Problem(detail: result.Message, statusCode: 404);
            return Ok(result.Data);
        }
    }
}
