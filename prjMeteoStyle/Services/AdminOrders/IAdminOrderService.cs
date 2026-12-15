using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.AdminOrders;
using prjMeteoStyle.DTOs.Common;

namespace prjMeteoStyle.Services.AdminOrders
{
    // 員工後台：訂單管理
    public interface IAdminOrderService
    {
        // 這個員工編號存在而且啟用中嗎？
        Task<bool> IsActiveAdminAsync(long adminId);

        Task<PagedResultDto<AdminOrderSummaryDto>> GetOrdersAsync(string? status, int page, int pageSize);
        Task<AdminOrderDetailDto?> GetOrderDetailAsync(long orderId);

        // 出貨：已付款 → 運送中，新增出貨單
        Task<ServiceResponse<AdminOrderDetailDto>> ShipAsync(long adminId, long orderId, OrderShipDto dto);

        // 已送達：出貨單 SHIPPED → DELIVERED（訂單還是運送中，等會員按確認收貨才完成）
        Task<ServiceResponse<AdminOrderDetailDto>> DeliverAsync(long orderId);
    }
}
