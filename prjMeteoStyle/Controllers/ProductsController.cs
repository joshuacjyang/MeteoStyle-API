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
        // 新增、修改、刪除另外放一個 Service，查詢的 ProductService 才不會越來越長
        private readonly IProductManageService _manageService;
        public ProductsController(IProductService productservice, IProductManageService manageService)
        {
            _productservice = productservice;
            _manageService = manageService;
        }

        // Service 回傳的結果 → HTTP 狀態碼（新增、修改、刪除共用）
        private IActionResult? ToProblem(ServiceResponse<long> result) => result.Result switch
        {
            ServiceResult.NotFound => Problem(detail: result.Message, statusCode: 404),
            ServiceResult.BadRequest => Problem(detail: result.Message, statusCode: 400),
            ServiceResult.Conflict => Problem(detail: result.Message, statusCode: 409),
            _ => null
        };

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

        // ================================
        // 後台：商品的新增、修改、刪除
        // ================================

        // POST /api/products
        [HttpPost]
        public async Task<IActionResult> CreateProduct(ProductSaveDto dto)
        {
            var result = await _manageService.CreateProductAsync(dto);
            var problem = ToProblem(result);
            if (problem != null) return problem;
            // 201，Location 指向商品詳細。注意：商品詳細只查上架中的，新商品預設 PENDING 時打開會是 404
            return CreatedAtAction(nameof(GetProduct), new { id = result.Data }, new { productId = result.Data });
        }

        // PUT /api/products/5
        [HttpPut("{id:long}")]
        public async Task<IActionResult> UpdateProduct(long id, ProductSaveDto dto)
        {
            var result = await _manageService.UpdateProductAsync(id, dto);
            return ToProblem(result) ?? NoContent();
        }

        // DELETE /api/products/5
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> DeleteProduct(long id)
        {
            var result = await _manageService.DeleteProductAsync(id);
            return ToProblem(result) ?? NoContent();
        }

        // ================================
        // 後台：規格的新增、修改、刪除（規格一定屬於某件商品，所以網址掛在商品底下）
        // ================================

        // POST /api/products/5/variants
        [HttpPost("{productId:long}/variants")]
        public async Task<IActionResult> CreateVariant(long productId, ProductVariantSaveDto dto)
        {
            var result = await _manageService.CreateVariantAsync(productId, dto);
            var problem = ToProblem(result);
            if (problem != null) return problem;
            return CreatedAtAction(nameof(GetProduct), new { id = productId }, new { variantId = result.Data });
        }

        // PUT /api/products/5/variants/12
        [HttpPut("{productId:long}/variants/{variantId:long}")]
        public async Task<IActionResult> UpdateVariant(long productId, long variantId, ProductVariantSaveDto dto)
        {
            var result = await _manageService.UpdateVariantAsync(productId, variantId, dto);
            return ToProblem(result) ?? NoContent();
        }

        // DELETE /api/products/5/variants/12
        [HttpDelete("{productId:long}/variants/{variantId:long}")]
        public async Task<IActionResult> DeleteVariant(long productId, long variantId)
        {
            var result = await _manageService.DeleteVariantAsync(productId, variantId);
            return ToProblem(result) ?? NoContent();
        }
    }

}
