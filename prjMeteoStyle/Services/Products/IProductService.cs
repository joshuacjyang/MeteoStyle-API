using prjMeteoStyle.DTOs.Products;

namespace prjMeteoStyle.Services.Products
{
    public interface IProductService
    {
        Task<List<ProductListDto>> GetAllProductsAsync();
        Task<ProductDetailDto?> GetProductByIdAsync(long id);
    }
}
