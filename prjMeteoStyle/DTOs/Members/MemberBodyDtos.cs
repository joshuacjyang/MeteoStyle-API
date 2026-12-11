using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Members;

// 會員表單送來的 JSON：身高用公分，體重用公斤。
public sealed class SaveMemberBodyRequest
{
    [Required(ErrorMessage = "請填身高")]
    [Range(100, 230, ErrorMessage = "身高要在 100–230 之間")]
    public decimal? Height { get; init; }

    [Required(ErrorMessage = "請填體重")]
    [Range(25, 200, ErrorMessage = "體重要在 25–200 之間")]
    public decimal? Weight { get; init; }

    [Range(1, 5, ErrorMessage = "怕冷程度要在 1–5 之間")]
    public int? ColdSensitivity { get; init; }
}

public sealed record MemberBodyResponse(
    decimal? Height,
    decimal? Weight,
    int? ColdSensitivity,
    DateTime UpdatedAt);
