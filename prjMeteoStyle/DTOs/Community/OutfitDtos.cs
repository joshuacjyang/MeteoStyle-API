using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Community
{
    // ================================
    // 請求
    // ================================

    // 新增／修改穿搭貼文（會員草稿、官方貼文共用）
    public class OutfitSaveDto
    {
        [Required]
        [StringLength(100)]
        public string Title { get; set; } = "";

        [StringLength(1000)]
        public string? Description { get; set; }

        [Range(1, long.MaxValue, ErrorMessage = "請選擇風格主題")]
        public long ThemeId { get; set; }

        [AllowedValues(null, "WORK", "DATE", "OUTING", "DAILY", "SPORT", "FORMAL",
            ErrorMessage = "場合只能是 WORK、DATE、OUTING、DAILY、SPORT、FORMAL")]
        public string? Occasion { get; set; }

        public bool ShowBodyInfo { get; set; }

        [Range(50, 250, ErrorMessage = "身高要在 50 到 250 公分之間")]
        public decimal? HeightCm { get; set; }

        [Range(20, 300, ErrorMessage = "體重要在 20 到 300 公斤之間")]
        public decimal? WeightKg { get; set; }

        // 依陣列順序就是顯示順序
        public List<OutfitImageSaveDto> Images { get; set; } = new();

        public List<OutfitItemSaveDto> Items { get; set; } = new();
    }

    public class OutfitImageSaveDto
    {
        [Required]
        [StringLength(500)]
        public string ImageUrl { get; set; } = "";
    }

    // 單品標記
    public class OutfitItemSaveDto
    {
        // 標在第幾張圖（對應 Images 陣列索引，從 0 開始）；不標在圖上就留空
        public int? ImageIndex { get; set; }

        // 站內商品；不是站內商品就留空，改填 CustomBrand / CustomName
        public long? ProductId { get; set; }

        // 指定規格時必須同時給 ProductId
        public long? VariantId { get; set; }

        [StringLength(100)]
        public string? CustomBrand { get; set; }

        [StringLength(100)]
        public string? CustomName { get; set; }

        [StringLength(10)]
        public string? SizeWorn { get; set; }

        [AllowedValues(null, "SMALL", "FIT", "LARGE", ErrorMessage = "穿著感只能是 SMALL、FIT、LARGE")]
        public string? FitNote { get; set; }

        // 標記點在圖上的位置，0～1 的比例（左上角是 0,0）
        [Range(0.0, 1.0)]
        public decimal? PosX { get; set; }

        [Range(0.0, 1.0)]
        public decimal? PosY { get; set; }
    }

    // 後台審核
    public class OutfitReviewDto
    {
        public bool Approve { get; set; }

        // 退回時必填
        [StringLength(200)]
        public string? RejectReason { get; set; }
    }

    // ================================
    // 回應
    // ================================

    public class OutfitAuthorDto
    {
        public long? UserId { get; set; }
        public long? AdminId { get; set; }
        public string DisplayName { get; set; } = "";
        public string? AvatarUrl { get; set; }
    }

    // 列表卡片
    public class OutfitCardDto
    {
        public long OutfitId { get; set; }
        public string Title { get; set; } = "";
        public string SourceType { get; set; } = "";
        public string Status { get; set; } = "";
        public long ThemeId { get; set; }
        public string ThemeName { get; set; } = "";
        public string AccentColor { get; set; } = "";
        public string? Occasion { get; set; }
        public string? CoverImageUrl { get; set; }
        public OutfitAuthorDto Author { get; set; } = new();
        public int LikeCount { get; set; }
        public bool LikedByMe { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? PublishedAt { get; set; }

        // 只有作者本人與後台看得到
        public string? RejectReason { get; set; }
        public DateTime? DeletedAt { get; set; }
    }

    public class OutfitImageDto
    {
        public long ImageId { get; set; }
        public string ImageUrl { get; set; } = "";
        public int SortOrder { get; set; }
    }

    public class OutfitItemDto
    {
        public long OutfitItemId { get; set; }
        public long? ImageId { get; set; }
        public long? ProductId { get; set; }
        public string? ProductName { get; set; }
        public long? VariantId { get; set; }
        public string? VariantColor { get; set; }
        public string? VariantSize { get; set; }
        public string? CustomBrand { get; set; }
        public string? CustomName { get; set; }
        public string? SizeWorn { get; set; }
        public string? FitNote { get; set; }
        public decimal? PosX { get; set; }
        public decimal? PosY { get; set; }
        public int SortOrder { get; set; }
    }

    // 單篇詳細
    public class OutfitDetailDto : OutfitCardDto
    {
        public string? Description { get; set; }
        public bool ShowBodyInfo { get; set; }

        // ShowBodyInfo = false 時，對作者與後台以外的人一律回 null
        public decimal? HeightCm { get; set; }
        public decimal? WeightKg { get; set; }

        public DateTime? SubmittedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }

        public List<OutfitImageDto> Images { get; set; } = new();
        public List<OutfitItemDto> Items { get; set; } = new();
    }

    // 分頁結果
    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
    }
}
