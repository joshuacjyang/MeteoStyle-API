
# MeteoStyle API

## 天氣穿搭電商平台 — 後端 Web API

MeteoStyle 是一個結合天氣資訊、智慧穿搭推薦、
服飾電商及穿搭社群的全端網站專題。

本 Repository 負責後端 Web API、
資料庫存取及各項業務邏輯。

---

## 1. 開發技術

| 項目 | 技術 |
| --- | --- |
| 前端 | Vue |
| 後端 | ASP.NET Core Web API |
| Framework | .NET 10 |
| 程式語言 | C# |
| 資料庫 | Microsoft SQL Server |
| ORM | Entity Framework Core |
| 資料庫開發模式 | Database First |
| 資料交換格式 | JSON |
| API 測試 | Postman |
| API 規格文件 | OpenAPI |
| 身分驗證 | JWT（預計實作） |
| 版本控制 | Git / GitHub |

---

## 2. 開發環境

請先確認電腦已安裝：

- Visual Studio（支援 .NET 10）
- .NET 10 SDK
- Visual Studio Code
- SQL Server（須與共用資料庫相容）
- SQL Server Management Studio（SSMS）
- Git
- Postman
- Node.js（前端開發使用）

目前共用資料庫來源為 SQL Server 2025，
請確認本機資料庫引擎支援該資料庫版本。

---

## 3. 專題功能模組

| 模組 | 主要功能 |
| --- | --- |
| 會員與員工管理 | 註冊、登入、會員資料、員工管理 |
| 商品管理 | 商品、品牌、分類、商品規格 |
| 社群管理 | 穿搭貼文、留言、按讚、收藏 |
| 進貨庫存管理 | 供應商、進貨、庫存管理 |

其他功能包含購物車、訂單、
天氣穿搭推薦及數位衣櫥等。

---

## 4. 專案架構

    slnMeteoStyle/
    ├── prjMeteoStyle/
    │   ├── Common/
    │   ├── Controllers/
    │   ├── Data/
    │   │   └── MeteoStyleContext.cs
    │   ├── DTOs/
    │   │   ├── Auth/
    │   │   ├── Members/
    │   │   └── Employees/
    │   ├── Models/
    │   ├── Services/
    │   │   ├── Auth/
    │   │   ├── Members/
    │   │   └── Employees/
    │   ├── Properties/
    │   ├── appsettings.json
    │   ├── appsettings.Development.json
    │   ├── Program.cs
    │   └── prjMeteoStyle.csproj
    ├── slnMeteoStyle.slnx
    ├── .gitignore
    └── README.md

Database/Updates 及 Postman 資料夾
將依後續開發需求建立。

### 資料夾用途

| 資料夾 | 用途 |
| --- | --- |
| Controllers | 接收 HTTP Request、回傳 API Response |
| Models | 對應 SQL Server 資料表 |
| Data | DbContext 與資料庫存取設定 |
| DTOs | 定義前後端資料交換格式 |
| Services | 處理業務邏輯 |
| Common | 跨模組共用工具及設定 |
| Properties | 專案啟動相關設定 |
| Database/Updates | 未來的資料庫異動 SQL 腳本 |

---

## 5. 首次下載專案

取得 Repository 存取權限後，
使用 GitHub 提供的 Clone URL 下載專案。

    git clone https://github.com/joshuacjyang/MeteoStyle-API.git

進入下載後的專案資料夾。

使用 Visual Studio 開啟：

    slnMeteoStyle.slnx

請確認 NuGet 套件已成功還原。

如有需要，可在方案根目錄執行：

    dotnet restore

不需要自行重新安裝所有 NuGet 套件。

---

## 6. SQL Server 資料庫建置

本專題採用本機 SQL Server 資料庫。

每位組員使用自己的資料庫，
不直接連線至其他組員的電腦。

### 6.1 取得資料庫檔案

請向組長取得共用資料庫：

    MeteoStyle.mdf
    MeteoStyle_log.ldf

資料庫實體檔案不透過 GitHub 傳送，
請使用團隊指定的私人分享管道。

### 6.2 確認 SQL Server 版本

在 SSMS 執行：

    SELECT
        SERVERPROPERTY('ProductVersion') AS Version,
        SERVERPROPERTY('Edition') AS Edition;

請確認資料庫引擎版本相容。

### 6.3 附加資料庫

1. 開啟 SSMS。
2. 連線至本機 SQL Server。
3. 將 MDF、LDF 放在 SQL Server 可存取的位置。
4. 在 Databases 按滑鼠右鍵。
5. 選擇 Attach（附加）。
6. 選擇 Add（新增）。
7. 選擇 MeteoStyle.mdf。
8. 確認 LDF 檔案路徑正確。
9. 按下 OK。
10. 確認資料庫名稱為 MeteoStyle。

若已存在同名資料庫，請先確認並備份需要
保留的資料，不要直接刪除或覆蓋。

---

## 7. 設定資料庫連線字串

本專題使用 ASP.NET Core User Secrets
管理各組員自己的資料庫連線設定。

請勿將個人連線設定直接寫入 Program.cs。

### 設定方式

在 Visual Studio 的方案總管中：

1. 找到 prjMeteoStyle 專案。
2. 在專案名稱按滑鼠右鍵。
3. 選擇 Manage User Secrets。
4. 設定 ConnectionStrings。
5. 儲存檔案。

### 本機預設 SQL Server 執行個體

```json
{
  "ConnectionStrings": {
    "MeteoStyle": "Server=.;Database=MeteoStyle;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

### SQL Server Express 範例

```json
{
  "ConnectionStrings": {
    "MeteoStyle": "Server=.\\SQLEXPRESS;Database=MeteoStyle;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

請依照自己電腦的 SQL Server 名稱調整。

以上設定適用於本機 Windows 驗證開發環境。

若已存在其他 User Secrets 設定，
請保留原有內容。

注意：

- Secrets.json 不得上傳 GitHub。
- appsettings.json 僅存放非機密的共用設定。
- 未來 JWT 金鑰及 Email 帳密也不得上傳。
- UserSecretsId 可以保留在專案檔內。

---

## 8. 啟動 Web API

使用 Visual Studio 開啟方案，
將 prjMeteoStyle 設定為啟動專案。

按下 F5 或 Ctrl + F5 啟動。

目前開發環境網址：

| 類型 | URL |
| --- | --- |
| HTTPS | <https://localhost:7231> |
| HTTP | <http://localhost:5204> |
| Vue 前端 | <http://localhost:5183> |

實際 Port 請依 launchSettings.json
及執行時顯示的網址為準。

若前端 Port 不同，
請在本機設定 Cors:AllowedOrigins，
或先與組長討論共用設定。

---

## 9. 測試資料庫連線

使用 Postman 建立 GET Request。

    GET https://localhost:7231/api/health/database

預期回傳：

```json
{
  "message": "資料庫連線成功",
  "brandCount": 5
}
```

HTTP Status：

    200 OK

brandCount 會依實際資料庫內容改變。

若出現錯誤，請確認：

- SQL Server 是否正常執行。
- 是否已附加 MeteoStyle 資料庫。
- User Secrets 連線字串是否正確。
- Web API 是否已啟動。
- API Port 是否正確。
- 本機 HTTPS 開發憑證是否已受信任。

必要時可執行：

    dotnet dev-certs https --trust

HealthController 為開發測試用途，
正式部署前應移除或限制存取。

本專題使用 Postman 作為 API 測試工具。

- 不需要註冊或登入 Postman 帳號。
- 不另外建立團隊共用 Postman Collection。
- 各組員自行測試負責的 API。
- API 規格可透過 OpenAPI 或專案文件查閱。

---

## 10. GitHub 分支規劃

| 分支 | 用途 |
| --- | --- |
| main | 穩定展示版本 |
| dev | 團隊整合及測試版本 |
| HCJ | 組員開發分支 |
| WHC | 組員開發分支 |
| YCK | 組員開發分支 |
| 組長開發分支 | 會員與員工管理 |

以上為預計建立的分支，
實際分支名稱依團隊通知為準。

### 團隊協作流程

    個人開發分支
          ↓
    Pull Request
          ↓
    dev（整合測試）
          ↓
    Pull Request
          ↓
    main（穩定版本）

### 切換至自己的分支

    git switch <自己的分支名稱>

### 將自己的修改上傳

    git status
    git add .
    git commit -m "feat: 說明本次新增功能"
    git push

若是首次推送新分支：

    git push -u origin <自己的分支名稱>

### 同步 dev 最新版本

先確認自己的修改已適當提交，
並位於自己的開發分支。

    git fetch origin
    git merge origin/dev

若出現 Merge Conflict，
請與組長確認後處理。

### 協作規範

- 不直接修改 main 分支。
- 不直接將個人功能推送至 dev。
- 各自於指定分支開發。
- 完成階段性功能後建立 Pull Request。
- 由組長協助整合及確認共用設定。
- 不任意覆蓋其他組員的程式碼。

---

## 11. Commit 訊息規範

| 類型 | 用途 |
| --- | --- |
| feat | 新增功能 |
| fix | 修正錯誤 |
| docs | 修改文件 |
| refactor | 重構程式碼 |
| test | 新增或修改測試 |
| chore | 環境及其他維護工作 |

範例：

    feat: 新增商品查詢 API
    fix: 修正庫存數量計算
    docs: 更新資料庫建置說明
    refactor: 重構會員服務
    chore: 更新共用開發設定

---

## 12. 資料庫管理規範

本專題使用 Database First。

以下共用檔案由組長統籌管理：

- Data/MeteoStyleContext.cs
- Models/
- Program.cs
- appsettings.json
- Database/Updates/

如需修改資料庫結構：

1. 先向組長提出修改需求。
2. 確認是否影響其他模組。
3. 建立資料庫異動 SQL 腳本。
4. 更新相關 Models 與 DbContext。
5. 透過 GitHub 同步程式碼。
6. 組員備份後執行尚未執行的更新腳本。

請勿自行重新 Scaffold 整個共用資料庫。

請勿直接使用新版 MDF、LDF
覆蓋其他組員原有的開發資料庫。

各組員本機新增的測試資料不會自動同步。

---

## 13. JWT 與角色權限

JWT 共用身分驗證功能將由組長統一建立。

暫定角色：

- MEMBER：前台會員
- STAFF：後台員工
- ADMIN：後台管理員

目前 JWT 尚未正式實作，
請勿自行建立不同的驗證機制。

開發時應注意：

- 不直接信任前端傳入的使用者身分。
- 使用者身分取得與業務邏輯應適當分離。
- 未來統一使用 JWT 與授權規則。
- 暫時的測試帳號或測試 ID 僅限本機使用。
- 尚未受權限保護的 API 不得對外部署。

忘記密碼使用的重設憑證，
與登入 Access Token 分開設計。

---

## 14. 不得上傳 GitHub 的檔案

- .vs/
- bin/
- obj/
- Secrets.json
- MDF / LDF / NDF
- BAK / TRN
- 個人帳號密碼
- JWT 金鑰及 Token
- Email 寄信帳密
- 真實會員個人資料

相關規則統一設定於 .gitignore。

請注意，.gitignore 不會清除
已經存在於 Git 歷史中的機密資訊。

---

## 15. 開發進度

- [x] ASP.NET Core Web API 建置
- [x] SQL Server 資料庫建置
- [x] Entity Framework Core 設定
- [x] Scaffold-DbContext
- [x] User Secrets
- [x] CORS
- [x] Vue 與 Web API 串接測試
- [x] Postman 測試
- [x] 共用資料夾架構
- [x] .gitignore
- [ ] GitHub Repository 建置
- [ ] 組員開發環境測試
- [ ] JWT 身分驗證
- [ ] 會員與員工管理
- [ ] 商品管理
- [ ] 社群管理
- [ ] 進貨庫存管理
- [ ] 系統整合測試

---

## 16. 專題聲明

本專案為全端工程師養成班分組專題，
目前僅供教育、開發及專題展示使用。
