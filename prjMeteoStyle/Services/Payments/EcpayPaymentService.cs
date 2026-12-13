using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using prjMeteoStyle.Common;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Payments;
using prjMeteoStyle.Models;

namespace prjMeteoStyle.Services.Payments
{
    // 綠界信用卡付款（全方位金流 AIO，測試環境）
    // 整個流程：
    //   1. 前端按付款 → CreateCheckoutAsync：新增 PENDING 付款紀錄、產生表單（含檢查碼）
    //   2. 前端把表單 POST 到綠界 → 使用者在綠界輸入信用卡
    //   3. 綠界告訴我們結果，有兩條路（兩條都會進 HandleResultAsync，誰先到誰處理，另一條什麼都不用做）：
    //      a. 伺服器通知 /api/payments/ecpay/notify：綠界的伺服器直接打過來，最可靠，但 localhost 收不到
    //      b. 瀏覽器導回 /api/payments/ecpay/result：使用者的瀏覽器帶著結果回來，本機開發靠這條
    //   4. 驗證檢查碼 → 付款紀錄 PENDING → PAID、訂單 UNPAID → PAID
    public class EcpayPaymentService : IEcpayPaymentService
    {
        public const string Provider = "ECPAY_DEMO"; // 測試環境，跟其他示範付款一樣加 _DEMO

        private readonly MeteoStyleContext _context;
        private readonly EcpayOptions _options;
        private readonly ILogger<EcpayPaymentService> _logger;

        public EcpayPaymentService(MeteoStyleContext context, IOptions<EcpayOptions> options, ILogger<EcpayPaymentService> logger)
        {
            _context = context;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<ServiceResponse<EcpayCheckoutDto>> CreateCheckoutAsync(long userId, long orderId)
        {
            // 1. 找訂單（只能付自己的），連商品一起拿，商品名稱要送給綠界
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.UserId == userId && o.OrderId == orderId);
            if (order == null)
            {
                return new ServiceResponse<EcpayCheckoutDto> { Result = ServiceResult.NotFound, Message = "訂單不存在" };
            }

            // 2. 只有待付款、還沒過期的訂單可以付款
            var now = DateTime.UtcNow;
            if (order.Status != "UNPAID")
            {
                return new ServiceResponse<EcpayCheckoutDto> { Result = ServiceResult.Conflict, Message = "只有待付款的訂單可以付款" };
            }
            if (now > order.PaymentDeadline)
            {
                return new ServiceResponse<EcpayCheckoutDto> { Result = ServiceResult.Conflict, Message = "付款期限已過" };
            }

            // 3. 特店交易編號：每次送去綠界都要不一樣（同一筆訂單付失敗再付，要用新的編號）
            //    規定：最多 20 個字、只能英文和數字 → MS + 訂單編號 + T + 一段亂數，切到 20 個字
            var tradeNo = $"MS{order.OrderId}T{Guid.NewGuid():N}"[..20];

            // 4. 先記一筆「處理中」的付款紀錄：綠界通知回來時，用交易編號找到它
            _context.Payments.Add(new Payment
            {
                OrderId = order.OrderId,
                Provider = Provider,
                ProviderTradeNo = tradeNo,
                Status = "PENDING",
                Amount = order.TotalAmount,
                CreatedAt = now
            });
            await _context.SaveChangesAsync();

            // 5. 要送給綠界的欄位（名稱和格式照綠界文件，大小寫不能錯）
            var notifyBase = string.IsNullOrWhiteSpace(_options.NotifyBaseUrl) ? _options.BackendBaseUrl : _options.NotifyBaseUrl;
            var taiwanNow = now.AddHours(8); // 綠界要台灣時間；台灣沒有日光節約時間，直接 +8
            var fields = new Dictionary<string, string>
            {
                ["MerchantID"] = _options.MerchantId,
                ["MerchantTradeNo"] = tradeNo,
                ["MerchantTradeDate"] = taiwanNow.ToString("yyyy/MM/dd HH:mm:ss"),
                ["PaymentType"] = "aio",                                  // 固定值
                ["TotalAmount"] = ((int)order.TotalAmount).ToString(),   // 只能是整數
                ["TradeDesc"] = "MeteoStyle訂單",                         // 不能有特殊字元
                ["ItemName"] = BuildItemName(order),
                ["ReturnURL"] = $"{notifyBase}/api/payments/ecpay/notify",           // 綠界伺服器 → 我們
                ["OrderResultURL"] = $"{_options.BackendBaseUrl}/api/payments/ecpay/result", // 使用者瀏覽器 → 我們
                ["ChoosePayment"] = "Credit",                             // 只開信用卡
                ["EncryptType"] = "1"                                     // 1 = SHA256
            };

            // 6. 最後算檢查碼（要用上面全部的欄位算）
            fields["CheckMacValue"] = EcpayCheckMac.Compute(fields, _options.HashKey, _options.HashIV);

            return new ServiceResponse<EcpayCheckoutDto>
            {
                Result = ServiceResult.Success,
                Data = new EcpayCheckoutDto { Action = _options.CheckoutUrl, Fields = fields }
            };
        }

        // 商品名稱：多件用 # 分開（綠界付款頁會一行一件）；超過 400 個字會被綠界截斷、檢查碼就對不上，改用簡短的寫法
        private static string BuildItemName(Order order)
        {
            var name = string.Join("#", order.OrderItems.Select(oi => $"{oi.ItemName} x{oi.Quantity}"));
            return name.Length <= 400 ? name : $"MeteoStyle 訂單 {order.OrderId}（共 {order.OrderItems.Sum(oi => oi.Quantity)} 件）";
        }

        public async Task<EcpayResult> HandleResultAsync(IEnumerable<KeyValuePair<string, string>> fields)
        {
            var data = fields.ToDictionary(f => f.Key, f => f.Value);
            string Get(string key) => data.TryGetValue(key, out var value) ? value : "";

            // 1. 驗證檢查碼：不對就是假的（或被改過），什麼都不做
            if (!EcpayCheckMac.IsValid(data, _options.HashKey, _options.HashIV) || Get("MerchantID") != _options.MerchantId)
            {
                _logger.LogWarning("綠界付款結果檢查碼不正確，交易編號 {TradeNo}", Get("MerchantTradeNo"));
                return new EcpayResult(false, null, false);
            }

            // 2. 用交易編號找回當初那筆付款紀錄
            var tradeNo = Get("MerchantTradeNo");
            var payment = await _context.Payments
                .FirstOrDefaultAsync(p => p.Provider == Provider && p.ProviderTradeNo == tradeNo);
            if (payment == null)
            {
                _logger.LogWarning("綠界付款結果找不到付款紀錄，交易編號 {TradeNo}", tradeNo);
                return new EcpayResult(false, null, false);
            }

            // 3. 金額要一樣（多一道保險）
            if (Get("TradeAmt") != ((int)payment.Amount).ToString())
            {
                _logger.LogWarning("綠界付款金額不符，交易編號 {TradeNo}：綠界 {TradeAmt}，我們 {Amount}", tradeNo, Get("TradeAmt"), payment.Amount);
                return new EcpayResult(false, payment.OrderId, false);
            }

            // 4. 付款失敗（RtnCode 不是 1）或是綠界後台的「模擬付款」（SimulatePaid=1，不是真的付款）
            var success = Get("RtnCode") == "1" && Get("SimulatePaid") != "1";
            if (!success)
            {
                await _context.Payments
                    .Where(p => p.PaymentId == payment.PaymentId && p.Status == "PENDING")
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, "FAILED"));
                _logger.LogInformation("綠界付款沒有成功，交易編號 {TradeNo}：{RtnCode} {RtnMsg}", tradeNo, Get("RtnCode"), Get("RtnMsg"));
                return new EcpayResult(true, payment.OrderId, false);
            }

            // 5. 付款成功：付款紀錄、訂單、狀態紀錄一起改（交易）
            var now = DateTime.UtcNow;
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // 5-1 條件式 UPDATE：只有 PENDING 才改成 PAID。
            //     伺服器通知和瀏覽器導回都會進來，第二個進來的改了 0 列 → 代表已經處理過了，不要重複做
            var paymentChanged = await _context.Payments
                .Where(p => p.PaymentId == payment.PaymentId && p.Status == "PENDING")
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Status, "PAID")
                    .SetProperty(p => p.PaidAt, now));
            if (paymentChanged == 0)
            {
                await transaction.RollbackAsync();
                var alreadyPaid = await _context.Orders.AnyAsync(o => o.OrderId == payment.OrderId && o.Status == "PAID");
                return new EcpayResult(true, payment.OrderId, alreadyPaid);
            }

            // 5-2 訂單：還是待付款才改成已付款（不看付款期限：錢已經付了）
            var orderChanged = await _context.Orders
                .Where(o => o.OrderId == payment.OrderId && o.Status == "UNPAID")
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "PAID"));

            if (orderChanged == 1)
            {
                // 5-3 狀態紀錄：UNPAID → PAID，由 SYSTEM（金流通知）改
                _context.OrderStatusLogs.Add(new OrderStatusLog
                {
                    OrderId = payment.OrderId,
                    FromStatus = "UNPAID",
                    ToStatus = "PAID",
                    ChangedByType = "SYSTEM",
                    ChangedById = null,
                    ChangedAt = now
                });
                await _context.SaveChangesAsync();
            }
            else
            {
                // 錢付了，但訂單已經不是待付款（例如剛好被逾時自動取消）→ 付款紀錄照記，留下警告，要人工退款
                _logger.LogWarning("訂單 {OrderId} 已不是待付款，但綠界付款成功（交易編號 {TradeNo}），需要人工退款", payment.OrderId, tradeNo);
            }

            await transaction.CommitAsync();
            return new EcpayResult(true, payment.OrderId, orderChanged == 1);
        }
    }
}
