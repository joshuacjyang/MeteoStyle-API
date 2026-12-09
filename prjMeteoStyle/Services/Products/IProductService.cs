using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Common;
using prjMeteoStyle.DTOs.Products;

namespace prjMeteoStyle.Services.Products
{
    public interface IProductService
    {
        Task<PagedResultDto<ProductListDto>> GetAllProductsAsync(long? categoryId, int? temp, string? sort, decimal? minPrice, decimal? maxPrice, int page, int pageSize, string? keyword, List<long>? brandIds, long? themeId, List<string>? colors,List<string>? sizes, List<long>? ids);
        Task<ProductDetailDto?> GetProductByIdAsync(long id);
        Task<ServiceResult> UpdateThemesAsync(long id, ProductThemesUpdateDto dto);
        Task<ProductFilterOptionsDto> GetFilterOptionsAsync();
     }
}
