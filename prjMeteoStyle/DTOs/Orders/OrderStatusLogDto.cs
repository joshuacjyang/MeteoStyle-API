namespace prjMeteoStyle.DTOs.Orders
{
    public class OrderStatusLogDto
    {

        public string? FromStatus { get; set; }

        public string ToStatus { get; set; } = null!;

        public DateTime ChangedAt { get; set; }
    }
}
