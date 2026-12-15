// 引入資料驗證的工具
using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Members;

// Vue 登入表單送來的 JSON 欄位(init 在建立物件時可以填，建立後就不能再改。)
public sealed class LoginMemberRequest
{
    [Required(ErrorMessage = "請填電子郵件")]
    [StringLength(254)]
    public string Email { get; init; } = "";

    [Required(ErrorMessage = "請填密碼")]
    [StringLength(128)]
    public string Password { get; init; } = "";

    public bool Remember { get; init; }
}

// 密碼正確且驗證信寄出後，回傳給登入頁的資料。
public sealed record EmailLoginChallengeResponse(
    bool RequiresTwoFactor,
    string VerificationId,
    string MaskedEmail);

// 接收登入頁送回的識別碼和會員輸入的驗證碼。
public sealed class VerifyEmailLoginRequest
{
    [Required(ErrorMessage = "缺少登入驗證識別碼")]
    [RegularExpression(@"[0-9a-fA-F]{64}", ErrorMessage = "登入驗證識別碼格式不正確")]
    public string VerificationId { get; init; } = "";

    [Required(ErrorMessage = "請填驗證碼")]
    [RegularExpression(@"[0-9]{6}", ErrorMessage = "請輸入六位數驗證碼")]
    public string Code { get; init; } = "";
}

// 接收登入頁送來的識別碼，找出需要重新寄信的登入。
public sealed class ResendEmailLoginRequest
{
    [Required(ErrorMessage = "缺少登入驗證識別碼")]
    [RegularExpression(@"[0-9a-fA-F]{64}", ErrorMessage = "登入驗證識別碼格式不正確")]
    public string VerificationId { get; init; } = "";
}

// 接收 Vue 送過來的 Google 登入證明。
public sealed class GoogleLoginRequest
{
    [Required(ErrorMessage = "請提供 Google 登入證明")]
    [StringLength(10000)]
    //Credential放的是 Google 給的登入證明，init：建立物件時可以填值，建立好之後，其他程式碼就不能再對這個屬性重新指定值。
    public string Credential { get; init; } = "";
}

//「忘記密碼」視窗所送來的Email欄位。
public sealed class ForgotPasswordRequest
{
    [Required(ErrorMessage = "請填電子郵件")]
    [EmailAddress(ErrorMessage = "請輸入有效的電子郵件")]
    [StringLength(254)]
    public string Email { get; init; } = "";
}

// 定義新增會員需要填寫的資料及檢查規則
public sealed class CreateMemberRequest
{
    [Required(ErrorMessage = "請填姓名")]
    [StringLength(50, ErrorMessage = "姓名最多 50 個字元")]
    public string Name { get; init; } = "";

    [Required(ErrorMessage = "請填電子郵件")]
    [StringLength(254, ErrorMessage = "電子郵件最多 254 個字元")]
    [RegularExpression(@"[^\s@]+@[^\s@]+\.[^\s@]+", ErrorMessage = "電子郵件格式不對")]
    public string Email { get; init; } = "";

    [Required(ErrorMessage = "請填密碼")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "密碼長度需為 8 到 128 碼")]
    [RegularExpression(@"(?s)(?=.*[a-zA-Z])(?=.*[0-9]).+", ErrorMessage = "密碼要有英文與數字")]
    public string Password { get; init; } = "";

    [StringLength(20, ErrorMessage = "手機號碼最多 20 個字元")]
    public string? Phone { get; init; }

    [RegularExpression("(?i:female|male|other|unsaid)", ErrorMessage = "性別選項不正確")]
    public string? Gender { get; init; }

    [RegularExpression("(?i:active|suspended)", ErrorMessage = "會員狀態只能是啟用或停用")]
    public string? Status { get; init; }
}

// 定義修改會員時可以提供的資料及檢查規則
public class UpdateMemberRequest
{
    [Required(ErrorMessage = "請填姓名")]
    [StringLength(50, ErrorMessage = "姓名最多 50 個字元")]
    public string Name { get; init; } = "";

    [StringLength(20, ErrorMessage = "手機號碼最多 20 個字元")]
    public string? Phone { get; init; }

    // (?i:...) 讓大小寫皆可通過檢查，寫入資料庫時統一轉成大寫。
    [RegularExpression("(?i:female|male|other|unsaid)", ErrorMessage = "性別選項不正確")]
    public string? Gender { get; init; }
}
public sealed class AdminUpdateMemberRequest : UpdateMemberRequest
{
    [StringLength(128, MinimumLength = 8, ErrorMessage = "密碼長度需為 8 到 128 碼")]
    [RegularExpression(@"(?s)(?=.*[a-zA-Z])(?=.*[0-9]).+", ErrorMessage = "密碼要有英文與數字")]
    public string? NewPassword { get; init; }

    [StringLength(64, ErrorMessage = "後台重設金鑰格式不正確")]
    public string? ResetKey { get; init; }

    [StringLength(254, MinimumLength = 1, ErrorMessage = "電子郵件長度需為 1 到 254 個字元")]
    [RegularExpression(@"[^\s@]+@[^\s@]+\.[^\s@]+", ErrorMessage = "電子郵件格式不對")]
    public string? Email { get; init; }

    [StringLength(9, MinimumLength = 1, ErrorMessage = "請選擇會員狀態")]
    [RegularExpression("(?i:active|suspended)", ErrorMessage = "會員狀態只能是啟用或停用")]
    public string? Status { get; init; }
}
public sealed class UpdateMemberStatusRequest
{
    [Required(ErrorMessage = "請選擇會員狀態")]
    [RegularExpression("(?i:active|suspended)", ErrorMessage = "會員狀態只能是啟用或停用")]
    public string Status { get; init; } = "";
}


// 接收更改密碼表單送來的三個欄位。
public sealed class ChangeMemberPasswordRequest
{
    [Required(ErrorMessage = "請填目前的密碼")]
    [StringLength(128, ErrorMessage = "密碼最多 128 碼")]
    public string Current { get; init; } = "";

    // 新密碼長度與註冊相同，並且至少各有一個英文字母和數字。
    [Required(ErrorMessage = "請填新密碼")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "密碼長度需為 8 到 128 碼")]
    [RegularExpression(@"(?s)(?=.*[a-zA-Z])(?=.*[0-9]).+", ErrorMessage = "密碼要有英文與數字")]
    public string Next { get; init; } = "";

    [Required(ErrorMessage = "請再輸入一次新密碼")]
    [Compare(nameof(Next), ErrorMessage = "兩次輸入的密碼不一樣")] // 伺服器也會比對兩次輸入。
    public string Confirm { get; init; } = "";
}

// 定義後端要回傳給前端的會員資料
public sealed record MemberResponse(
    long Id,
    string Name,
    string Email,
    string Phone,
    string Gender,
    string? AvatarUrl,
    DateTime CreatedAt);

// 定義 API 回傳給前端的一筆收件地址。
public sealed record MemberAddressResponse(
    long Id,              // 地址編號，之後用來指定要編輯或刪除哪一筆。
    string Recipient,     // 收件人姓名。
    string Phone,         // 收件電話，用文字保存開頭的 0。
    string CityDistrict,  // 縣市和鄉鎮市區，例如「臺中市西屯區」。
    string Street,        // 街道、門牌和樓層。
    bool IsDefault);      // 是否為預設地址，值會是 true 或 false。

// 接收地址簿表單送來的新增或修改資料。
public sealed class SaveMemberAddressRequest
{
    [Required(ErrorMessage = "請填收件人")]
    [StringLength(80, ErrorMessage = "收件人最多 80 個字元")]
    public string Recipient { get; init; } = "";

    [Required(ErrorMessage = "請填手機號碼")]
    [RegularExpression(@"^09[0-9]{8}$", ErrorMessage = "手機號碼須為 09 開頭的 10 位數字")]
    public string Phone { get; init; } = "";

    [Required(ErrorMessage = "請填縣市和鄉鎮市區")]
    [StringLength(30, ErrorMessage = "縣市和鄉鎮市區最多 30 個字元")]
    public string CityDistrict { get; init; } = "";

    [Required(ErrorMessage = "請填街道地址")]
    [StringLength(200, ErrorMessage = "街道地址最多 200 個字元")]
    public string Street { get; init; } = "";
}
