using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class Admin
{
    public long AdminId { get; set; }

    public string Account { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public string Role { get; set; } = null!;

    public bool IsActive { get; set; }

    public virtual ICollection<OutfitPost> OutfitPostAuthorAdmins { get; set; } = new List<OutfitPost>();

    public virtual ICollection<OutfitPost> OutfitPostDeletedByAdmins { get; set; } = new List<OutfitPost>();

    public virtual ICollection<OutfitPost> OutfitPostReviewedByAdmins { get; set; } = new List<OutfitPost>();

    public virtual ICollection<OutfitReport> OutfitReports { get; set; } = new List<OutfitReport>();
}
