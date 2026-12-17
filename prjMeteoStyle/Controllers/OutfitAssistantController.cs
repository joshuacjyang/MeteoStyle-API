using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.OutfitRecommendations;
using prjMeteoStyle.Services.OutfitRecommendations;

namespace prjMeteoStyle.Controllers
{
    [Route("api/outfit-assistant")]
    [ApiController]
    public class OutfitAssistantController : ControllerBase
    {
        private readonly IOutfitRecommendationService _outfit;
        public OutfitAssistantController(IOutfitRecommendationService outfit)
        {
            _outfit = outfit;
        }
        [HttpGet("candidates")]

        public async Task<IActionResult> GetOutFit(string? style)
        {
            var response = await _outfit.GetOutfitCandidatesAsync(style);
            if (response.Result == ServiceResult.NotFound) return Problem(detail: response.Message, statusCode: 404);
            return Ok(response.Data);

        }
        [HttpPost]
        public async Task<IActionResult> Ask(OutfitAssistantRequestDto dto)
        {
            // 呼叫 _outfit.AskAsync(...)，把 dto 的三個屬性傳進去
            var outfitRes = await _outfit.AskAsync(dto.Question, dto.City, dto.Style);
            if (outfitRes.Result == ServiceResult.NotFound) return Problem(detail: outfitRes.Message, statusCode: 404);
            if (outfitRes.Result == ServiceResult.ServiceUnavailable) return Problem(detail: outfitRes.Message, statusCode: 503);
            return Ok(outfitRes.Data);
        }
    }
}
