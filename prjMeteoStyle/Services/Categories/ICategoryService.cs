using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Categories;

namespace prjMeteoStyle.Services.Categories

{
    public interface ICategoryService
    {

        Task<List<CategoryDto>> GetAllAsync();
        Task<CategoryDto?> GetByIdAsync(long id);
        Task<ServiceResponse<CategoryDto>> CreateAsync(CategoryCreateDto dto);
        Task<ServiceResponse<CategoryDto>> UpdateAsync(long id, CategoryUpdateDto dto);
        Task<ServiceResponse<CategoryDto>> DeleteAsync(long id);

    }
}
