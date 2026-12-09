namespace prjMeteoStyle.DTOs.Carts
{
    public class CartItemResultDto
    {
        public int RequestedQuantity { get; set; }
        public int ActualQuantity { get; set; }
        public CartDto Cart { get; set; } = new CartDto();
    }
}