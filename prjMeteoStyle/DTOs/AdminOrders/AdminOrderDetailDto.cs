using prjMeteoStyle.DTOs.Orders;

namespace prjMeteoStyle.DTOs.AdminOrders
{
    // 員工後台訂單明細：會員資料 + 會員看到的那份明細（OrderDetailDto 直接沿用，不重寫一份）
    public class AdminOrderDetailDto
    {
        public long MemberId { get; set; }
        public string MemberName { get; set; } = "";
        public string MemberEmail { get; set; } = "";
        public OrderDetailDto Order { get; set; } = null!;
    }
}
