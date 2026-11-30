using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class OutfitPost
{
    public long OutfitId { get; set; }

    public string SourceType { get; set; } = null!;

    public long? AuthorUserId { get; set; }

    public long? AuthorAdminId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public long ThemeId { get; set; }

    public string? Occasion { get; set; }

    public bool ShowBodyInfo { get; set; }

    public decimal? PosterHeightCm { get; set; }

    public decimal? PosterWeightKg { get; set; }

    public string Status { get; set; } = null!;

    public string? RejectReason { get; set; }

    public long? ReviewedByAdminId { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public int LikeCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public DateTime? PublishedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public long? DeletedByAdminId { get; set; }

    public virtual Admin? AuthorAdmin { get; set; }

    public virtual User? AuthorUser { get; set; }

    public virtual Admin? DeletedByAdmin { get; set; }

    public virtual ICollection<OutfitImage> OutfitImages { get; set; } = new List<OutfitImage>();

    public virtual ICollection<OutfitItem> OutfitItems { get; set; } = new List<OutfitItem>();

    public virtual ICollection<OutfitLike> OutfitLikes { get; set; } = new List<OutfitLike>();

    public virtual ICollection<OutfitReport> OutfitReports { get; set; } = new List<OutfitReport>();

    public virtual Admin? ReviewedByAdmin { get; set; }

    public virtual StyleTheme Theme { get; set; } = null!;
}
