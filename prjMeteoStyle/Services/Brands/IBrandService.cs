using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Brands;

namespace prjMeteoStyle.Services.Brands
{
    public interface IBrandService
    {
        Task<List<BrandDto>> GetAllAsync();
        Task<BrandDto?> GetByIdAsync(long id);
        Task<BrandDto?> CreateAsync(BrandCreateDto dto);
        Task<ServiceResult> UpdateAsync(long id, BrandUpdateDto dto);
        Task<ServiceResult> DeleteAsync(long id);
    }
}
