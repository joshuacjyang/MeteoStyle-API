namespace prjMeteoStyle.DTOs.Payments
{
    // 給前端的「綠界付款表單」：前端用這些欄位做一個隱藏表單，POST 到 Action（綠界付款頁）
    // 為什麼不是後端直接轉過去？綠界規定要「瀏覽器」送表單過去，使用者才會看到付款頁
    public class EcpayCheckoutDto
    {
        public string Action { get; set; } = "";
        public Dictionary<string, string> Fields { get; set; } = new();
    }
}
