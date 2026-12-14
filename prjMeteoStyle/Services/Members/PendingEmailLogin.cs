using System;

namespace prjMeteoStyle.Services.Members;

// 保存一次已通過密碼檢查、正在等待 Email 驗證的登入資料。
internal sealed class PendingEmailLogin
{
    public long UserId { get; init; }
    public bool Remember { get; init; }

    // 保存之後用來比對驗證碼的資料。
    public required byte[] CodeHash { get; init; }

    // 用 UTC 記錄驗證截止時間。
    public DateTimeOffset ExpiresAtUtc { get; init; }

    // 每次驗證碼比對失敗時加 1。
    public int FailedAttempts { get; set; } = 0;
}