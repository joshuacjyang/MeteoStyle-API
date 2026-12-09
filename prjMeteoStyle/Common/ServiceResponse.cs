namespace prjMeteoStyle.Common;

public class ServiceResponse<T>
{
    public ServiceResult Result { get; set; }   // 結果代號
    public T? Data { get; set; }                // 資料
    public string? Message { get; set; }        // 訊息
}