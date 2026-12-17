
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using prjMeteoStyle.Data;
using prjMeteoStyle.Services.AdminOrders;
using prjMeteoStyle.Services.Brands;
using prjMeteoStyle.Services.Carts;
using prjMeteoStyle.Services.Categories;
using prjMeteoStyle.Services.Community;
using prjMeteoStyle.Services.Favorites;
using prjMeteoStyle.Services.Orders;
using prjMeteoStyle.Services.OutfitRecommendations;
using prjMeteoStyle.Services.Payments;
using prjMeteoStyle.Services.Products;
using prjMeteoStyle.Services.SizeCharts;
using prjMeteoStyle.Services.Themes;
using prjMeteoStyle.Services.Weather;
using System.Text.Json;
using System.Text.Json.Serialization;
var builder = WebApplication.CreateBuilder(args);

// ================================
// 取得資料庫連線字串
// ================================
var connectionString =
    builder.Configuration.GetConnectionString("MeteoStyle");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("尚未設定 MeteoStyle 資料庫連線字串");
}

// ================================
// 註冊資料庫服務（DI）
// ================================
builder.Services.AddDbContext<MeteoStyleContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddScoped<IBrandService, BrandService>();
builder.Services.AddCommunity(); // 社群模組（HCJ），註冊內容見 Services/Community/CommunityServiceCollectionExtensions.cs
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IProductManageService, ProductManageService>();
builder.Services.AddScoped<ISizeChartService, SizeChartService>();
builder.Services.AddScoped<IThemesService, ThemesService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IFavoriteService, FavoriteService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddHostedService<OrderTimeoutService>(); // 每分鐘自動取消逾時未付款的訂單並還庫存
// 綠界金流（測試環境）：設定在 appsettings.json 的 "Ecpay" 區塊
builder.Services.Configure<EcpayOptions>(builder.Configuration.GetSection("Ecpay"));
builder.Services.AddScoped<IEcpayPaymentService, EcpayPaymentService>();
builder.Services.AddScoped<IAdminOrderService, AdminOrderService>(); // 員工後台：訂單管理（出貨、已送達）
builder.Services.AddHttpClient<IOutfitRecommendationService, OutfitRecommendationService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
});
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<IWeatherService, WeatherService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(5);
});

// ================================
// 註冊 Controller（含循環參考忽略）、HttpClient 與 OpenAPI
// ================================
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.MaxDepth = 64;
    });
builder.Services.AddHttpClient();
builder.Services.AddOpenApi();

//===============================
// 註冊記憶體快取，之後用來暫存會員登入驗證資料。
//===============================
builder.Services.AddMemoryCache();

//===============================
// 設定會員與管理員的 Cookie 登入驗證
//===============================
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "MeteoStyle.Member";
        options.Cookie.Path = "/api/members";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = false;
    })
    .AddCookie("AdminCookie", options =>
    {
        options.Cookie.Name = "MeteoStyle.Admin";
        options.Cookie.Path = "/api";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnValidatePrincipal = async context =>
        {
            var adminIdClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var database = context.HttpContext.RequestServices.GetRequiredService<MeteoStyleContext>();
            if (!long.TryParse(adminIdClaim, out var adminId) ||
                !await database.Admins.AnyAsync(
                    admin => admin.AdminId == adminId && admin.IsActive, context.HttpContext.RequestAborted))
            {
                context.RejectPrincipal();
            }
        };
    });

//===============================
// 註冊 JWT 驗證，預設驗證方式仍使用上面設定的會員 Cookie。
//===============================
builder.Services.AddAuthentication().AddJwtBearer(options =>
    {
        // 保留 JWT 欄位原本的名稱，例如存放會員編號的 sub。
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "MeteoStyle.MemberJwt",
            ValidateAudience = true,
            ValidAudience = "MeteoStyle.MemberApi",
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            ValidateIssuerSigningKey = true,
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }
        };

        // 開發環境才使用我們剛才存入 User Secrets 的簽章金鑰。
        if (builder.Environment.IsDevelopment())
        {
            string? signingKey = builder.Configuration["Jwt:SigningKey"];

            if (!string.IsNullOrWhiteSpace(signingKey))
            {
                options.TokenValidationParameters.IssuerSigningKey =
                    new SymmetricSecurityKey(Convert.FromBase64String(signingKey));
            }
        }
    });


// ================================
// 設定 CORS
// ================================
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? new[] { "http://localhost:5183" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("VuePolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseRouting();



// ================================
// 啟用 CORS
// ================================
app.UseCors("VuePolicy");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.UseStaticFiles();

app.Run();
