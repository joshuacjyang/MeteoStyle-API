using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class User
{
    public long UserId { get; set; }

    public string Email { get; set; } = null!;

    // 一般帳密會員可以留空，Google 會員會存自己的 Google 帳號編號。
    public string? GoogleSub { get; set; }

    public string PasswordHash { get; set; } = null!;

    public string DisplayName { get; set; } = null!;

    public string? Phone { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public string? AvatarUrl { get; set; }

    public string? Gender { get; set; }

    public virtual Cart? Cart { get; set; }

    public virtual ICollection<DigitalWardrobe> DigitalWardrobes { get; set; } = new List<DigitalWardrobe>();

    public virtual ICollection<DigitalWardrobesItem> DigitalWardrobesItems { get; set; } = new List<DigitalWardrobesItem>();

    public virtual ICollection<OrderReview> OrderReviews { get; set; } = new List<OrderReview>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<OutfitLike> OutfitLikes { get; set; } = new List<OutfitLike>();

    public virtual ICollection<OutfitPost> OutfitPosts { get; set; } = new List<OutfitPost>();

    public virtual ICollection<OutfitRecommendation> OutfitRecommendations { get; set; } = new List<OutfitRecommendation>();

    public virtual ICollection<OutfitReport> OutfitReports { get; set; } = new List<OutfitReport>();

    public virtual ICollection<ProductFavorite> ProductFavorites { get; set; } = new List<ProductFavorite>();

    public virtual ICollection<ProductReview> ProductReviews { get; set; } = new List<ProductReview>();

    public virtual ICollection<UserAddress> UserAddresses { get; set; } = new List<UserAddress>();

    public virtual UserStyleProfile? UserStyleProfile { get; set; }
}
