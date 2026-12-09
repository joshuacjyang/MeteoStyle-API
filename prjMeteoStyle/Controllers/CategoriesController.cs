using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Brands;
using prjMeteoStyle.DTOs.Categories;
using prjMeteoStyle.Services.Brands;
using prjMeteoStyle.Services.Categories;

namespace prjMeteoStyle.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;
        public CategoriesController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        [HttpGet]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await _categoryService.GetAllAsync();
            return Ok(categories);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetCategory(long id)
        {
            var category = await _categoryService.GetByIdAsync(id);
            if (category == null) return Problem(detail: "分類不存在", statusCode: 404);
            return Ok(category);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCategory(CategoryCreateDto dto)
        {
            var response = await _categoryService.CreateAsync(dto);
            if (response.Result == ServiceResult.BadRequest) return Problem(detail: response.Message, statusCode: 400);
            if (response.Result == ServiceResult.Conflict) return Problem(detail: response.Message, statusCode: 409);

            var category = response.Data!;
            return CreatedAtAction(nameof(GetCategory), new { id = category.CategoryId }, category);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCategory(long id, CategoryUpdateDto dto)
        {
            var response = await _categoryService.UpdateAsync(id, dto);

            if (response.Result == ServiceResult.NotFound) return Problem(detail: response.Message, statusCode: 404);
            if (response.Result == ServiceResult.BadRequest) return Problem(detail: response.Message, statusCode: 400);
            if (response.Result == ServiceResult.Conflict) return Problem(detail: response.Message, statusCode: 409);

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(long id)
        {
            var response = await _categoryService.DeleteAsync(id);

            if (response.Result == ServiceResult.NotFound) return Problem(detail: response.Message, statusCode: 404);
            if (response.Result == ServiceResult.Conflict) return Problem(detail: response.Message, statusCode: 409);

            return NoContent();
        }
    }
}
