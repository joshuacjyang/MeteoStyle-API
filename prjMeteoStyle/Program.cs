using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;
using prjMeteoStyle.Services.Brands;
using prjMeteoStyle.Services.Categories;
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

// ================================
// 3. 註冊 Controller 與 OpenAPI
// ================================
// Add services to the container.
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// ================================
// 4. 設定 CORS
// ================================

// 從 Configuration 取得允許的前端網址
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

// 設定 CORS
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

//================================
// 啟用 CORS
//===============================
app.UseCors("VuePolicy");

app.UseAuthorization();

app.MapControllers();

app.Run();
