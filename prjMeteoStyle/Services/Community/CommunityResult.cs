namespace prjMeteoStyle.Services.Community
{
    // 社群服務的回傳結果。共用的 ServiceResult 只有 Success / NotFound / Conflict，
    // 社群還需要「沒登入」「沒權限」「資料不合規則」，所以另外定義，不去改共用檔。
    public enum CommunityStatus
    {
        Success,
        Unauthorized,   // 沒有登入身分
        Forbidden,      // 有身分但不能做這件事
        NotFound,
        Conflict,       // 狀態不允許、重複等
        Invalid         // 資料不合規則（DataAnnotations 擋不到的部分）
    }

    public class CommunityResult
    {
        public CommunityStatus Status { get; init; }
        public string? Code { get; init; }
        public string? Message { get; init; }

        public bool IsSuccess => Status == CommunityStatus.Success;

        public static CommunityResult Ok() => new() { Status = CommunityStatus.Success };

        public static CommunityResult Fail(CommunityStatus status, string code, string message) =>
            new() { Status = status, Code = code, Message = message };
    }

    public class CommunityResult<T> : CommunityResult
    {
        public T? Value { get; init; }

        public static CommunityResult<T> Ok(T value) => new() { Status = CommunityStatus.Success, Value = value };

        public static new CommunityResult<T> Fail(CommunityStatus status, string code, string message) =>
            new() { Status = status, Code = code, Message = message };

        // 把不帶值的失敗結果轉成帶值的型別
        public static CommunityResult<T> From(CommunityResult failure) =>
            new() { Status = failure.Status, Code = failure.Code, Message = failure.Message };
    }
}
