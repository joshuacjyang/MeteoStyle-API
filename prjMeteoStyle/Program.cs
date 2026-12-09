
using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;
using prjMeteoStyle.Services.Brands;
using prjMeteoStyle.Services.Carts;
using prjMeteoStyle.Services.Categories;
using prjMeteoStyle.Services.Products;
using prjMeteoStyle.Services.SizeCharts;
using prjMeteoStyle.Services.Themes;
using System.Text.Json;
using System.Text.Json.Serialization;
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
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IProductManageService, ProductManageService>();
builder.Services.AddScoped<ISizeChartService, SizeChartService>();
builder.Services.AddScoped<IThemesService, ThemesService>();
builder.Services.AddScoped<ICartService, CartService>();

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

app.UseStaticFiles();

// ================================
// 啟用 CORS
// ================================
app.UseCors("VuePolicy");

app.UseAuthorization();

app.MapControllers();

app.Run();