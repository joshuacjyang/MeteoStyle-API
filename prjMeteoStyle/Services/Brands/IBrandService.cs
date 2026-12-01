using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Brands;
using prjMeteoStyle.Models;

namespace prjMeteoStyle.Services.Brands
{
    public interface IBrandService
    {
        Task<List<Brand>> GetAllAsync();
        Task<Brand?> GetByIdAsync(long id);
        Task<Brand?> CreateAsync(BrandCreateDto dto);
        Task<ServiceResult> UpdateAsync(long id, BrandUpdateDto dto);
        Task<ServiceResult> DeleteAsync(long id);
    }
}
