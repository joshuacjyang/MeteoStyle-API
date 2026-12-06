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
        public async Task<IActionResult> GetProducts(long? categoryId, int? temp, string? sort, decimal? minPrice, decimal? maxPrice, string? keyword, [FromQuery] List<long>? brandIds, int page = 1, int pageSize = 12)
        {
            if (page < 1 || pageSize < 1 || pageSize > 50)
            {
                return BadRequest("頁碼必須大於等於 1，每頁項目數必須介於 1 到 50");
            }
            var products = await _productservice.GetAllProductsAsync(categoryId, temp, sort, minPrice, maxPrice, page, pageSize, keyword, brandIds);
            return Ok(products);
        }
        [HttpGet("{id}")]

        public async Task<IActionResult> GetProduct(long id)
        {
            var product = await _productservice.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound("商品不存在或已下架");
            }
            return Ok(product);
        }

        [HttpPut("{id}/themes")]
        public async Task<IActionResult> UpdateProductThemes(long id, ProductThemesUpdateDto dto)
        {
            var result = await _productservice.UpdateThemesAsync(id, dto);
            if (result == ServiceResult.NotFound)
            {
                return NotFound("商品不存在");
            }
            if (result == ServiceResult.BadRequest)
            {
                return BadRequest("部分主題不存在");
            }
            return NoContent();
        }
    }

}
