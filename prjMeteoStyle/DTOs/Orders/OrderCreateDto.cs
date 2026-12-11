using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Orders
{
    // 下單時前端送來的資料（商品從資料庫的購物車拿，不用前端送）
    public class OrderCreateDto
    {
        [Required(ErrorMessage = "請填收件人姓名")]
        [StringLength(80, ErrorMessage = "收件人姓名最多 80 個字")]
        public string RecipientName { get; set; } = "";

        [Required(ErrorMessage = "請填收件人電話")]
        [StringLength(32, ErrorMessage = "收件人電話最多 32 個字")]
        public string RecipientPhone { get; set; } = "";

        [Required(ErrorMessage = "請填收件地址")]
        [StringLength(250, ErrorMessage = "收件地址最多 250 個字")]
        public string ShippingAddress { get; set; } = "";

        // 先只做宅配，前端不送就用預設值
        [StringLength(30, ErrorMessage = "配送方式最多 30 個字")]
        public string ShippingMethod { get; set; } = "宅配";
    }
}
