namespace prjMeteoStyle.Services.Logistics
{
    public class EcpayLogisticsOptions
    {
        public string MerchantId { get; set; } = "";
        public string HashKey { get; set; } = "";
        public string HashIV { get; set; } = "";
        public string BackendBaseUrl { get; set; } = "";
        public string MapUrl { get; set; } = "";
        public string FrontendBaseUrl { get; set; } = "";
    }
}
