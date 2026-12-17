using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.OutfitRecommendations;

namespace prjMeteoStyle.Services.OutfitRecommendations
{
    public interface  IOutfitRecommendationService
    {
        Task<ServiceResponse<List<OutfitCandidate>>> GetOutfitCandidatesAsync(string? styleCode);
        Task<ServiceResponse<OutfitAssistantResponseDto>> AskAsync(string? question, string? city, string? style);
    }
}
