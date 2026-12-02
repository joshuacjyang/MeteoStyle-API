using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Members;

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

public sealed record MemberResponse(
    long Id,
    string Name,
    string Email,
    string Phone,
    string Gender,
    string? AvatarUrl,
    DateTime CreatedAt);
