using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Products;
using prjMeteoStyle.Services.SizeCharts;

namespace prjMeteoStyle.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SizeChartsController : ControllerBase
    {
        private readonly ISizeChartService _sizeChartService;

        public SizeChartsController(ISizeChartService sizeChartService)
        {
            _sizeChartService = sizeChartService;
        }

        [HttpPost]
        public async Task<IActionResult> CreateSizeChart(ProductSizeChartCreateDto dto)
        {
            var result = await _sizeChartService.CreateAsync(dto);
            if (result.Result == ServiceResult.BadRequest) return BadRequest(result.Message);
            if (result.Result == ServiceResult.Conflict) return Conflict(result.Message);
            return CreatedAtAction(
    nameof(ProductsController.GetProduct),
    "Products",
    new { id = dto.ProductId },
    result.Data);
        }
    }
}
