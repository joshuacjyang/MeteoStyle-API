namespace prjMeteoStyle.Services.Payments
{
    // 綠界設定：對應 appsettings.json 的 "Ecpay" 區塊（Program.cs 用 Configure<EcpayOptions> 綁定）
    public class EcpayOptions
    {
        // 特店編號、HashKey、HashIV：綠界給的。現在用的是官方公開的「測試」資料，只能在測試環境用
        public string MerchantId { get; set; } = "";
        public string HashKey { get; set; } = "";
        public string HashIV { get; set; } = "";

        // 付款頁網址：瀏覽器要用表單 POST 到這裡（測試環境是 payment-stage）
        public string CheckoutUrl { get; set; } = "";

        // 後端網址：給「瀏覽器」用的（付款完綠界把瀏覽器帶回 {BackendBaseUrl}/api/payments/ecpay/result）
        public string BackendBaseUrl { get; set; } = "";

        // 對外網址：給「綠界伺服器」用的（付款結果通知 {NotifyBaseUrl}/api/payments/ecpay/notify）
        // localhost 綠界連不到；要用 Dev Tunnels / ngrok 開一個對外網址填在這裡。沒填就用 BackendBaseUrl
        public string NotifyBaseUrl { get; set; } = "";

        // 前端網址：處理完付款結果後，把瀏覽器轉回前端的訂單明細頁
        public string FrontendBaseUrl { get; set; } = "";
    }
}
