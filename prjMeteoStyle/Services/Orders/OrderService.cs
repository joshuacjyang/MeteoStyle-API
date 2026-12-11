using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Common;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Orders;
using prjMeteoStyle.Models;

namespace prjMeteoStyle.Services.Orders
{
    public class OrderService : IOrderService
    {
        private readonly MeteoStyleContext _context;
        public OrderService(MeteoStyleContext context)
        {
            _context = context;
        }

        public async Task<ServiceResponse<OrderDetailDto>> CancelOrderAsync(long userId, long orderId)
        {
            var order = await _context.Orders.Where(o => o.UserId == userId && o.OrderId == orderId).FirstOrDefaultAsync();
            if (order == null)
            {
                return new ServiceResponse<OrderDetailDto>
                {
                    Result = ServiceResult.NotFound,
                    Message = "訂單不存在"
                };
            }
            if (order.Status != "UNPAID")
            {
                return new ServiceResponse<OrderDetailDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "只有待付款的訂單可以取消"
                };
            }
            order.Status = "CANCELLED";
            var neworderstatus = new OrderStatusLog
            {
                FromStatus = "UNPAID",
                ToStatus = "CANCELLED",
                ChangedById = userId,
                OrderId = order.OrderId,
                ChangedByType = "MEMBER"
            };
            _context.OrderStatusLogs.Add(neworderstatus);
            await _context.SaveChangesAsync();
            return new ServiceResponse<OrderDetailDto>
            {
                Result = ServiceResult.Success,
                Data = await GetOrderDetailAsync(userId, orderId)

            };
        }

        public async Task<ServiceResponse<OrderDetailDto>> ConfirmReceiptAsync(long userId, long orderId)
        {
            var order = await _context.Orders.Include(o => o.Shipment).Where(o => o.UserId == userId && o.OrderId == orderId)
                                            .FirstOrDefaultAsync();
            if (order == null)
            {
                return new ServiceResponse<OrderDetailDto>
                {
                    Result = ServiceResult.NotFound,
                    Message = "訂單不存在"
                };
            }

            if (order.Status != "SHIPPING"
                || order.Shipment == null
                || order.Shipment.Status != "DELIVERED")
            {
                return new ServiceResponse<OrderDetailDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "訂單狀態產生衝突"
                };
            }
            order.Status = "COMPLETED";
            order.CompletedAt = DateTime.UtcNow;
            var neworder = new OrderStatusLog
            {
                FromStatus = "SHIPPING",
                ToStatus = "COMPLETED",
                ChangedById = order.UserId,
                ChangedByType = "MEMBER",
                OrderId=orderId
            };
            _context.OrderStatusLogs.Add(neworder);
            await _context.SaveChangesAsync();
            return new ServiceResponse<OrderDetailDto>
            {
                Result = ServiceResult.Success,
                Data = await GetOrderDetailAsync(userId, orderId)
            };
        }

        public async Task<OrderDetailDto?> GetOrderDetailAsync(long userId, long orderId)
        {
            var order = await _context.Orders.Where(o => o.UserId == userId && o.OrderId == orderId)
                                              .Select(o => new OrderDetailDto
                                              {
                                                  OrderId = o.OrderId,
                                                  Status = o.Status,
                                                  CreatedAt = o.CreatedAt,
                                                  PaymentDeadline = o.Status == "UNPAID" ? o.PaymentDeadline : null,
                                                  TotalAmount = o.TotalAmount,
                                                  Subtotal = o.OrderItems.Sum(oi => oi.UnitPrice * oi.Quantity),
                                                  RecipientName = o.RecipientName,
                                                  RecipientPhone = o.RecipientPhone,
                                                  ShippingAddress = o.ShippingAddress,
                                                  ShippingMethod = o.ShippingMethod,
                                                  Items = o.OrderItems.Select(oi => new OrderItemDto
                                                  {
                                                      ProductId = oi.ProductId,
                                                      VariantId = oi.VariantId,
                                                      ItemName = oi.ItemName,
                                                      Color = oi.ProductVariant.Color,
                                                      Size = oi.ProductVariant.Size,
                                                      Quantity = oi.Quantity,
                                                      UnitPrice = oi.UnitPrice,
                                                  }).ToList(),
                                                  Shipment = o.Shipment == null ? null : new ShipmentDto
                                                  {
                                                      Status = o.Shipment.Status,
                                                      Carrier = o.Shipment.Carrier,
                                                      ShippedAt = o.Shipment.ShippedAt,
                                                      DeliveredAt = o.Shipment.DeliveredAt,
                                                      TrackingNo = o.Shipment.TrackingNo
                                                  },
                                                  Payment = o.Payments
                                                    .OrderByDescending(p => p.CreatedAt)
                                                    .Select(p => new PaymentDto
                                                    {
                                                        Status = p.Status,
                                                        Amount = p.Amount,
                                                        Provider = p.Provider,
                                                        PaidAt = p.PaidAt
                                                    })
                                                    .FirstOrDefault(),
                                                  History = o.OrderStatusLogs.OrderBy(c => c.ChangedAt)
                                                                             .Select(c => new OrderStatusLogDto
                                                                             {
                                                                                 ChangedAt = c.ChangedAt,
                                                                                 FromStatus = c.FromStatus,
                                                                                 ToStatus = c.ToStatus,
                                                                             }).ToList()
                                              }

                                              ).FirstOrDefaultAsync();
            return order;
        }



        public async Task<List<OrderSummaryDto>> GetOrdersAsync(long userId)
        {
            var orders = await _context.Orders.Where(o => o.UserId == userId)
                        .OrderByDescending(o => o.CreatedAt)
                        .Select(o => new OrderSummaryDto
                        {
                            OrderId = o.OrderId,
                            Status = o.Status,
                            CreatedAt = o.CreatedAt,
                            TotalQuantity = o.OrderItems.Sum(oi => oi.Quantity),
                            TotalAmount = o.TotalAmount,
                            PaymentDeadline = o.Status == "UNPAID" ? o.PaymentDeadline : null

                        })
                        .ToListAsync();
            return orders;
        }
    }
}
