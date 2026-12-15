using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using prjMeteoStyle.Services.Payments;

namespace prjMeteoStyle.Controllers
{
    // 綠界打過來的兩支：不用登入（綠界沒有我們的 JWT），安全靠「檢查碼」
    // 綠界送來的是表單（application/x-www-form-urlencoded），不是 JSON，所以直接讀 Request.Form
    [Route("api/payments/ecpay")]
    [ApiController]
    [AllowAnonymous]
    public class EcpayController : ControllerBase
    {
        private readonly IEcpayPaymentService _ecpayService;
        private readonly EcpayOptions _options;

        public EcpayController(IEcpayPaymentService ecpayService, IOptions<EcpayOptions> options)
        {
            _ecpayService = ecpayService;
            _options = options.Value;
        }

        // POST /api/payments/ecpay/notify：綠界「伺服器」通知付款結果
        // 一定要回純文字 1|OK，綠界才知道我們收到了；沒回的話它會隔幾分鐘再送（一天最多四次）
        [HttpPost("notify")]
        public async Task<IActionResult> Notify()
        {
            var result = await _ecpayService.HandleResultAsync(await ReadFormAsync());
            return Content(result.Valid ? "1|OK" : "0|CheckMacValue Error", "text/plain");
        }

        // POST /api/payments/ecpay/result：付款完，綠界把使用者的「瀏覽器」帶回來（也帶著付款結果）
        // 處理完把瀏覽器轉到前端的訂單明細頁，用 ?just= 告訴前端結果
        [HttpPost("result")]
        public async Task<IActionResult> Result()
        {
            var result = await _ecpayService.HandleResultAsync(await ReadFormAsync());
            var frontend = _options.FrontendBaseUrl.TrimEnd('/');
            if (result.OrderId == null)
            {
                return Redirect($"{frontend}/account/orders?just=payfail");
            }
            return Redirect($"{frontend}/account/orders/{result.OrderId}?just={(result.Paid ? "paid" : "payfail")}");
        }

        private async Task<List<KeyValuePair<string, string>>> ReadFormAsync()
        {
            var form = await Request.ReadFormAsync();
            return form.Select(f => new KeyValuePair<string, string>(f.Key, f.Value.ToString())).ToList();
        }
    }
}
