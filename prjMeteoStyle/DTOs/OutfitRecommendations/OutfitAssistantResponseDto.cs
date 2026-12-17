using prjMeteoStyle.Services.OutfitRecommendations;

namespace prjMeteoStyle.DTOs.OutfitRecommendations
{
    public class OutfitAssistantResponseDto
    {
        public string Answer { get; set; } = "";
        public List<OutfitCandidate> Outfits { get; set; } = new List<OutfitCandidate>();
    }
}
