using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Carts;
using prjMeteoStyle.Services.Carts;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace prjMeteoStyle.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class CartsController : ControllerBase
    {
        private readonly ICartService _cartService;
        public CartsController(ICartService cartService)
        {
            _cartService = cartService;
        }
        // 從 JWT 的 sub 讀出會員編號；讀不到就回傳 false
        private bool TryGetMemberId(out long memberId)
        {
            string? text = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return long.TryParse(text, out memberId);
        }

        [HttpGet]
        public async Task<IActionResult> GetCart()
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var cart = await _cartService.GetCartAsync(userId);
            if (cart == null)
            {
                return Problem(detail: "會員不存在", statusCode: 404);
            }
            return Ok(cart);
        }
        
        [HttpPost("items")]
        public async Task<IActionResult> AddItem( CartItemAddDto dto)
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var result = await _cartService.AddItemAsync(userId, dto);

            if (result.Result == ServiceResult.NotFound) return Problem(detail: result.Message, statusCode: 404);
            if (result.Result == ServiceResult.BadRequest) return Problem(detail: result.Message, statusCode: 400);
            if (result.Result == ServiceResult.Conflict) return Problem(detail: result.Message, statusCode: 409);

            return Ok(result.Data);
        }

        [HttpPut("items/{variantId:long}")]
        public async Task<IActionResult> UpdateItem( long variantId, CartItemUpdateDto dto)
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var result = await _cartService.UpdateItemAsync(userId, variantId, dto);

            if (result.Result==ServiceResult.NotFound)return Problem(detail: result.Message, statusCode: 404);
            if(result.Result==ServiceResult.BadRequest)return Problem(detail: result.Message, statusCode: 400);
            if(result.Result==ServiceResult.Conflict)return Problem(detail: result.Message, statusCode: 409);

            return Ok(result.Data);
        }

        
        [HttpDelete("items/{variantId:long}")]
        public async Task<IActionResult> RemoveItem( long variantId)
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var result = await _cartService.RemoveItemAsync(userId, variantId);
            if (result.Result == ServiceResult.NotFound) return Problem(detail: result.Message, statusCode: 404);
            return Ok(result.Data);
        }
    }
}