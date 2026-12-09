namespace prjMeteoStyle.DTOs.Carts
{
    public class CartAddResultDto
    {
        public int RequestedQuantity { get; set; }
        public int AddedQuantity { get; set; }
        public CartDto Cart { get; set; } = new CartDto();
    }
}