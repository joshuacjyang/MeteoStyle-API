
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;

namespace prjMeteoStyle.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HealthController : ControllerBase
    {
        private readonly MeteoStyleContext _context;

        // 建構子注入
        public HealthController(MeteoStyleContext context)
        {
            _context = context;
        }

        // 測試資料庫連線
        [HttpGet("database")]
        public async Task<IActionResult> CheckDatabase()
        {
            bool connected =
                await _context.Database.CanConnectAsync();

            if (!connected)
            {
                return StatusCode(503, new
                {
                    message = "資料庫連線失敗"
                });
            }

            // 實際查詢品牌資料表的資料筆數
            int brandCount = await _context.Brands.CountAsync();

            return Ok(new
            {
                message = "資料庫連線成功",
                brandCount = brandCount
            });
        }
    }
}
