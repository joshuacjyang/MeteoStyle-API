using prjMeteoStyle.Common;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Categories;
using prjMeteoStyle.Models;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
namespace prjMeteoStyle.Services.Categories
{
    public class CategoryService : ICategoryService
    {
        private readonly MeteoStyleContext _context;
        public CategoryService(MeteoStyleContext context)
        {
            _context = context;
        }

        public async Task<ServiceResponse<CategoryDto>> CreateAsync(CategoryCreateDto dto)
        {
            dto.CategoryCode = dto.CategoryCode.ToUpper().Trim();
            if (!Regex.IsMatch(dto.CategoryCode, @"^[A-Z0-9_]+$"))
            {
                return new ServiceResponse<CategoryDto>
                {
                    Result = ServiceResult.BadRequest,
                    Message = "分類代碼只能包含大寫字母、數字和底線"
                };
            }


            var isExist = await _context.Categories.AnyAsync(c => c.CategoryCode == dto.CategoryCode);
            if (isExist)
            {
                return new ServiceResponse<CategoryDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "分類代碼已存在"
                };
            }

            if (dto.ParentCategoryId.HasValue)
            {
                var parentCategory = await _context.Categories.FindAsync(dto.ParentCategoryId.Value);
                if (parentCategory == null)
                {
                    return new ServiceResponse<CategoryDto>
                    {
                        Result = ServiceResult.BadRequest,
                        Message = "上層分類不存在"
                    };
                }
                else if (parentCategory.ParentCategoryId != null)
                {
                    return new ServiceResponse<CategoryDto>
                    {
                        Result = ServiceResult.BadRequest,
                        Message = "上層分類必須是最上層分類"
                    };
                }

            }

            var category = new Category
            {
                CategoryName = dto.CategoryName,
                SortOrder = dto.SortOrder,
                IsActive = dto.IsActive,
                CategoryCode = dto.CategoryCode,
                ParentCategoryId = dto.ParentCategoryId

            };
            _context.Categories.Add(category);
            await _context.SaveChangesAsync();
            return new ServiceResponse<CategoryDto>
            {
                Result = ServiceResult.Success,
                Data = new CategoryDto
                {
                    CategoryId = category.CategoryId,
                    ParentCategoryId = category.ParentCategoryId,
                    CategoryName = category.CategoryName,
                    SortOrder = category.SortOrder,
                    IsActive = category.IsActive,
                    CategoryCode = category.CategoryCode
                }
            };
        }

        public async Task<List<CategoryDto>> GetAllAsync()
        {
            var categories = await _context.Categories
                .Select(p => new CategoryDto
                {
                    CategoryId = p.CategoryId,
                    ParentCategoryId = p.ParentCategoryId,
                    CategoryName = p.CategoryName,
                    SortOrder = p.SortOrder,
                    IsActive = p.IsActive,
                    CategoryCode = p.CategoryCode
                })
                .ToListAsync();
            return categories;
        }

        public async Task<CategoryDto?> GetByIdAsync(long id)
        {
            var category = await _context.Categories.Where(p => p.CategoryId == id)
                                                .Select(p => new CategoryDto
                                                {
                                                    CategoryId = p.CategoryId,
                                                    ParentCategoryId = p.ParentCategoryId,
                                                    CategoryName = p.CategoryName,
                                                    SortOrder = p.SortOrder,
                                                    IsActive = p.IsActive,
                                                    CategoryCode = p.CategoryCode
                                                })
                                                .FirstOrDefaultAsync();
            return category;
        }
    }
}
