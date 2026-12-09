using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Favorites;

namespace prjMeteoStyle.Services.Favorites
{
    public class FavoriteService : IFavoriteService
    {
        private readonly MeteoStyleContext _context;
        public FavoriteService(MeteoStyleContext context)
        {
            _context = context;
        }
        public async Task<List<FavoriteDto>> GetFavoritesAsync(long userId)
        {
            var favorites = await _context.ProductFavorites.Where(f => f.UserId == userId)
                                                     .OrderByDescending(f => f.CreatedAt)
                                                     .Select(f => new FavoriteDto
                                                     {
                                                         ProductId=f.ProductId,
                                                         CreatedAt= f.CreatedAt,
                                                         IsAvailable = f.Product.Status == "ON_SALE"
                                                     })
                                                     .ToListAsync();

            return favorites;



        }
    }
}
