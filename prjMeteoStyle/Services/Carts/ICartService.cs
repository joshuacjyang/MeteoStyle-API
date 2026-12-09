using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Carts;

namespace prjMeteoStyle.Services.Carts
{
    public interface ICartService
    {
        Task<CartDto?> GetCartAsync(long userId);
        Task<ServiceResponse<CartItemResultDto>> AddItemAsync(long userId, CartItemAddDto dto);
        Task<ServiceResponse<CartItemResultDto>> UpdateItemAsync(long userId, long variantId, CartItemUpdateDto dto);
        Task<ServiceResponse<CartDto>> RemoveItemAsync(long userId, long variantId);
    }
}
