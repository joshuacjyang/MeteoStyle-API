using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class OutfitReport
{
    public long ReportId { get; set; }

    public long OutfitId { get; set; }

    public long ReporterUserId { get; set; }

    public string ReasonCode { get; set; } = null!;

    public string? Detail { get; set; }

    public string Status { get; set; } = null!;

    public long? HandledByAdminId { get; set; }

    public DateTime? HandledAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Admin? HandledByAdmin { get; set; }

    public virtual OutfitPost Outfit { get; set; } = null!;

    public virtual User ReporterUser { get; set; } = null!;
}
