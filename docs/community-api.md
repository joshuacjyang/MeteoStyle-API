# 社群模組 Web API（HCJ）

穿搭貼文、圖片與單品標記、按讚、檢舉、風格主題。資料表照共用資料庫現有的
`OUTFIT_POSTS`、`OUTFIT_IMAGES`、`OUTFIT_ITEMS`、`OUTFIT_LIKES`、`OUTFIT_REPORTS`、`STYLE_THEMES`，
沒有改任何資料表、Models 或 DbContext。

## 給組長：合併時要看的地方

- `Program.cs` 只多兩行：`using prjMeteoStyle.Services.Community;` 和 `builder.Services.AddCommunity();`。
  社群要註冊的服務都集中在 `Services/Community/CommunityServiceCollectionExtensions.cs`。
- 沒有改共用的 `Common/ServiceResult.cs`。社群需要「沒登入／沒權限／資料不合規則」三種結果，
  另外寫在 `Services/Community/CommunityResult.cs`。
- 其他都是新檔：`Controllers/` 四個、`DTOs/Community/`、`Services/Community/`。

## 身分怎麼取得

社群不自己做登入，只讀目前的身分（`Services/Community/CurrentActor.cs`）：

1. **正式**：讀 JWT 的 `sub`，格式照 dev 分支的 AuthService：`member:{user_id}`、`backoffice:{admin_id}`。
   JWT 合進 main 後不用改程式就能讀到。到時可以再替各端點加 `[Authorize(Policy = ...)]`；
   在那之前，社群程式自己檢查身分，沒身分回 401。
2. **本機測試用**（README 第 13 節「測試 ID 僅限本機」）：只有 Development 環境，
   而且設定 `Community:DevIdentity:Enabled = true` 時，才讀這兩個標頭：
   - `X-Dev-Member-Id: 3`：當作會員 3
   - `X-Dev-Admin-Id: 1`：當作後台管理員 1

   預設是關的，要用請放在自己的 User Secrets：

   ```json
   { "Community": { "DevIdentity": { "Enabled": true } } }
   ```

   JWT 上線後，把 `CurrentActor.cs` 裡標頭那一段刪掉即可。

寫入動作會再查一次資料庫：會員要是 `ACTIVE`（停權回 403），後台帳號要 `is_active`。
後台目前不分 STAFF／SUPER，兩種角色都能做所有社群管理。

## 回應格式

- 成功：200（有內容）、201（新增）、204（沒有內容）。
- 失敗：跟 MembersController 一樣是 `{ "error": { "code": "...", "message": "中文訊息" } }`。
  - 400：資料不合規則（DataAnnotations 自動驗證則是 ASP.NET Core 預設的 ValidationProblem 格式）
  - 401：沒有身分；403：會員停權或後台帳號停用
  - 404：找不到，或是你沒有權限看（不告訴別人草稿存在）
  - 409：狀態不允許，例如待審核的貼文不能改、重複檢舉
- 時間都是 UTC，JSON 字串結尾帶 `Z`；前台顯示時再轉台灣時間。
- 列表都有分頁：`{ items, page, pageSize, totalCount }`，前台預設每頁 12 筆、後台 20 筆，最多 50。

## 前台端點

| 方法 | 路徑 | 身分 | 說明 |
| --- | --- | --- | --- |
| GET | `/api/style-themes` | 不用 | 啟用中的主題，依 sort_order |
| GET | `/api/outfits` | 不用 | 已發布的貼文。參數：`themeId`、`occasion`、`sort`（`latest` 預設／`popular`）、`page`、`pageSize` |
| GET | `/api/outfits/{id}` | 不用 | 單篇。未發布的只有作者看得到 |
| GET | `/api/outfits/mine` | 會員 | 我的貼文，可用 `status` 篩選，含退回原因 |
| POST | `/api/outfits` | 會員 | 新增草稿 |
| PUT | `/api/outfits/{id}` | 會員 | 修改草稿或被退回的貼文，圖片和單品整批換掉 |
| POST | `/api/outfits/{id}/submit` | 會員 | 送審（至少一張照片、主題要啟用中） |
| DELETE | `/api/outfits/{id}` | 會員 | 刪除自己的貼文（軟刪除） |
| PUT | `/api/outfits/{id}/like` | 會員 | 按讚，重複按不會重複計 |
| DELETE | `/api/outfits/{id}/like` | 會員 | 收回讚 |
| POST | `/api/outfits/{id}/reports` | 會員 | 檢舉別人已發布的貼文 |

登入的會員呼叫列表和單篇時，`likedByMe` 會標出自己按過讚的貼文。

### 新增／修改貼文的內容

```json
{
  "title": "台北雨天通勤穿搭",
  "description": "防潑水外套配寬褲",
  "themeId": 2,
  "occasion": "WORK",
  "showBodyInfo": true,
  "heightCm": 170.5,
  "weightKg": 60,
  "images": [
    { "imageUrl": "/uploads/outfits/a.jpg" },
    { "imageUrl": "/uploads/outfits/b.jpg" }
  ],
  "items": [
    { "imageIndex": 0, "productId": 1, "variantId": 1, "sizeWorn": "M", "fitNote": "FIT", "posX": 0.42, "posY": 0.31 },
    { "customBrand": "Uniqlo", "customName": "白色短 T" }
  ]
}
```

- `images` 的順序就是顯示順序，第一張是封面；最多 10 張。
- `items` 最多 20 件。每件要選站內商品（`productId`），不然就要填 `customName`。
- `imageIndex` 是標在第幾張照片（從 0 起算）；`posX`、`posY` 是標記點位置，0～1 的比例，左上角是 (0, 0)，
  兩個要一起給，而且要有 `imageIndex`。
- `variantId` 要同時給 `productId`，而且規格要屬於那個商品。還沒上架（`PENDING`）的商品不能標。
- `occasion`：`WORK`、`DATE`、`OUTING`、`DAILY`、`SPORT`、`FORMAL`，可留空。
- `fitNote`：`SMALL`、`FIT`、`LARGE`，可留空。
- `showBodyInfo = false` 時，身高體重仍會存，但只有作者自己看得到。

### 檢舉

```json
{ "reasonCode": "INAPPROPRIATE", "detail": "選填，原因是 OTHER 時必填" }
```

`reasonCode`：`INAPPROPRIATE`、`INFRINGEMENT`、`NOT_OUTFIT`、`OTHER`。
同一個人對同一篇只能有一筆還沒處理的檢舉；不能檢舉自己的貼文。

## 後台端點（都要後台身分）

| 方法 | 路徑 | 說明 |
| --- | --- | --- |
| GET | `/api/admin/outfits` | 全部貼文。參數：`status`、`sourceType`、`includeDeleted`、`page`、`pageSize`；`status=PENDING` 依送審先後排 |
| GET | `/api/admin/outfits/{id}` | 單篇，任何狀態都看得到 |
| POST | `/api/admin/outfits` | 新增官方貼文，直接發布（內容格式同上，至少一張照片） |
| POST | `/api/admin/outfits/{id}/review` | 審核：`{ "approve": true }` 或 `{ "approve": false, "rejectReason": "照片太暗" }` |
| POST | `/api/admin/outfits/{id}/hide` | 已發布 → 隱藏 |
| POST | `/api/admin/outfits/{id}/restore` | 隱藏 → 已發布 |
| DELETE | `/api/admin/outfits/{id}` | 軟刪除，記下是哪位管理員刪的 |
| GET | `/api/admin/outfit-reports` | 檢舉列表，未處理的排前面。參數：`status`、`outfitId` |
| POST | `/api/admin/outfit-reports/{id}/handle` | `{ "result": "RESOLVED", "hidePost": true }` 或 `{ "result": "DISMISSED" }` |
| GET | `/api/admin/style-themes` | 全部主題（含停用） |
| GET | `/api/admin/style-themes/{id}` | 單一主題 |
| POST | `/api/admin/style-themes` | 新增主題 |
| PUT | `/api/admin/style-themes/{id}` | 修改主題 |
| DELETE | `/api/admin/style-themes/{id}` | 刪除主題；已被貼文、商品、測驗或推薦用到的不能刪（409），請改成停用 |

主題代碼只能用大寫英文、數字、底線；主題色是 `#RRGGBB`。

## 貼文狀態

```
會員：DRAFT ──送審──▶ PENDING ──核准──▶ PUBLISHED ◀──恢復── HIDDEN
         ▲              │                    │                 ▲
         └──修改後再送審── REJECTED ◀──退回──┘     └──隱藏／檢舉成立──┘
官方：直接 PUBLISHED
```

- 只有 `DRAFT`、`REJECTED` 可以修改與送審。
- 刪除是軟刪除（填 `deleted_at`），刪掉的貼文前台誰都看不到，後台用 `includeDeleted=true` 才看得到。

## 還沒做的事

- **照片上傳**：目前只收網址字串，存檔位置和上傳端點要全組決定。
- **留言、收藏、追蹤**：共用資料庫沒有這些資料表（README 的模組表寫了留言和收藏）。要做的話需要先提資料庫異動。
- 官方貼文建立後不能修改，只能刪掉重發。
- STAFF 和 SUPER 權限沒有分開。

## 驗證紀錄

在本機 SQL Server LocalDB 掛共用資料庫的複本，用 HTTP 實際打過全部端點，87 項檢查全過，
包含資料庫內容核對（例如按讚數要等於按讚紀錄的筆數），以及同時送出多個請求的情況：
同一人連按讚、同時檢舉同一篇、兩位管理員同時審核或處理同一筆、同時新增同一個主題代碼，
結果都只成功一次，沒有 500。另外故意改壞兩處程式，確認對應的檢查會失敗，再改回來。

沒有測到的：JWT 真正上線後的身分讀取（目前 main 還沒有 JWT，只用本機測試標頭驗過）；
前台實際串接。
