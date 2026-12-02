namespace prjMeteoStyle.Dtos
{
    // Tab 1：建立商品主檔 (SPU) 與多筆顏色/尺寸規格 (SKU)
    public class CreateProductWithVariantsDto
    {
        public string ProductName { get; set; } = string.Empty;
        public long BrandId { get; set; }
        public long CategoryId { get; set; }
        public decimal BasePrice { get; set; }
        public decimal? SalePrice { get; set; }
        public int? MinTempC { get; set; }
        public int? MaxTempC { get; set; }
        public bool IsWaterResistant { get; set; }
        public string? LayerType { get; set; }
        public string? Description { get; set; }
        public string? Status { get; set; }
        public long? InitialWarehouseId { get; set; }
        public List<VariantItemDto> Variants { get; set; } = new();
    }
    public class VariantItemDto
    {
        public string SkuCode { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public int InitialStock { get; set; } = 0;
        public int SafetyStock { get; set; } = 10;
    }

    // Tab 2：建立進貨單與明細
    public class CreatePurchaseOrderDto
    {
        public long SupplierId { get; set; }
        public long WarehouseId { get; set; }
        public long EmployeeId { get; set; }
        public string Status { get; set; } = "PENDING"; // PENDING 或 COMPLETED
        public List<PurchaseOrderItemDto> Items { get; set; } = new();
    }

    public class PurchaseOrderItemDto
    {
        public long VariantId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitCost { get; set; }
    }

    // Tab 2：修改庫存數量與安全水位
    public class UpdateInventoryDto
    {
        public int Quantity { get; set; }
        public int SafetyStock { get; set; }
    }

    // Tab 3：基礎資料通用新增/修改 DTO
    public class MasterUpsertDto
    {
        public string Name { get; set; } = string.Empty;
        public string? CodeOrContact { get; set; } // 品牌描述 / 分類代碼 / 供應商聯絡人 / 倉庫地點 / 員工職稱
        public string? PhoneOrAddress { get; set; } // 供應商電話 / 倉庫地點
        public string? ExtraInfo { get; set; }      // 供應商地址
    }

    // Tab 4：修改商品主檔與規格
    public class UpdateProductDto
    {
        public string ProductName { get; set; } = string.Empty;
        public long BrandId { get; set; }
        public long CategoryId { get; set; }
        public decimal BasePrice { get; set; }
        public string? Status { get; set; }
        public string? Description { get; set; }
    }

    public class UpdateVariantDto
    {
        public string SkuCode { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
    public class CreateVariantDto
    {
        public long ProductId { get; set; }
        public string? Sku { get; set; }
        public string? SkuCode { get; set; }
        public string Color { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}