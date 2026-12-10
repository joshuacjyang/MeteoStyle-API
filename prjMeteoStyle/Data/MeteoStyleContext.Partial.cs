using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Models;

namespace prjMeteoStyle.Data;

public partial class MeteoStyleContext
{
    //MeteoStyleContext.Partial.cs這個檔案就是放"額外要補上的設定"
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
        
        //==================================================================
        // 讓會員 Model 使用 SQL Server 裡的 google_sub 欄位。
        //==================================================================
        // 找到 User 這個 C# 類別的設定。在你的專題裡，Models中User 對應 USERS 資料表。
        modelBuilder.Entity<User>()

            // 從 User 裡選出 GoogleSub 這個屬性，接下來的設定都套用在它身上。
            .Property(user => user.GoogleSub)

            // 告訴 EF Core，這個屬性在 SQL Server 裡的欄位名稱叫 google_sub。
            .HasColumnName("google_sub")

            // 設定欄位的長度上限為 255。像「最多可以填多少字」的規格。
            .HasMaxLength(255)

            // Google 帳號識別碼可以用一般英數文字儲存，這裡設定使用 varchar。
            .IsUnicode(false)

            // 設定 SQL Server 的文字比對規則，讓大寫 A 和小寫 a 被視為不同。
            .UseCollation("Latin1_General_100_BIN2");
    }
}