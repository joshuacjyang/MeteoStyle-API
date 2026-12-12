using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Carts
{
    public class CartItemUpdateDto
    {
        [Range(1, 999, ErrorMessage = "數量要在 1～999 件之間")]
        public int Quantity { get; set; }
    }
}
