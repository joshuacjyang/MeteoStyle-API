// 引入資料驗證的工具
using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Members;

// Vue 登入表單送來的 JSON 欄位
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
}

// 定義修改會員時可以提供的資料及檢查規則
public sealed class UpdateMemberRequest
{
    [Required(ErrorMessage = "請填姓名")]
    [StringLength(50, ErrorMessage = "姓名最多 50 個字元")]
    public string Name { get; init; } = "";

    [StringLength(20, ErrorMessage = "手機號碼最多 20 個字元")]
    public string? Phone { get; init; }

    [RegularExpression("female|male|other|unsaid", ErrorMessage = "性別選項不正確")]
    public string? Gender { get; init; }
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
