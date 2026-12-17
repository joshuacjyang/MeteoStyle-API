namespace prjMeteoStyle.Services.OutfitRecommendations
{
    public class AiAnswer
    {
        public string Answer { get; set; } = "";
        public List<long> OutfitIds { get; set; } = new List<long>();
    }
}
