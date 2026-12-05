using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Text.Json;
using System.Text.Json.Serialization;
using prjMeteoStyle.Data;
using prjMeteoStyle.Services.Brands;
var builder = WebApplication.CreateBuilder(args);

// ================================
// 1. 取得資料庫連線字串
// ================================
var connectionString =
    builder.Configuration.GetConnectionString("MeteoStyle");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("尚未設定 MeteoStyle 資料庫連線字串");
}

// ================================
// 2. 註冊資料庫服務（DI）
// ================================
builder.Services.AddDbContext<MeteoStyleContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddScoped<IBrandService, BrandService>();

// ================================
// 3. 註冊 Controller（含循環參考忽略）、HttpClient 與 OpenAPI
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
    });

// ================================
// 4. 設定 CORS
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
