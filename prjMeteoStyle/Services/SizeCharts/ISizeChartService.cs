using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Products;

namespace prjMeteoStyle.Services.SizeCharts
{
    public interface ISizeChartService
    {
        Task<ServiceResponse<ProductSizeChartDto>> CreateAsync(ProductSizeChartCreateDto dto);
        Task<ServiceResult> UpdateAsync(long id, ProductSizeChartUpdateDto dto);
        Task<ServiceResult> DeleteAsync(long id);
    }
}

