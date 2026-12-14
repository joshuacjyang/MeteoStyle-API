using System;
using System.Security.Cryptography; //讓我們直接使用 .NET 提供的 RandomNumberGenerator

namespace prjMeteoStyle.Services.Members;

internal static class EmailLoginCodeGenerator
{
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
}