using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Favorites;
using prjMeteoStyle.Models;
using prjMeteoStyle.Services.Favorites;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace prjMeteoStyle.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class FavoritesController : ControllerBase
    {
        private readonly IFavoriteService _favoriteService;
        public FavoritesController(IFavoriteService favoriteService)
        {
            _favoriteService = favoriteService;
        }
        private bool TryGetMemberId(out long memberId)
        {
            string? text = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return long.TryParse(text, out memberId);
        }
        [HttpGet]
        public async Task<IActionResult> GetFavorites()
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var favorites = await _favoriteService.GetFavoritesAsync(userId);
            return Ok(favorites);
        }

        [HttpPost("{productId:long}")]
        public async Task<IActionResult> AddFavorite(long productId)
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var response = await _favoriteService.AddFavoriteAsync(userId, productId);
            if (response.Result == ServiceResult.NotFound) return Problem(detail: response.Message, statusCode: 404);
            if (response.Result == ServiceResult.BadRequest) return Problem(detail: response.Message, statusCode: 400);

            return Ok(response.Data);
        }

        [HttpDelete("{productId:long}")]
        public async Task<IActionResult> RemoveFavorite(long productId)
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var response = await _favoriteService.RemoveFavoriteAsync(userId, productId);
            if (response.Result == ServiceResult.NotFound) return Problem(detail: response.Message, statusCode: 404);
            return Ok(response.Data);
        }

        [HttpPost("merge")]
        public async Task<IActionResult> MergeFavorites([FromBody] FavoriteMergeDto mergeDto)
        {
            if (!TryGetMemberId(out long userId)) return Unauthorized();
            var response = await _favoriteService.MergeFavoritesAsync(userId, mergeDto.ProductIds);
            if (response.Result == ServiceResult.BadRequest) return Problem(detail: response.Message, statusCode: 400);
            return Ok(response.Data);
        }

    }
}
