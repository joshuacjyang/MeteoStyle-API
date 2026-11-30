using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class Product
{
    public long ProductId { get; set; }

    public long BrandId { get; set; }

    public long CategoryId { get; set; }

    public string ProductName { get; set; } = null!;

    public string? Description { get; set; }

    public decimal BasePrice { get; set; }

    public decimal? SalePrice { get; set; }

    public int? MinTempC { get; set; }

    public int? MaxTempC { get; set; }

    public bool IsWaterResistant { get; set; }

    public string? LayerType { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public decimal? ModelHeightCm { get; set; }

    public decimal? ModelWeightKg { get; set; }

    public string? ModelSizeWorn { get; set; }

    public string? ModelFitNote { get; set; }

    public virtual Brand Brand { get; set; } = null!;

    public virtual Category Category { get; set; } = null!;

    public virtual ICollection<OutfitItem> OutfitItems { get; set; } = new List<OutfitItem>();

    public virtual ICollection<OutfitRecommendationItem> OutfitRecommendationItems { get; set; } = new List<OutfitRecommendationItem>();

    public virtual ICollection<ProductFavorite> ProductFavorites { get; set; } = new List<ProductFavorite>();

    public virtual ProductImage? ProductImage { get; set; }

    public virtual ICollection<ProductReview> ProductReviews { get; set; } = new List<ProductReview>();

    public virtual ICollection<ProductSizeChart> ProductSizeCharts { get; set; } = new List<ProductSizeChart>();

    public virtual ICollection<ProductVariant> ProductVariants { get; set; } = new List<ProductVariant>();

    public virtual ICollection<StyleTheme> Themes { get; set; } = new List<StyleTheme>();
}
