using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Models;

namespace prjMeteoStyle.Data;

public partial class MeteoStyleContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        // 資料庫預設 true 的 bool 欄位：EF 會把 false 當成「沒填」而改用預設值
        // ValueGeneratedNever = 一律照程式給的值存
        modelBuilder.Entity<Brand>().Property(e => e.IsActive).ValueGeneratedNever();
        modelBuilder.Entity<Category>().Property(e => e.IsActive).ValueGeneratedNever();
        modelBuilder.Entity<ProductVariant>().Property(e => e.IsActive).ValueGeneratedNever();
        modelBuilder.Entity<Admin>().Property(e => e.IsActive).ValueGeneratedNever();
        modelBuilder.Entity<Supplier>().Property(e => e.IsActive).ValueGeneratedNever();
        modelBuilder.Entity<StyleTheme>().Property(e => e.IsActive).ValueGeneratedNever();
    }
}