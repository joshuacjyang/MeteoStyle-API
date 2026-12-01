using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Data;
using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.DTOs.Brands;
using prjMeteoStyle.Models;

namespace prjMeteoStyle.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BrandsController : ControllerBase
    {
        private readonly MeteoStyleContext _context;
        public BrandsController(MeteoStyleContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetBrands()
        {
            var brands = await _context.Brands.ToListAsync();
            return Ok(brands);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetBrand(long id)
        {
            var brand = await _context.Brands
                    .FindAsync(id);
            if (brand == null)
            {
                return NotFound();
            }
            else
            {
                return Ok(brand);
            }
        }
        [HttpPost]
        public async Task<IActionResult> CreateBrand(BrandCreateDto dto)
        {
            var isExist = await _context.Brands.AnyAsync(b => b.BrandName == dto.BrandName);
            if (isExist)
            { 
                return Conflict("品牌名稱已存在");
            }
            var brand = new Brand 
            {
                BrandName = dto.BrandName,
                Description = dto.Description,
                IsActive = dto.IsActive
            };

            _context.Brands.Add(brand);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetBrand), new { id = brand.BrandId }, brand);

        }
    }
}
