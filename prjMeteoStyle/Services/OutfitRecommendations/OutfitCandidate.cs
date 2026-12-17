namespace prjMeteoStyle.Services.OutfitRecommendations
{
    public class OutfitCandidate
    {
        public long OutfitId { get; set; }
        public string Title { get; set; } = "";
        public string? Occasion { get; set; }

        public string ThemeName { get; set; } = "";
        public List<OutfitCandidateItem> Items { get; set; } = new List<OutfitCandidateItem>();

    }
    public class OutfitCandidateItem
    {
        public long ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public int? MaxTempC { get; set; }

        public int? MinTempC { get; set; }
        public string? LayerType { get; set; }


    }
}
