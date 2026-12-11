namespace prjMeteoStyle.DTOs.Orders
{
    public class PaymentDto
    {

        public string Status { get; set; } = null!;

        public decimal Amount { get; set; }

        public DateTime? PaidAt { get; set; }

        public string Provider { get; set; } = null!;

    }
}
