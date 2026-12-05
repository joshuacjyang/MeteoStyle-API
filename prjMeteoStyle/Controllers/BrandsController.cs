using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Brands;
using prjMeteoStyle.Services.Brands;

namespace prjMeteoStyle.Controllers 
{
    [Route("api/[controller]")]
    [ApiController]
    public class BrandsController : ControllerBase
    {
        private readonly IBrandService _brandService;
        public BrandsController(IBrandService brandService)
        {
            _brandService = brandService;
        }

        [HttpGet]
        public async Task<IActionResult> GetBrands()
        {
            var brands = await _brandService.GetAllAsync();
            return Ok(brands);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetBrand(long id)
        {
            var brand = await _brandService.GetByIdAsync(id);
            if (brand == null) return NotFound("品牌不存在");
            return Ok(brand);
        }
        [HttpPost]
        public async Task<IActionResult> CreateBrand(BrandCreateDto dto)
        {
            var brand = await _brandService.CreateAsync(dto);
            if (brand == null) return Conflict("該品牌已存在");
            return CreatedAtAction(nameof(GetBrand), new { id = brand.BrandId }, brand);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateBrand(long id, BrandUpdateDto dto)
        {
            var result = await _brandService.UpdateAsync(id, dto);
            if (result == ServiceResult.NotFound) return NotFound("品牌不存在");
            if (result == ServiceResult.Conflict) return Conflict("該品牌已存在");
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBrand(long id)
        {
            var result = await _brandService.DeleteAsync(id);
            if (result == ServiceResult.NotFound) return NotFound("品牌不存在");
            if (result == ServiceResult.Conflict) return Conflict("此品牌底下還有商品，無法刪除");
            return NoContent();
        }

    }
}
