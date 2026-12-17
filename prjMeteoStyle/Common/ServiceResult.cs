namespace prjMeteoStyle.Common;

public enum ServiceResult
{
    Success,    // 成功
    NotFound,   // 找不到
    Conflict,  // 跟現有資料衝突
    BadRequest, // 資料本身有錯
    ServiceUnavailable, //服務無法使用

}