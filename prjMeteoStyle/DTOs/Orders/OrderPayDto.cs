using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Orders
{
    // 付款時前端送來的資料（模擬付款，不接真的金流）
    public class OrderPayDto
    {
        [Required(ErrorMessage = "請選付款方式")]
        [RegularExpression("^(card|mock)$", ErrorMessage = "付款方式只能是 card 或 mock")]
        public string Method { get; set; } = "";
    }
}
