using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class UserAddress
{
    public long AddressId { get; set; }

    public long UserId { get; set; }

    public string RecipientName { get; set; } = null!;

    public string Phone { get; set; } = null!;

    public string CityDistrict { get; set; } = null!;

    public string AddressLine { get; set; } = null!;

    public bool IsDefault { get; set; }

    public virtual User User { get; set; } = null!;
}
