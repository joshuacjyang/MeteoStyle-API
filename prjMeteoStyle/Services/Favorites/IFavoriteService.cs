using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Favorites;

namespace prjMeteoStyle.Services.Favorites
{
    public interface IFavoriteService
    {
        Task<List<FavoriteDto>> GetFavoritesAsync(long userId);
        Task<ServiceResponse<List<FavoriteDto>>> AddFavoriteAsync(long userId, long productId);
        Task<ServiceResponse<List<FavoriteDto>>> RemoveFavoriteAsync(long userId, long productId);
        Task<ServiceResponse<List<FavoriteDto>>> MergeFavoritesAsync(long userId, List<long> productIds);

    }
}
