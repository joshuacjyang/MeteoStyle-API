using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Carts;

namespace prjMeteoStyle.Services.Carts
{
    public interface ICartService
    {
        Task<CartDto?> GetCartAsync(long userId);
        Task<ServiceResponse<CartAddResultDto>> AddItemAsync(long userId, CartItemAddDto dto);
    }
}
