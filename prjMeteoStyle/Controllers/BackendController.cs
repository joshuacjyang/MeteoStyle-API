using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
using prjMeteoStyle.Data;
using prjMeteoStyle.Models;
using prjMeteoStyle.Dtos;

namespace prjMeteoStyle.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BackendController : ControllerBase
    {
        private readonly MeteoStyleContext _db;
        private readonly IConfiguration _config;
        private readonly IHttpClientFactory _httpClientFactory;

        public BackendController(MeteoStyleContext db, IConfiguration config, IHttpClientFactory httpClientFactory)
        {
            _db = db;
            _config = config;
            _httpClientFactory = httpClientFactory;
        }

        // =========================================================================
        // 0. 總覽儀表板與全域搜尋篩選 (GET: /api/backend/dashboard)
        // =========================================================================
        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard(
            [FromQuery] string? searchKeyword,
            [FromQuery] string? poStatusFilter,
            [FromQuery] bool lowStockOnly = false)
        {
            var productsQuery = _db.Products
                .AsNoTracking()
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .AsQueryable();

            var variantsQuery = _db.ProductVariants
                .AsNoTracking()
                .Include(v => v.Product)
                .AsQueryable();

            var inventoriesQuery = _db.Inventories
                .AsNoTracking()
                .Include(i => i.Variant).ThenInclude(v => v.Product).ThenInclude(p => p.Brand)
                .Include(i => i.Variant).ThenInclude(v => v.Product).ThenInclude(p => p.Category)
                .Include(i => i.Warehouse)
                .AsQueryable();

            var poQuery = _db.PurchaseOrders
                .AsNoTracking()
                .Include(po => po.Supplier)
                .Include(po => po.Warehouse)
                .Include(po => po.Employee)
                .Include(po => po.PurchaseOrderDetails).ThenInclude(d => d.Variant).ThenInclude(v => v.Product)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchKeyword))
            {
                string kw = searchKeyword.Trim();

                productsQuery = productsQuery.Where(p =>
                    p.ProductName.Contains(kw) ||
                    p.Brand.BrandName.Contains(kw) ||
                    p.Category.CategoryName.Contains(kw));

                variantsQuery = variantsQuery.Where(v =>
                    v.Sku.Contains(kw) ||
                    v.Color.Contains(kw) ||
                    v.Size.Contains(kw) ||
                    v.Product.ProductName.Contains(kw));

                inventoriesQuery = inventoriesQuery.Where(i =>
                    i.Variant.Product.ProductName.Contains(kw) ||
                    i.Variant.Sku.Contains(kw) ||
                    i.Variant.Color.Contains(kw) ||
                    i.Variant.Size.Contains(kw) ||
                    i.Warehouse.WarehouseName.Contains(kw));

                poQuery = poQuery.Where(po =>
                    po.PoId.ToString().Contains(kw) ||
                    po.Supplier.SupplierName.Contains(kw) ||
                    po.Warehouse.WarehouseName.Contains(kw));
            }

            if (!string.IsNullOrWhiteSpace(poStatusFilter))
            {
                string filterUpper = poStatusFilter.Trim().ToUpperInvariant();
                if (filterUpper == "COMPLETED" || filterUpper == "RECEIVED")
                {
                    poQuery = poQuery.Where(po => po.Status == "RECEIVED" || po.Status == "COMPLETED");
                }
                else
                {
                    poQuery = poQuery.Where(po => po.Status == filterUpper);
                }
            }

            if (lowStockOnly)
            {
                inventoriesQuery = inventoriesQuery.Where(i => i.StockQuantity <= i.SafetyStock);
            }

            var products = await productsQuery
                .OrderByDescending(p => p.ProductId)
                .Select(p => new
                {
                    p.ProductId,
                    p.BrandId,
                    p.CategoryId,
                    p.ProductName,
                    p.Description,
                    p.BasePrice,
                    p.SalePrice,
                    p.MinTempC,
                    p.MaxTempC,
                    p.IsWaterResistant,
                    p.LayerType,
                    p.Status,
                    p.CreatedAt,
                    brand = new { p.Brand.BrandId, p.Brand.BrandName },
                    category = new { p.Category.CategoryId, p.Category.CategoryName, p.Category.CategoryCode }
                })
                .ToListAsync();

            var variants = await variantsQuery
                .OrderByDescending(v => v.VariantId)
                .Select(v => new
                {
                    v.VariantId,
                    v.ProductId,
                    v.Sku,
                    v.Color,
                    v.Size,
                    v.IsActive,
                    product = new { v.Product.ProductId, v.Product.ProductName, v.Product.BasePrice }
                })
                .ToListAsync();

            var inventories = await inventoriesQuery
                .OrderBy(i => i.StockQuantity)
                .Select(i => new
                {
                    i.InventoryId,
                    i.WarehouseId,
                    i.VariantId,
                    i.StockQuantity,
                    i.SafetyStock,
                    i.LastUpdated,
                    warehouse = new { i.Warehouse.WarehouseId, i.Warehouse.WarehouseName, i.Warehouse.Location },
                    variant = new
                    {
                        i.Variant.VariantId,
                        i.Variant.Sku,
                        i.Variant.Color,
                        i.Variant.Size,
                        product = new
                        {
                            i.Variant.Product.ProductId,
                            i.Variant.Product.ProductName,
                            i.Variant.Product.BasePrice,
                            brand = new { i.Variant.Product.Brand.BrandId, i.Variant.Product.Brand.BrandName },
                            category = new { i.Variant.Product.Category.CategoryId, i.Variant.Product.Category.CategoryName }
                        }
                    }
                })
                .ToListAsync();

            var purchaseOrders = await poQuery
                .OrderByDescending(po => po.OrderDate)
                .Select(po => new
                {
                    po.PoId,
                    po.SupplierId,
                    po.WarehouseId,
                    po.EmployeeId,
                    po.OrderDate,
                    po.TotalAmount,
                    po.Status,
                    isCompleted = po.Status == "RECEIVED" || po.Status == "COMPLETED",
                    supplier = new { po.Supplier.SupplierId, po.Supplier.SupplierName },
                    warehouse = new { po.Warehouse.WarehouseId, po.Warehouse.WarehouseName },
                    employee = new { po.Employee.EmployeeId, po.Employee.EmployeeName },
                    purchaseOrderDetails = po.PurchaseOrderDetails.Select(d => new
                    {
                        d.PoDetailId,
                        d.PoId,
                        d.VariantId,
                        d.Quantity,
                        d.UnitCost,
                        variant = new
                        {
                            d.Variant.VariantId,
                            d.Variant.Sku,
                            d.Variant.Color,
                            d.Variant.Size,
                            product = new { d.Variant.Product.ProductId, d.Variant.Product.ProductName }
                        }
                    }).ToList()
                })
                .ToListAsync();

            var kpis = new
            {
                totalProducts = await _db.Products.CountAsync(),
                totalVariants = await _db.ProductVariants.CountAsync(),
                totalStock = await _db.Inventories.SumAsync(i => (int?)i.StockQuantity) ?? 0,
                warehouseCount = await _db.Warehouses.CountAsync(),
                totalPoAmount = purchaseOrders.Sum(po => po.TotalAmount),
                poCount = purchaseOrders.Count,
                lowStockCount = await _db.Inventories.CountAsync(i => i.StockQuantity <= i.SafetyStock)
            };

            var masters = new
            {
                brands = await _db.Brands.AsNoTracking().OrderBy(b => b.BrandId)
                    .Select(b => new { b.BrandId, b.BrandName, b.Description, b.IsActive }).ToListAsync(),
                categories = await _db.Categories.AsNoTracking().OrderBy(c => c.CategoryId)
                    .Select(c => new { c.CategoryId, c.ParentCategoryId, c.CategoryName, c.SortOrder, c.IsActive, c.CategoryCode }).ToListAsync(),
                suppliers = await _db.Suppliers.AsNoTracking().OrderBy(s => s.SupplierId)
                    .Select(s => new { s.SupplierId, s.SupplierName, s.ContactPerson, s.Phone, s.Address, s.IsActive, s.Vat }).ToListAsync(),
                warehouses = await _db.Warehouses.AsNoTracking().OrderBy(w => w.WarehouseId)
                    .Select(w => new { w.WarehouseId, w.WarehouseName, w.Location }).ToListAsync(),
                employees = await _db.Employees.AsNoTracking().OrderBy(e => e.EmployeeId)
                    .Select(e => new { e.EmployeeId, e.EmployeeName, e.Role }).ToListAsync()
            };

            return Ok(new
            {
                success = true,
                kpis,
                products,
                variants,
                inventories,
                purchaseOrders,
                masters
            });
        }

        // =========================================================================
        // 0-1. 後台總覽 Dashboard 統計資料與 Chart.js 銷售報表 (GET: /api/backend/overview)
        // =========================================================================
        [HttpGet("overview")]
        public async Task<IActionResult> GetOverview([FromQuery] int days = 7)
        {
            if (days != 7 && days != 14 && days != 30) days = 7;

            var memberCount = await _db.Users.CountAsync();
            var productCount = await _db.Products.CountAsync();
            var pendingOrderCount = await _db.Orders
                .CountAsync(o => o.Status == "PENDING" || o.Status == "PROCESSING" || o.Status == "待處理" || o.Status == "處理中");

            var totalRevenue = await _db.Orders
                .Where(o => o.Status != "CANCELLED" && o.Status != "已取消")
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;

            var recentOrders = await _db.Orders
                .AsNoTracking()
                .OrderByDescending(o => o.OrderId)
                .Take(5)
                .Select(o => new
                {
                    o.OrderId,
                    orderNo = $"ORD-{o.OrderId:D6}",
                    orderDate = o.CreatedAt,
                    memberName = $"會員 #{o.UserId}",
                    totalAmount = o.TotalAmount,
                    status = o.Status
                })
                .ToListAsync();

            var topSales = await (
                from oi in _db.OrderItems.AsNoTracking()
                join v in _db.ProductVariants.AsNoTracking() on oi.VariantId equals v.VariantId
                join p in _db.Products.AsNoTracking() on v.ProductId equals p.ProductId
                group oi by new { p.ProductId, p.ProductName } into g
                orderby g.Sum(x => x.Quantity) descending
                select new
                {
                    productId = g.Key.ProductId,
                    productName = g.Key.ProductName,
                    soldQty = g.Sum(x => x.Quantity)
                })
                .Take(3)
                .ToListAsync();

            if (topSales.Count == 0)
            {
                topSales = await _db.Products
                    .AsNoTracking()
                    .OrderByDescending(p => p.ProductId)
                    .Take(3)
                    .Select(p => new
                    {
                        productId = p.ProductId,
                        productName = p.ProductName,
                        soldQty = 0
                    })
                    .ToListAsync();
            }

            var topPosts = await _db.OutfitPosts
                .AsNoTracking()
                .Where(p => p.DeletedAt == null)
                .OrderByDescending(p => p.LikeCount)
                .ThenByDescending(p => p.OutfitId)
                .Take(3)
                .Select(p => new
                {
                    postId = p.OutfitId,
                    title = string.IsNullOrWhiteSpace(p.Title) ? $"穿搭貼文 #{p.OutfitId}" : p.Title,
                    likeCount = p.LikeCount,
                    commentCount = 0
                })
                .ToListAsync();

            var startDate = DateTime.Today.AddDays(-(days - 1));
            var validOrders = await _db.Orders
                .AsNoTracking()
                .Where(o => o.CreatedAt >= startDate && o.Status != "CANCELLED" && o.Status != "已取消")
                .Select(o => new { o.CreatedAt, o.TotalAmount })
                .ToListAsync();

            var ordersByDate = validOrders
                .GroupBy(o => o.CreatedAt.Date)
                .ToDictionary(
                    g => g.Key,
                    g => new
                    {
                        amount = g.Sum(x => x.TotalAmount),
                        count = g.Count()
                    });

            var dailySalesTrend = Enumerable.Range(0, days)
                .Select(offset =>
                {
                    var d = startDate.AddDays(offset);
                    ordersByDate.TryGetValue(d, out var stat);
                    return new
                    {
                        date = d.ToString("MM/dd"),
                        salesAmount = stat?.amount ?? 0m,
                        orderCount = stat?.count ?? 0
                    };
                })
                .ToList();

            var categorySales = await (
                from oi in _db.OrderItems.AsNoTracking()
                join v in _db.ProductVariants.AsNoTracking() on oi.VariantId equals v.VariantId
                join p in _db.Products.AsNoTracking() on v.ProductId equals p.ProductId
                join c in _db.Categories.AsNoTracking() on p.CategoryId equals c.CategoryId
                group oi by c.CategoryName into g
                orderby g.Sum(x => x.Quantity * x.UnitPrice) descending
                select new
                {
                    categoryName = g.Key,
                    amount = g.Sum(x => x.Quantity * x.UnitPrice),
                    qty = g.Sum(x => x.Quantity)
                })
                .ToListAsync();

            if (categorySales.Count == 0)
            {
                categorySales = await (
                    from p in _db.Products.AsNoTracking()
                    join c in _db.Categories.AsNoTracking() on p.CategoryId equals c.CategoryId
                    group p by c.CategoryName into g
                    orderby g.Count() descending
                    select new
                    {
                        categoryName = g.Key,
                        amount = g.Sum(x => x.BasePrice),
                        qty = g.Count()
                    })
                    .ToListAsync();
            }

            return Ok(new
            {
                success = true,
                stats = new
                {
                    memberCount,
                    productCount,
                    pendingOrderCount,
                    totalRevenue
                },
                recentOrders,
                topProducts = topSales,
                topPosts,
                dailySalesTrend,
                categorySales
            });
        }

        // =========================================================================
        // 0-2. 會員管理 CRUD (USERS 資料表串接)
        // =========================================================================
        [HttpGet("members")]
        public async Task<IActionResult> GetMembers()
        {
            var rawUsers = await _db.Users
                .AsNoTracking()
                .OrderBy(u => u.UserId)
                .ToListAsync();

            var list = rawUsers.Select(u =>
            {
                var name = GetEntityPropStr(u, "FullName", "Name", "DisplayName", "Username", "Account");
                if (string.IsNullOrWhiteSpace(name)) name = $"會員 #{u.UserId}";

                var email = GetEntityPropStr(u, "Email", "Mail");
                var phone = GetEntityPropStr(u, "Phone", "PhoneNumber", "Mobile");
                var createdAt = GetEntityPropValue(u, "CreatedAt", "RegisterDate", "CreatedDate") ?? DateTime.Now;

                bool isActive = true;
                var activeVal = GetEntityPropValue(u, "IsActive", "Active");
                if (activeVal is bool b)
                {
                    isActive = b;
                }
                else
                {
                    var statusStr = GetEntityPropStr(u, "Status").ToUpperInvariant();
                    if (statusStr == "INACTIVE" || statusStr == "DISABLED" || statusStr == "SUSPENDED" || statusStr == "0" || statusStr == "停用")
                        isActive = false;
                }

                return new
                {
                    userId = u.UserId,
                    memberCode = $"U{u.UserId:D10}",
                    name,
                    email,
                    phone,
                    createdAt,
                    isActive,
                    statusLabel = isActive ? "啟用" : "停用"
                };
            }).ToList();

            return Ok(new { success = true, members = list });
        }

        [HttpPost("members")]
        public async Task<IActionResult> CreateMember([FromBody] System.Text.Json.JsonElement rawBody)
        {
            var body = UnwrapJsonBody(rawBody);
            string name = GetJsonStr(body, "name", "Name", "fullName", "FullName", "username", "Username");
            string email = GetJsonStr(body, "email", "Email");
            string phone = GetJsonStr(body, "phone", "Phone", "phoneNumber", "PhoneNumber");
            bool isActive = true;
            if (body.ValueKind == System.Text.Json.JsonValueKind.Object && body.TryGetProperty("isActive", out var actProp))
            {
                isActive = actProp.ValueKind != System.Text.Json.JsonValueKind.False;
            }

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email))
                return BadRequest(new { success = false, message = "會員姓名與 Email 不可為空" });

            try
            {
                var user = new User();
                SetEntityPropIfExists(user, name, "FullName", "Name", "DisplayName", "Username", "Account");
                SetEntityPropIfExists(user, email, "Email", "Mail");
                SetEntityPropIfExists(user, phone, "Phone", "PhoneNumber", "Mobile");
                SetEntityPropIfExists(user, "DEFAULT_HASH_123456", "PasswordHash", "Password");
                SetEntityPropIfExists(user, DateTime.Now, "CreatedAt", "UpdatedAt", "RegisterDate");
                SetEntityPropIfExists(user, isActive, "IsActive", "Active");
                SetEntityPropIfExists(user, isActive ? "ACTIVE" : "INACTIVE", "Status");

                _db.Users.Add(user);
                await _db.SaveChangesAsync();
                return Ok(new { success = true, userId = user.UserId, message = $"會員「{name}」新增成功！" });
            }
            catch (Exception ex)
            {
                var realError = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, new { success = false, message = $"新增會員失敗：{realError}" });
            }
        }

        [HttpPut("members/{id}")]
        public async Task<IActionResult> UpdateMember(long id, [FromBody] System.Text.Json.JsonElement rawBody)
        {
            var body = UnwrapJsonBody(rawBody);
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound(new { success = false, message = "找不到該會員資料" });

            try
            {
                if (TryGetJsonStr(body, out var name, "name", "Name", "fullName", "FullName", "username", "Username") && !string.IsNullOrWhiteSpace(name))
                    SetEntityPropIfExists(user, name, "FullName", "Name", "DisplayName", "Username", "Account");

                if (TryGetJsonStr(body, out var email, "email", "Email") && !string.IsNullOrWhiteSpace(email))
                    SetEntityPropIfExists(user, email, "Email", "Mail");

                if (TryGetJsonStr(body, out var phone, "phone", "Phone", "phoneNumber", "PhoneNumber"))
                    SetEntityPropIfExists(user, phone, "Phone", "PhoneNumber", "Mobile");

                if (body.ValueKind == System.Text.Json.JsonValueKind.Object && body.TryGetProperty("isActive", out var actProp))
                {
                    bool isActive = actProp.ValueKind == System.Text.Json.JsonValueKind.True;
                    SetEntityPropIfExists(user, isActive, "IsActive", "Active");
                    SetEntityPropIfExists(user, isActive ? "ACTIVE" : "INACTIVE", "Status");
                }

                SetEntityPropIfExists(user, DateTime.Now, "UpdatedAt");
                await _db.SaveChangesAsync();
                return Ok(new { success = true, message = "會員資料已更新！" });
            }
            catch (Exception ex)
            {
                var realError = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, new { success = false, message = $"更新失敗：{realError}" });
            }
        }

        [HttpDelete("members/{id}")]
        public async Task<IActionResult> DeleteMember(long id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound(new { success = false, message = "找不到該會員" });

            try
            {
                _db.Users.Remove(user);
                await _db.SaveChangesAsync();
                return Ok(new { success = true, message = "會員已從資料庫刪除" });
            }
            catch (Exception ex)
            {
                var realError = ex.InnerException?.Message ?? ex.Message;
                return BadRequest(new { success = false, message = $"無法刪除（該會員可能已有訂單或貼文關聯，建議改用狀態切換為「停用」）：{realError}" });
            }
        }

        // =========================================================================
        // 0-3. 社群管理 CRUD (OUTFIT_POSTS / OUTFIT_IMAGES / OUTFIT_REPORTS / STYLE_THEMES)
        // =========================================================================
        [HttpGet("community")]
        public async Task<IActionResult> GetCommunityData()
        {
            var rawPosts = await _db.OutfitPosts
                .AsNoTracking()
                .OrderByDescending(p => p.OutfitId)
                .ToListAsync();

            var rawImages = await _db.OutfitImages
                .AsNoTracking()
                .ToListAsync();

            var rawThemes = GetStyleThemeEntities();

            var rawUsers = await _db.Users
                .AsNoTracking()
                .ToListAsync();

            var rawReports = await _db.OutfitReports
                .AsNoTracking()
                .ToListAsync();

            var userMap = rawUsers.ToDictionary(
                u => u.UserId,
                u =>
                {
                    var n = GetEntityPropStr(u, "FullName", "Name", "DisplayName", "Username", "Account");
                    return string.IsNullOrWhiteSpace(n) ? $"會員 #{u.UserId}" : n;
                });

            var themeMap = rawThemes.ToDictionary(
                t => Convert.ToInt64(GetEntityPropValue(t, "ThemeId", "StyleThemeId", "Id") ?? 0),
                t => GetEntityPropStr(t, "ThemeName", "Name", "Title"));

            var imageMap = rawImages
                .GroupBy(img => Convert.ToInt64(GetEntityPropValue(img, "OutfitId") ?? 0))
                .ToDictionary(
                    g => g.Key,
                    g => GetEntityPropStr(g.First(), "ImageUrl", "Url", "FilePath"));

            var posts = rawPosts.Select(p =>
            {
                string srcUpper = (p.SourceType ?? "MEMBER").ToUpperInvariant();
                bool isOfficial = srcUpper == "OFFICIAL" || srcUpper == "ADMIN" || p.AuthorUserId == null || p.AuthorUserId == 0;

                string authorName = isOfficial
                    ? $"官方管理員 #{p.AuthorAdminId ?? 1}"
                    : (p.AuthorUserId.HasValue && userMap.TryGetValue(p.AuthorUserId.Value, out var uName)
                        ? uName
                        : $"會員 #{p.AuthorUserId ?? 0}");

                string themeName = themeMap.TryGetValue(p.ThemeId, out var tName) && !string.IsNullOrWhiteSpace(tName)
                    ? tName
                    : $"風格 #{p.ThemeId}";

                imageMap.TryGetValue(p.OutfitId, out var coverUrl);

                return new
                {
                    outfitId = p.OutfitId,
                    postCode = $"POST-{p.OutfitId:D5}",
                    sourceType = isOfficial ? "OFFICIAL" : "USER",
                    authorName,
                    title = p.Title ?? string.Empty,
                    description = p.Description ?? string.Empty,
                    themeId = p.ThemeId,
                    themeName,
                    occasion = p.Occasion ?? string.Empty,
                    showBodyInfo = p.ShowBodyInfo,
                    posterHeightCm = p.PosterHeightCm,
                    posterWeightKg = p.PosterWeightKg,
                    status = (p.Status ?? "PENDING").ToUpperInvariant(),
                    rejectReason = p.RejectReason ?? string.Empty,
                    likeCount = p.LikeCount,
                    createdAt = p.CreatedAt,
                    submittedAt = p.SubmittedAt,
                    publishedAt = p.PublishedAt,
                    deletedAt = p.DeletedAt,
                    isDeleted = p.DeletedAt != null,
                    coverUrl = coverUrl ?? string.Empty
                };
            }).ToList();

            var postTitleMap = posts.ToDictionary(x => x.outfitId, x => x.title);

            var reports = rawReports.Select((r, idx) =>
            {
                long reportId = Convert.ToInt64(GetEntityPropValue(r, "ReportId") ?? (idx + 1));
                long outfitId = Convert.ToInt64(GetEntityPropValue(r, "OutfitId") ?? 0);
                long reporterId = Convert.ToInt64(GetEntityPropValue(r, "ReporterUserId", "UserId") ?? 0);
                string reason = GetEntityPropStr(r, "Reason", "ReportReason", "Description");
                string rStatus = GetEntityPropStr(r, "Status").ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(rStatus)) rStatus = "PENDING";
                var created = GetEntityPropValue(r, "CreatedAt") ?? DateTime.Now;

                return new
                {
                    reportId,
                    outfitId,
                    postCode = outfitId > 0 ? $"POST-{outfitId:D5}" : "-",
                    postTitle = postTitleMap.TryGetValue(outfitId, out var pt) ? pt : $"貼文 #{outfitId}",
                    reporterName = userMap.TryGetValue(reporterId, out var rn) ? rn : $"會員 #{reporterId}",
                    reason = string.IsNullOrWhiteSpace(reason) ? "不當內容檢舉" : reason,
                    status = rStatus,
                    createdAt = created
                };
            }).OrderByDescending(x => x.reportId).ToList();

            var themes = rawThemes.Select(t =>
            {
                long tid = Convert.ToInt64(GetEntityPropValue(t, "ThemeId", "StyleThemeId", "Id") ?? 0);
                string tname = GetEntityPropStr(t, "ThemeName", "Name", "Title");
                string tdesc = GetEntityPropStr(t, "Description");
                bool active = GetEntityPropValue(t, "IsActive") is bool b ? b : true;
                int postCount = posts.Count(p => p.themeId == tid && !p.isDeleted);

                return new
                {
                    themeId = tid,
                    themeName = tname,
                    description = tdesc,
                    isActive = active,
                    postCount
                };
            }).ToList();

            return Ok(new
            {
                success = true,
                posts,
                reports,
                themes
            });
        }

        [HttpPost("community/posts")]
        public async Task<IActionResult> CreateOfficialPost(
            [FromForm] string? title,
            [FromForm] long themeId,
            [FromForm] string? occasion,
            [FromForm] string? description,
            [FromForm] string? coverUrl,
            IFormFile? imageFile)
        {
            if (string.IsNullOrWhiteSpace(title))
                return BadRequest(new { success = false, message = "穿搭標題不可為空" });

            long validThemeId = themeId;
            if (validThemeId <= 0)
            {
                var firstTheme = GetStyleThemeEntities().FirstOrDefault();
                if (firstTheme != null)
                    validThemeId = Convert.ToInt64(GetEntityPropValue(firstTheme, "ThemeId", "StyleThemeId", "Id") ?? 1);
            }

            if (validThemeId <= 0)
                return BadRequest(new { success = false, message = "請先建立至少一個風格主題" });

            long validAdminId = 1;
            var firstAdmin = await _db.Admins.AsNoTracking().FirstOrDefaultAsync();
            if (firstAdmin != null)
                validAdminId = Convert.ToInt64(GetEntityPropValue(firstAdmin, "AdminId") ?? 1);

            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                string? savedImageUrl = string.IsNullOrWhiteSpace(coverUrl) ? null : coverUrl.Trim();
                var uploadFile = imageFile ?? Request.Form.Files.FirstOrDefault();

                if (uploadFile != null && uploadFile.Length > 0)
                {
                    string ext = Path.GetExtension(uploadFile.FileName).ToLowerInvariant();
                    var allowedExts = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
                    if (!allowedExts.Contains(ext))
                        return BadRequest(new { success = false, message = "僅支援 jpg、png、webp 或 gif 格式的圖片" });

                    string webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                    string uploadFolder = Path.Combine(webRoot, "images", "outfits");
                    if (!Directory.Exists(uploadFolder))
                        Directory.CreateDirectory(uploadFolder);

                    string fileName = $"outfit_{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid():N}{ext}";
                    string fullPath = Path.Combine(uploadFolder, fileName);

                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await uploadFile.CopyToAsync(stream);
                    }

                    savedImageUrl = $"/images/outfits/{fileName}";
                }

                string dbOfficialSourceType = await _db.OutfitPosts
                    .AsNoTracking()
                    .Where(p => p.AuthorAdminId != null || p.AuthorUserId == null || p.AuthorUserId == 0)
                    .Select(p => p.SourceType)
                    .FirstOrDefaultAsync() ?? "OFFICIAL";

                var existingOccasions = await _db.OutfitPosts
                    .AsNoTracking()
                    .Where(p => p.Occasion != null && p.Occasion != "")
                    .Select(p => p.Occasion!)
                    .Distinct()
                    .ToListAsync();

                string mappedOccasion = (occasion ?? "").Trim() switch
                {
                    "日常" => "CASUAL",
                    "通勤" => "COMMUTE",
                    "戶外" => "OUTDOOR",
                    "約會" => "DATE",
                    _ => (occasion ?? "").Trim().ToUpperInvariant()
                };

                string? finalOccasion = null;
                if (existingOccasions.Count > 0)
                {
                    finalOccasion = existingOccasions.FirstOrDefault(x => x.Equals(mappedOccasion, StringComparison.OrdinalIgnoreCase))
                                 ?? existingOccasions.FirstOrDefault();
                }

                var post = new OutfitPost
                {
                    SourceType = dbOfficialSourceType,
                    AuthorAdminId = validAdminId,
                    Title = title.Trim(),
                    Description = string.IsNullOrWhiteSpace(description) ? "官方精選氣候穿搭示範" : description.Trim(),
                    ThemeId = validThemeId,
                    Occasion = finalOccasion,
                    ShowBodyInfo = false,
                    Status = "PUBLISHED",
                    LikeCount = 0,
                    CreatedAt = DateTime.Now,
                    SubmittedAt = DateTime.Now,
                    PublishedAt = DateTime.Now
                };

                _db.OutfitPosts.Add(post);
                await _db.SaveChangesAsync();

                if (!string.IsNullOrWhiteSpace(savedImageUrl))
                {
                    var img = new OutfitImage();
                    SetEntityPropIfExists(img, post.OutfitId, "OutfitId");
                    SetEntityPropIfExists(img, savedImageUrl, "ImageUrl", "Url", "FilePath");
                    SetEntityPropIfExists(img, 1, "SortOrder", "DisplayOrder");
                    SetEntityPropIfExists(img, true, "IsCover", "IsMain");
                    _db.OutfitImages.Add(img);
                    await _db.SaveChangesAsync();
                }

                await tx.CommitAsync();
                return Ok(new
                {
                    success = true,
                    outfitId = post.OutfitId,
                    imageUrl = savedImageUrl,
                    message = $"官方穿搭「{post.Title}」已發布！" + (savedImageUrl != null ? "（封面圖片已儲存至 wwwroot/images/outfits）" : "")
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                var realError = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, new { success = false, message = $"新增官方穿搭失敗：{realError}" });
            }
        }

        [HttpPut("community/posts/{id}/status")]
        public async Task<IActionResult> UpdateCommunityPostStatus(long id, [FromBody] System.Text.Json.JsonElement rawBody)
        {
            var body = UnwrapJsonBody(rawBody);
            var post = await _db.OutfitPosts.FindAsync(id);
            if (post == null) return NotFound(new { success = false, message = "找不到該篇穿搭貼文" });

            string newStatus = GetJsonStr(body, "status", "Status").Trim().ToUpperInvariant();
            string rejectReason = GetJsonStr(body, "rejectReason", "RejectReason");

            long adminId = 1;
            var firstAdmin = await _db.Admins.AsNoTracking().FirstOrDefaultAsync();
            if (firstAdmin != null)
                adminId = Convert.ToInt64(GetEntityPropValue(firstAdmin, "AdminId") ?? 1);

            if (newStatus == "APPROVED" || newStatus == "PUBLISHED")
            {
                post.Status = "PUBLISHED";
                post.PublishedAt = DateTime.Now;
                post.ReviewedByAdminId = adminId;
                post.ReviewedAt = DateTime.Now;
                post.RejectReason = null;
            }
            else if (newStatus == "REJECTED")
            {
                post.Status = "REJECTED";
                post.ReviewedByAdminId = adminId;
                post.ReviewedAt = DateTime.Now;
                post.RejectReason = string.IsNullOrWhiteSpace(rejectReason) ? "未符合社群穿搭規範" : rejectReason;
            }
            else if (newStatus == "RESTORE")
            {
                post.DeletedAt = null;
                post.DeletedByAdminId = null;
            }
            else if (!string.IsNullOrWhiteSpace(newStatus))
            {
                post.Status = newStatus;
            }

            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = $"貼文 #{post.OutfitId} 狀態已更新！" });
        }

        [HttpDelete("community/posts/{id}")]
        public async Task<IActionResult> DeleteCommunityPost(long id)
        {
            var post = await _db.OutfitPosts.FindAsync(id);
            if (post == null) return NotFound(new { success = false, message = "找不到該篇穿搭貼文" });

            long adminId = 1;
            var firstAdmin = await _db.Admins.AsNoTracking().FirstOrDefaultAsync();
            if (firstAdmin != null)
                adminId = Convert.ToInt64(GetEntityPropValue(firstAdmin, "AdminId") ?? 1);

            post.DeletedAt = DateTime.Now;
            post.DeletedByAdminId = adminId;
            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = $"貼文 #{post.OutfitId} 已移至已刪除" });
        }

        [HttpPut("community/reports/{id}")]
        public async Task<IActionResult> ResolveCommunityReport(long id, [FromBody] System.Text.Json.JsonElement rawBody)
        {
            var body = UnwrapJsonBody(rawBody);
            var report = await _db.OutfitReports.FindAsync(id);
            if (report == null) return NotFound(new { success = false, message = "找不到該筆檢舉紀錄" });

            string status = GetJsonStr(body, "status", "Status").ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(status)) status = "RESOLVED";

            SetEntityPropIfExists(report, status, "Status");
            SetEntityPropIfExists(report, DateTime.Now, "ReviewedAt", "ResolvedAt", "UpdatedAt");
            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = "檢舉案件已處理完成" });
        }

        [HttpPost("community/themes")]
        public async Task<IActionResult> CreateStyleTheme([FromBody] System.Text.Json.JsonElement rawBody)
        {
            var body = UnwrapJsonBody(rawBody);
            string themeName = GetJsonStr(body, "themeName", "ThemeName", "name", "Name");
            string desc = GetJsonStr(body, "description", "Description");

            if (string.IsNullOrWhiteSpace(themeName))
                return BadRequest(new { success = false, message = "風格主題名稱不可為空" });

            var themeEntityType = _db.Model.GetEntityTypes()
                .FirstOrDefault(et => et.ClrType.Name.Contains("Theme", StringComparison.OrdinalIgnoreCase));

            if (themeEntityType == null)
                return BadRequest(new { success = false, message = "找不到風格主題資料表實體" });

            var themeInstance = Activator.CreateInstance(themeEntityType.ClrType);
            if (themeInstance == null)
                return StatusCode(500, new { success = false, message = "無法建立風格主題實體" });

            SetEntityPropIfExists(themeInstance, themeName.Trim(), "ThemeName", "Name", "Title");
            SetEntityPropIfExists(themeInstance, desc.Trim(), "Description");
            SetEntityPropIfExists(themeInstance, true, "IsActive");

            _db.Add(themeInstance);
            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = $"風格主題「{themeName}」已新增！" });
        }

        // =========================================================================
        // 1. Tab 1：紙本規格單 AI 掃描辨識 - GroqCloud (動態偵測可用視覺模型) + OpenRouter 免費備援
        // =========================================================================
        [HttpPost("ocr-scan")]
        public async Task<IActionResult> ScanProductSpecSheet()
        {
            var file = Request.Form.Files.FirstOrDefault();
            if (file == null || file.Length == 0)
                return BadRequest(new { success = false, message = "請選擇要掃描的紙本規格單圖片" });

            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            string base64Image = Convert.ToBase64String(ms.ToArray());
            string mimeType = string.IsNullOrWhiteSpace(file.ContentType) ? "image/jpeg" : file.ContentType;
            string dataUrl = $"data:{mimeType};base64,{base64Image}";

            string legacyKey = SanitizeApiKey(_config["AiVisionApiKey"]);
            string groqKey = SanitizeApiKey(_config["GroqApiKey"]);
            if (string.IsNullOrWhiteSpace(groqKey) && legacyKey.StartsWith("gsk_", StringComparison.OrdinalIgnoreCase))
                groqKey = legacyKey;

            string openRouterKey = SanitizeApiKey(_config["OpenRouterApiKey"]);
            if (string.IsNullOrWhiteSpace(openRouterKey) && legacyKey.StartsWith("sk-or-", StringComparison.OrdinalIgnoreCase))
                openRouterKey = legacyKey;

            if (string.IsNullOrWhiteSpace(groqKey) && string.IsNullOrWhiteSpace(openRouterKey))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "尚未設定 GroqApiKey 或 OpenRouterApiKey，請檢查 secrets.json"
                });
            }

            var promptText = """
                你是一個服飾進貨規格單 OCR 解析助手。請辨識圖片中的商品規格表，並嚴格只輸出合法的純 JSON 物件（不要包含 Markdown 標記或任何解釋文字）。
                注意：variants 陣列中每一筆的 skuCode 必須唯一不可重複，若原表格只有商品編號與尺寸，請組合成「商品編號-尺寸」（例如 MS-001-S、MS-001-M）。
                {
                  "brandName": "品牌名稱",
                  "categoryName": "分類名稱",
                  "productName": "商品名稱",
                  "basePrice": 0,
                  "salePrice": null,
                  "minTempC": 10,
                  "maxTempC": 25,
                  "layerType": "穿搭層次（內搭/中層/外層）",
                  "isWaterResistant": false,
                  "description": "材質與商品描述",
                  "variants": [
                    {
                      "skuCode": "貨號-尺寸",
                      "color": "顏色",
                      "size": "尺寸",
                      "initialStock": 10,
                      "safetyStock": 5
                    }
                  ]
                }
                """;

            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(85);

            var errorLogs = new List<string>();

            // ---------------------------------------------------------------------
            // 第一層（主引擎）：GroqCloud（自動查詢目前金鑰有權限的視覺模型）
            // ---------------------------------------------------------------------
            if (!string.IsNullOrWhiteSpace(groqKey))
            {
                try
                {
                    var availableGroqModels = new List<string>();
                    using (var listCts = new CancellationTokenSource(TimeSpan.FromSeconds(8)))
                    using (var listReq = new HttpRequestMessage(HttpMethod.Get, "https://api.groq.com/openai/v1/models"))
                    {
                        listReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", groqKey);
                        using var listRes = await client.SendAsync(listReq, listCts.Token);
                        if (listRes.IsSuccessStatusCode)
                        {
                            var listJson = await listRes.Content.ReadAsStringAsync(listCts.Token);
                            using var doc = JsonDocument.Parse(listJson);
                            if (doc.RootElement.TryGetProperty("data", out var dataArr) && dataArr.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var m in dataArr.EnumerateArray())
                                {
                                    var id = GetJsonStr(m, "id");
                                    if (!string.IsNullOrWhiteSpace(id) &&
                                        (id.Contains("llama-4", StringComparison.OrdinalIgnoreCase) ||
                                         id.Contains("vision", StringComparison.OrdinalIgnoreCase) ||
                                         id.Contains("-vl", StringComparison.OrdinalIgnoreCase) ||
                                         id.Contains("qwen", StringComparison.OrdinalIgnoreCase)))
                                    {
                                        availableGroqModels.Add(id);
                                    }
                                }
                            }
                        }
                    }

                    if (availableGroqModels.Count == 0)
                    {
                        availableGroqModels.AddRange(new[]
                        {
                            "meta-llama/llama-4-scout-17b-16e-instruct",
                            "meta-llama/llama-4-maverick-17b-128e-instruct"
                        });
                    }

                    var groqUri = new Uri("https://api.groq.com/openai/v1/chat/completions");
                    foreach (var modelId in availableGroqModels)
                    {
                        try
                        {
                            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(18));
                            var groqReqBody = new
                            {
                                model = modelId,
                                temperature = 0.1,
                                response_format = new { type = "json_object" },
                                messages = new object[]
                                {
                                    new
                                    {
                                        role = "user",
                                        content = new object[]
                                        {
                                            new { type = "text", text = promptText },
                                            new { type = "image_url", image_url = new { url = dataUrl } }
                                        }
                                    }
                                }
                            };

                            using var groqReq = new HttpRequestMessage(HttpMethod.Post, groqUri)
                            {
                                Content = new StringContent(JsonSerializer.Serialize(groqReqBody), Encoding.UTF8, "application/json")
                            };
                            groqReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", groqKey);

                            using var groqRes = await client.SendAsync(groqReq, cts.Token);
                            string groqResStr = await groqRes.Content.ReadAsStringAsync(cts.Token);

                            if (groqRes.IsSuccessStatusCode)
                            {
                                var parsed = ExtractJsonObjectFromChatResponse(groqResStr);
                                if (parsed != null)
                                {
                                    return Ok(new
                                    {
                                        success = true,
                                        provider = $"GroqCloud ({modelId})",
                                        data = parsed
                                    });
                                }
                            }
                            errorLogs.Add($"Groq [{modelId}] ({groqRes.StatusCode})");
                        }
                        catch (OperationCanceledException)
                        {
                            errorLogs.Add($"Groq [{modelId}] 逾時 (18s)");
                        }
                    }
                }
                catch (Exception ex)
                {
                    errorLogs.Add($"Groq 例外: {ex.Message}");
                }
            }

            // ---------------------------------------------------------------------
            // 第二層（備援引擎）：OpenRouter (:free 免費視覺模型自動輪詢)
            // ---------------------------------------------------------------------
            if (!string.IsNullOrWhiteSpace(openRouterKey))
            {
                var orUri = new Uri("https://openrouter.ai/api/v1/chat/completions");
                var freeVisionModels = new[]
                {
                    "google/gemma-3-27b-it:free",
                    "qwen/qwen2.5-vl-72b-instruct:free",
                    "meta-llama/llama-4-scout:free",
                    "openrouter/free"
                };

                foreach (var modelName in freeVisionModels)
                {
                    try
                    {
                        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                        var orReqBody = new
                        {
                            model = modelName,
                            temperature = 0.1,
                            messages = new object[]
                            {
                                new
                                {
                                    role = "user",
                                    content = new object[]
                                    {
                                        new { type = "text", text = promptText },
                                        new { type = "image_url", image_url = new { url = dataUrl } }
                                    }
                                }
                            }
                        };

                        using var orReq = new HttpRequestMessage(HttpMethod.Post, orUri)
                        {
                            Content = new StringContent(JsonSerializer.Serialize(orReqBody), Encoding.UTF8, "application/json")
                        };
                        orReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", openRouterKey);
                        orReq.Headers.Add("HTTP-Referer", "http://localhost:5183");
                        orReq.Headers.Add("X-Title", "MeteoStyle Admin");
                        orReq.Headers.Accept.ParseAdd("application/json");

                        using var orRes = await client.SendAsync(orReq, cts.Token);
                        string orResStr = await orRes.Content.ReadAsStringAsync(cts.Token);

                        if (orRes.IsSuccessStatusCode)
                        {
                            var parsed = ExtractJsonObjectFromChatResponse(orResStr);
                            if (parsed != null)
                            {
                                return Ok(new
                                {
                                    success = true,
                                    provider = $"OpenRouter Fallback ({modelName})",
                                    data = parsed
                                });
                            }
                        }

                        errorLogs.Add($"OpenRouter [{modelName}] ({orRes.StatusCode})");

                        if (orRes.StatusCode == System.Net.HttpStatusCode.Unauthorized ||
                            orRes.StatusCode == System.Net.HttpStatusCode.PaymentRequired)
                            break;
                    }
                    catch (OperationCanceledException)
                    {
                        errorLogs.Add($"OpenRouter [{modelName}] 逾時 (15s)");
                    }
                    catch (Exception ex)
                    {
                        errorLogs.Add($"OpenRouter [{modelName}] 例外: {ex.Message}");
                    }
                }
            }

            return StatusCode(502, new
            {
                success = false,
                message = $"視覺辨識失敗（請確認 Groq 專案已開啟 Llama 4 模型權限，或於 secrets.json 填入有效的 OpenRouterApiKey）：{string.Join(" | ", errorLogs)}"
            });
        }

        // =========================================================================
        // 2. Tab 1：建立商品主檔 (SPU) + 規格 (SKU) 與商品照片實體存檔 (POST: /api/backend/products)
        // =========================================================================
        [HttpPost("products")]
        public async Task<IActionResult> CreateProduct([FromForm] CreateProductWithVariantsDto dto, IFormFile? imageFile)
        {
            if (string.IsNullOrWhiteSpace(dto.ProductName))
                return BadRequest(new { success = false, message = "商品名稱不可為空" });

            long validBrandId = await _db.Brands.AnyAsync(b => b.BrandId == dto.BrandId)
                ? dto.BrandId
                : await _db.Brands.Select(b => b.BrandId).FirstOrDefaultAsync();

            long validCategoryId = await _db.Categories.AnyAsync(c => c.CategoryId == dto.CategoryId)
                ? dto.CategoryId
                : await _db.Categories.Select(c => c.CategoryId).FirstOrDefaultAsync();

            if (validBrandId == 0 || validCategoryId == 0)
                return BadRequest(new { success = false, message = "請先在「3. 基礎資料管理」建立至少一筆品牌與分類資料" });

            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                string? savedImageUrl = null;
                var uploadFile = imageFile ?? Request.Form.Files.FirstOrDefault();
                if (uploadFile != null && uploadFile.Length > 0)
                {
                    string ext = Path.GetExtension(uploadFile.FileName).ToLowerInvariant();
                    var allowedExts = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
                    if (!allowedExts.Contains(ext))
                        return BadRequest(new { success = false, message = "僅支援 jpg、png、webp 或 gif 格式的商品照片" });

                    string uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                    if (!Directory.Exists(uploadFolder))
                        Directory.CreateDirectory(uploadFolder);

                    string fileName = $"prod_{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid():N}{ext}";
                    string fullPath = Path.Combine(uploadFolder, fileName);

                    using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await uploadFile.CopyToAsync(stream);
                    }

                    savedImageUrl = $"/images/products/{fileName}";
                }

                string rawLayer = !string.IsNullOrWhiteSpace(dto.LayerType)
                    ? dto.LayerType
                    : (Request.Form["layerLevel"].FirstOrDefault() ?? "MID");

                var product = new Product
                {
                    ProductName = dto.ProductName.Trim(),
                    BrandId = validBrandId,
                    CategoryId = validCategoryId,
                    BasePrice = dto.BasePrice,
                    SalePrice = dto.SalePrice,
                    MinTempC = dto.MinTempC,
                    MaxTempC = dto.MaxTempC,
                    IsWaterResistant = dto.IsWaterResistant,
                    LayerType = NormalizeLayerType(rawLayer),
                    Description = dto.Description,
                    Status = string.IsNullOrWhiteSpace(dto.Status) ? "ON_SALE" : dto.Status.Trim(),
                    CreatedAt = DateTime.Now
                };

                _db.Products.Add(product);
                await _db.SaveChangesAsync();

                long targetWarehouseId = dto.InitialWarehouseId
                    ?? await _db.Warehouses.Select(w => w.WarehouseId).FirstOrDefaultAsync();

                if (dto.Variants != null && dto.Variants.Count > 0)
                {
                    var usedSkus = new HashSet<string>(
                        await _db.ProductVariants.Select(x => x.Sku).ToListAsync(),
                        StringComparer.OrdinalIgnoreCase);

                    foreach (var v in dto.Variants)
                    {
                        if (string.IsNullOrWhiteSpace(v.Color) && string.IsNullOrWhiteSpace(v.Size))
                            continue;

                        string color = string.IsNullOrWhiteSpace(v.Color) ? "單一色" : v.Color.Trim();
                        string size = string.IsNullOrWhiteSpace(v.Size) ? "F" : v.Size.Trim();
                        string baseSku = string.IsNullOrWhiteSpace(v.SkuCode)
                            ? $"SKU-{product.ProductId}-{size}"
                            : v.SkuCode.Trim();

                        string finalSku = baseSku;
                        if (usedSkus.Contains(finalSku))
                        {
                            finalSku = $"{baseSku}-{size}";
                        }
                        int suffix = 2;
                        while (usedSkus.Contains(finalSku))
                        {
                            finalSku = $"{baseSku}-{size}-{suffix++}";
                        }
                        usedSkus.Add(finalSku);

                        var variant = new ProductVariant
                        {
                            ProductId = product.ProductId,
                            Sku = finalSku,
                            Color = color,
                            Size = size,
                            IsActive = true
                        };
                        _db.ProductVariants.Add(variant);
                        await _db.SaveChangesAsync();

                        if (targetWarehouseId > 0)
                        {
                            _db.Inventories.Add(new Inventory
                            {
                                WarehouseId = targetWarehouseId,
                                VariantId = variant.VariantId,
                                StockQuantity = v.InitialStock,
                                SafetyStock = v.SafetyStock > 0 ? v.SafetyStock : 10,
                                LastUpdated = DateTime.Now
                            });
                        }
                    }
                    await _db.SaveChangesAsync();
                }

                await tx.CommitAsync();
                return Ok(new
                {
                    success = true,
                    productId = product.ProductId,
                    imageUrl = savedImageUrl,
                    message = $"商品「{product.ProductName}」建檔完成！" + (savedImageUrl != null ? "（照片已同步上傳）" : "")
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                var realError = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, new { success = false, message = $"建檔失敗：{realError}" });
            }
        }

        // =========================================================================
        // 3. Tab 2 & Tab 4：進貨單建立、修改、驗收入庫、庫存水位調整與刪除
        // =========================================================================
        [HttpPost("purchase-orders")]
        public async Task<IActionResult> CreatePurchaseOrder([FromBody] System.Text.Json.JsonElement rawBody)
        {
            var body = UnwrapJsonBody(rawBody);

            System.Text.Json.JsonElement itemsArray = default;
            bool hasItems = false;
            foreach (var key in new[] { "items", "Items", "details", "Details", "purchaseOrderDetails", "PurchaseOrderDetails" })
            {
                if (body.ValueKind == System.Text.Json.JsonValueKind.Object &&
                    body.TryGetProperty(key, out var prop) &&
                    prop.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    itemsArray = prop;
                    hasItems = true;
                    break;
                }
            }

            if (!hasItems || itemsArray.GetArrayLength() == 0)
                return BadRequest(new { success = false, message = "進貨單至少需包含一筆商品規格明細" });

            long reqSupplierId = GetJsonLong(body, 0, "supplierId", "SupplierId");
            long reqWarehouseId = GetJsonLong(body, 0, "warehouseId", "WarehouseId");
            long reqEmployeeId = GetJsonLong(body, 0, "employeeId", "EmployeeId", "createdBy", "CreatedBy");

            long validSupplierId = await _db.Suppliers.AnyAsync(s => s.SupplierId == reqSupplierId)
                ? reqSupplierId
                : await _db.Suppliers.Select(s => s.SupplierId).FirstOrDefaultAsync();

            long validWarehouseId = await _db.Warehouses.AnyAsync(w => w.WarehouseId == reqWarehouseId)
                ? reqWarehouseId
                : await _db.Warehouses.Select(w => w.WarehouseId).FirstOrDefaultAsync();

            long validEmployeeId = await _db.Employees.AnyAsync(e => e.EmployeeId == reqEmployeeId)
                ? reqEmployeeId
                : await _db.Employees.Select(e => e.EmployeeId).FirstOrDefaultAsync();

            if (validSupplierId == 0 || validWarehouseId == 0 || validEmployeeId == 0)
                return BadRequest(new { success = false, message = "請先在「3. 基礎資料管理」建立至少一筆供應廠商、倉庫與員工資料" });

            bool autoReceive = false;
            foreach (var bKey in new[] { "directStockIn", "DirectStockIn", "immediateReceive", "ImmediateReceive" })
            {
                if (body.ValueKind == System.Text.Json.JsonValueKind.Object &&
                    body.TryGetProperty(bKey, out var bProp) &&
                    bProp.ValueKind == System.Text.Json.JsonValueKind.True)
                {
                    autoReceive = true;
                    break;
                }
            }
            string status = autoReceive ? "RECEIVED" : "PENDING";

            var parsedDetails = new List<PurchaseOrderDetail>();
            foreach (var itemEl in itemsArray.EnumerateArray())
            {
                long variantId = GetJsonLong(itemEl, 0, "variantId", "VariantId", "skuId", "SkuId");
                int qty = GetJsonInt(itemEl, 0, "quantity", "Quantity", "qty", "Qty", "count", "Count");
                TryGetJsonDecimal(itemEl, out decimal unitCost, "unitCost", "UnitCost", "costPrice", "CostPrice", "unitPrice", "UnitPrice", "price", "Price", "cost", "Cost");

                if (variantId > 0 && qty > 0)
                {
                    parsedDetails.Add(new PurchaseOrderDetail
                    {
                        VariantId = variantId,
                        Quantity = qty,
                        UnitCost = unitCost
                    });
                }
            }

            if (parsedDetails.Count == 0)
                return BadRequest(new { success = false, message = "進貨明細的規格或數量無效，請確認已選擇規格且數量大於 0" });

            decimal totalAmount = parsedDetails.Sum(x => x.Quantity * x.UnitCost);
            if (totalAmount == 0)
            {
                TryGetJsonDecimal(body, out totalAmount, "totalAmount", "TotalAmount");
            }

            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                var po = new PurchaseOrder
                {
                    SupplierId = validSupplierId,
                    WarehouseId = validWarehouseId,
                    EmployeeId = validEmployeeId,
                    OrderDate = DateTime.Now,
                    Status = status,
                    TotalAmount = totalAmount
                };
                _db.PurchaseOrders.Add(po);
                await _db.SaveChangesAsync();

                foreach (var detail in parsedDetails)
                {
                    detail.PoId = po.PoId;
                    _db.PurchaseOrderDetails.Add(detail);

                    if (status == "RECEIVED")
                    {
                        await UpsertInventoryAsync(validWarehouseId, detail.VariantId, detail.Quantity);
                    }
                }

                await _db.SaveChangesAsync();
                await tx.CommitAsync();
                string stockMsg = status == "RECEIVED"
                    ? "並已同步增加庫存件數！"
                    : "（狀態：待進貨驗收，請至分頁 4 按「驗收」入庫）";
                return Ok(new { success = true, message = $"進貨單 PO-{po.PoId:D6} 建立成功！（總金額 NT$ {totalAmount:N0}）{stockMsg}" });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                var realError = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, new { success = false, message = $"建立失敗：{realError}" });
            }
        }

        [HttpPut("purchase-orders/{id}")]
        public async Task<IActionResult> UpdatePurchaseOrder(long id, [FromBody] System.Text.Json.JsonElement rawBody)
        {
            var body = UnwrapJsonBody(rawBody);
            var po = await _db.PurchaseOrders.FindAsync(id);
            if (po == null) return NotFound(new { success = false, message = "找不到該筆進貨單" });

            long supplierId = GetJsonLong(body, po.SupplierId, "supplierId", "SupplierId");
            if (supplierId > 0) po.SupplierId = supplierId;

            long warehouseId = GetJsonLong(body, po.WarehouseId, "warehouseId", "WarehouseId");
            if (warehouseId > 0) po.WarehouseId = warehouseId;

            if (TryGetJsonDecimal(body, out var totalAmount, "totalAmount", "TotalAmount"))
                po.TotalAmount = totalAmount;

            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = $"進貨單 PO-{po.PoId:D6} 已更新！" });
        }

        [HttpPut("purchase-orders/{id}/complete")]
        public async Task<IActionResult> CompletePurchaseOrder(long id)
        {
            var po = await _db.PurchaseOrders
                .Include(p => p.PurchaseOrderDetails)
                .FirstOrDefaultAsync(p => p.PoId == id);

            if (po == null) return NotFound(new { success = false, message = "找不到該筆進貨單" });
            if (po.Status == "RECEIVED" || po.Status == "COMPLETED")
                return BadRequest(new { success = false, message = "此進貨單已驗收入庫" });

            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                po.Status = "RECEIVED";
                foreach (var d in po.PurchaseOrderDetails)
                {
                    await UpsertInventoryAsync(po.WarehouseId, d.VariantId, d.Quantity);
                }

                await _db.SaveChangesAsync();
                await tx.CommitAsync();
                return Ok(new { success = true, message = $"進貨單 PO-{po.PoId:D6} 已完成驗收入庫，庫存數量已同步增加！" });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, new { success = false, message = $"驗收失敗：{ex.Message}" });
            }
        }

        [HttpDelete("purchase-orders/{id}")]
        public async Task<IActionResult> DeletePurchaseOrder(long id)
        {
            var po = await _db.PurchaseOrders
                .Include(p => p.PurchaseOrderDetails)
                .FirstOrDefaultAsync(p => p.PoId == id);

            if (po == null) return NotFound(new { success = false, message = "找不到進貨單" });

            _db.PurchaseOrderDetails.RemoveRange(po.PurchaseOrderDetails);
            _db.PurchaseOrders.Remove(po);
            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = "進貨單已刪除" });
        }

        [HttpPut("inventories/{id}")]
        public async Task<IActionResult> UpdateInventory(long id, [FromBody] System.Text.Json.JsonElement rawBody)
        {
            var body = UnwrapJsonBody(rawBody);
            var inv = await _db.Inventories.FindAsync(id);
            if (inv == null) return NotFound(new { success = false, message = "找不到庫存紀錄" });

            inv.StockQuantity = GetJsonInt(body, inv.StockQuantity, "stockQuantity", "StockQuantity", "quantity", "Quantity");
            inv.SafetyStock = GetJsonInt(body, inv.SafetyStock, "safetyStock", "SafetyStock");
            inv.LastUpdated = DateTime.Now;

            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = "庫存數量與安全水位已更新" });
        }

        [HttpDelete("inventories/{id}")]
        public async Task<IActionResult> DeleteInventory(long id)
        {
            var inv = await _db.Inventories.FindAsync(id);
            if (inv == null) return NotFound(new { success = false, message = "找不到庫存紀錄" });

            _db.Inventories.Remove(inv);
            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = "庫存紀錄已移除" });
        }

        // =========================================================================
        // 4. Tab 3：5 張基礎資料表 CRUD (Brands / Categories / Suppliers / Warehouses / Employees)
        // =========================================================================
        [HttpPost("masters/{type}")]
        public async Task<IActionResult> CreateMaster(string type, [FromBody] System.Text.Json.JsonElement rawBody)
        {
            var body = UnwrapJsonBody(rawBody);

            try
            {
                switch (type.ToLower())
                {
                    case "brands":
                        var bName = GetJsonStr(body, "brandName", "BrandName", "name", "Name");
                        if (string.IsNullOrWhiteSpace(bName))
                            return BadRequest(new { success = false, message = "品牌名稱不可為空" });

                        _db.Brands.Add(new Brand
                        {
                            BrandName = bName,
                            Description = GetJsonStr(body, "description", "Description", "codeOrContact", "CodeOrContact"),
                            IsActive = true
                        });
                        break;

                    case "categories":
                        var cName = GetJsonStr(body, "categoryName", "CategoryName", "name", "Name");
                        if (string.IsNullOrWhiteSpace(cName))
                            return BadRequest(new { success = false, message = "分類名稱不可為空" });

                        string uniqueCode = $"C{DateTime.Now:mmss}{Random.Shared.Next(10, 99)}";
                        int sortVal = GetJsonInt(body, 1, "sortOrder", "SortOrder", "codeOrContact", "CodeOrContact");

                        _db.Categories.Add(new Category
                        {
                            CategoryName = cName,
                            CategoryCode = uniqueCode,
                            SortOrder = sortVal,
                            IsActive = true
                        });
                        break;

                    case "suppliers":
                        var sName = GetJsonStr(body, "supplierName", "SupplierName", "name", "Name");
                        if (string.IsNullOrWhiteSpace(sName))
                            return BadRequest(new { success = false, message = "供應商名稱不可為空" });

                        var vat = GetJsonStr(body, "vat", "Vat", "taxId", "TaxId");
                        if (string.IsNullOrWhiteSpace(vat))
                            return BadRequest(new { success = false, message = "統一編號為必填欄位，請輸入 8 碼數字" });

                        if (vat.Length != 8 || !vat.All(char.IsDigit))
                            return BadRequest(new { success = false, message = "統一編號格式錯誤，必須為 8 碼純數字" });

                        _db.Suppliers.Add(new Supplier
                        {
                            SupplierName = sName,
                            Vat = vat,
                            ContactPerson = GetJsonStr(body, "contactPerson", "ContactPerson", "codeOrContact", "CodeOrContact"),
                            Phone = GetJsonStr(body, "phone", "Phone", "phoneOrAddress", "PhoneOrAddress"),
                            Address = GetJsonStr(body, "address", "Address", "extraInfo", "ExtraInfo"),
                            IsActive = true
                        });
                        break;

                    case "warehouses":
                        var wName = GetJsonStr(body, "warehouseName", "WarehouseName", "name", "Name");
                        if (string.IsNullOrWhiteSpace(wName))
                            return BadRequest(new { success = false, message = "倉庫名稱不可為空" });

                        var loc = GetJsonStr(body, "location", "Location", "address", "Address", "phoneOrAddress", "PhoneOrAddress", "codeOrContact", "CodeOrContact");
                        _db.Warehouses.Add(new Warehouse
                        {
                            WarehouseName = wName,
                            Location = string.IsNullOrWhiteSpace(loc) ? "台灣本島倉" : loc
                        });
                        break;

                    case "employees":
                        var eName = GetJsonStr(body, "employeeName", "EmployeeName", "name", "Name");
                        if (string.IsNullOrWhiteSpace(eName))
                            return BadRequest(new { success = false, message = "員工姓名不可為空" });

                        var rawRole = GetJsonStr(body, "role", "Role", "position", "Position", "codeOrContact", "CodeOrContact");
                        string normalizedRole = NormalizeEmployeeRole(rawRole);

                        _db.Employees.Add(new Employee
                        {
                            EmployeeName = eName,
                            Role = normalizedRole
                        });
                        break;

                    default:
                        return BadRequest(new { success = false, message = "不支援的主檔類型" });
                }

                await _db.SaveChangesAsync();
                return Ok(new { success = true, message = "新增成功！" });
            }
            catch (Exception ex)
            {
                var realError = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, new { success = false, message = $"新增失敗：{realError}" });
            }
        }

        [HttpPut("masters/{type}/{id}")]
        public async Task<IActionResult> UpdateMaster(string type, long id, [FromBody] System.Text.Json.JsonElement rawBody)
        {
            var body = UnwrapJsonBody(rawBody);

            try
            {
                switch (type.ToLower())
                {
                    case "brands":
                        var brand = await _db.Brands.FindAsync(id);
                        if (brand == null) return NotFound(new { success = false, message = "找不到該品牌" });
                        if (TryGetJsonStr(body, out var bName, "brandName", "BrandName", "name", "Name") && !string.IsNullOrWhiteSpace(bName))
                            brand.BrandName = bName;
                        if (TryGetJsonStr(body, out var bDesc, "description", "Description", "codeOrContact", "CodeOrContact"))
                            brand.Description = bDesc;
                        break;

                    case "categories":
                        var cat = await _db.Categories.FindAsync(id);
                        if (cat == null) return NotFound(new { success = false, message = "找不到該分類" });
                        if (TryGetJsonStr(body, out var cName, "categoryName", "CategoryName", "name", "Name") && !string.IsNullOrWhiteSpace(cName))
                            cat.CategoryName = cName;
                        cat.SortOrder = GetJsonInt(body, cat.SortOrder, "sortOrder", "SortOrder");
                        break;

                    case "suppliers":
                        var sup = await _db.Suppliers.FindAsync(id);
                        if (sup == null) return NotFound(new { success = false, message = "找不到該供應商" });
                        if (TryGetJsonStr(body, out var sName, "supplierName", "SupplierName", "name", "Name") && !string.IsNullOrWhiteSpace(sName))
                            sup.SupplierName = sName;

                        var updatedVat = GetJsonStr(body, "vat", "Vat", "taxId", "TaxId");
                        if (string.IsNullOrWhiteSpace(updatedVat))
                            return BadRequest(new { success = false, message = "統一編號不可清空，必須為 8 碼純數字" });

                        if (updatedVat.Length != 8 || !updatedVat.All(char.IsDigit))
                            return BadRequest(new { success = false, message = "統一編號格式錯誤，必須為 8 碼純數字" });

                        sup.Vat = updatedVat;

                        if (TryGetJsonStr(body, out var cp, "contactPerson", "ContactPerson", "codeOrContact", "CodeOrContact"))
                            sup.ContactPerson = cp;
                        if (TryGetJsonStr(body, out var phone, "phone", "Phone", "phoneOrAddress", "PhoneOrAddress"))
                            sup.Phone = phone;
                        if (TryGetJsonStr(body, out var addr, "address", "Address", "extraInfo", "ExtraInfo"))
                            sup.Address = addr;
                        break;

                    case "warehouses":
                        var wh = await _db.Warehouses.FindAsync(id);
                        if (wh == null) return NotFound(new { success = false, message = "找不到該倉庫" });
                        if (TryGetJsonStr(body, out var wName, "warehouseName", "WarehouseName", "name", "Name") && !string.IsNullOrWhiteSpace(wName))
                            wh.WarehouseName = wName;
                        if (TryGetJsonStr(body, out var loc, "location", "Location", "address", "Address", "phoneOrAddress", "PhoneOrAddress"))
                            wh.Location = loc;
                        break;

                    case "employees":
                        var emp = await _db.Employees.FindAsync(id);
                        if (emp == null) return NotFound(new { success = false, message = "找不到該員工" });
                        if (TryGetJsonStr(body, out var eName, "employeeName", "EmployeeName", "name", "Name") && !string.IsNullOrWhiteSpace(eName))
                            emp.EmployeeName = eName;
                        if (TryGetJsonStr(body, out var role, "role", "Role", "position", "Position", "codeOrContact", "CodeOrContact") && !string.IsNullOrWhiteSpace(role))
                            emp.Role = NormalizeEmployeeRole(role);
                        break;

                    default:
                        return BadRequest(new { success = false, message = "不支援的基礎資料類型" });
                }

                await _db.SaveChangesAsync();
                return Ok(new { success = true, message = "基礎資料更新成功！" });
            }
            catch (Exception ex)
            {
                var realError = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, new { success = false, message = $"更新失敗：{realError}" });
            }
        }

        [HttpDelete("masters/{type}/{id}")]
        public async Task<IActionResult> DeleteMaster(string type, long id)
        {
            try
            {
                switch (type.ToLower())
                {
                    case "brands":
                        var b = await _db.Brands.FindAsync(id);
                        if (b == null) return NotFound(new { success = false, message = "找不到該品牌" });
                        _db.Brands.Remove(b);
                        break;
                    case "categories":
                        var c = await _db.Categories.FindAsync(id);
                        if (c == null) return NotFound(new { success = false, message = "找不到該分類" });
                        _db.Categories.Remove(c);
                        break;
                    case "suppliers":
                        var s = await _db.Suppliers.FindAsync(id);
                        if (s == null) return NotFound(new { success = false, message = "找不到該供應商" });
                        _db.Suppliers.Remove(s);
                        break;
                    case "warehouses":
                        var w = await _db.Warehouses.FindAsync(id);
                        if (w == null) return NotFound(new { success = false, message = "找不到該倉庫" });
                        _db.Warehouses.Remove(w);
                        break;
                    case "employees":
                        var e = await _db.Employees.FindAsync(id);
                        if (e == null) return NotFound(new { success = false, message = "找不到該員工" });
                        _db.Employees.Remove(e);
                        break;
                    default:
                        return BadRequest(new { success = false, message = "不支援的主檔類型" });
                }

                await _db.SaveChangesAsync();
                return Ok(new { success = true, message = "已成功刪除該筆資料" });
            }
            catch (Exception ex)
            {
                var realError = ex.InnerException?.Message ?? ex.Message;
                return BadRequest(new { success = false, message = $"無法刪除（可能仍被商品或進貨單關聯使用中）：{realError}" });
            }
        }

        // =========================================================================
        // 5. Tab 4：商品主檔 (SPU) 與規格 (SKU) 修改與連帶刪除
        // =========================================================================
        [HttpPut("products/{id}")]
        public async Task<IActionResult> UpdateProduct(long id, [FromBody] System.Text.Json.JsonElement rawBody)
        {
            var body = UnwrapJsonBody(rawBody);
            var p = await _db.Products.FindAsync(id);
            if (p == null) return NotFound(new { success = false, message = "找不到該商品主檔" });

            if (TryGetJsonStr(body, out var pName, "productName", "ProductName") && !string.IsNullOrWhiteSpace(pName))
                p.ProductName = pName;

            long brandId = GetJsonLong(body, p.BrandId, "brandId", "BrandId");
            if (brandId > 0) p.BrandId = brandId;

            long catId = GetJsonLong(body, p.CategoryId, "categoryId", "CategoryId");
            if (catId > 0) p.CategoryId = catId;

            if (TryGetJsonDecimal(body, out var basePrice, "basePrice", "BasePrice"))
                p.BasePrice = basePrice;

            if (TryGetJsonDecimal(body, out var salePrice, "salePrice", "SalePrice"))
                p.SalePrice = salePrice > 0 ? salePrice : null;

            if (TryGetJsonStr(body, out var layer, "layerType", "LayerType", "layerLevel", "LayerLevel") && !string.IsNullOrWhiteSpace(layer))
                p.LayerType = NormalizeLayerType(layer);

            if (TryGetJsonStr(body, out var status, "status", "Status") && !string.IsNullOrWhiteSpace(status))
                p.Status = status;

            if (TryGetJsonStr(body, out var desc, "description", "Description"))
                p.Description = desc;

            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = $"商品「{p.ProductName}」已更新！" });
        }

        [HttpDelete("products/{id}")]
        public async Task<IActionResult> DeleteProduct(long id)
        {
            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                var p = await _db.Products
                    .Include(x => x.ProductVariants)
                    .FirstOrDefaultAsync(x => x.ProductId == id);
                if (p == null) return NotFound(new { success = false, message = "找不到該商品" });

                var variantIds = p.ProductVariants.Select(v => v.VariantId).ToList();
                if (variantIds.Count > 0)
                {
                    var relatedInventories = await _db.Inventories
                        .Where(i => variantIds.Contains(i.VariantId))
                        .ToListAsync();
                    _db.Inventories.RemoveRange(relatedInventories);

                    var relatedPoDetails = await _db.PurchaseOrderDetails
                        .Where(d => variantIds.Contains(d.VariantId))
                        .ToListAsync();
                    _db.PurchaseOrderDetails.RemoveRange(relatedPoDetails);
                }

                _db.ProductVariants.RemoveRange(p.ProductVariants);
                _db.Products.Remove(p);
                await _db.SaveChangesAsync();
                await tx.CommitAsync();

                return Ok(new { success = true, message = $"商品「{p.ProductName}」及其關聯規格、庫存與進貨明細已一併刪除" });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                var realError = ex.InnerException?.Message ?? ex.Message;
                return BadRequest(new { success = false, message = $"無法刪除：{realError}" });
            }
        }

        [HttpPost("variants")]
        public async Task<IActionResult> CreateVariant([FromBody] CreateVariantDto dto)
        {
            if (dto.ProductId <= 0)
                return BadRequest(new { success = false, message = "請選擇所屬商品主檔" });

            string rawSku = !string.IsNullOrWhiteSpace(dto.SkuCode) ? dto.SkuCode : (dto.Sku ?? string.Empty);
            string finalSku = string.IsNullOrWhiteSpace(rawSku)
                ? $"SKU-{dto.ProductId}-{Random.Shared.Next(100, 999)}"
                : rawSku.Trim();
            string finalColor = string.IsNullOrWhiteSpace(dto.Color) ? "單一色" : dto.Color.Trim();
            string finalSize = string.IsNullOrWhiteSpace(dto.Size) ? "F" : dto.Size.Trim();

            bool isDuplicateSku = await _db.ProductVariants
                .AnyAsync(v => v.Sku.ToLower() == finalSku.ToLower());
            if (isDuplicateSku)
                return BadRequest(new { success = false, message = $"重複的貨號 (SKU)：「{finalSku}」已存在，請勿重複新增！" });

            bool isDuplicateSpec = await _db.ProductVariants
                .AnyAsync(v =>
                    v.ProductId == dto.ProductId &&
                    v.Color.ToLower() == finalColor.ToLower() &&
                    v.Size.ToLower() == finalSize.ToLower());
            if (isDuplicateSpec)
                return BadRequest(new { success = false, message = $"該商品已存在「{finalColor} / {finalSize}」規格，無法重複新增！" });

            var variant = new ProductVariant
            {
                ProductId = dto.ProductId,
                Sku = finalSku,
                Color = finalColor,
                Size = finalSize,
                IsActive = dto.IsActive
            };

            _db.ProductVariants.Add(variant);
            await _db.SaveChangesAsync();

            return Ok(new { success = true, variantId = variant.VariantId, message = $"規格「{variant.Sku}」新增成功！" });
        }

        [HttpPut("variants/{id}")]
        public async Task<IActionResult> UpdateVariant(long id, [FromBody] System.Text.Json.JsonElement rawBody)
        {
            var body = UnwrapJsonBody(rawBody);
            var v = await _db.ProductVariants.FindAsync(id);
            if (v == null) return NotFound(new { success = false, message = "找不到該規格" });

            if (TryGetJsonStr(body, out var sku, "skuCode", "SkuCode", "sku", "Sku") && !string.IsNullOrWhiteSpace(sku))
                v.Sku = sku;

            if (TryGetJsonStr(body, out var color, "color", "Color") && !string.IsNullOrWhiteSpace(color))
                v.Color = color;

            if (TryGetJsonStr(body, out var size, "size", "Size") && !string.IsNullOrWhiteSpace(size))
                v.Size = size;

            if (body.ValueKind == System.Text.Json.JsonValueKind.Object &&
                (body.TryGetProperty("isActive", out var activeProp) || body.TryGetProperty("IsActive", out activeProp)))
            {
                if (activeProp.ValueKind == System.Text.Json.JsonValueKind.True) v.IsActive = true;
                else if (activeProp.ValueKind == System.Text.Json.JsonValueKind.False) v.IsActive = false;
            }

            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = $"規格「{v.Sku}」已更新！" });
        }

        [HttpDelete("variants/{id}")]
        public async Task<IActionResult> DeleteVariant(long id)
        {
            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                var v = await _db.ProductVariants.FindAsync(id);
                if (v == null) return NotFound(new { success = false, message = "找不到該規格" });

                var relatedInventories = await _db.Inventories.Where(i => i.VariantId == id).ToListAsync();
                _db.Inventories.RemoveRange(relatedInventories);

                var relatedPoDetails = await _db.PurchaseOrderDetails.Where(d => d.VariantId == id).ToListAsync();
                _db.PurchaseOrderDetails.RemoveRange(relatedPoDetails);

                _db.ProductVariants.Remove(v);
                await _db.SaveChangesAsync();
                await tx.CommitAsync();

                return Ok(new { success = true, message = $"規格「{v.Sku}」及其關聯紀錄已刪除" });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                var realError = ex.InnerException?.Message ?? ex.Message;
                return BadRequest(new { success = false, message = $"無法刪除：{realError}" });
            }
        }

        // =========================================================================
        // 6. 匯出即時庫存 CSV 報表 (GET: /api/backend/export-csv)
        // =========================================================================
        [HttpGet("export-csv")]
        public async Task<IActionResult> ExportInventoryCsv()
        {
            var list = await _db.Inventories
                .Include(i => i.Warehouse)
                .Include(i => i.Variant).ThenInclude(v => v.Product)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("倉庫名稱,SKU貨號,商品名稱,顏色,尺寸,現有庫存,安全庫存,狀態");

            foreach (var i in list)
            {
                string status = i.StockQuantity <= i.SafetyStock ? "低庫存預警" : "正常";
                sb.AppendLine($"{i.Warehouse.WarehouseName},{i.Variant.Sku},{i.Variant.Product.ProductName},{i.Variant.Color},{i.Variant.Size},{i.StockQuantity},{i.SafetyStock},{status}");
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"meteostyle-inventory-{DateTime.Now:yyyyMMdd}.csv");
        }

        // =========================================================================
        // 7. 經濟部商工行政資料開放平臺 - 統一編號查詢代理 (GET: /api/backend/company-lookup/{vat})
        // =========================================================================
        [HttpGet("company-lookup/{vat}")]
        public async Task<IActionResult> LookupCompanyByVat(string vat)
        {
            string cleanVat = (vat ?? string.Empty).Trim();
            if (cleanVat.Length != 8 || !cleanVat.All(char.IsDigit))
                return BadRequest(new { success = false, message = "統一編號必須為 8 碼純數字" });

            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(12);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (MeteoStyle-Admin)");

            string companyApiUrl =
                $"https://data.gcis.nat.gov.tw/od/data/api/59536A3C-39D6-4845-A6C8-7F6862161743?$format=json&$filter=Business_Accounting_NO%20eq%20{cleanVat}&$skip=0&$top=1";

            string businessApiUrl =
                $"https://data.gcis.nat.gov.tw/od/data/api/7E6AFA72-AD6A-46D3-8681-ED77951D912D?$format=json&$filter=President_No%20eq%20{cleanVat}&$skip=0&$top=1";

            string g0vFallbackUrl = $"https://company.g0v.ronny.tw/api/show/{cleanVat}";

            try
            {
                var res1 = await client.GetAsync(companyApiUrl);
                if (res1.IsSuccessStatusCode)
                {
                    string json1 = await res1.Content.ReadAsStringAsync();
                    if (!string.IsNullOrWhiteSpace(json1) && json1.TrimStart().StartsWith("["))
                    {
                        using var doc = JsonDocument.Parse(json1);
                        if (doc.RootElement.GetArrayLength() > 0)
                        {
                            var item = doc.RootElement[0];
                            string name = GetJsonStr(item, "Company_Name");
                            if (!string.IsNullOrWhiteSpace(name))
                            {
                                return Ok(new
                                {
                                    success = true,
                                    source = "經濟部商工行政資料開放平臺（公司登記）",
                                    vat = cleanVat,
                                    companyName = name,
                                    responsibleName = GetJsonStr(item, "Responsible_Name"),
                                    address = GetJsonStr(item, "Company_Location"),
                                    statusDesc = GetJsonStr(item, "Company_Status_Desc")
                                });
                            }
                        }
                    }
                }

                var res2 = await client.GetAsync(businessApiUrl);
                if (res2.IsSuccessStatusCode)
                {
                    string json2 = await res2.Content.ReadAsStringAsync();
                    if (!string.IsNullOrWhiteSpace(json2) && json2.TrimStart().StartsWith("["))
                    {
                        using var doc = JsonDocument.Parse(json2);
                        if (doc.RootElement.GetArrayLength() > 0)
                        {
                            var item = doc.RootElement[0];
                            string name = GetJsonStr(item, "Business_Name");
                            if (!string.IsNullOrWhiteSpace(name))
                            {
                                return Ok(new
                                {
                                    success = true,
                                    source = "經濟部商工行政資料開放平臺（商業登記）",
                                    vat = cleanVat,
                                    companyName = name,
                                    responsibleName = GetJsonStr(item, "Responsible_Name"),
                                    address = GetJsonStr(item, "Business_Address"),
                                    statusDesc = GetJsonStr(item, "Business_Current_Status_Desc")
                                });
                            }
                        }
                    }
                }

                var res3 = await client.GetAsync(g0vFallbackUrl);
                if (res3.IsSuccessStatusCode)
                {
                    string json3 = await res3.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(json3);
                    if (doc.RootElement.TryGetProperty("data", out var dataEl) && dataEl.ValueKind == JsonValueKind.Object)
                    {
                        string name = GetJsonStr(dataEl, "公司名稱", "商業名稱", "名稱");
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            return Ok(new
                            {
                                success = true,
                                source = "經濟部商工開放資料鏡像",
                                vat = cleanVat,
                                companyName = name,
                                responsibleName = GetJsonStr(dataEl, "負責人姓名", "代表人姓名"),
                                address = GetJsonStr(dataEl, "公司所在地", "營業地址", "地址"),
                                statusDesc = GetJsonStr(dataEl, "公司狀況", "現況")
                            });
                        }
                    }
                }

                return NotFound(new
                {
                    success = false,
                    message = $"查無統一編號「{cleanVat}」的公司或商業登記資料（或本機 IP 尚未申請經濟部 API 白名單）"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = $"查詢統編例外：{ex.Message}" });
            }
        }

        // =========================================================================
        // 私有輔助方法：OCR JSON 擷取、庫存累加、穿搭層次與角色標準化、動態主題讀取、反射與 JSON 解析
        // =========================================================================
        private static string SanitizeApiKey(string? rawToken)
            => new string((rawToken ?? string.Empty)
                .Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-')
                .ToArray());

        private static object? ExtractJsonObjectFromChatResponse(string responseJson)
        {
            try
            {
                using var doc = JsonDocument.Parse(responseJson);
                var rawContent = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString() ?? "{}";

                int startIdx = rawContent.IndexOf('{');
                int endIdx = rawContent.LastIndexOf('}');
                if (startIdx >= 0 && endIdx > startIdx)
                {
                    rawContent = rawContent.Substring(startIdx, endIdx - startIdx + 1);
                }

                return JsonSerializer.Deserialize<object>(rawContent);
            }
            catch
            {
                return null;
            }
        }

        private List<object> GetStyleThemeEntities()
        {
            var themeProp = _db.GetType().GetProperties()
                .FirstOrDefault(p => p.Name.Contains("Theme", StringComparison.OrdinalIgnoreCase) &&
                                     p.PropertyType.IsGenericType &&
                                     p.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>));

            if (themeProp == null) return new List<object>();
            var queryable = themeProp.GetValue(_db) as System.Collections.IEnumerable;
            return queryable?.Cast<object>().ToList() ?? new List<object>();
        }

        private async Task UpsertInventoryAsync(long warehouseId, long variantId, int addQty)
        {
            var inv = await _db.Inventories
                .FirstOrDefaultAsync(i => i.WarehouseId == warehouseId && i.VariantId == variantId);

            if (inv == null)
            {
                _db.Inventories.Add(new Inventory
                {
                    WarehouseId = warehouseId,
                    VariantId = variantId,
                    StockQuantity = addQty,
                    SafetyStock = 10,
                    LastUpdated = DateTime.Now
                });
            }
            else
            {
                inv.StockQuantity += addQty;
                inv.LastUpdated = DateTime.Now;
            }
        }

        private static string NormalizeLayerType(string? rawLayer)
        {
            if (string.IsNullOrWhiteSpace(rawLayer)) return "MID";

            return rawLayer.Trim().ToUpperInvariant() switch
            {
                "內搭" or "內層" or "打底" or "INNER" or "BASE" => "INNER",
                "中層" or "保暖層" or "MID" or "MIDDLE" => "MID",
                "外搭" or "外層" or "外套" or "OUTER" or "SHELL" => "OUTER",
                _ => "MID"
            };
        }

        private static string NormalizeEmployeeRole(string? rawRole)
        {
            if (string.IsNullOrWhiteSpace(rawRole)) return "STAFF";

            var trimmed = rawRole.Trim();
            return trimmed.ToUpperInvariant() switch
            {
                "BUYER" or "採購專員" or "採購" => "BUYER",
                "WAREHOUSE_MANAGER" or "倉管主管" or "倉管" or "庫存管理員" => "WAREHOUSE_MANAGER",
                "ADMIN" or "系統管理員" or "管理員" or "主管" => "ADMIN",
                "STAFF" or "一般專員" or "員工" or "門市人員" => "STAFF",
                _ => "STAFF"
            };
        }

        private static object? GetEntityPropValue(object entity, params string[] propNames)
        {
            var type = entity.GetType();
            foreach (var pName in propNames)
            {
                var prop = type.GetProperty(pName);
                if (prop != null)
                {
                    var val = prop.GetValue(entity);
                    if (val != null) return val;
                }
            }
            return null;
        }

        private static string GetEntityPropStr(object entity, params string[] propNames)
            => GetEntityPropValue(entity, propNames)?.ToString()?.Trim() ?? string.Empty;

        private static void SetEntityPropIfExists(object entity, object? value, params string[] propNames)
        {
            if (value == null) return;
            var type = entity.GetType();
            foreach (var pName in propNames)
            {
                var prop = type.GetProperty(pName);
                if (prop != null && prop.CanWrite)
                {
                    var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                    if (targetType.IsInstanceOfType(value))
                    {
                        prop.SetValue(entity, value);
                        return;
                    }
                    try
                    {
                        var converted = Convert.ChangeType(value, targetType);
                        prop.SetValue(entity, converted);
                        return;
                    }
                    catch { }
                }
            }
        }

        private static System.Text.Json.JsonElement UnwrapJsonBody(System.Text.Json.JsonElement root)
        {
            if (root.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                foreach (var wrapperKey in new[] { "data", "payload", "item", "dto" })
                {
                    if (root.TryGetProperty(wrapperKey, out var inner) && inner.ValueKind == System.Text.Json.JsonValueKind.Object)
                        return inner;
                }
            }
            return root;
        }

        private static bool TryGetJsonStr(System.Text.Json.JsonElement body, out string result, params string[] keys)
        {
            if (body.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                foreach (var k in keys)
                {
                    if (body.TryGetProperty(k, out var prop))
                    {
                        if (prop.ValueKind == System.Text.Json.JsonValueKind.String)
                        {
                            result = prop.GetString()?.Trim() ?? string.Empty;
                            return true;
                        }
                        if (prop.ValueKind == System.Text.Json.JsonValueKind.Number)
                        {
                            result = prop.GetRawText();
                            return true;
                        }
                    }
                }
            }
            result = string.Empty;
            return false;
        }

        private static string GetJsonStr(System.Text.Json.JsonElement body, params string[] keys)
            => TryGetJsonStr(body, out var val, keys) ? val : string.Empty;

        private static int GetJsonInt(System.Text.Json.JsonElement body, int fallback, params string[] keys)
        {
            if (body.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                foreach (var k in keys)
                {
                    if (body.TryGetProperty(k, out var prop))
                    {
                        if (prop.ValueKind == System.Text.Json.JsonValueKind.Number && prop.TryGetInt32(out int v)) return v;
                        if (prop.ValueKind == System.Text.Json.JsonValueKind.String && int.TryParse(prop.GetString(), out int sv)) return sv;
                    }
                }
            }
            return fallback;
        }

        private static long GetJsonLong(System.Text.Json.JsonElement body, long fallback, params string[] keys)
        {
            if (body.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                foreach (var k in keys)
                {
                    if (body.TryGetProperty(k, out var prop))
                    {
                        if (prop.ValueKind == System.Text.Json.JsonValueKind.Number && prop.TryGetInt64(out long v)) return v;
                        if (prop.ValueKind == System.Text.Json.JsonValueKind.String && long.TryParse(prop.GetString(), out long sv)) return sv;
                    }
                }
            }
            return fallback;
        }

        private static bool TryGetJsonDecimal(System.Text.Json.JsonElement body, out decimal result, params string[] keys)
        {
            if (body.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                foreach (var k in keys)
                {
                    if (body.TryGetProperty(k, out var prop))
                    {
                        if (prop.ValueKind == System.Text.Json.JsonValueKind.Number && prop.TryGetDecimal(out decimal v))
                        {
                            result = v;
                            return true;
                        }
                        if (prop.ValueKind == System.Text.Json.JsonValueKind.String && decimal.TryParse(prop.GetString(), out decimal sv))
                        {
                            result = sv;
                            return true;
                        }
                    }
                }
            }
            result = 0;
            return false;
        }
    }
}