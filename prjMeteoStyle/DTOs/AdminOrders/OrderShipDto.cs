using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.AdminOrders
{
    // 出貨時員工填的資料（宅配：手動選物流商、輸入追蹤碼；之後的超商店到店改由綠界產生）
    public class OrderShipDto
    {
        // BLACKCAT 黑貓宅急便、HCT 新竹物流、POST 中華郵政
        [Required(ErrorMessage = "請選物流商")]
        [AllowedValues("BLACKCAT", "HCT", "POST", ErrorMessage = "物流商只能是 BLACKCAT、HCT、POST")]
        public string Carrier { get; set; } = "";

        [Required(ErrorMessage = "請輸入追蹤碼")]
        [StringLength(80, MinimumLength = 4, ErrorMessage = "追蹤碼要 4～80 個字")]
        [RegularExpression("^[A-Za-z0-9-]+$", ErrorMessage = "追蹤碼只能有英文、數字和 -")]
        public string TrackingNo { get; set; } = "";
    }
}
