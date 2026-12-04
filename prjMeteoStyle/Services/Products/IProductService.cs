using prjMeteoStyle.DTOs.Products;

namespace prjMeteoStyle.Services.Products
{
    public interface IProductService
    {
        Task<List<ProductListDto>> GetAllProductsAsync(long? categoryId,int? temp);
        Task<ProductDetailDto?> GetProductByIdAsync(long id);
    }
}
