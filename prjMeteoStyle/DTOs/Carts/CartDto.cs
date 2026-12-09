namespace prjMeteoStyle.DTOs.Carts
{
    public class CartDto
    {
        public List<CartItemDto> Items { get; set; } = new List<CartItemDto>();

        public decimal Subtotal { get; set; }

        public int TotalQuantity { get; set; }

       
    }
}
