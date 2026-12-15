using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Common;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.AdminOrders;
using prjMeteoStyle.DTOs.Common;
using prjMeteoStyle.Models;
using prjMeteoStyle.Services.Orders;

namespace prjMeteoStyle.Services.AdminOrders
{
    // 員工後台的訂單管理。訂單狀態的完整流程：
    //   UNPAID ─付款(綠界)→ PAID ─員工出貨→ SHIPPING ─員工按已送達→（出貨單 DELIVERED）─會員確認收貨→ COMPLETED
    public class AdminOrderService : IAdminOrderService
    {
        private static readonly string[] Statuses = { "UNPAID", "PAID", "SHIPPING", "COMPLETED", "CANCELLED" };

        private readonly MeteoStyleContext _context;
        private readonly IOrderService _orderService;

        public AdminOrderService(MeteoStyleContext context, IOrderService orderService)
        {
            _context = context;
            _orderService = orderService;
        }

        public Task<bool> IsActiveAdminAsync(long adminId)
        {
            return _context.Admins.AnyAsync(a => a.AdminId == adminId && a.IsActive);
        }

        public async Task<PagedResultDto<AdminOrderSummaryDto>> GetOrdersAsync(string? status, int page, int pageSize)
        {
            // 頁碼、每頁筆數擋在合理範圍
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 1, 50);

            var query = _context.Orders.AsQueryable();
            if (!string.IsNullOrWhiteSpace(status) && Statuses.Contains(status))
            {
                query = query.Where(o => o.Status == status);
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(o => o.CreatedAt)
                .ThenByDescending(o => o.OrderId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(o => new AdminOrderSummaryDto
                {
                    OrderId = o.OrderId,
                    Status = o.Status,
                    CreatedAt = o.CreatedAt,
                    TotalAmount = o.TotalAmount,
                    TotalQuantity = o.OrderItems.Sum(oi => oi.Quantity),
                    MemberId = o.UserId,
                    MemberName = o.User.DisplayName,
                    RecipientName = o.RecipientName,
                    ShippingMethod = o.ShippingMethod,
                    ShipmentStatus = o.Shipment == null ? null : o.Shipment.Status
                })
                .ToListAsync();

            return new PagedResultDto<AdminOrderSummaryDto>
            {
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                Items = items
            };
        }

        public async Task<AdminOrderDetailDto?> GetOrderDetailAsync(long orderId)
        {
            // 1. 先找是誰的訂單
            var member = await _context.Orders
                .Where(o => o.OrderId == orderId)
                .Select(o => new { o.UserId, o.User.DisplayName, o.User.Email })
                .FirstOrDefaultAsync();
            if (member == null) return null;

            // 2. 明細直接沿用會員那支（同一份程式，畫面上的資料才會一致）
            var detail = await _orderService.GetOrderDetailAsync(member.UserId, orderId);
            if (detail == null) return null;

            return new AdminOrderDetailDto
            {
                MemberId = member.UserId,
                MemberName = member.DisplayName,
                MemberEmail = member.Email,
                Order = detail
            };
        }

        public async Task<ServiceResponse<AdminOrderDetailDto>> ShipAsync(long adminId, long orderId, OrderShipDto dto)
        {
            // 1. 找訂單、檢查狀態：只有已付款的可以出貨
            var order = await _context.Orders
                .Include(o => o.Shipment)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order == null)
            {
                return new ServiceResponse<AdminOrderDetailDto> { Result = ServiceResult.NotFound, Message = "訂單不存在" };
            }
            if (order.Status != "PAID")
            {
                return new ServiceResponse<AdminOrderDetailDto> { Result = ServiceResult.Conflict, Message = "只有已付款的訂單可以出貨" };
            }
            // 一筆訂單只能有一筆出貨單（資料庫有 UNIQUE 限制）
            if (order.Shipment != null)
            {
                return new ServiceResponse<AdminOrderDetailDto> { Result = ServiceResult.Conflict, Message = "這筆訂單已經有出貨單了" };
            }

            var now = DateTime.UtcNow;
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // 2. 條件式 UPDATE：還是已付款才改成運送中（兩個員工同時按出貨，只有一個會成功）
            var changed = await _context.Orders
                .Where(o => o.OrderId == orderId && o.Status == "PAID")
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "SHIPPING"));
            if (changed == 0)
            {
                await transaction.RollbackAsync();
                return new ServiceResponse<AdminOrderDetailDto> { Result = ServiceResult.Conflict, Message = "只有已付款的訂單可以出貨" };
            }

            // 3. 新增出貨單：已寄出
            _context.Shipments.Add(new Shipment
            {
                OrderId = orderId,
                Carrier = dto.Carrier,
                TrackingNo = dto.TrackingNo.Trim(),
                Status = "SHIPPED",
                ShippedAt = now
            });

            // 4. 狀態紀錄：PAID → SHIPPING，由哪個員工改的
            _context.OrderStatusLogs.Add(new OrderStatusLog
            {
                OrderId = orderId,
                FromStatus = "PAID",
                ToStatus = "SHIPPING",
                ChangedByType = "ADMIN",
                ChangedById = adminId,
                ChangedAt = now
            });

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // 極少數情況：兩個請求同時通過上面的檢查，第二個新增出貨單時撞到 UNIQUE 限制
                await transaction.RollbackAsync();
                return new ServiceResponse<AdminOrderDetailDto> { Result = ServiceResult.Conflict, Message = "這筆訂單已經有出貨單了" };
            }
            await transaction.CommitAsync();

            return new ServiceResponse<AdminOrderDetailDto>
            {
                Result = ServiceResult.Success,
                Data = await GetOrderDetailAsync(orderId)
            };
        }

        public async Task<ServiceResponse<AdminOrderDetailDto>> DeliverAsync(long orderId)
        {
            // 1. 訂單要存在
            var exists = await _context.Orders.AnyAsync(o => o.OrderId == orderId);
            if (!exists)
            {
                return new ServiceResponse<AdminOrderDetailDto> { Result = ServiceResult.NotFound, Message = "訂單不存在" };
            }

            // 2. 條件式 UPDATE：訂單運送中、出貨單已寄出，才改成已送達
            //    訂單狀態不變（還是 SHIPPING），會員按「確認收貨」才會變成完成，所以這裡不寫狀態紀錄
            var changed = await _context.Shipments
                .Where(s => s.OrderId == orderId && s.Status == "SHIPPED" && s.Order.Status == "SHIPPING")
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, "DELIVERED")
                    .SetProperty(x => x.DeliveredAt, DateTime.UtcNow));
            if (changed == 0)
            {
                return new ServiceResponse<AdminOrderDetailDto> { Result = ServiceResult.Conflict, Message = "只有運送中、已寄出的訂單可以標記已送達" };
            }

            return new ServiceResponse<AdminOrderDetailDto>
            {
                Result = ServiceResult.Success,
                Data = await GetOrderDetailAsync(orderId)
            };
        }
    }
}
