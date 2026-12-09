using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Brands;
using prjMeteoStyle.Models;
using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Common;

namespace prjMeteoStyle.Services.Brands
{
    public class BrandService : IBrandService
    {

        private readonly MeteoStyleContext _context;
        public BrandService(MeteoStyleContext context)
        {
            _context = context;
        }

        public async Task<BrandDto?> CreateAsync(BrandCreateDto dto)
        {
            var isExist = await _context.Brands.AnyAsync(b => b.BrandName == dto.BrandName);
            if (isExist)
            {
                return null;
            }
            var brand = new Brand
            {
                BrandName = dto.BrandName,
                Description = dto.Description,
                IsActive = dto.IsActive
            };

            _context.Brands.Add(brand);
            await _context.SaveChangesAsync();
            return new BrandDto
            {
                BrandId = brand.BrandId,
                BrandName = brand.BrandName,
                Description = brand.Description,
                IsActive = brand.IsActive
            };

        }

        public async Task<ServiceResult> DeleteAsync(long id)
        {
            var brand = await _context.Brands.FindAsync(id);
            if (brand == null)
            {
                return ServiceResult.NotFound;
            }

            var hasproduct = await _context.Products.AnyAsync(p => p.BrandId == id);
            if (hasproduct)
            {
                return ServiceResult.Conflict;
            }
            _context.Brands.Remove(brand);

            await _context.SaveChangesAsync();
            return ServiceResult.Success;
        }

        public async Task<List<BrandDto>> GetAllAsync()
        {
            var brands = await _context.Brands
                .Select(b => new BrandDto
                {
                    BrandId = b.BrandId,
                    BrandName = b.BrandName,
                    Description = b.Description,
                    IsActive = b.IsActive
                })
                .ToListAsync();
            return brands;
        }

        public async Task<BrandDto?> GetByIdAsync(long id)
        {
            var brand = await _context.Brands
                    .Where(b => b.BrandId == id)
                    .Select(b => new BrandDto
                    {
                        BrandId = b.BrandId,
                        BrandName = b.BrandName,
                        Description = b.Description,
                        IsActive = b.IsActive
                    })
                    .FirstOrDefaultAsync();
           
                return brand;
            
        }

        public async Task<ServiceResult> UpdateAsync(long id, BrandUpdateDto dto)
        {
            var brand = await _context.Brands.FindAsync(id);
            if (brand == null)
            {
                return ServiceResult.NotFound;
            }

            var isExist = await _context.Brands.AnyAsync(p => p.BrandName == dto.BrandName && p.BrandId != id);

            if (isExist)
            {
                return ServiceResult.Conflict;
            }
            brand.BrandName = dto.BrandName;
            brand.IsActive = dto.IsActive;
            brand.Description = dto.Description;
            await _context.SaveChangesAsync();
            return ServiceResult.Success;
        }
    }
}
