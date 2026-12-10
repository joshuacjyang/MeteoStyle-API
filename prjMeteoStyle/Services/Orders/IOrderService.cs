using prjMeteoStyle.DTOs.Orders;

namespace prjMeteoStyle.Services.Orders
{
    public interface IOrderService
    {
        Task<List<OrderSummaryDto>> GetOrdersAsync(long userId);
        Task<OrderDetailDto?> GetOrderDetailAsync(long userId, long orderId);
    }
}
