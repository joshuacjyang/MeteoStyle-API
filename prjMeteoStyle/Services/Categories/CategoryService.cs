using prjMeteoStyle.Common;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Categories;
using prjMeteoStyle.Models;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;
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

        public async Task<ServiceResponse<CategoryDto>> UpdateAsync(long id, CategoryUpdateDto dto)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return new ServiceResponse<CategoryDto>
                {
                    Result = ServiceResult.NotFound,
                    Message = "分類不存在",
                };
            }
            dto.CategoryCode = dto.CategoryCode.ToUpper().Trim();
            if (!Regex.IsMatch(dto.CategoryCode, @"^[A-Z0-9_]+$"))
            {
                return new ServiceResponse<CategoryDto>
                {
                    Result = ServiceResult.BadRequest,
                    Message = "分類代碼只能包含大寫字母、數字和底線"
                };
            }


            var isExist = await _context.Categories.AnyAsync(c => c.CategoryCode == dto.CategoryCode && c.CategoryId != id);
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
                if (dto.ParentCategoryId.Value == id)
                {
                    return new ServiceResponse<CategoryDto>
                    {
                        Result = ServiceResult.BadRequest,
                        Message = "上層分類不能是自己"
                    };
                }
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
                else if (await _context.Categories.AnyAsync(c => c.ParentCategoryId == id))
                {
                    return new ServiceResponse<CategoryDto>
                    {
                        Result = ServiceResult.Conflict,
                        Message = "此分類底下有子分類，不能移到其他分類底下"
                    };
                }
            }
            category.CategoryName = dto.CategoryName;
            category.SortOrder = dto.SortOrder;
            category.IsActive = dto.IsActive;
            category.CategoryCode = dto.CategoryCode;
            category.ParentCategoryId = dto.ParentCategoryId;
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
        public async Task<ServiceResponse<CategoryDto>> DeleteAsync(long id)
        {
            var category = await _context.Categories.FindAsync(id);

            if (category == null)
            {
                return new ServiceResponse<CategoryDto>
                {
                    Result = ServiceResult.NotFound,
                    Message = "分類不存在"
                };
            }

           var hasChildren = await _context.Categories.AnyAsync(c => c.ParentCategoryId == id);
            if (hasChildren) 
            {
                return new ServiceResponse<CategoryDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "此分類底下有子分類，不能刪除"
                };
            }

                var hasproduct = await _context.Products.AnyAsync(p =>p.CategoryId == id);
            if (hasproduct)
            {
                return new ServiceResponse<CategoryDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "此分類底下有產品，不能刪除"
                };
            }
            _context.Categories.Remove(category);

            await _context.SaveChangesAsync();
            return new ServiceResponse<CategoryDto>
            {
                Result = ServiceResult.Success,
                
            };
        }
    }
}
