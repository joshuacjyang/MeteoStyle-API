using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Products
{
    // 新增、修改規格共用的欄位（POST/PUT /api/products/{productId}/variants）
    // 哪件商品由網址決定，所以這裡沒有 ProductId
    public class ProductVariantSaveDto
    {
        [Required(ErrorMessage = "請輸入 SKU")]
        [StringLength(80, ErrorMessage = "SKU 最多 80 字")]
        public string Sku { get; set; } = null!;

        [Required(ErrorMessage = "請輸入顏色")]
        [StringLength(30, ErrorMessage = "顏色最多 30 字")]
        public string Color { get; set; } = null!;

        [Required(ErrorMessage = "請輸入尺寸")]
        [StringLength(10, ErrorMessage = "尺寸最多 10 字")]
        public string Size { get; set; } = null!;

        // 停用的規格前台不顯示；已經賣過、不能刪的規格就改成 false
        public bool IsActive { get; set; } = true;
    }
}
