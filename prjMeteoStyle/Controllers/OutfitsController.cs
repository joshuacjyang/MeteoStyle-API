using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.DTOs.Community;
using prjMeteoStyle.Services.Community;

namespace prjMeteoStyle.Controllers
{
    // 前台：穿搭貼文（瀏覽不用登入；發文、按讚、檢舉要會員身分）
    [CommunityIdentity]
    [Route("api/outfits")]
    [ApiController]
    public class OutfitsController : ControllerBase
    {
        private readonly IOutfitService _outfitService;
        private readonly IOutfitReportService _reportService;

        public OutfitsController(IOutfitService outfitService, IOutfitReportService reportService)
        {
            _outfitService = outfitService;
            _reportService = reportService;
        }

        // 已發布的貼文列表。sort = latest（預設）| popular
        [HttpGet]
        public async Task<ActionResult<PagedResult<OutfitCardDto>>> GetOutfits(
            [FromQuery] long? themeId,
            [FromQuery] long? productId,
            [FromQuery][AllowedValues(null, "", "WORK", "DATE", "OUTING", "DAILY", "SPORT", "FORMAL")] string? occasion,
            [FromQuery][AllowedValues(null, "", "latest", "popular")] string? sort,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 12)
        {
            return await _outfitService.GetPublishedAsync(themeId, occasion, sort, page, pageSize, productId);
        }

        // 單篇。已發布的大家都看得到；未發布的只有作者看得到
        [HttpGet("{id:long}")]
        public async Task<IActionResult> GetOutfit(long id)
        {
            return this.ToOk(await _outfitService.GetDetailAsync(id));
        }

        // 我的貼文（含草稿、待審核、被退回）
        [HttpGet("mine")]
        public async Task<IActionResult> GetMine(
            [FromQuery][AllowedValues(null, "", "DRAFT", "PENDING", "PUBLISHED", "REJECTED", "HIDDEN")] string? status,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 12)
        {
            return this.ToOk(await _outfitService.GetMineAsync(status, page, pageSize));
        }

        // 新增草稿
        [HttpPost]
        public async Task<IActionResult> CreateOutfit(OutfitSaveDto dto)
        {
            var result = await _outfitService.CreateDraftAsync(dto);
            if (!result.IsSuccess) return this.ToError(result);
            return CreatedAtAction(nameof(GetOutfit), new { id = result.Value!.OutfitId }, result.Value);
        }

        // 修改草稿或被退回的貼文（圖片、單品整批換掉）
        [HttpPut("{id:long}")]
        public async Task<IActionResult> UpdateOutfit(long id, OutfitSaveDto dto)
        {
            return this.ToNoContent(await _outfitService.UpdateDraftAsync(id, dto));
        }

        // 送審
        [HttpPost("{id:long}/submit")]
        public async Task<IActionResult> SubmitOutfit(long id)
        {
            return this.ToNoContent(await _outfitService.SubmitAsync(id));
        }

        // 刪除自己的貼文（軟刪除）
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> DeleteOutfit(long id)
        {
            return this.ToNoContent(await _outfitService.DeleteOwnAsync(id));
        }

        // 按讚（重複按不會重複計）
        [HttpPut("{id:long}/like")]
        public async Task<IActionResult> Like(long id)
        {
            return this.ToOk(await _outfitService.LikeAsync(id));
        }

        // 收回讚
        [HttpDelete("{id:long}/like")]
        public async Task<IActionResult> Unlike(long id)
        {
            return this.ToOk(await _outfitService.UnlikeAsync(id));
        }

        // 檢舉
        [HttpPost("{id:long}/reports")]
        public async Task<IActionResult> Report(long id, OutfitReportCreateDto dto)
        {
            var result = await _reportService.CreateAsync(id, dto);
            if (!result.IsSuccess) return this.ToError(result);
            return StatusCode(StatusCodes.Status201Created, result.Value);
        }
    }
}
