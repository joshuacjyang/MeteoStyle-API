using System.Security.Cryptography;
using System.Text;
using System.Web;

namespace prjMeteoStyle.Services.Payments
{
    // 綠界檢查碼（CheckMacValue）：防止別人竄改金額或假裝付款成功
    // 規則照綠界文件「檢查碼機制說明」https://developers.ecpay.com.tw/2902/
    //   1. 參數照名稱 A→Z 排序，用 & 接起來（CheckMacValue 自己不算）
    //   2. 前面加 HashKey=...&，後面加 &HashIV=...
    //   3. URL encode → 全部轉小寫
    //   4. SHA256 → 轉大寫
    // 送去綠界時用它「產生」；收到綠界通知時用它「驗證」：自己再算一次，跟對方帶來的比，一樣才是真的
    public static class EcpayCheckMac
    {
        public static string Compute(IEnumerable<KeyValuePair<string, string>> parameters, string hashKey, string hashIV)
        {
            // 1. 排序後接起來
            var joined = string.Join("&", parameters
                .Where(p => !string.Equals(p.Key, "CheckMacValue", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase)
                .Select(p => $"{p.Key}={p.Value}"));

            // 2. 前後加上 HashKey、HashIV
            var raw = $"HashKey={hashKey}&{joined}&HashIV={hashIV}";

            // 3. URL encode、轉小寫，再把綠界規定「不編碼」的字元換回來（.NET 編碼和綠界的對照表）
            var encoded = HttpUtility.UrlEncode(raw).ToLowerInvariant()
                .Replace("%2d", "-")
                .Replace("%5f", "_")
                .Replace("%2e", ".")
                .Replace("%21", "!")
                .Replace("%2a", "*")
                .Replace("%28", "(")
                .Replace("%29", ")");

            // 4. SHA256、轉成大寫的 16 進位字串
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(encoded));
            return Convert.ToHexString(hash); // ToHexString 本來就是大寫
        }

        // 驗證綠界送來的資料：自己算一次，和它帶來的 CheckMacValue 比
        public static bool IsValid(IEnumerable<KeyValuePair<string, string>> parameters, string hashKey, string hashIV)
        {
            var received = parameters.FirstOrDefault(p => p.Key == "CheckMacValue").Value;
            if (string.IsNullOrEmpty(received)) return false;

            var expected = Compute(parameters, hashKey, hashIV);
            // FixedTimeEquals：比對花的時間固定，別人沒辦法從回應快慢猜出正確的值
            return CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(expected),
                Encoding.ASCII.GetBytes(received.ToUpperInvariant()));
        }
    }
}
