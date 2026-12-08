using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.DTOs.Community;
using prjMeteoStyle.Services.Community;

namespace prjMeteoStyle.Controllers
{
    // 後台：穿搭貼文管理（審核、官方貼文、隱藏、刪除）
    [CommunityIdentity]
    [Route("api/admin/outfits")]
    [ApiController]
    public class AdminOutfitsController : ControllerBase
    {
        private readonly IOutfitService _outfitService;

        public AdminOutfitsController(IOutfitService outfitService)
        {
            _outfitService = outfitService;
        }

        // status 不給就是全部；status=PENDING 是審核佇列（依送審先後）
        [HttpGet]
        public async Task<IActionResult> GetOutfits(
            [FromQuery][AllowedValues(null, "", "DRAFT", "PENDING", "PUBLISHED", "REJECTED", "HIDDEN")] string? status,
            [FromQuery][AllowedValues(null, "", "MEMBER", "OFFICIAL")] string? sourceType,
            [FromQuery] bool includeDeleted = false,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            return this.ToOk(await _outfitService.AdminListAsync(status, sourceType, includeDeleted, page, pageSize));
        }

        [HttpGet("{id:long}")]
        public async Task<IActionResult> GetOutfit(long id)
        {
            return this.ToOk(await _outfitService.AdminGetDetailAsync(id));
        }

        // 官方貼文：直接發布
        [HttpPost]
        public async Task<IActionResult> CreateOfficial(OutfitSaveDto dto)
        {
            var result = await _outfitService.AdminCreateOfficialAsync(dto);
            if (!result.IsSuccess) return this.ToError(result);
            return CreatedAtAction(nameof(GetOutfit), new { id = result.Value!.OutfitId }, result.Value);
        }

        // 審核：{ "approve": true } 或 { "approve": false, "rejectReason": "..." }
        [HttpPost("{id:long}/review")]
        public async Task<IActionResult> Review(long id, OutfitReviewDto dto)
        {
            return this.ToNoContent(await _outfitService.ReviewAsync(id, dto));
        }

        [HttpPost("{id:long}/hide")]
        public async Task<IActionResult> Hide(long id)
        {
            return this.ToNoContent(await _outfitService.HideAsync(id));
        }

        [HttpPost("{id:long}/restore")]
        public async Task<IActionResult> Restore(long id)
        {
            return this.ToNoContent(await _outfitService.RestoreAsync(id));
        }

        // 軟刪除，記錄是哪位管理員刪的
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            return this.ToNoContent(await _outfitService.AdminDeleteAsync(id));
        }
    }

    // 後台：檢舉處理
    [CommunityIdentity]
    [Route("api/admin/outfit-reports")]
    [ApiController]
    public class AdminOutfitReportsController : ControllerBase
    {
        private readonly IOutfitReportService _reportService;

        public AdminOutfitReportsController(IOutfitReportService reportService)
        {
            _reportService = reportService;
        }

        // 未處理的排前面
        [HttpGet]
        public async Task<IActionResult> GetReports(
            [FromQuery][AllowedValues(null, "", "OPEN", "RESOLVED", "DISMISSED")] string? status,
            [FromQuery] long? outfitId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            return this.ToOk(await _reportService.AdminListAsync(status, outfitId, page, pageSize));
        }

        // { "result": "RESOLVED", "hidePost": true } 或 { "result": "DISMISSED" }
        [HttpPost("{id:long}/handle")]
        public async Task<IActionResult> Handle(long id, OutfitReportHandleDto dto)
        {
            return this.ToNoContent(await _reportService.HandleAsync(id, dto));
        }
    }
}
