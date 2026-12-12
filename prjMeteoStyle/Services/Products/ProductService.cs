using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Common;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Common;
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

        public async Task<PagedResultDto<ProductListDto>> GetAllProductsAsync(long? categoryId, int? temp, string? sort, decimal? minPrice, decimal? maxPrice, int page, int pageSize, string? keyword, List<long>? brandIds, long? themeId, List<string>? colors, List<string>? sizes, List<long>? ids)
        {
            var query = _context.Products.Where(p => p.Status == "ON_SALE");

            if (categoryId != null)
            {
                query = query.Where(p => p.CategoryId == categoryId
         || p.Category.ParentCategoryId == categoryId);
            }
           
            if (brandIds != null && brandIds.Count > 0)
            {
                query = query.Where(p => brandIds.Contains(p.BrandId));
            }

            if (themeId != null)
            {
                query = query.Where(p => p.Themes.Any(t => t.ThemeId == themeId));
            }
            if (colors != null && colors.Count > 0)
            {
                query = query.Where(p => p.ProductVariants.Any(v => colors.Contains(v.Color)&& v.IsActive));
            }

            if (sizes != null && sizes.Count > 0)
            {
                query = query.Where(p => p.ProductVariants.Any(v => sizes.Contains(v.Size) && v.IsActive));
            }

            if (ids != null && ids.Count > 0)
            {
                query = query.Where(p => ids.Contains(p.ProductId));
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(p =>p.ProductName.Contains(keyword.Trim()));
            }

            if (temp != null)
            {
                query = query.Where(p => p.MinTempC <= temp && p.MaxTempC >= temp);
            }
            if (minPrice != null)
            {
                query = query.Where(p => (p.SalePrice ?? p.BasePrice) >= minPrice);
            }

            if (maxPrice != null)
            {
                query = query.Where(p => (p.SalePrice ?? p.BasePrice) <= maxPrice);
            }

            var totalCount = await query.CountAsync();

            if (sort == "price_asc")
            {
                query = query.OrderBy(p => p.SalePrice != null ? p.SalePrice : p.BasePrice);
            }
            else if (sort == "price_desc")
            {
                query = query.OrderByDescending(p => p.SalePrice != null ? p.SalePrice : p.BasePrice);
            }
            else if (sort == "popular")
            {
                var soldStatuses = new List<string> { "PAID", "SHIPPING", "COMPLETED" };
                query = query
                .OrderByDescending(p => _context.OrderItems
                    .Where(oi => oi.ProductId == p.ProductId && soldStatuses.Contains(oi.Order.Status))
                    .Sum(oi => oi.Quantity))
                .ThenByDescending(p => p.CreatedAt);
            }
            else
            {
                query = query.OrderByDescending(p => p.CreatedAt);
            }
            if (ids == null|| ids.Count == 0)
            {
                query = query.Skip((page - 1) * pageSize).Take(pageSize);
            }
            var products = await query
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
                                     }).ToListAsync();


            return new PagedResultDto<ProductListDto>
            {
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                Items = products
            };
        }

        public async Task<ProductDetailDto?> GetProductByIdAsync(long id)
        {
            var product = await _context.Products.Where(p => p.ProductId == id && p.Status == "ON_SALE")
                                                 .Select(p => new ProductDetailDto
                                                 {
                                                     ProductId = p.ProductId,
                                                     ProductName = p.ProductName,
                                                     BrandId = p.BrandId,
                                                     BrandName = p.Brand.BrandName,
                                                     BasePrice = p.BasePrice,
                                                     SalePrice = p.SalePrice,
                                                     CategoryName = p.Category.CategoryName,
                                                     MinTempC = p.MinTempC,
                                                     MaxTempC = p.MaxTempC,
                                                     IsWaterResistant = p.IsWaterResistant,
                                                     LayerType = p.LayerType,
                                                     ModelFitNote = p.ModelFitNote,
                                                     ModelHeightCm = p.ModelHeightCm,
                                                     ModelSizeWorn = p.ModelSizeWorn,
                                                     ModelWeightKg = p.ModelWeightKg,
                                                     Description = p.Description,
                                                     SizeCharts = p.ProductSizeCharts.Select(sc => new ProductSizeChartDto
                                                     {
                                                         ChartId = sc.ChartId,
                                                         SizeLabel = sc.SizeLabel,
                                                         LengthCm = sc.LengthCm,
                                                         ChestCm = sc.ChestCm,
                                                         ShoulderCm = sc.ShoulderCm,
                                                         WaistCm = sc.WaistCm
                                                     }).ToList(),
                                                     Variants = p.ProductVariants.Where(v => v.IsActive)
                                                     .Select(v => new ProductVariantDto
                                                     {
                                                         VariantId = v.VariantId,
                                                         Sku = v.Sku,
                                                         Color = v.Color,
                                                         Size = v.Size,
                                                         StockQuantity = v.Inventories.Sum(i => i.StockQuantity)
                                                     }).ToList(),
                                                     Images = _context.ProductImages
                                                       .Where(i => i.ProductId == p.ProductId)
                                                       .OrderBy(i => i.SortOrder)
                                                       .Select(i => new ProductImageDto
                                                       {
                                                           SortOrder = i.SortOrder,
                                                           ImageUrl = i.ImageUrl,
                                                           IsPrimary = i.IsPrimary,
                                                           VariantId = i.VariantId,
                                                           ImageId = i.ImageId

                                                       })
                                                       .ToList(),
                                                     Themes = p.Themes.Where(t => t.IsActive)
                                                     .OrderBy(t => t.SortOrder)
                                                     .Select(t => new ProductThemeDto 
                                                     {
                                                        ThemeId = t.ThemeId,
                                                         ThemeCode = t.ThemeCode,
                                                         ThemeName = t.ThemeName,
                                                         AccentColor = t.AccentColor
                                                     })
                                                     .ToList(),


                                                 })
                                                  .FirstOrDefaultAsync();

            return product;
        }

        public async Task<ProductFilterOptionsDto> GetFilterOptionsAsync()
        {
            var filtercolors = await _context.ProductVariants
                         .Where(v => v.IsActive && v.Product.Status == "ON_SALE")    // 啟用的，而且商品上架中
                         .Select(v =>v.Color)                 // 只拿顏色
                         .Distinct()                          // 去掉重複
                         .OrderBy(c => c)                     // 照名稱排序
                         .ToListAsync();                      // 變成清單
            var filtersizes = await _context.ProductVariants
                         .Where(v => v.IsActive && v.Product.Status == "ON_SALE")    // 啟用的，而且商品上架中
                         .Select(v => v.Size)                 // 只拿尺寸
                         .Distinct()                          // 去掉重複
                         .OrderBy(s => s)                     // 照名稱排序
                         .ToListAsync();                      // 變成清單
            return new ProductFilterOptionsDto
            {
                Colors = filtercolors,
                Sizes = filtersizes
            };
        }

        public async Task<ServiceResult> UpdateThemesAsync(long id, ProductThemesUpdateDto dto)
        {
            var product = await _context.Products
                   .Include(p => p.Themes)
                   .FirstOrDefaultAsync(p => p.ProductId == id);
            if (product == null)
            {
                return ServiceResult.NotFound;
            }
            var themeIds = dto.ThemeIds.Distinct().ToList(); 
            var themes = await _context.StyleThemes
                   .Where(t => themeIds.Contains(t.ThemeId))
                   .ToListAsync();

            if (themes.Count != themeIds.Count)
            {
                return ServiceResult.BadRequest;
            }

            product.Themes.Clear();
            foreach (var theme in themes)
            {
                product.Themes.Add(theme);
            }
            await _context.SaveChangesAsync();

            return ServiceResult.Success;
        }
    }
}
