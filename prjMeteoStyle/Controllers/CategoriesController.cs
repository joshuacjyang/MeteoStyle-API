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
            if (category == null) return NotFound();
            return Ok(category);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCategory(CategoryCreateDto dto)
        {
            // 拿到便當盒
            var response = await _categoryService.CreateAsync(dto);

            // 看 Result 格
            if (response.Result == ServiceResult.BadRequest) return BadRequest(response.Message);
            if (response.Result == ServiceResult.Conflict) return Conflict(response.Message);

            // 成功：從 Data 格拿出新分類
            var category = response.Data!;
            return CreatedAtAction(nameof(GetCategory), new { id = category.CategoryId }, category);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCategory(long id, CategoryUpdateDto dto)
        {
            var response = await _categoryService.UpdateAsync(id, dto);

            if (response.Result == ServiceResult.NotFound) return NotFound(response.Message);
            if (response.Result == ServiceResult.BadRequest) return BadRequest(response.Message);
            if (response.Result == ServiceResult.Conflict) return Conflict(response.Message);
            
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(long id)
        {
            var response = await _categoryService.DeleteAsync(id);

            if (response.Result == ServiceResult.NotFound) return NotFound(response.Message);
            if (response.Result == ServiceResult.Conflict) return Conflict(response.Message);

            return NoContent();
        }
    }
}
