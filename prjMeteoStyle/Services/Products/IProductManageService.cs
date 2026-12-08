using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Products;

namespace prjMeteoStyle.Services.Products
{
    // 商品、規格的新增修改刪除（後台用）。查詢在 IProductService，這裡只放「寫入」
    public interface IProductManageService
    {
        // 成功時 Data = 新商品的 ProductId
        Task<ServiceResponse<long>> CreateProductAsync(ProductSaveDto dto);
        Task<ServiceResponse<long>> UpdateProductAsync(long id, ProductSaveDto dto);
        Task<ServiceResponse<long>> DeleteProductAsync(long id);

        // 成功時 Data = 新規格的 VariantId
        Task<ServiceResponse<long>> CreateVariantAsync(long productId, ProductVariantSaveDto dto);
        Task<ServiceResponse<long>> UpdateVariantAsync(long productId, long variantId, ProductVariantSaveDto dto);
        Task<ServiceResponse<long>> DeleteVariantAsync(long productId, long variantId);
    }
}
