using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    }
}
