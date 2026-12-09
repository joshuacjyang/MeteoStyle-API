using prjMeteoStyle.DTOs.Favorites;

namespace prjMeteoStyle.Services.Favorites
{
    public interface IFavoriteService
    {
      Task<List<FavoriteDto>> GetFavoritesAsync(long userId);
    }
}
