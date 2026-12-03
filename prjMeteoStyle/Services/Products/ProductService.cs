using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Products;


namespace prjMeteoStyle.Services.Products
{
    public class ProductService : IProductService
    {
        private readonly MeteoStyleContext _context;

        public ProductService(MeteoStyleContext context)
        {
            _context = context;
        }

        public async Task<List<ProductListDto>> GetAllProductsAsync()
        {
            var porducts = await _context.Products.Where(p => p.Status == "ON_SALE")
                                     .OrderByDescending(p => p.CreatedAt)
                                     .Select(p => new ProductListDto
                                     {
                                         ProductId = p.ProductId,
                                         ProductName = p.ProductName,
                                         BrandName = p.Brand.BrandName,
                                         BasePrice = p.BasePrice,
                                         SalePrice = p.SalePrice,
                                         MinTempC = p.MinTempC,
                                         MaxTempC = p.MaxTempC,
                                         ProductImageUrl = _context.ProductImages
                                        .Where(i => i.ProductId == p.ProductId && i.IsPrimary && i.VariantId == null)
                                        .Select(i => i.ImageUrl)
                                        .FirstOrDefault(),
                                         CategoryName = p.Category.CategoryName,
                                     })
                                  .ToListAsync();
            return porducts;
        }
    }
}
