using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using prjMeteoStyle.DTOs.Payments;
using prjMeteoStyle.Services.Logistics;
using System.Security.Cryptography.X509Certificates;

namespace prjMeteoStyle.Controllers
{
    // 綠界物流（7-11 店到店）：選門市
    // GET  cvs-map       → 回傳要送去綠界地圖的表單（前端用隱藏表單送出）
    // POST cvs-map-reply → 綠界選完門市，帶瀏覽器回來（下一支）
    [Route("api/logistics")]
    [ApiController]
    [AllowAnonymous]
    public class LogisticsController : ControllerBase
    {
        private readonly EcpayLogisticsOptions _options;

        public LogisticsController(IOptions<EcpayLogisticsOptions> options)
        {

            _options = options.Value;
        }

        [HttpGet("cvs-map")]
        public IActionResult GetCvsMap()
        {
            var fields = new Dictionary<string, string>
            {
                ["MerchantID"] = _options.MerchantId,
                ["LogisticsType"] = "CVS",
                ["LogisticsSubType"] = "UNIMARTC2C",
                ["IsCollection"] = "N",
                ["ServerReplyURL"] = $"{_options.BackendBaseUrl}/api/logistics/cvs-map-reply"
            };

            return Ok(new EcpayCheckoutDto { Action = _options.MapUrl, Fields = fields });
        }

        [HttpPost("cvs-map-reply")]
        public IActionResult CvsMapReply(
            [FromForm] string? CVSStoreID,
            [FromForm] string? CVSStoreName,
            [FromForm] string? CVSAddress)
        {
            var frontend = _options.FrontendBaseUrl.TrimEnd('/');
            if (string.IsNullOrWhiteSpace(CVSStoreID)) { return Redirect($"{frontend}/checkout?storeError=1"); }
            var storeId = Uri.EscapeDataString((CVSStoreID ?? "").Trim());
            var storeName = Uri.EscapeDataString((CVSStoreName ?? "").Trim());
            var storeAddress = Uri.EscapeDataString((CVSAddress ?? "").Trim());

            var url = $"{frontend}/checkout?storeId={storeId}&storeName={storeName}&storeAddress={storeAddress}";
            return Redirect(url);
        }

    }
}
