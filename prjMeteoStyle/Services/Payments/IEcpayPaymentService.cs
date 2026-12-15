using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Payments;

namespace prjMeteoStyle.Services.Payments
{
    public interface IEcpayPaymentService
    {
        // 會員按「付款」：檢查訂單 → 新增一筆 PENDING 付款紀錄 → 回傳要送去綠界的表單
        Task<ServiceResponse<EcpayCheckoutDto>> CreateCheckoutAsync(long userId, long orderId);

        // 收到綠界的付款結果（伺服器通知、瀏覽器導回都用這個）：驗證 → 更新付款與訂單
        Task<EcpayResult> HandleResultAsync(IEnumerable<KeyValuePair<string, string>> fields);
    }

    // 處理結果：Valid＝檢查碼對、資料找得到；Paid＝這筆付款成功
    public record EcpayResult(bool Valid, long? OrderId, bool Paid);
}
