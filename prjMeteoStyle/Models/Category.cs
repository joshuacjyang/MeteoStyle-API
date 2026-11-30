using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class Category
{
    public long CategoryId { get; set; }

    public long? ParentCategoryId { get; set; }

    public string CategoryName { get; set; } = null!;

    public int SortOrder { get; set; }

    public bool IsActive { get; set; }

    public string CategoryCode { get; set; } = null!;

    public virtual ICollection<Category> InverseParentCategory { get; set; } = new List<Category>();

    public virtual Category? ParentCategory { get; set; }

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
}
