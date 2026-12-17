namespace prjMeteoStyle.Services.OutfitRecommendations
{
    // ===== 送出用 =====
    public class GeminiChatRequest
    {
        public string Model { get; set; } = "";
        public List<GeminiMessage> Messages { get; set; } = new List<GeminiMessage>();
    }

    public class GeminiMessage
    {
        public string Role { get; set; } = "";      // "system" 或 "user"
        public string Content { get; set; } = "";      // 訊息內容
    }

    // ===== 收回用 =====
    public class GeminiChatResponse
    {
        public List<GeminiChoice> Choices { get; set; } = new List<GeminiChoice>();
    }

    public class GeminiChoice
    {
        public GeminiMessage? Message { get; set; }
    }
}