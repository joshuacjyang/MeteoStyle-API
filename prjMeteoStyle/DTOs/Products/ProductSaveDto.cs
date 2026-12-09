using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Products
{
    // 新增、修改商品共用的欄位（POST /api/products、PUT /api/products/{id}）
    // 驗證規則照資料庫的 CHECK 條件寫，錯了就在進 Service 前被 [ApiController] 擋下來，回 400
    public class ProductSaveDto
    {
        [Required(ErrorMessage = "請選擇品牌")]
        public long BrandId { get; set; }

        [Required(ErrorMessage = "請選擇分類")]
        public long CategoryId { get; set; }

        [Required(ErrorMessage = "請輸入商品名稱")]
        [StringLength(150, ErrorMessage = "商品名稱最多 150 字")]
        public string ProductName { get; set; } = null!;

        public string? Description { get; set; }

        [Range(0, 9999999, ErrorMessage = "原價不能小於 0")]
        public decimal BasePrice { get; set; }

        [Range(0, 9999999, ErrorMessage = "特價不能小於 0")]
        public decimal? SalePrice { get; set; }

        [Range(-50, 60, ErrorMessage = "適穿溫度要在 -50～60 度之間")]
        public int? MinTempC { get; set; }

        [Range(-50, 60, ErrorMessage = "適穿溫度要在 -50～60 度之間")]
        public int? MaxTempC { get; set; }

        public bool IsWaterResistant { get; set; }

        [RegularExpression("^(INNER|MID|OUTER|BOTTOM)$", ErrorMessage = "穿搭層次只能是 INNER、MID、OUTER、BOTTOM")]
        public string? LayerType { get; set; }

        // 沒給就是 PENDING（待上架）
        [RegularExpression("^(PENDING|OFF_SHELF|ON_SALE)$", ErrorMessage = "狀態只能是 PENDING、OFF_SHELF、ON_SALE")]
        public string Status { get; set; } = "PENDING";

        [Range(0.1, 300, ErrorMessage = "模特兒身高要大於 0")]
        public decimal? ModelHeightCm { get; set; }

        [Range(0.1, 300, ErrorMessage = "模特兒體重要大於 0")]
        public decimal? ModelWeightKg { get; set; }

        [StringLength(10, ErrorMessage = "模特兒穿的尺寸最多 10 字")]
        public string? ModelSizeWorn { get; set; }

        [RegularExpression("^(SMALL|FIT|LARGE)$", ErrorMessage = "版型只能是 SMALL、FIT、LARGE")]
        public string? ModelFitNote { get; set; }
    }
}
