using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Orders;

namespace prjMeteoStyle.Services.Orders
{
    public interface IOrderService
    {
        Task<List<OrderSummaryDto>> GetOrdersAsync(long userId);
        Task<OrderDetailDto?> GetOrderDetailAsync(long userId, long orderId);
        Task<ServiceResponse<OrderDetailDto>> CancelOrderAsync(long userId, long orderId);
        Task<ServiceResponse<OrderDetailDto>> ConfirmReceiptAsync(long userId, long orderId);
        Task<ServiceResponse<OrderDetailDto>> CreateOrderAsync(long userId, OrderCreateDto dto);
        Task<ServiceResponse<OrderDetailDto>> PayOrderAsync(long userId, long orderId, OrderPayDto dto);
        Task<int> CancelExpiredOrdersAsync();
    }
}
