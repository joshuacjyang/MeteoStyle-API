-- 選錯資料庫時，先停下來。
IF DB_NAME() <> N'MeteoStyle'
    THROW 50001, N'請在 SSMS 選擇 MeteoStyle 資料庫後再執行。', 1;

-- 設定 SQL Server 建立篩選索引時需要的連線選項。
SET ANSI_NULLS, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT,
    CONCAT_NULL_YIELDS_NULL, QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

BEGIN TRY
    -- 把新增欄位和建立索引包在同一次交易裡。
    BEGIN TRANSACTION;

    -- 新增一個可留空的欄位，存 Google 帳號編號。
    ALTER TABLE dbo.USERS
        ADD google_sub VARCHAR(255) COLLATE Latin1_General_100_BIN2 NULL;

    -- 等新欄位建立好，再讓 SQL Server 處理這段建立索引的指令。
    EXEC sys.sp_executesql N'
        CREATE UNIQUE INDEX UX_USERS_google_sub
            ON dbo.USERS (google_sub)
            WHERE google_sub IS NOT NULL;
    ';

    -- 欄位和索引都成功，才正式保存。
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    -- 任一步出錯，就撤銷這次交易並顯示原本的錯誤。
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;