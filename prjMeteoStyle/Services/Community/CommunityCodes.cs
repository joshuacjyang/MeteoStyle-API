namespace prjMeteoStyle.Services.Community
{
    // 社群模組用到的代碼，全部對應資料庫 CHECK 條件（大小寫要完全一樣）
    public static class CommunityCodes
    {
        // OUTFIT_POSTS.source_type
        public const string SourceMember = "MEMBER";
        public const string SourceOfficial = "OFFICIAL";

        // OUTFIT_POSTS.status
        public const string Draft = "DRAFT";
        public const string Pending = "PENDING";
        public const string Published = "PUBLISHED";
        public const string Rejected = "REJECTED";
        public const string Hidden = "HIDDEN";

        // OUTFIT_REPORTS.status
        public const string ReportOpen = "OPEN";
        public const string ReportResolved = "RESOLVED";
        public const string ReportDismissed = "DISMISSED";

        // 驗證用的完整清單
        public static readonly string[] PostStatuses = { Draft, Pending, Published, Rejected, Hidden };
        public static readonly string[] SourceTypes = { SourceMember, SourceOfficial };
        public static readonly string[] Occasions = { "WORK", "DATE", "OUTING", "DAILY", "SPORT", "FORMAL" };
        public static readonly string[] FitNotes = { "SMALL", "FIT", "LARGE" };
        public static readonly string[] ReasonCodes = { "INAPPROPRIATE", "INFRINGEMENT", "NOT_OUTFIT", "OTHER" };
        public static readonly string[] ReportStatuses = { ReportOpen, ReportResolved, ReportDismissed };

        // 一篇貼文的上限（資料庫沒有限制，這是 API 自己訂的）
        public const int MaxImagesPerPost = 10;
        public const int MaxItemsPerPost = 20;
    }
}
