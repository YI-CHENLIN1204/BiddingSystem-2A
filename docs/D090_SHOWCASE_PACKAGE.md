# D090 — 2A 可展示版本（僅合成資料）

本包不是正式 Supabase 遷移包。全部歷史由 D062 公開代理價/幾何規則生成，D067 固定訓練分組，實際 Excel→人工材料範圍→Publish；非合作方真實標單、非真實工程精度。歷史案顯示 SYNTHETIC:，待偵錯案例有 SYNTHETIC 標記。不得匯入正式資料庫或當作真實歷史。價格僅選定結構體範圍。估算以 D067 受控 MAPE 為研究證據；異常正式 90/90/5 未達。

## 展示內容
- app/：Release .NET 10 Linux 執行所需檔案與已建置 Vue 靜態頁。需安裝 .NET 10 ASP.NET Core Runtime；不含真正的連線字串設定。
- demo-only.dump：PostgreSQL 16 格式、只含隔離 public schema 及合成資料。含 24 個歷史訓練案及受控測試案例、版本、紀錄；測試 case 不成為歷史。
- examples/：合成標單；evidence/：建案基本條件 cases.json、情境 variants.json、瀏覽器證據及快照、備份核對、build-commit.txt。
- SHA256SUMS：解壓後在 showcase 根目錄執行 sha256sum -c SHA256SUMS。

## 安全啟用原則（操作員執行；未對使用者主機執行）
1. 保留既有 9973/9974 與正式 Supabase，先不要停止舊服務。
2. 使用專用**新建且空白**的 PostgreSQL 16 資料庫（不得是既有正式資料庫）。專用帳號及密碼由操作員保管。若使用 Supabase，需另行核實新專案的 schema、角色、extensions 與 restore 相容性；本包的還原驗證僅為 PostgreSQL 16 CI。
3. 先確認連線目的地為本次專用新建 PostgreSQL 16 空白庫（非 Supabase、非正式 DB），確認 public 無任何使用者物件。僅在該新庫執行 `psql -X -v ON_ERROR_STOP=1 -d <專用空白DB> -c 'DROP SCHEMA public'`（不加 CASCADE；若失敗即停止），再用 `pg_restore --exit-on-error --no-owner --no-privileges -d <專用空白DB> demo-only.dump`；兩個命令均需明確指定同一展示主機、埠與帳號，禁止 --clean 或覆寫原資料庫。確認 24 Approved 歷史、來源名稱 SYNTHETIC:，來源資料不含公司原始檔。
4. 設定環境變數 ConnectionStrings__DefaultConnection 指向專用展示 DB，Standalone__Enabled=true，Standalone__InteractiveDemo=true，Standalone__Port=19973，OneD__BaseUrl 留空。進入 app/ 執行 dotnet 崴正.dll。先在 localhost 測試 health/live、工程與材料估算、待偵錯及歷次偵錯。不得把未授權真實資料放到公開無登入環境。
5. 如需正式展示網址，必須由操作員確認主機可達性、服務反向代理及隔離 DB；不要直接以本包取代 9974。回退為停止新服務、保留舊服務/舊 DB。
6. 如需展示舊正式 Supabase 資料而非獨立合成包，另走備份、兩個 nullable migrations、日期資格核對與實際使用者驗收；不能把未知結案日期填成假日期。

## 最短展示動線
工程與材料估算（不必上傳）→ 待偵錯案例 V1/V2/V3 比較數量及價格紅綠燈 → 歷次偵錯還原。另展示工作表及分類/材料量確認。D070 灰燈案例曾在隔離測試暫時停用住宅歷史後驗證；備份是在恢復 24 歷史之後建立。既存灰燈紀錄可查看，不代表當前歷史不足。

CI 還原驗證只驗 public 資料表內容指紋及包 SHA；本機操作、實際主機和 Supabase 還原須另行驗證。未處理真實原始標單核定、全面跨表自動防重、真實異常準確率。
