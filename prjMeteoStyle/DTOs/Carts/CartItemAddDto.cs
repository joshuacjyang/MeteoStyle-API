using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Carts
{
    public class CartItemAddDto
    {
        [Range(1, long.MaxValue, ErrorMessage = "請選擇規格")]
        public long VariantId { get; set; }

        [Range(1, 10, ErrorMessage = "一次可加入 1～10 件")]
        public int Quantity { get; set; }
    }
}
