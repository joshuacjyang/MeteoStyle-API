using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Community
{
    // 會員檢舉
    public class OutfitReportCreateDto
    {
        [Required]
        [AllowedValues("INAPPROPRIATE", "INFRINGEMENT", "NOT_OUTFIT", "OTHER",
            ErrorMessage = "檢舉原因只能是 INAPPROPRIATE、INFRINGEMENT、NOT_OUTFIT、OTHER")]
        public string ReasonCode { get; set; } = "";

        // 原因選 OTHER 時必填
        [StringLength(500)]
        public string? Detail { get; set; }
    }

    // 後台處理檢舉
    public class OutfitReportHandleDto
    {
        [Required]
        [AllowedValues("RESOLVED", "DISMISSED", ErrorMessage = "處理結果只能是 RESOLVED 或 DISMISSED")]
        public string Result { get; set; } = "";

        // RESOLVED 時是否一併隱藏被檢舉的貼文
        public bool HidePost { get; set; }
    }

    public class OutfitReportDto
    {
        public long ReportId { get; set; }
        public long OutfitId { get; set; }
        public string OutfitTitle { get; set; } = "";
        public string OutfitStatus { get; set; } = "";
        public long ReporterUserId { get; set; }
        public string ReporterDisplayName { get; set; } = "";
        public string ReasonCode { get; set; } = "";
        public string? Detail { get; set; }
        public string Status { get; set; } = "";
        public long? HandledByAdminId { get; set; }
        public DateTime? HandledAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
