using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Common;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Favorites;
using prjMeteoStyle.Models;

namespace prjMeteoStyle.Services.Favorites
{
    public class FavoriteService : IFavoriteService
    {
        private readonly MeteoStyleContext _context;
        public FavoriteService(MeteoStyleContext context)
        {
            _context = context;
        }

        public async Task<ServiceResponse<List<FavoriteDto>>> AddFavoriteAsync(long userId, long productId)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductId == productId);
            if (product == null)
            {
                return new ServiceResponse<List<FavoriteDto>>
                {
                    Result = ServiceResult.NotFound,
                    Message = "商品不存在"
                };
            }

            if (product.Status != "ON_SALE")
            {
                return new ServiceResponse<List<FavoriteDto>>
                {
                    Result = ServiceResult.BadRequest,
                    Message = "此商品目前無法收藏"
                };
            }
            var existingFavorite = await _context.ProductFavorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId);

            if (!existingFavorite)
            {
                var favorite = new ProductFavorite
                {
                    ProductId = productId,
                    UserId = userId,
                };
                _context.ProductFavorites.Add(favorite);
                await _context.SaveChangesAsync();
            }

            return new ServiceResponse<List<FavoriteDto>>
            {
                Result = ServiceResult.Success,
                Message = "商品已加入收藏清單",
                Data = await GetFavoritesAsync(userId)

            };
        }

        public async Task<List<FavoriteDto>> GetFavoritesAsync(long userId)
        {
            var favorites = await _context.ProductFavorites.Where(f => f.UserId == userId)
                                                     .OrderByDescending(f => f.CreatedAt)
                                                     .Select(f => new FavoriteDto
                                                     {
                                                         ProductId = f.ProductId,
                                                         CreatedAt = f.CreatedAt,
                                                         IsAvailable = f.Product.Status == "ON_SALE"
                                                     })
                                                     .ToListAsync();

            return favorites;



        }

        public async Task<ServiceResponse<List<FavoriteDto>>> RemoveFavoriteAsync(long userId, long productId)
        {
            var favorite = await _context.ProductFavorites.FirstOrDefaultAsync(f => f.UserId == userId && f.ProductId == productId);
            if (favorite == null)
            {
                return new ServiceResponse<List<FavoriteDto>>
                {
                    Result = ServiceResult.NotFound,
                    Message = "收藏裡沒有這件商品"
                };
            }

            _context.ProductFavorites.Remove(favorite);
            await _context.SaveChangesAsync();
            return new ServiceResponse<List<FavoriteDto>>
            {
                Result = ServiceResult.Success,
                Message = "商品已從收藏清單移除",
                Data = await GetFavoritesAsync(userId)
            };

        }

       public async Task<ServiceResponse<List<FavoriteDto>>> MergeFavoritesAsync(long userId, List<long> productIds)
        {
            var ids = productIds.Distinct().ToList();
            if (ids.Count > 50)
            {
                return new ServiceResponse<List<FavoriteDto>>
                {
                    Result = ServiceResult.BadRequest,
                    Message = "收藏清單合併數量不能超過50個商品"
                };
            }
            foreach (var productId in ids)
            {
                if (!await _context.Products.AnyAsync(p => p.ProductId == productId && p.Status == "ON_SALE"))
                {
                    continue;
                }
                else if (await _context.ProductFavorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId))
                {
                    continue;
                }
                else
                {
                    var favorite = new ProductFavorite
                    {
                        ProductId = productId,
                        UserId = userId,
                    };
                    _context.ProductFavorites.Add(favorite);
                }
            }
            await _context.SaveChangesAsync();
            return new ServiceResponse<List<FavoriteDto>>
            {
                Result = ServiceResult.Success,
                Message = "收藏清單已合併",
                Data = await GetFavoritesAsync(userId)
            };
        }
    }
}
