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

        // 運費規則（跟前端 products/labels.js 一樣）
        private const decimal FreeShippingFrom = 2000;
        private const decimal ShippingFee = 80;
        // 付款期限：下單後 15 分鐘
        private const int PayWindowMinutes = 15;

        // 下單：檢查購物車 → 扣庫存 → 建立訂單 → 清空購物車
        public async Task<ServiceResponse<OrderDetailDto>> CreateOrderAsync(long userId, OrderCreateDto dto)
        {
            // 1. 讀購物車：這個會員的購物車明細，一起帶出「規格 → 商品」和「規格 → 各倉庫存」
            var cartItems = await _context.CartItems
                .Include(ci => ci.Variant).ThenInclude(v => v.Product)
                .Include(ci => ci.Variant).ThenInclude(v => v.Inventories)
                .Where(ci => ci.Cart.UserId == userId)
                .ToListAsync();

            // 2. 購物車是空的 → 400
            if (cartItems.Count == 0)
            {
                return new ServiceResponse<OrderDetailDto>
                {
                    Result = ServiceResult.BadRequest,
                    Message = "購物車是空的"
                };
            }

            // 3. 一件一件檢查（全部檢查完才開始新增，有一件不行就什麼都不做）
            foreach (var ci in cartItems)
            {
                if (!ci.Variant.IsActive || ci.Variant.Product.Status != "ON_SALE")
                {
                    return new ServiceResponse<OrderDetailDto>
                    {
                        Result = ServiceResult.BadRequest,
                        Message = $"「{ci.Variant.Product.ProductName}」已下架，請從購物車移除"
                    };
                }

                var stock = ci.Variant.Inventories.Sum(i => i.StockQuantity);
                if (ci.Quantity > stock)
                {
                    return new ServiceResponse<OrderDetailDto>
                    {
                        Result = ServiceResult.Conflict,
                        Message = $"「{ci.Variant.Product.ProductName}」庫存只剩 {stock} 件"
                    };
                }
            }

            // 4. 算錢：小計 → 運費 → 總金額（價格一律用資料庫的，不相信前端）
            var subtotal = cartItems.Sum(ci => (ci.Variant.Product.SalePrice ?? ci.Variant.Product.BasePrice) * ci.Quantity);
            var shipping = subtotal >= FreeShippingFrom ? 0 : ShippingFee;
            var now = DateTime.UtcNow;

            // ===== 第 2 階段：扣庫存 =====
            // 4-1. 開始交易：下面扣庫存是「馬上」改資料庫的，
            //      中途失敗要能全部擦掉（Rollback），全部成功才正式寫入（Commit）
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // 4-2. 每件購物車商品，依倉庫編號由小到大扣（1 號倉先，不夠再扣 2 號倉）
            foreach (var ci in cartItems)
            {
                var need = ci.Quantity;   // 還需要扣幾件

                foreach (var inv in ci.Variant.Inventories.OrderBy(i => i.WarehouseId))
                {
                    if (need == 0) break;                          // 已經扣夠了

                    var take = Math.Min(need, inv.StockQuantity);  // 這一倉要扣幾件
                    if (take <= 0) continue;                       // 這一倉沒貨，看下一倉

                    // 條件式 UPDATE：只有「庫存還 >= 要扣的數量」才扣
                    // 回傳值 = 改了幾列；0 列代表剛剛被別人買走了
                    var rows = await _context.Inventories
                        .Where(i => i.InventoryId == inv.InventoryId && i.StockQuantity >= take)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(i => i.StockQuantity, i => i.StockQuantity - take)
                            .SetProperty(i => i.LastUpdated, now));

                    if (rows == 0)
                    {
                        await transaction.RollbackAsync();   // 前面扣過的全部還原
                        return new ServiceResponse<OrderDetailDto>
                        {
                            Result = ServiceResult.Conflict,
                            Message = $"「{ci.Variant.Product.ProductName}」剛剛被買走了，請重新確認購物車"
                        };
                    }

                    need -= take;
                }

                // 所有倉庫都看完了還不夠
                if (need > 0)
                {
                    await transaction.RollbackAsync();
                    return new ServiceResponse<OrderDetailDto>
                    {
                        Result = ServiceResult.Conflict,
                        Message = $"「{ci.Variant.Product.ProductName}」庫存不足"
                    };
                }
            }
            // ===== 扣庫存結束 =====

            // 5. 新增訂單（還沒存檔，所以這時候還沒有 OrderId）
            var order = new Order
            {
                UserId = userId,
                Status = "UNPAID",
                TotalAmount = subtotal + shipping,
                RecipientName = dto.RecipientName.Trim(),
                RecipientPhone = dto.RecipientPhone.Trim(),
                ShippingAddress = dto.ShippingAddress.Trim(),
                ShippingMethod = dto.ShippingMethod.Trim(),
                CreatedAt = now,
                PaymentDeadline = now.AddMinutes(PayWindowMinutes)
            };

            // 6. 每件購物車商品 → 一筆訂單明細，名稱和單價「抄一份」（快照）
            //    加進 order.OrderItems，EF Core 存檔時會自動幫它填上 OrderId
            foreach (var ci in cartItems)
            {
                order.OrderItems.Add(new OrderItem
                {
                    UserId = userId,
                    ProductId = ci.Variant.ProductId,
                    VariantId = ci.VariantId,
                    ItemName = ci.Variant.Product.ProductName,
                    Quantity = ci.Quantity,
                    UnitPrice = ci.Variant.Product.SalePrice ?? ci.Variant.Product.BasePrice
                });
            }

            // 7. 狀態紀錄：null → UNPAID（一樣掛在 order 底下，自動填 OrderId）
            order.OrderStatusLogs.Add(new OrderStatusLog
            {
                FromStatus = null,
                ToStatus = "UNPAID",
                ChangedByType = "MEMBER",
                ChangedById = userId,
                ChangedAt = now
            });

            _context.Orders.Add(order);

            // 8. 清空購物車明細（購物車本身留著）
            _context.CartItems.RemoveRange(cartItems);

            // 9. 存檔一次：訂單、明細、紀錄、清空購物車，一起成功或一起失敗
            await _context.SaveChangesAsync();

            // 存檔成功 → 正式寫入（扣庫存 + 訂單一起生效）
            await transaction.CommitAsync();

            // 10. 存檔後 order.OrderId 就有值了，回傳訂單詳細
            return new ServiceResponse<OrderDetailDto>
            {
                Result = ServiceResult.Success,
                Data = await GetOrderDetailAsync(userId, order.OrderId)
            };
        }

        // 還庫存：每項商品的數量全部加回 1 號倉
        // （下單時沒記錄從哪一倉扣，2026-12-11 決定一律還 1 號倉）
        // 用「資料庫當下的值 + 數量」，不會蓋掉別人同時扣的庫存
        // 會員取消、逾時自動取消都呼叫這個方法；呼叫的地方要自己開交易
        private async Task RestockAsync(IEnumerable<OrderItem> items, DateTime now)
        {
            const long returnWarehouseId = 1;
            foreach (var oi in items)
            {
                var rows = await _context.Inventories
                    .Where(i => i.VariantId == oi.VariantId && i.WarehouseId == returnWarehouseId)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(i => i.StockQuantity, i => i.StockQuantity + oi.Quantity)
                        .SetProperty(i => i.LastUpdated, now));

                // 1 號倉還沒有這個規格的庫存資料 → 新增一筆
                if (rows == 0)
                {
                    _context.Inventories.Add(new Inventory
                    {
                        WarehouseId = returnWarehouseId,
                        VariantId = oi.VariantId,
                        StockQuantity = oi.Quantity,
                        SafetyStock = 0,
                        LastUpdated = now
                    });
                }
            }
        }

        // 逾時自動取消：找出「待付款、付款期限已過」的訂單，一筆一筆取消並還庫存
        // 由背景服務 OrderTimeoutService 每分鐘呼叫一次；回傳這次取消了幾筆
        public async Task<int> CancelExpiredOrdersAsync()
        {
            var now = DateTime.UtcNow;

            // 1. 只拿編號，等一下一筆一筆處理（一筆失敗不影響其他筆）
            var expiredIds = await _context.Orders
                .Where(o => o.Status == "UNPAID" && o.PaymentDeadline < now)
                .Select(o => o.OrderId)
                .ToListAsync();

            var cancelled = 0;
            foreach (var orderId in expiredIds)
            {
                // 2. 每一筆用自己的交易：改狀態、還庫存、寫紀錄一起成功或一起失敗
                await using var transaction = await _context.Database.BeginTransactionAsync();

                // 3. 條件式 UPDATE：還是待付款、還是過期才取消
                //    （剛好有人在這一刻付款成功 → 改了 0 列 → 跳過，不會把已付款的訂單取消）
                var changed = await _context.Orders
                    .Where(o => o.OrderId == orderId && o.Status == "UNPAID" && o.PaymentDeadline < now)
                    .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "CANCELLED"));
                if (changed == 0)
                {
                    await transaction.RollbackAsync();
                    continue;
                }

                // 4. 還庫存（跟會員取消共用）
                var items = await _context.OrderItems
                    .Where(oi => oi.OrderId == orderId)
                    .ToListAsync();
                await RestockAsync(items, now);

                // 5. 狀態紀錄：UNPAID → CANCELLED，由 SYSTEM 改（SYSTEM 的 ChangedById 一定是 null）
                _context.OrderStatusLogs.Add(new OrderStatusLog
                {
                    OrderId = orderId,
                    FromStatus = "UNPAID",
                    ToStatus = "CANCELLED",
                    ChangedByType = "SYSTEM",
                    ChangedById = null,
                    ChangedAt = now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                cancelled++;
            }

            return cancelled;
        }

        // 付款（模擬）：待付款 → 已付款，新增付款紀錄
        public async Task<ServiceResponse<OrderDetailDto>> PayOrderAsync(long userId, long orderId, OrderPayDto dto)
        {
            // 1. 找訂單（UserId + OrderId）
            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.UserId == userId && o.OrderId == orderId);
            if (order == null)
            {
                return new ServiceResponse<OrderDetailDto>
                {
                    Result = ServiceResult.NotFound,
                    Message = "訂單不存在"
                };
            }

            // 2. 檢查：要是待付款、而且還沒超過付款期限
            if (order.Status != "UNPAID")
            {
                return new ServiceResponse<OrderDetailDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "只有待付款的訂單可以付款"
                };
            }
            var now = DateTime.UtcNow;
            if (now > order.PaymentDeadline)
            {
                return new ServiceResponse<OrderDetailDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "付款期限已過"
                };
            }

            // 3. 開始交易：改狀態、付款紀錄、狀態紀錄一起成功或一起失敗
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // 4. 條件式 UPDATE：還是待付款、還沒過期才改成已付款（防止同一筆訂單付兩次）
            var changed = await _context.Orders
                .Where(o => o.OrderId == order.OrderId && o.Status == "UNPAID" && o.PaymentDeadline >= now)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "PAID"));
            if (changed == 0)
            {
                await transaction.RollbackAsync();
                return new ServiceResponse<OrderDetailDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "只有待付款的訂單可以付款"
                };
            }

            // 5. 新增付款紀錄（card → CARD_DEMO、mock → MOCK_DEMO）
            _context.Payments.Add(new Payment
            {
                OrderId = order.OrderId,
                Provider = dto.Method == "card" ? "CARD_DEMO" : "MOCK_DEMO",
                Status = "PAID",
                Amount = order.TotalAmount,
                CreatedAt = now,
                PaidAt = now
            });

            // 6. 狀態紀錄：UNPAID → PAID，由 SYSTEM（金流通知）改，照現有資料的慣例
            _context.OrderStatusLogs.Add(new OrderStatusLog
            {
                OrderId = order.OrderId,
                FromStatus = "UNPAID",
                ToStatus = "PAID",
                ChangedByType = "SYSTEM",
                ChangedById = null,
                ChangedAt = now
            });

            // 7. 存檔 → 正式寫入
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            // 8. 回傳訂單詳細
            return new ServiceResponse<OrderDetailDto>
            {
                Result = ServiceResult.Success,
                Data = await GetOrderDetailAsync(userId, orderId)
            };
        }

        public async Task<ServiceResponse<OrderDetailDto>> CancelOrderAsync(long userId, long orderId)
        {
            // 第 3 階段：多 Include 訂單明細，才知道要還哪些規格、幾件
            var order = await _context.Orders.Include(o => o.OrderItems)
                                             .Where(o => o.UserId == userId && o.OrderId == orderId).FirstOrDefaultAsync();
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

            // ===== 第 3 階段：取消時還庫存 =====
            // 改狀態和還庫存要一起成功或一起失敗 → 用交易
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // 條件式 UPDATE 改狀態：只有「還是 UNPAID」才改成 CANCELLED
            // 防止連按兩次取消（兩個請求都看到 UNPAID）→ 庫存被還兩次
            var changed = await _context.Orders
                .Where(o => o.OrderId == order.OrderId && o.Status == "UNPAID")
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "CANCELLED"));
            if (changed == 0)
            {
                await transaction.RollbackAsync();
                return new ServiceResponse<OrderDetailDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "只有待付款的訂單可以取消"
                };
            }

            // 每項商品：數量全部加回 1 號倉（共用方法，逾時自動取消也用同一個）
            var now = DateTime.UtcNow;
            await RestockAsync(order.OrderItems, now);
            // ===== 還庫存結束 =====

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
            await transaction.CommitAsync();   // 狀態、還庫存、紀錄一起生效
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
                                                  // 付款紀錄可能有好幾筆（綠界付失敗再付）：付成功的優先，其次才是最新的
                                                  Payment = o.Payments
                                                    .OrderByDescending(p => p.Status == "PAID")
                                                    .ThenByDescending(p => p.CreatedAt)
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
