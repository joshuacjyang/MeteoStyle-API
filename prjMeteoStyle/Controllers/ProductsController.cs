using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Data;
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
        public async Task<IActionResult> GetProducts(long? categoryId, int? temp, string? sort, decimal? minPrice, decimal? maxPrice)
        {
            var products = await _productservice.GetAllProductsAsync(categoryId, temp, sort, minPrice, maxPrice);
            return Ok(products);
        }
        [HttpGet("{id}")]

        public async Task<IActionResult> GetProduct(long id)
        {
            var product = await _productservice.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return Ok(product);
        }

    }

}
