using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Models;

namespace prjMeteoStyle.Data;

public partial class MeteoStyleContext : DbContext
{
    public MeteoStyleContext(DbContextOptions<MeteoStyleContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Admin> Admins { get; set; }

    public virtual DbSet<Brand> Brands { get; set; }

    public virtual DbSet<Cart> Carts { get; set; }

    public virtual DbSet<CartItem> CartItems { get; set; }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<DigitalWardrobe> DigitalWardrobes { get; set; }

    public virtual DbSet<DigitalWardrobesItem> DigitalWardrobesItems { get; set; }

    public virtual DbSet<Employee> Employees { get; set; }

    public virtual DbSet<GoodsReceipt> GoodsReceipts { get; set; }

    public virtual DbSet<GoodsReceiptItem> GoodsReceiptItems { get; set; }

    public virtual DbSet<Inventory> Inventories { get; set; }

    public virtual DbSet<InventoryMovement> InventoryMovements { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<OrderItem> OrderItems { get; set; }

    public virtual DbSet<OrderReview> OrderReviews { get; set; }

    public virtual DbSet<OrderStatusLog> OrderStatusLogs { get; set; }

    public virtual DbSet<OutfitImage> OutfitImages { get; set; }

    public virtual DbSet<OutfitItem> OutfitItems { get; set; }

    public virtual DbSet<OutfitLike> OutfitLikes { get; set; }

    public virtual DbSet<OutfitPost> OutfitPosts { get; set; }

    public virtual DbSet<OutfitRecommendation> OutfitRecommendations { get; set; }

    public virtual DbSet<OutfitRecommendationItem> OutfitRecommendationItems { get; set; }

    public virtual DbSet<OutfitReport> OutfitReports { get; set; }

    public virtual DbSet<Payment> Payments { get; set; }

    public virtual DbSet<Product> Products { get; set; }

    public virtual DbSet<ProductFavorite> ProductFavorites { get; set; }

    public virtual DbSet<ProductImage> ProductImages { get; set; }

    public virtual DbSet<ProductReview> ProductReviews { get; set; }

    public virtual DbSet<ProductSizeChart> ProductSizeCharts { get; set; }

    public virtual DbSet<ProductVariant> ProductVariants { get; set; }

    public virtual DbSet<PurchaseOrder> PurchaseOrders { get; set; }

    public virtual DbSet<PurchaseOrderDetail> PurchaseOrderDetails { get; set; }

    public virtual DbSet<Shipment> Shipments { get; set; }

    public virtual DbSet<StyleQuiz> StyleQuizzes { get; set; }

    public virtual DbSet<StyleQuizOption> StyleQuizOptions { get; set; }

    public virtual DbSet<StyleQuizQuestion> StyleQuizQuestions { get; set; }

    public virtual DbSet<StyleQuizResult> StyleQuizResults { get; set; }

    public virtual DbSet<StyleQuizResultScore> StyleQuizResultScores { get; set; }

    public virtual DbSet<StyleTheme> StyleThemes { get; set; }

    public virtual DbSet<Supplier> Suppliers { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserAddress> UserAddresses { get; set; }

    public virtual DbSet<UserStyleProfile> UserStyleProfiles { get; set; }

    public virtual DbSet<Warehouse> Warehouses { get; set; }

    public virtual DbSet<WeatherForecast> WeatherForecasts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Admin>(entity =>
        {
            entity.ToTable("ADMINS");

            entity.HasIndex(e => e.Account, "UQ_ADMINS_account").IsUnique();

            entity.Property(e => e.AdminId).HasColumnName("admin_id");
            entity.Property(e => e.Account)
                .HasMaxLength(50)
                .HasColumnName("account");
            entity.Property(e => e.DisplayName)
                .HasMaxLength(50)
                .HasColumnName("display_name");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true, "DF_ADMINS_is_active")
                .HasColumnName("is_active");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .HasColumnName("password_hash");
            entity.Property(e => e.Role)
                .HasMaxLength(10)
                .HasDefaultValue("STAFF", "DF_ADMINS_role")
                .HasColumnName("role");
        });

        modelBuilder.Entity<Brand>(entity =>
        {
            entity.ToTable("BRANDS");

            entity.HasIndex(e => e.BrandName, "UQ_BRANDS_brand_name").IsUnique();

            entity.Property(e => e.BrandId).HasColumnName("brand_id");
            entity.Property(e => e.BrandName)
                .HasMaxLength(100)
                .HasColumnName("brand_name");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true, "DF_BRANDS_is_active")
                .HasColumnName("is_active");
        });

        modelBuilder.Entity<Cart>(entity =>
        {
            entity.ToTable("CARTS");

            entity.HasIndex(e => e.UserId, "UQ_CARTS_user_id").IsUnique();

            entity.Property(e => e.CartId).HasColumnName("cart_id");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_CARTS_updated_at")
                .HasColumnName("updated_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithOne(p => p.Cart)
                .HasForeignKey<Cart>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CARTS_user_id");
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.HasKey(e => new { e.CartId, e.VariantId });

            entity.ToTable("CART_ITEMS");

            entity.Property(e => e.CartId).HasColumnName("cart_id");
            entity.Property(e => e.VariantId).HasColumnName("variant_id");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_CART_ITEMS_updated_at")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.Cart).WithMany(p => p.CartItems)
                .HasForeignKey(d => d.CartId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CART_ITEMS_cart_id");

            entity.HasOne(d => d.Variant).WithMany(p => p.CartItems)
                .HasForeignKey(d => d.VariantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CART_ITEMS_variant_id");
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("CATEGORIES");

            entity.HasIndex(e => e.CategoryCode, "UQ_CATEGORIES_category_code").IsUnique();

            entity.Property(e => e.CategoryId).HasColumnName("category_id");
            entity.Property(e => e.CategoryCode)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("category_code");
            entity.Property(e => e.CategoryName)
                .HasMaxLength(50)
                .HasColumnName("category_name");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true, "DF_CATEGORIES_is_active")
                .HasColumnName("is_active");
            entity.Property(e => e.ParentCategoryId).HasColumnName("parent_category_id");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order");

            entity.HasOne(d => d.ParentCategory).WithMany(p => p.InverseParentCategory)
                .HasForeignKey(d => d.ParentCategoryId)
                .HasConstraintName("FK_CATEGORIES_parent_category_id");
        });

        modelBuilder.Entity<DigitalWardrobe>(entity =>
        {
            entity.HasKey(e => e.ClosetId);

            entity.ToTable("DIGITAL_WARDROBES");

            entity.HasIndex(e => new { e.ClosetId, e.UserId }, "UQ_DIGITAL_WARDROBES_closet_id_user_id").IsUnique();

            entity.Property(e => e.ClosetId).HasColumnName("closet_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_DIGITAL_WARDROBES_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.Name)
                .HasMaxLength(80)
                .HasColumnName("name");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithMany(p => p.DigitalWardrobes)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DIGITAL_WARDROBES_user_id");
        });

        modelBuilder.Entity<DigitalWardrobesItem>(entity =>
        {
            entity.HasKey(e => e.WardrobeId);

            entity.ToTable("DIGITAL_WARDROBES_ITEMS");

            entity.Property(e => e.WardrobeId).HasColumnName("wardrobe_id");
            entity.Property(e => e.AddedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_DIGITAL_WARDROBES_ITEMS_added_at")
                .HasColumnName("added_at");
            entity.Property(e => e.ClosetId).HasColumnName("closet_id");
            entity.Property(e => e.CustomImageUrl)
                .HasMaxLength(500)
                .HasColumnName("custom_image_url");
            entity.Property(e => e.CustomName)
                .HasMaxLength(100)
                .HasColumnName("custom_name");
            entity.Property(e => e.OrderItemId).HasColumnName("order_item_id");
            entity.Property(e => e.SourceType)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("source_type");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.VariantId).HasColumnName("variant_id");

            entity.HasOne(d => d.User).WithMany(p => p.DigitalWardrobesItems)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DIGITAL_WARDROBES_ITEMS_user_id");

            entity.HasOne(d => d.Variant).WithMany(p => p.DigitalWardrobesItems)
                .HasForeignKey(d => d.VariantId)
                .HasConstraintName("FK_DIGITAL_WARDROBES_ITEMS_variant_id");

            entity.HasOne(d => d.DigitalWardrobe).WithMany(p => p.DigitalWardrobesItems)
                .HasPrincipalKey(p => new { p.ClosetId, p.UserId })
                .HasForeignKey(d => new { d.ClosetId, d.UserId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DIGITAL_WARDROBES_ITEMS_closet_id_user_id");

            entity.HasOne(d => d.OrderItem).WithMany(p => p.DigitalWardrobesItems)
                .HasPrincipalKey(p => new { p.OrderItemId, p.UserId, p.VariantId })
                .HasForeignKey(d => new { d.OrderItemId, d.UserId, d.VariantId })
                .HasConstraintName("FK_DIGITAL_WARDROBES_ITEMS_order_item_id_user_id_variant_id");
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("EMPLOYEES");

            entity.Property(e => e.EmployeeId).HasColumnName("employee_id");
            entity.Property(e => e.EmployeeName)
                .HasMaxLength(50)
                .HasColumnName("employee_name");
            entity.Property(e => e.Role)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("role");
        });

        modelBuilder.Entity<GoodsReceipt>(entity =>
        {
            entity.HasKey(e => e.ReceiptId);

            entity.ToTable("GOODS_RECEIPTS");

            entity.HasIndex(e => new { e.ReceiptId, e.PoId }, "UQ_GOODS_RECEIPTS_receipt_id_po_id").IsUnique();

            entity.Property(e => e.ReceiptId).HasColumnName("receipt_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_GOODS_RECEIPTS_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.EmployeeId).HasColumnName("employee_id");
            entity.Property(e => e.PoId).HasColumnName("po_id");
            entity.Property(e => e.PostedAt).HasColumnName("posted_at");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("DRAFT", "DF_GOODS_RECEIPTS_status")
                .HasColumnName("status");

            entity.HasOne(d => d.Employee).WithMany(p => p.GoodsReceipts)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GOODS_RECEIPTS_employee_id");

            entity.HasOne(d => d.Po).WithMany(p => p.GoodsReceipts)
                .HasForeignKey(d => d.PoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GOODS_RECEIPTS_po_id");
        });

        modelBuilder.Entity<GoodsReceiptItem>(entity =>
        {
            entity.HasKey(e => e.ReceiptItemId);

            entity.ToTable("GOODS_RECEIPT_ITEMS");

            entity.Property(e => e.ReceiptItemId).HasColumnName("receipt_item_id");
            entity.Property(e => e.PoDetailId).HasColumnName("po_detail_id");
            entity.Property(e => e.PoId).HasColumnName("po_id");
            entity.Property(e => e.ReceiptId).HasColumnName("receipt_id");
            entity.Property(e => e.ReceivedQuantity).HasColumnName("received_quantity");

            entity.HasOne(d => d.PurchaseOrderDetail).WithMany(p => p.GoodsReceiptItems)
                .HasPrincipalKey(p => new { p.PoId, p.PoDetailId })
                .HasForeignKey(d => new { d.PoId, d.PoDetailId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GOODS_RECEIPT_ITEMS_po_id_po_detail_id");

            entity.HasOne(d => d.GoodsReceipt).WithMany(p => p.GoodsReceiptItems)
                .HasPrincipalKey(p => new { p.ReceiptId, p.PoId })
                .HasForeignKey(d => new { d.ReceiptId, d.PoId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GOODS_RECEIPT_ITEMS_receipt_id_po_id");
        });

        modelBuilder.Entity<Inventory>(entity =>
        {
            entity.ToTable("INVENTORIES");

            entity.HasIndex(e => new { e.WarehouseId, e.VariantId }, "UQ_INVENTORIES_warehouse_id_variant_id").IsUnique();

            entity.Property(e => e.InventoryId).HasColumnName("inventory_id");
            entity.Property(e => e.LastUpdated)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_INVENTORIES_last_updated")
                .HasColumnName("last_updated");
            entity.Property(e => e.SafetyStock).HasColumnName("safety_stock");
            entity.Property(e => e.StockQuantity).HasColumnName("stock_quantity");
            entity.Property(e => e.VariantId).HasColumnName("variant_id");
            entity.Property(e => e.WarehouseId).HasColumnName("warehouse_id");

            entity.HasOne(d => d.Variant).WithMany(p => p.Inventories)
                .HasForeignKey(d => d.VariantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_INVENTORIES_variant_id");

            entity.HasOne(d => d.Warehouse).WithMany(p => p.Inventories)
                .HasForeignKey(d => d.WarehouseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_INVENTORIES_warehouse_id");
        });

        modelBuilder.Entity<InventoryMovement>(entity =>
        {
            entity.HasKey(e => e.MovementId);

            entity.ToTable("INVENTORY_MOVEMENTS");

            entity.HasIndex(e => e.EventKey, "UQ_INVENTORY_MOVEMENTS_event_key").IsUnique();

            entity.HasIndex(e => e.ReceiptItemId, "UX_INVENTORY_MOVEMENTS_receipt_item_id")
                .IsUnique()
                .HasFilter("([receipt_item_id] IS NOT NULL)");

            entity.Property(e => e.MovementId).HasColumnName("movement_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_INVENTORY_MOVEMENTS_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.EmployeeId).HasColumnName("employee_id");
            entity.Property(e => e.EventKey)
                .HasMaxLength(96)
                .IsUnicode(false)
                .HasColumnName("event_key");
            entity.Property(e => e.InventoryId).HasColumnName("inventory_id");
            entity.Property(e => e.MovementType)
                .HasMaxLength(24)
                .IsUnicode(false)
                .HasColumnName("movement_type");
            entity.Property(e => e.OrderItemId).HasColumnName("order_item_id");
            entity.Property(e => e.QuantityDelta).HasColumnName("quantity_delta");
            entity.Property(e => e.ReceiptItemId).HasColumnName("receipt_item_id");

            entity.HasOne(d => d.Employee).WithMany(p => p.InventoryMovements)
                .HasForeignKey(d => d.EmployeeId)
                .HasConstraintName("FK_INVENTORY_MOVEMENTS_employee_id");

            entity.HasOne(d => d.Inventory).WithMany(p => p.InventoryMovements)
                .HasForeignKey(d => d.InventoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_INVENTORY_MOVEMENTS_inventory_id");

            entity.HasOne(d => d.OrderItem).WithMany(p => p.InventoryMovements)
                .HasForeignKey(d => d.OrderItemId)
                .HasConstraintName("FK_INVENTORY_MOVEMENTS_order_item_id");

            entity.HasOne(d => d.ReceiptItem).WithOne(p => p.InventoryMovement)
                .HasForeignKey<InventoryMovement>(d => d.ReceiptItemId)
                .HasConstraintName("FK_INVENTORY_MOVEMENTS_receipt_item_id");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("ORDERS");

            entity.HasIndex(e => new { e.OrderId, e.UserId }, "UQ_ORDERS_order_id_user_id").IsUnique();

            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.CompletedAt).HasColumnName("completed_at");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ORDERS_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.Currency)
                .HasMaxLength(3)
                .IsUnicode(false)
                .IsFixedLength()
                .HasDefaultValue("TWD", "DF_ORDERS_currency")
                .HasColumnName("currency");
            entity.Property(e => e.PaymentDeadline).HasColumnName("payment_deadline");
            entity.Property(e => e.RecipientName)
                .HasMaxLength(80)
                .HasColumnName("recipient_name");
            entity.Property(e => e.RecipientPhone)
                .HasMaxLength(32)
                .HasColumnName("recipient_phone");
            entity.Property(e => e.ShippingAddress)
                .HasMaxLength(250)
                .HasColumnName("shipping_address");
            entity.Property(e => e.ShippingMethod)
                .HasMaxLength(30)
                .HasColumnName("shipping_method");
            entity.Property(e => e.Status)
                .HasMaxLength(24)
                .IsUnicode(false)
                .HasDefaultValue("UNPAID", "DF_ORDERS_status")
                .HasColumnName("status");
            entity.Property(e => e.TotalAmount)
                .HasColumnType("decimal(12, 2)")
                .HasColumnName("total_amount");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithMany(p => p.Orders)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ORDERS_user_id");
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("ORDER_ITEMS");

            entity.HasIndex(e => new { e.OrderItemId, e.UserId, e.ProductId }, "UQ_ORDER_ITEMS_order_item_id_user_id_product_id").IsUnique();

            entity.HasIndex(e => new { e.OrderItemId, e.UserId, e.VariantId }, "UQ_ORDER_ITEMS_order_item_id_user_id_variant_id").IsUnique();

            entity.Property(e => e.OrderItemId).HasColumnName("order_item_id");
            entity.Property(e => e.ItemName)
                .HasMaxLength(160)
                .HasColumnName("item_name");
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
            entity.Property(e => e.UnitPrice)
                .HasColumnType("decimal(12, 2)")
                .HasColumnName("unit_price");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.VariantId).HasColumnName("variant_id");

            entity.HasOne(d => d.Order).WithMany(p => p.OrderItems)
                .HasPrincipalKey(p => new { p.OrderId, p.UserId })
                .HasForeignKey(d => new { d.OrderId, d.UserId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ORDER_ITEMS_order_id_user_id");

            entity.HasOne(d => d.ProductVariant).WithMany(p => p.OrderItems)
                .HasPrincipalKey(p => new { p.ProductId, p.VariantId })
                .HasForeignKey(d => new { d.ProductId, d.VariantId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ORDER_ITEMS_product_id_variant_id");
        });

        modelBuilder.Entity<OrderReview>(entity =>
        {
            entity.ToTable("ORDER_REVIEWS");

            entity.HasIndex(e => e.OrderId, "UQ_ORDER_REVIEWS_order_id").IsUnique();

            entity.Property(e => e.OrderreviewId).HasColumnName("orderreview_id");
            entity.Property(e => e.Content).HasColumnName("content");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ORDER_REVIEWS_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.Rating).HasColumnName("rating");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithMany(p => p.OrderReviews)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ORDER_REVIEWS_user_id");

            entity.HasOne(d => d.Order).WithMany(p => p.OrderReviews)
                .HasPrincipalKey(p => new { p.OrderId, p.UserId })
                .HasForeignKey(d => new { d.OrderId, d.UserId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ORDER_REVIEWS_order_id_user_id");
        });

        modelBuilder.Entity<OrderStatusLog>(entity =>
        {
            entity.HasKey(e => e.LogId);

            entity.ToTable("ORDER_STATUS_LOGS");

            entity.Property(e => e.LogId).HasColumnName("log_id");
            entity.Property(e => e.ChangedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ORDER_STATUS_LOGS_changed_at")
                .HasColumnName("changed_at");
            entity.Property(e => e.ChangedById).HasColumnName("changed_by_id");
            entity.Property(e => e.ChangedByType)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("changed_by_type");
            entity.Property(e => e.FromStatus)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("from_status");
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.ToStatus)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("to_status");

            entity.HasOne(d => d.Order).WithMany(p => p.OrderStatusLogs)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ORDER_STATUS_LOGS_order_id");
        });

        modelBuilder.Entity<OutfitImage>(entity =>
        {
            entity.HasKey(e => e.ImageId);

            entity.ToTable("OUTFIT_IMAGES");

            entity.HasIndex(e => new { e.OutfitId, e.ImageId }, "UQ_OUTFIT_IMAGES_outfit_id_image_id").IsUnique();

            entity.Property(e => e.ImageId).HasColumnName("image_id");
            entity.Property(e => e.ImageUrl)
                .HasMaxLength(500)
                .HasColumnName("image_url");
            entity.Property(e => e.OutfitId).HasColumnName("outfit_id");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order");

            entity.HasOne(d => d.Outfit).WithMany(p => p.OutfitImages)
                .HasForeignKey(d => d.OutfitId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OUTFIT_IMAGES_outfit_id");
        });

        modelBuilder.Entity<OutfitItem>(entity =>
        {
            entity.ToTable("OUTFIT_ITEMS");

            entity.Property(e => e.OutfitItemId).HasColumnName("outfit_item_id");
            entity.Property(e => e.CustomBrand)
                .HasMaxLength(100)
                .HasColumnName("custom_brand");
            entity.Property(e => e.CustomName)
                .HasMaxLength(100)
                .HasColumnName("custom_name");
            entity.Property(e => e.FitNote)
                .HasMaxLength(10)
                .HasColumnName("fit_note");
            entity.Property(e => e.ImageId).HasColumnName("image_id");
            entity.Property(e => e.OutfitId).HasColumnName("outfit_id");
            entity.Property(e => e.PosX)
                .HasColumnType("decimal(6, 5)")
                .HasColumnName("pos_x");
            entity.Property(e => e.PosY)
                .HasColumnType("decimal(6, 5)")
                .HasColumnName("pos_y");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.SizeWorn)
                .HasMaxLength(10)
                .HasColumnName("size_worn");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order");
            entity.Property(e => e.VariantId).HasColumnName("variant_id");

            entity.HasOne(d => d.Outfit).WithMany(p => p.OutfitItems)
                .HasForeignKey(d => d.OutfitId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OUTFIT_ITEMS_outfit_id");

            entity.HasOne(d => d.Product).WithMany(p => p.OutfitItems)
                .HasForeignKey(d => d.ProductId)
                .HasConstraintName("FK_OUTFIT_ITEMS_product_id");

            entity.HasOne(d => d.OutfitImage).WithMany(p => p.OutfitItems)
                .HasPrincipalKey(p => new { p.OutfitId, p.ImageId })
                .HasForeignKey(d => new { d.OutfitId, d.ImageId })
                .HasConstraintName("FK_OUTFIT_ITEMS_outfit_id_image_id");

            entity.HasOne(d => d.ProductVariant).WithMany(p => p.OutfitItems)
                .HasPrincipalKey(p => new { p.ProductId, p.VariantId })
                .HasForeignKey(d => new { d.ProductId, d.VariantId })
                .HasConstraintName("FK_OUTFIT_ITEMS_product_id_variant_id");
        });

        modelBuilder.Entity<OutfitLike>(entity =>
        {
            entity.HasKey(e => e.LikeId);

            entity.ToTable("OUTFIT_LIKES");

            entity.HasIndex(e => new { e.OutfitId, e.UserId }, "UQ_OUTFIT_LIKES_outfit_id_user_id").IsUnique();

            entity.Property(e => e.LikeId).HasColumnName("like_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_OUTFIT_LIKES_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.OutfitId).HasColumnName("outfit_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Outfit).WithMany(p => p.OutfitLikes)
                .HasForeignKey(d => d.OutfitId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OUTFIT_LIKES_outfit_id");

            entity.HasOne(d => d.User).WithMany(p => p.OutfitLikes)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OUTFIT_LIKES_user_id");
        });

        modelBuilder.Entity<OutfitPost>(entity =>
        {
            entity.HasKey(e => e.OutfitId);

            entity.ToTable("OUTFIT_POSTS");

            entity.Property(e => e.OutfitId).HasColumnName("outfit_id");
            entity.Property(e => e.AuthorAdminId).HasColumnName("author_admin_id");
            entity.Property(e => e.AuthorUserId).HasColumnName("author_user_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_OUTFIT_POSTS_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
            entity.Property(e => e.DeletedByAdminId).HasColumnName("deleted_by_admin_id");
            entity.Property(e => e.Description)
                .HasMaxLength(1000)
                .HasColumnName("description");
            entity.Property(e => e.LikeCount).HasColumnName("like_count");
            entity.Property(e => e.Occasion)
                .HasMaxLength(10)
                .HasColumnName("occasion");
            entity.Property(e => e.PosterHeightCm)
                .HasColumnType("decimal(4, 1)")
                .HasColumnName("poster_height_cm");
            entity.Property(e => e.PosterWeightKg)
                .HasColumnType("decimal(4, 1)")
                .HasColumnName("poster_weight_kg");
            entity.Property(e => e.PublishedAt).HasColumnName("published_at");
            entity.Property(e => e.RejectReason)
                .HasMaxLength(200)
                .HasColumnName("reject_reason");
            entity.Property(e => e.ReviewedAt).HasColumnName("reviewed_at");
            entity.Property(e => e.ReviewedByAdminId).HasColumnName("reviewed_by_admin_id");
            entity.Property(e => e.ShowBodyInfo).HasColumnName("show_body_info");
            entity.Property(e => e.SourceType)
                .HasMaxLength(10)
                .HasColumnName("source_type");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .HasDefaultValue("DRAFT", "DF_OUTFIT_POSTS_status")
                .HasColumnName("status");
            entity.Property(e => e.SubmittedAt).HasColumnName("submitted_at");
            entity.Property(e => e.ThemeId).HasColumnName("theme_id");
            entity.Property(e => e.Title)
                .HasMaxLength(100)
                .HasColumnName("title");

            entity.HasOne(d => d.AuthorAdmin).WithMany(p => p.OutfitPostAuthorAdmins)
                .HasForeignKey(d => d.AuthorAdminId)
                .HasConstraintName("FK_OUTFIT_POSTS_author_admin_id");

            entity.HasOne(d => d.AuthorUser).WithMany(p => p.OutfitPosts)
                .HasForeignKey(d => d.AuthorUserId)
                .HasConstraintName("FK_OUTFIT_POSTS_author_user_id");

            entity.HasOne(d => d.DeletedByAdmin).WithMany(p => p.OutfitPostDeletedByAdmins)
                .HasForeignKey(d => d.DeletedByAdminId)
                .HasConstraintName("FK_OUTFIT_POSTS_deleted_by_admin_id");

            entity.HasOne(d => d.ReviewedByAdmin).WithMany(p => p.OutfitPostReviewedByAdmins)
                .HasForeignKey(d => d.ReviewedByAdminId)
                .HasConstraintName("FK_OUTFIT_POSTS_reviewed_by_admin_id");

            entity.HasOne(d => d.Theme).WithMany(p => p.OutfitPosts)
                .HasForeignKey(d => d.ThemeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OUTFIT_POSTS_theme_id");
        });

        modelBuilder.Entity<OutfitRecommendation>(entity =>
        {
            entity.HasKey(e => e.RecommendationId);

            entity.ToTable("OUTFIT_RECOMMENDATIONS");

            entity.Property(e => e.RecommendationId).HasColumnName("recommendation_id");
            entity.Property(e => e.AlgorithmVersion)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("algorithm_version");
            entity.Property(e => e.AppliedThemeId).HasColumnName("applied_theme_id");
            entity.Property(e => e.EffectiveTempC)
                .HasColumnType("decimal(4, 1)")
                .HasColumnName("effective_temp_c");
            entity.Property(e => e.ForecastId).HasColumnName("forecast_id");
            entity.Property(e => e.GeneratedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_OUTFIT_RECOMMENDATIONS_generated_at")
                .HasColumnName("generated_at");
            entity.Property(e => e.ProfileId).HasColumnName("profile_id");
            entity.Property(e => e.ResultId).HasColumnName("result_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.AppliedTheme).WithMany(p => p.OutfitRecommendations)
                .HasForeignKey(d => d.AppliedThemeId)
                .HasConstraintName("FK_OUTFIT_RECOMMENDATIONS_applied_theme_id");

            entity.HasOne(d => d.Forecast).WithMany(p => p.OutfitRecommendations)
                .HasForeignKey(d => d.ForecastId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OUTFIT_RECOMMENDATIONS_forecast_id");

            entity.HasOne(d => d.User).WithMany(p => p.OutfitRecommendations)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OUTFIT_RECOMMENDATIONS_user_id");

            entity.HasOne(d => d.UserStyleProfile).WithMany(p => p.OutfitRecommendations)
                .HasPrincipalKey(p => new { p.ProfileId, p.UserId })
                .HasForeignKey(d => new { d.ProfileId, d.UserId })
                .HasConstraintName("FK_OUTFIT_RECOMMENDATIONS_profile_id_user_id");

            entity.HasOne(d => d.StyleQuizResult).WithMany(p => p.OutfitRecommendations)
                .HasPrincipalKey(p => new { p.ResultId, p.ProfileId })
                .HasForeignKey(d => new { d.ResultId, d.ProfileId })
                .HasConstraintName("FK_OUTFIT_RECOMMENDATIONS_result_id_profile_id");
        });

        modelBuilder.Entity<OutfitRecommendationItem>(entity =>
        {
            entity.HasKey(e => new { e.RecommendationId, e.ProductId });

            entity.ToTable("OUTFIT_RECOMMENDATION_ITEMS");

            entity.HasIndex(e => new { e.RecommendationId, e.RankNo }, "UQ_OUTFIT_RECOMMENDATION_ITEMS_recommendation_id_rank_no").IsUnique();

            entity.Property(e => e.RecommendationId).HasColumnName("recommendation_id");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.RankNo).HasColumnName("rank_no");
            entity.Property(e => e.Reason)
                .HasMaxLength(180)
                .HasColumnName("reason");
            entity.Property(e => e.Score)
                .HasColumnType("decimal(5, 2)")
                .HasColumnName("score");

            entity.HasOne(d => d.Product).WithMany(p => p.OutfitRecommendationItems)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OUTFIT_RECOMMENDATION_ITEMS_product_id");

            entity.HasOne(d => d.Recommendation).WithMany(p => p.OutfitRecommendationItems)
                .HasForeignKey(d => d.RecommendationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OUTFIT_RECOMMENDATION_ITEMS_recommendation_id");
        });

        modelBuilder.Entity<OutfitReport>(entity =>
        {
            entity.HasKey(e => e.ReportId);

            entity.ToTable("OUTFIT_REPORTS");

            entity.Property(e => e.ReportId).HasColumnName("report_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_OUTFIT_REPORTS_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.Detail)
                .HasMaxLength(500)
                .HasColumnName("detail");
            entity.Property(e => e.HandledAt).HasColumnName("handled_at");
            entity.Property(e => e.HandledByAdminId).HasColumnName("handled_by_admin_id");
            entity.Property(e => e.OutfitId).HasColumnName("outfit_id");
            entity.Property(e => e.ReasonCode)
                .HasMaxLength(20)
                .HasColumnName("reason_code");
            entity.Property(e => e.ReporterUserId).HasColumnName("reporter_user_id");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .HasDefaultValue("OPEN", "DF_OUTFIT_REPORTS_status")
                .HasColumnName("status");

            entity.HasOne(d => d.HandledByAdmin).WithMany(p => p.OutfitReports)
                .HasForeignKey(d => d.HandledByAdminId)
                .HasConstraintName("FK_OUTFIT_REPORTS_handled_by_admin_id");

            entity.HasOne(d => d.Outfit).WithMany(p => p.OutfitReports)
                .HasForeignKey(d => d.OutfitId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OUTFIT_REPORTS_outfit_id");

            entity.HasOne(d => d.ReporterUser).WithMany(p => p.OutfitReports)
                .HasForeignKey(d => d.ReporterUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OUTFIT_REPORTS_reporter_user_id");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("PAYMENTS");

            entity.HasIndex(e => new { e.Provider, e.ProviderTradeNo }, "UX_PAYMENTS_provider_trade_no")
                .IsUnique()
                .HasFilter("([provider_trade_no] IS NOT NULL)");

            entity.Property(e => e.PaymentId).HasColumnName("payment_id");
            entity.Property(e => e.Amount)
                .HasColumnType("decimal(12, 2)")
                .HasColumnName("amount");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_PAYMENTS_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.PaidAt).HasColumnName("paid_at");
            entity.Property(e => e.Provider)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("provider");
            entity.Property(e => e.ProviderTradeNo)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("provider_trade_no");
            entity.Property(e => e.Status)
                .HasMaxLength(24)
                .IsUnicode(false)
                .HasDefaultValue("PENDING", "DF_PAYMENTS_status")
                .HasColumnName("status");

            entity.HasOne(d => d.Order).WithMany(p => p.Payments)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PAYMENTS_order_id");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("PRODUCTS");

            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.BasePrice)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("base_price");
            entity.Property(e => e.BrandId).HasColumnName("brand_id");
            entity.Property(e => e.CategoryId).HasColumnName("category_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_PRODUCTS_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.IsWaterResistant).HasColumnName("is_water_resistant");
            entity.Property(e => e.LayerType)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("layer_type");
            entity.Property(e => e.MaxTempC).HasColumnName("max_temp_c");
            entity.Property(e => e.MinTempC).HasColumnName("min_temp_c");
            entity.Property(e => e.ModelFitNote)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("model_fit_note");
            entity.Property(e => e.ModelHeightCm)
                .HasColumnType("decimal(4, 1)")
                .HasColumnName("model_height_cm");
            entity.Property(e => e.ModelSizeWorn)
                .HasMaxLength(10)
                .HasColumnName("model_size_worn");
            entity.Property(e => e.ModelWeightKg)
                .HasColumnType("decimal(4, 1)")
                .HasColumnName("model_weight_kg");
            entity.Property(e => e.ProductName)
                .HasMaxLength(150)
                .HasColumnName("product_name");
            entity.Property(e => e.SalePrice)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("sale_price");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("PENDING", "DF_PRODUCTS_status")
                .HasColumnName("status");

            entity.HasOne(d => d.Brand).WithMany(p => p.Products)
                .HasForeignKey(d => d.BrandId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PRODUCTS_brand_id");

            entity.HasOne(d => d.Category).WithMany(p => p.Products)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PRODUCTS_category_id");

            entity.HasMany(d => d.Themes).WithMany(p => p.Products)
                .UsingEntity<Dictionary<string, object>>(
                    "ProductStyleTheme",
                    r => r.HasOne<StyleTheme>().WithMany()
                        .HasForeignKey("ThemeId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_PRODUCT_STYLE_THEMES_theme_id"),
                    l => l.HasOne<Product>().WithMany()
                        .HasForeignKey("ProductId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_PRODUCT_STYLE_THEMES_product_id"),
                    j =>
                    {
                        j.HasKey("ProductId", "ThemeId");
                        j.ToTable("PRODUCT_STYLE_THEMES");
                        j.IndexerProperty<long>("ProductId").HasColumnName("product_id");
                        j.IndexerProperty<long>("ThemeId").HasColumnName("theme_id");
                    });
        });

        modelBuilder.Entity<ProductFavorite>(entity =>
        {
            entity.HasKey(e => e.FavoriteId);

            entity.ToTable("PRODUCT_FAVORITES");

            entity.HasIndex(e => new { e.UserId, e.ProductId }, "UQ_PRODUCT_FAVORITES_user_id_product_id").IsUnique();

            entity.Property(e => e.FavoriteId).HasColumnName("favorite_id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_PRODUCT_FAVORITES_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductFavorites)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PRODUCT_FAVORITES_product_id");

            entity.HasOne(d => d.User).WithMany(p => p.ProductFavorites)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PRODUCT_FAVORITES_user_id");
        });

        modelBuilder.Entity<ProductImage>(entity =>
        {
            entity.HasKey(e => e.ImageId);

            entity.ToTable("PRODUCT_IMAGES");

            entity.HasIndex(e => e.ProductId, "UX_PRODUCT_IMAGES_primary_product")
                .IsUnique()
                .HasFilter("([variant_id] IS NULL AND [is_primary]=(1))");

            entity.HasIndex(e => e.VariantId, "UX_PRODUCT_IMAGES_primary_variant")
                .IsUnique()
                .HasFilter("([variant_id] IS NOT NULL AND [is_primary]=(1))");

            entity.Property(e => e.ImageId).HasColumnName("image_id");
            entity.Property(e => e.ImageUrl)
                .HasMaxLength(500)
                .HasColumnName("image_url");
            entity.Property(e => e.IsPrimary).HasColumnName("is_primary");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order");
            entity.Property(e => e.VariantId).HasColumnName("variant_id");

            entity.HasOne(d => d.Product).WithOne(p => p.ProductImage)
                .HasForeignKey<ProductImage>(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PRODUCT_IMAGES_product_id");

            entity.HasOne(d => d.ProductVariant).WithMany(p => p.ProductImages)
                .HasPrincipalKey(p => new { p.ProductId, p.VariantId })
                .HasForeignKey(d => new { d.ProductId, d.VariantId })
                .HasConstraintName("FK_PRODUCT_IMAGES_product_id_variant_id");
        });

        modelBuilder.Entity<ProductReview>(entity =>
        {
            entity.HasKey(e => e.ReviewId);

            entity.ToTable("PRODUCT_REVIEWS");

            entity.HasIndex(e => e.OrderItemId, "UQ_PRODUCT_REVIEWS_order_item_id").IsUnique();

            entity.Property(e => e.ReviewId).HasColumnName("review_id");
            entity.Property(e => e.Content).HasColumnName("content");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_PRODUCT_REVIEWS_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.OrderItemId).HasColumnName("order_item_id");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.Rating).HasColumnName("rating");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductReviews)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PRODUCT_REVIEWS_product_id");

            entity.HasOne(d => d.User).WithMany(p => p.ProductReviews)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PRODUCT_REVIEWS_user_id");

            entity.HasOne(d => d.OrderItem).WithMany(p => p.ProductReviews)
                .HasPrincipalKey(p => new { p.OrderItemId, p.UserId, p.ProductId })
                .HasForeignKey(d => new { d.OrderItemId, d.UserId, d.ProductId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PRODUCT_REVIEWS_order_item_id_user_id_product_id");
        });

        modelBuilder.Entity<ProductSizeChart>(entity =>
        {
            entity.HasKey(e => e.ChartId);

            entity.ToTable("PRODUCT_SIZE_CHARTS");

            entity.HasIndex(e => new { e.ProductId, e.SizeLabel }, "UQ_PRODUCT_SIZE_CHARTS_product_id_size_label").IsUnique();

            entity.Property(e => e.ChartId).HasColumnName("chart_id");
            entity.Property(e => e.ChestCm)
                .HasColumnType("decimal(5, 1)")
                .HasColumnName("chest_cm");
            entity.Property(e => e.LengthCm)
                .HasColumnType("decimal(5, 1)")
                .HasColumnName("length_cm");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.ShoulderCm)
                .HasColumnType("decimal(5, 1)")
                .HasColumnName("shoulder_cm");
            entity.Property(e => e.SizeLabel)
                .HasMaxLength(10)
                .HasColumnName("size_label");
            entity.Property(e => e.WaistCm)
                .HasColumnType("decimal(5, 1)")
                .HasColumnName("waist_cm");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductSizeCharts)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PRODUCT_SIZE_CHARTS_product_id");
        });

        modelBuilder.Entity<ProductVariant>(entity =>
        {
            entity.HasKey(e => e.VariantId);

            entity.ToTable("PRODUCT_VARIANTS");

            entity.HasIndex(e => new { e.ProductId, e.Color, e.Size }, "UQ_PRODUCT_VARIANTS_product_id_color_size").IsUnique();

            entity.HasIndex(e => new { e.ProductId, e.VariantId }, "UQ_PRODUCT_VARIANTS_product_id_variant_id").IsUnique();

            entity.HasIndex(e => e.Sku, "UQ_PRODUCT_VARIANTS_sku").IsUnique();

            entity.Property(e => e.VariantId).HasColumnName("variant_id");
            entity.Property(e => e.Color)
                .HasMaxLength(30)
                .HasColumnName("color");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true, "DF_PRODUCT_VARIANTS_is_active")
                .HasColumnName("is_active");
            entity.Property(e => e.ProductId).HasColumnName("product_id");
            entity.Property(e => e.Size)
                .HasMaxLength(10)
                .HasColumnName("size");
            entity.Property(e => e.Sku)
                .HasMaxLength(80)
                .HasColumnName("sku");

            entity.HasOne(d => d.Product).WithMany(p => p.ProductVariants)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PRODUCT_VARIANTS_product_id");
        });

        modelBuilder.Entity<PurchaseOrder>(entity =>
        {
            entity.HasKey(e => e.PoId);

            entity.ToTable("PURCHASE_ORDERS");

            entity.Property(e => e.PoId).HasColumnName("po_id");
            entity.Property(e => e.EmployeeId).HasColumnName("employee_id");
            entity.Property(e => e.OrderDate).HasColumnName("order_date");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("PENDING", "DF_PURCHASE_ORDERS_status")
                .HasColumnName("status");
            entity.Property(e => e.SupplierId).HasColumnName("supplier_id");
            entity.Property(e => e.TotalAmount)
                .HasColumnType("decimal(12, 2)")
                .HasColumnName("total_amount");
            entity.Property(e => e.WarehouseId).HasColumnName("warehouse_id");

            entity.HasOne(d => d.Employee).WithMany(p => p.PurchaseOrders)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PURCHASE_ORDERS_employee_id");

            entity.HasOne(d => d.Supplier).WithMany(p => p.PurchaseOrders)
                .HasForeignKey(d => d.SupplierId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PURCHASE_ORDERS_supplier_id");

            entity.HasOne(d => d.Warehouse).WithMany(p => p.PurchaseOrders)
                .HasForeignKey(d => d.WarehouseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PURCHASE_ORDERS_warehouse_id");
        });

        modelBuilder.Entity<PurchaseOrderDetail>(entity =>
        {
            entity.HasKey(e => e.PoDetailId);

            entity.ToTable("PURCHASE_ORDER_DETAILS");

            entity.HasIndex(e => new { e.PoId, e.PoDetailId }, "UQ_PURCHASE_ORDER_DETAILS_po_id_po_detail_id").IsUnique();

            entity.Property(e => e.PoDetailId).HasColumnName("po_detail_id");
            entity.Property(e => e.PoId).HasColumnName("po_id");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
            entity.Property(e => e.UnitCost)
                .HasColumnType("decimal(12, 2)")
                .HasColumnName("unit_cost");
            entity.Property(e => e.VariantId).HasColumnName("variant_id");

            entity.HasOne(d => d.Po).WithMany(p => p.PurchaseOrderDetails)
                .HasForeignKey(d => d.PoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PURCHASE_ORDER_DETAILS_po_id");

            entity.HasOne(d => d.Variant).WithMany(p => p.PurchaseOrderDetails)
                .HasForeignKey(d => d.VariantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PURCHASE_ORDER_DETAILS_variant_id");
        });

        modelBuilder.Entity<Shipment>(entity =>
        {
            entity.ToTable("SHIPMENTS");

            entity.HasIndex(e => e.OrderId, "UQ_SHIPMENTS_order_id").IsUnique();

            entity.Property(e => e.ShipmentId).HasColumnName("shipment_id");
            entity.Property(e => e.Carrier)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("carrier");
            entity.Property(e => e.DeliveredAt).HasColumnName("delivered_at");
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.ShippedAt).HasColumnName("shipped_at");
            entity.Property(e => e.Status)
                .HasMaxLength(24)
                .IsUnicode(false)
                .HasDefaultValue("PENDING", "DF_SHIPMENTS_status")
                .HasColumnName("status");
            entity.Property(e => e.TrackingNo)
                .HasMaxLength(80)
                .IsUnicode(false)
                .HasColumnName("tracking_no");

            entity.HasOne(d => d.Order).WithOne(p => p.Shipment)
                .HasForeignKey<Shipment>(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SHIPMENTS_order_id");
        });

        modelBuilder.Entity<StyleQuiz>(entity =>
        {
            entity.HasKey(e => e.QuizId);

            entity.ToTable("STYLE_QUIZZES");

            entity.Property(e => e.QuizId).HasColumnName("quiz_id");
            entity.Property(e => e.Title)
                .HasMaxLength(100)
                .HasColumnName("title");
            entity.Property(e => e.Version)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("version");
        });

        modelBuilder.Entity<StyleQuizOption>(entity =>
        {
            entity.HasKey(e => e.OptionId);

            entity.ToTable("STYLE_QUIZ_OPTIONS");

            entity.Property(e => e.OptionId).HasColumnName("option_id");
            entity.Property(e => e.ImageUrl)
                .HasMaxLength(500)
                .HasColumnName("image_url");
            entity.Property(e => e.OptionText)
                .HasMaxLength(100)
                .HasColumnName("option_text");
            entity.Property(e => e.QuestionId).HasColumnName("question_id");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order");
            entity.Property(e => e.ThemeId).HasColumnName("theme_id");

            entity.HasOne(d => d.Question).WithMany(p => p.StyleQuizOptions)
                .HasForeignKey(d => d.QuestionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_STYLE_QUIZ_OPTIONS_question_id");

            entity.HasOne(d => d.Theme).WithMany(p => p.StyleQuizOptions)
                .HasForeignKey(d => d.ThemeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_STYLE_QUIZ_OPTIONS_theme_id");
        });

        modelBuilder.Entity<StyleQuizQuestion>(entity =>
        {
            entity.HasKey(e => e.QuestionId);

            entity.ToTable("STYLE_QUIZ_QUESTIONS");

            entity.Property(e => e.QuestionId).HasColumnName("question_id");
            entity.Property(e => e.QuestionText)
                .HasMaxLength(200)
                .HasColumnName("question_text");
            entity.Property(e => e.QuizId).HasColumnName("quiz_id");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order");

            entity.HasOne(d => d.Quiz).WithMany(p => p.StyleQuizQuestions)
                .HasForeignKey(d => d.QuizId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_STYLE_QUIZ_QUESTIONS_quiz_id");
        });

        modelBuilder.Entity<StyleQuizResult>(entity =>
        {
            entity.HasKey(e => e.ResultId);

            entity.ToTable("STYLE_QUIZ_RESULTS");

            entity.HasIndex(e => new { e.ProfileId, e.CompletedAt, e.ResultId }, "IX_STYLE_QUIZ_RESULTS_latest_by_profile").IsDescending(false, true, true);

            entity.HasIndex(e => new { e.ResultId, e.ProfileId }, "UQ_STYLE_QUIZ_RESULTS_result_id_profile_id").IsUnique();

            entity.Property(e => e.ResultId).HasColumnName("result_id");
            entity.Property(e => e.CompletedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_STYLE_QUIZ_RESULTS_completed_at")
                .HasColumnName("completed_at");
            entity.Property(e => e.ProfileId).HasColumnName("profile_id");
            entity.Property(e => e.QuizId).HasColumnName("quiz_id");
            entity.Property(e => e.ResultCode)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("result_code");
            entity.Property(e => e.ThemeId).HasColumnName("theme_id");

            entity.HasOne(d => d.Profile).WithMany(p => p.StyleQuizResults)
                .HasForeignKey(d => d.ProfileId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_STYLE_QUIZ_RESULTS_profile_id");

            entity.HasOne(d => d.Quiz).WithMany(p => p.StyleQuizResults)
                .HasForeignKey(d => d.QuizId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_STYLE_QUIZ_RESULTS_quiz_id");

            entity.HasOne(d => d.Theme).WithMany(p => p.StyleQuizResults)
                .HasForeignKey(d => d.ThemeId)
                .HasConstraintName("FK_STYLE_QUIZ_RESULTS_theme_id");
        });

        modelBuilder.Entity<StyleQuizResultScore>(entity =>
        {
            entity.HasKey(e => new { e.ResultId, e.ThemeId });

            entity.ToTable("STYLE_QUIZ_RESULT_SCORES");

            entity.Property(e => e.ResultId).HasColumnName("result_id");
            entity.Property(e => e.ThemeId).HasColumnName("theme_id");
            entity.Property(e => e.ScorePct)
                .HasColumnType("decimal(5, 2)")
                .HasColumnName("score_pct");

            entity.HasOne(d => d.Result).WithMany(p => p.StyleQuizResultScores)
                .HasForeignKey(d => d.ResultId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_STYLE_QUIZ_RESULT_SCORES_result_id");

            entity.HasOne(d => d.Theme).WithMany(p => p.StyleQuizResultScores)
                .HasForeignKey(d => d.ThemeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_STYLE_QUIZ_RESULT_SCORES_theme_id");
        });

        modelBuilder.Entity<StyleTheme>(entity =>
        {
            entity.HasKey(e => e.ThemeId);

            entity.ToTable("STYLE_THEMES");

            entity.HasIndex(e => e.ThemeCode, "UQ_STYLE_THEMES_theme_code").IsUnique();

            entity.Property(e => e.ThemeId).HasColumnName("theme_id");
            entity.Property(e => e.AccentColor)
                .HasMaxLength(7)
                .HasColumnName("accent_color");
            entity.Property(e => e.CoverImageUrl)
                .HasMaxLength(500)
                .HasColumnName("cover_image_url");
            entity.Property(e => e.Description)
                .HasMaxLength(200)
                .HasColumnName("description");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true, "DF_STYLE_THEMES_is_active")
                .HasColumnName("is_active");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order");
            entity.Property(e => e.ThemeCode)
                .HasMaxLength(40)
                .HasColumnName("theme_code");
            entity.Property(e => e.ThemeName)
                .HasMaxLength(40)
                .HasColumnName("theme_name");
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.ToTable("SUPPLIERS");

            entity.Property(e => e.SupplierId).HasColumnName("supplier_id");
            entity.Property(e => e.Address)
                .HasMaxLength(200)
                .HasColumnName("address");
            entity.Property(e => e.ContactPerson)
                .HasMaxLength(50)
                .HasColumnName("contact_person");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true, "DF_SUPPLIERS_is_active")
                .HasColumnName("is_active");
            entity.Property(e => e.Phone)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("phone");
            entity.Property(e => e.SupplierName)
                .HasMaxLength(100)
                .HasColumnName("supplier_name");
            entity.Property(e => e.Vat)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("VAT");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("USERS");

            entity.HasIndex(e => e.Email, "UQ_USERS_email").IsUnique();

            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.AvatarUrl)
                .HasMaxLength(500)
                .HasColumnName("avatar_url");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_USERS_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.DisplayName)
                .HasMaxLength(50)
                .HasColumnName("display_name");
            entity.Property(e => e.Email)
                .HasMaxLength(254)
                .IsUnicode(false)
                .HasColumnName("email");
            entity.Property(e => e.Gender)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("gender");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .HasColumnName("password_hash");
            entity.Property(e => e.Phone)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("phone");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("ACTIVE", "DF_USERS_status")
                .HasColumnName("status");
        });

        modelBuilder.Entity<UserAddress>(entity =>
        {
            entity.HasKey(e => e.AddressId);

            entity.ToTable("USER_ADDRESSES");

            entity.HasIndex(e => e.UserId, "UX_USER_ADDRESSES_one_default")
                .IsUnique()
                .HasFilter("([is_default]=(1))");

            entity.Property(e => e.AddressId).HasColumnName("address_id");
            entity.Property(e => e.AddressLine)
                .HasMaxLength(200)
                .HasColumnName("address_line");
            entity.Property(e => e.CityDistrict)
                .HasMaxLength(30)
                .HasColumnName("city_district");
            entity.Property(e => e.IsDefault).HasColumnName("is_default");
            entity.Property(e => e.Phone)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("phone");
            entity.Property(e => e.RecipientName)
                .HasMaxLength(80)
                .HasColumnName("recipient_name");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithOne(p => p.UserAddress)
                .HasForeignKey<UserAddress>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_USER_ADDRESSES_user_id");
        });

        modelBuilder.Entity<UserStyleProfile>(entity =>
        {
            entity.HasKey(e => e.ProfileId);

            entity.ToTable("USER_STYLE_PROFILES");

            entity.HasIndex(e => new { e.ProfileId, e.UserId }, "UQ_USER_STYLE_PROFILES_profile_id_user_id").IsUnique();

            entity.HasIndex(e => e.UserId, "UQ_USER_STYLE_PROFILES_user_id").IsUnique();

            entity.Property(e => e.ProfileId).HasColumnName("profile_id");
            entity.Property(e => e.ColdSensitivity).HasColumnName("cold_sensitivity");
            entity.Property(e => e.FitPreference)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("fit_preference");
            entity.Property(e => e.HeightCm)
                .HasColumnType("decimal(4, 1)")
                .HasColumnName("height_cm");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_USER_STYLE_PROFILES_updated_at")
                .HasColumnName("updated_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.WeightKg)
                .HasColumnType("decimal(4, 1)")
                .HasColumnName("weight_kg");

            entity.HasOne(d => d.User).WithOne(p => p.UserStyleProfile)
                .HasForeignKey<UserStyleProfile>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_USER_STYLE_PROFILES_user_id");
        });

        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.ToTable("WAREHOUSES");

            entity.Property(e => e.WarehouseId).HasColumnName("warehouse_id");
            entity.Property(e => e.Location)
                .HasMaxLength(200)
                .HasColumnName("location");
            entity.Property(e => e.WarehouseName)
                .HasMaxLength(50)
                .HasColumnName("warehouse_name");
        });

        modelBuilder.Entity<WeatherForecast>(entity =>
        {
            entity.HasKey(e => e.ForecastId);

            entity.ToTable("WEATHER_FORECASTS");

            entity.HasIndex(e => new { e.Source, e.AreaCode, e.LocalDate, e.ValidFrom, e.FetchedAt }, "IX_WEATHER_FORECASTS_local_period").IsDescending(false, false, false, false, true);

            entity.HasIndex(e => new { e.Source, e.AreaCode, e.ValidFrom, e.FetchedAt }, "UQ_WEATHER_FORECASTS_source_area_code_valid_from_fetched_at").IsUnique();

            entity.Property(e => e.ForecastId).HasColumnName("forecast_id");
            entity.Property(e => e.AirTempC)
                .HasColumnType("decimal(4, 1)")
                .HasColumnName("air_temp_c");
            entity.Property(e => e.ApparentTempC)
                .HasColumnType("decimal(4, 1)")
                .HasColumnName("apparent_temp_c");
            entity.Property(e => e.AreaCode)
                .HasMaxLength(48)
                .IsUnicode(false)
                .HasColumnName("area_code");
            entity.Property(e => e.AreaName)
                .HasMaxLength(80)
                .HasColumnName("area_name");
            entity.Property(e => e.FetchedAt).HasColumnName("fetched_at");
            entity.Property(e => e.LocalDate).HasColumnName("local_date");
            entity.Property(e => e.RainProbability).HasColumnName("rain_probability");
            entity.Property(e => e.Source)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("source");
            entity.Property(e => e.ValidFrom).HasColumnName("valid_from");
            entity.Property(e => e.ValidTo).HasColumnName("valid_to");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
