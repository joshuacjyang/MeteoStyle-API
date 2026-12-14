using System;
using System.Security.Cryptography; //讓我們直接使用 .NET 提供的 RandomNumberGenerator
using System.Text;  //讓後面可以使用 Encoding.UTF8

namespace prjMeteoStyle.Services.Members;

internal static class EmailLoginCodeGenerator
{
    // 供這次 API 執行期間計算驗證碼的比對資料。
    private static readonly byte[] CodeHashKey = RandomNumberGenerator.GetBytes(32);
    private const int CodeLifetimeMinutes = 5;

    // 產生寄到會員信箱的六位數驗證碼。
    public static string CreateCode()
    {
        int number = RandomNumberGenerator.GetInt32(1000000);
        return number.ToString("D6");  // ToString("D6")：轉成六位數字字串，前面補零(例如抽到 42 就傳回 "000042")
    }

    // 產生用來查找這次登入資料的識別碼。
    public static string CreateVerificationId()
    {
        byte[] randomBytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToHexString(randomBytes);  //把每個位元組轉成 2 個十六進位字元
    }

    // 結合本次登入的識別碼與驗證碼，算出後端要保存的比對資料。
    public static byte[] ComputeCodeHash(string verificationId, string code)
    {
        string valueToHash = $"{verificationId}:{code}";
        byte[] valueBytes = Encoding.UTF8.GetBytes(valueToHash);
        return HMACSHA256.HashData(CodeHashKey, valueBytes);
    }

    // 把這次登入需要暫存的資料整理成一個物件。
    public static PendingEmailLogin CreatePendingLogin(
        long userId, bool remember, string verificationId, string code)
    {
        return new PendingEmailLogin
        {
            UserId = userId,
            Remember = remember,
            CodeHash = ComputeCodeHash(verificationId, code),
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(CodeLifetimeMinutes)
        };
    }
}