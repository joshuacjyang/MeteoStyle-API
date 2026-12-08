using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Common;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Products;
using prjMeteoStyle.Models;

namespace prjMeteoStyle.Services.Products
{
    public class ProductManageService : IProductManageService
    {
        private readonly MeteoStyleContext _context;

        public ProductManageService(MeteoStyleContext context)
        {
            _context = context;
        }

        // 小工具：少打一點字
        private static ServiceResponse<long> Fail(ServiceResult result, string message) =>
            new ServiceResponse<long> { Result = result, Message = message };

        private static ServiceResponse<long> Ok(long id, string message) =>
            new ServiceResponse<long> { Result = ServiceResult.Success, Data = id, Message = message };

        // ================================
        // 商品
        // ================================

        public async Task<ServiceResponse<long>> CreateProductAsync(ProductSaveDto dto)
        {
            var error = await CheckProductAsync(dto);
            if (error != null) return Fail(ServiceResult.BadRequest, error);

            var product = new Product();
            CopyToProduct(dto, product);
            // CreatedAt 交給資料庫的預設值 sysutcdatetime()

            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            return Ok(product.ProductId, "商品建立成功");
        }

        public async Task<ServiceResponse<long>> UpdateProductAsync(long id, ProductSaveDto dto)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return Fail(ServiceResult.NotFound, "商品不存在");

            var error = await CheckProductAsync(dto);
            if (error != null) return Fail(ServiceResult.BadRequest, error);

            // 逐欄指定，不用 _context.Update：CreatedAt 不能被改
            CopyToProduct(dto, product);
            await _context.SaveChangesAsync();
            return Ok(product.ProductId, "商品修改成功");
        }

        public async Task<ServiceResponse<long>> DeleteProductAsync(long id)
        {
            var product = await _context.Products
                .Include(p => p.Themes)
                .Include(p => p.ProductSizeCharts)
                .FirstOrDefaultAsync(p => p.ProductId == id);
            if (product == null) return Fail(ServiceResult.NotFound, "商品不存在");

            // 有規格、圖片、評價、收藏、穿搭用到的商品不能刪：刪了會讓訂單、收藏找不到商品
            var inUse =
                await _context.ProductVariants.AnyAsync(v => v.ProductId == id) ||
                await _context.ProductImages.AnyAsync(i => i.ProductId == id) ||
                await _context.ProductReviews.AnyAsync(r => r.ProductId == id) ||
                await _context.ProductFavorites.AnyAsync(f => f.ProductId == id) ||
                await _context.OutfitItems.AnyAsync(o => o.ProductId == id) ||
                await _context.OutfitRecommendationItems.AnyAsync(o => o.ProductId == id);
            if (inUse)
            {
                return Fail(ServiceResult.Conflict, "此商品已有規格、圖片或其他資料在使用，無法刪除；請改成下架（OFF_SHELF）");
            }

            // 主題標籤、尺寸表只屬於這件商品，跟著一起刪（同一次 SaveChanges，一起成功或一起失敗）
            product.Themes.Clear();
            _context.ProductSizeCharts.RemoveRange(product.ProductSizeCharts);
            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return Ok(id, "商品刪除成功");
        }

        // 新增、修改共用的檢查：資料庫的 CHECK 只能檢查一欄，跨欄位、跨資料表的規則在這裡檢查
        private async Task<string?> CheckProductAsync(ProductSaveDto dto)
        {
            var brand = await _context.Brands.FindAsync(dto.BrandId);
            if (brand == null) return "品牌不存在";
            if (!brand.IsActive) return "品牌已停用";

            var category = await _context.Categories.FindAsync(dto.CategoryId);
            if (category == null) return "分類不存在";
            if (!category.IsActive) return "分類已停用";

            if (string.IsNullOrWhiteSpace(dto.ProductName)) return "請輸入商品名稱";
            if (dto.SalePrice != null && dto.SalePrice > dto.BasePrice) return "特價不能高於原價";
            if (dto.MinTempC != null && dto.MaxTempC != null && dto.MinTempC > dto.MaxTempC) return "最低適穿溫度不能高於最高溫度";

            return null;
        }

        private static void CopyToProduct(ProductSaveDto dto, Product product)
        {
            product.BrandId = dto.BrandId;
            product.CategoryId = dto.CategoryId;
            product.ProductName = dto.ProductName.Trim();
            product.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
            product.BasePrice = dto.BasePrice;
            product.SalePrice = dto.SalePrice;
            product.MinTempC = dto.MinTempC;
            product.MaxTempC = dto.MaxTempC;
            product.IsWaterResistant = dto.IsWaterResistant;
            product.LayerType = dto.LayerType;
            product.Status = dto.Status;
            product.ModelHeightCm = dto.ModelHeightCm;
            product.ModelWeightKg = dto.ModelWeightKg;
            product.ModelSizeWorn = string.IsNullOrWhiteSpace(dto.ModelSizeWorn) ? null : dto.ModelSizeWorn.Trim().ToUpper();
            product.ModelFitNote = dto.ModelFitNote;
        }

        // ================================
        // 規格
        // ================================

        public async Task<ServiceResponse<long>> CreateVariantAsync(long productId, ProductVariantSaveDto dto)
        {
            var productExists = await _context.Products.AnyAsync(p => p.ProductId == productId);
            if (!productExists) return Fail(ServiceResult.NotFound, "商品不存在");

            Normalize(dto);
            var conflict = await CheckVariantConflictAsync(productId, null, dto);
            if (conflict != null) return Fail(ServiceResult.Conflict, conflict);

            var variant = new ProductVariant
            {
                ProductId = productId,
                Sku = dto.Sku,
                Color = dto.Color,
                Size = dto.Size,
                IsActive = dto.IsActive
            };
            _context.ProductVariants.Add(variant);
            await _context.SaveChangesAsync();
            return Ok(variant.VariantId, "規格建立成功");
        }

        public async Task<ServiceResponse<long>> UpdateVariantAsync(long productId, long variantId, ProductVariantSaveDto dto)
        {
            // 規格要屬於網址上的那件商品，避免用 A 商品的網址改到 B 商品的規格
            var variant = await _context.ProductVariants
                .FirstOrDefaultAsync(v => v.VariantId == variantId && v.ProductId == productId);
            if (variant == null) return Fail(ServiceResult.NotFound, "規格不存在");

            Normalize(dto);
            var conflict = await CheckVariantConflictAsync(productId, variantId, dto);
            if (conflict != null) return Fail(ServiceResult.Conflict, conflict);

            variant.Sku = dto.Sku;
            variant.Color = dto.Color;
            variant.Size = dto.Size;
            variant.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();
            return Ok(variant.VariantId, "規格修改成功");
        }

        public async Task<ServiceResponse<long>> DeleteVariantAsync(long productId, long variantId)
        {
            var variant = await _context.ProductVariants
                .FirstOrDefaultAsync(v => v.VariantId == variantId && v.ProductId == productId);
            if (variant == null) return Fail(ServiceResult.NotFound, "規格不存在");

            // 有庫存、訂單、購物車、圖片、進貨、穿搭用到的規格不能刪
            var inUse =
                await _context.Inventories.AnyAsync(i => i.VariantId == variantId) ||
                await _context.OrderItems.AnyAsync(o => o.VariantId == variantId) ||
                await _context.CartItems.AnyAsync(c => c.VariantId == variantId) ||
                await _context.ProductImages.AnyAsync(i => i.VariantId == variantId) ||
                await _context.PurchaseOrderDetails.AnyAsync(p => p.VariantId == variantId) ||
                await _context.OutfitItems.AnyAsync(o => o.VariantId == variantId) ||
                await _context.DigitalWardrobesItems.AnyAsync(d => d.VariantId == variantId);
            if (inUse)
            {
                return Fail(ServiceResult.Conflict, "此規格已有庫存、訂單或其他資料在使用，無法刪除；請改成停用（isActive: false）");
            }

            _context.ProductVariants.Remove(variant);
            await _context.SaveChangesAsync();
            return Ok(variantId, "規格刪除成功");
        }

        // 去掉前後空白；SKU、尺寸統一大寫，避免 m 和 M 被當成兩個尺寸
        private static void Normalize(ProductVariantSaveDto dto)
        {
            dto.Sku = dto.Sku.Trim().ToUpper();
            dto.Color = dto.Color.Trim();
            dto.Size = dto.Size.Trim().ToUpper();
        }

        // 資料庫的兩個唯一規則：SKU 全站不能重複；同一件商品的「顏色＋尺寸」不能重複
        // exceptVariantId：修改時要排除自己
        private async Task<string?> CheckVariantConflictAsync(long productId, long? exceptVariantId, ProductVariantSaveDto dto)
        {
            var skuTaken = await _context.ProductVariants
                .AnyAsync(v => v.Sku == dto.Sku && v.VariantId != exceptVariantId);
            if (skuTaken) return "SKU 已存在";

            var comboTaken = await _context.ProductVariants
                .AnyAsync(v => v.ProductId == productId && v.Color == dto.Color && v.Size == dto.Size && v.VariantId != exceptVariantId);
            if (comboTaken) return "這件商品已經有相同顏色和尺寸的規格";

            return null;
        }
    }
}
