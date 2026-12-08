using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Common;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Products;
using prjMeteoStyle.Services.Products;

namespace prjMeteoStyle.Controllers
{
    [Route("api/[controller]")]
    [ApiController]


    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productservice;
        public ProductsController(IProductService productservice)
        { _productservice = productservice; }

        [HttpGet]
        public async Task<IActionResult> GetProducts(long? categoryId, int? temp, string? sort, decimal? minPrice, decimal? maxPrice, string? keyword, [FromQuery] List<long>? brandIds, [FromQuery] List<string>? colors, [FromQuery] List<string>? sizes, long? themeId, [FromQuery] List<long>? ids, int page = 1, int pageSize = 12)
        {
            if (page < 1 || pageSize < 1 || pageSize > 50)
            {
                return Problem(detail: "頁碼必須大於等於 1，每頁項目數必須介於 1 到 50", statusCode: 400);
            }
            if (ids != null && ids.Count > 50)
            {
                return Problem(detail: "選取的商品數量不能超過 50", statusCode: 400);
            }

            // 用具名引數：每個值都寫明要給哪個參數，順序寫錯也不會傳錯
            var products = await _productservice.GetAllProductsAsync(
                categoryId: categoryId,
                temp: temp,
                sort: sort,
                minPrice: minPrice,
                maxPrice: maxPrice,
                page: page,
                pageSize: pageSize,
                keyword: keyword,
                brandIds: brandIds,
                themeId: themeId,
                colors: colors,
                sizes: sizes,
                ids: ids);
            return Ok(products);
        }
        [HttpGet("{id:long}")]

        public async Task<IActionResult> GetProduct(long id)
        {
            var product = await _productservice.GetProductByIdAsync(id);
            if (product == null)
            {
                return Problem(detail: "商品不存在或已下架", statusCode: 404);
            }
            return Ok(product);
        }

        [HttpPut("{id:long}/themes")]
        public async Task<IActionResult> UpdateProductThemes(long id, ProductThemesUpdateDto dto)
        {
            var result = await _productservice.UpdateThemesAsync(id, dto);
            if (result == ServiceResult.NotFound)
            {
                return Problem(detail: "商品不存在", statusCode: 404);
            }
            if (result == ServiceResult.BadRequest)
            {
                return Problem(detail: "部分主題不存在", statusCode: 400);
            }
            return NoContent();
        }

        [HttpGet("filters")]
        public async Task<IActionResult> GetFilterOptions()
        {
            var options = await _productservice.GetFilterOptionsAsync();
            return Ok(options);
        }
    }

}
