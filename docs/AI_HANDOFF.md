## 2026-12-01 — 2A 前後端獨立發布及部署驗證

- 以實際部署基線 `e8f6a23d65f50a8b11ce990f34cb1700ba3ada6f` 建立 `deploy/split-20261201`。本節所在提交即為拆分變更；平行的 UI 候選另有其提交。 `崴正/Program.cs` 加入 API-only 服務模式，僅綁本機且沿用具名操作員驗證，毋須 Vue 產物。 `崴正/Services/StandaloneAccess.cs` 支援單一指定的 HTTPS 代理來源。一般開發及現行合併包各有既有啟動模式。部署新增 `scripts/publish-split.sh`、`deploy/split/nginx.conf`、`deploy/split/2a-api.service`、`deploy/split/README.md` 與獨立 Actions 產物。Vue 仍以同源 `/api` 存取後端。
- 實測：Vue 型別檢查與建置成功，.NET Release 建置成功，systemd unit 靜態驗證成功。 `scripts/smoke-split.sh` 以 Nginx 1.26.3、.NET 10 及隔離 PostgreSQL 18.7 通過。實測 Vue 首頁、深層路由及靜態檔回應，匿名請求與跨來源請求拒絕，API 錯路由不回網頁。驗證 API 停止和重啟時仍可讀前端，以及切換與回滾前端時 API 維持運作。隔離合成 Excel 完成決標匯入、鋼筋人工對應、正式發布並確認一筆有效數量歷史寫入。另上傳待偵錯案，用五個合成參考案完成鋼筋數量及結構體金額區間。這是拆分後的運作驗收。 `MappingReviewFixture` 以獨立參數提供合成估算資料。
- Linux 主機 SSH 從執行環境回報 `Network is unreachable`，因此正式主機切換、TLS、公司登入與角色、真實資料端到端驗收仍待執行。本次無 schema 或 Migration，未寫入既有資料庫，未切換 `9973` 或 `9974`。下一階段由具主機存取權的環境並行建立 Nginx 候選入口及 API，先做限域操作驗收，再切換入口並保留前一版回滾。API-only 部署以 Nginx 提供靜態檔和 SPA 路由，取代原部署由 ASP.NET Core 的 `wwwroot` 提供 Vue 的方式。
- 發布提交 `794da700768e160e556cb3f7964d8b4ce8d005fb` 的 [Split deployment release #46474851093](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46474851093) 全步驟成功，產物 `2a-frontend-794da700768e160e556cb3f7964d8b4ce8d005fb`（artifact 15404078687）與 `2a-api-794da700768e160e556cb3f7964d8b4ce8d005fb`（artifact 15403509457）已上傳。另以 Chromium 經同一 Nginx 和隔離 PostgreSQL 開啟待偵錯案件頁，驗證登入後案件清單 API 回應成功，且新匯入的合成案件實際顯示。正式主機尚未切換。

## 2026-11-30 — 核心身份自動對應與數量核定隔離候選

- 基線f6aefe9，連接器仍無push CI資訊。唯讀全量117952列：鋼筋混凝土3087列中971列帶「示意」（混凝土500、鋼筋471）；結構鋼骨1066列另494示意，共1465。採明確主檔名稱、鋼筋SD等級/混凝土預拌與f'c/結構鋼骨詞、名稱規格正規化、排除示意/非材料/歧義/單位及既有字典衝突，SQL近似新增核心3類身份2688/4153（鋼筋混凝土2116/3087，非示意2116/2116；鋼骨572/1066），住宅1680、廠房1008，均與合成代理標籤一致。與上一輪非核心113799互斥合計116487/117952；非盲測、不是實際C#重播或真實正確率，不將示意列強行Auto。尚無核心新增自動數量發布率提升。
- 修改SafeMaterialDictionary.cs新增核心身份後備，保留完整核定別名優先、非核心精確主檔優先、既有供料施工/衝突/規格/單位/數量守門；成功存Auto、MaterialId、IDENTITY:標記與QUANTITY_REVIEW_REQUIRED，非直接量項核定。FinalBidService.cs拒絕身份標記或重查身份後備的Auto數量歷史；FinalBidQueryService.cs同樣區分、DRAFT_AUTO_REVIEW納入，ProjectManagementService.cs明示發布阻擋原因；兩個Vue頁面提示。人工對應原流程仍可核定或排除數量，既有正式歷史不動。新增C#守門及隔離PG實際匯入、衝突拒絕、身份Auto、阻擋發布及人工確認後發布測試。未編譯/CI尚未確認；現有資料庫、參數、Linux、9974無變更。無Migration。後續確認CI，獨立真實量項及核定資料仍缺，不宣稱正式部署或95%材料數量目標達成。

## 2026-11-30 — 多階段材料身份實驗及實際非核心主檔Auto導入候選

- 基線97da71c；唯讀336 Approved案、117952列、104材料代理標籤。使用同先前建案分層五折及NFKC名稱；移除明確樓棟/樓層與作業區尾碼（合成命名模式觀察所得，不是未見真實盲測），名稱＋相容單位。主檔唯一名稱匹配114807/117952；加入鋼筋/混凝土特徵（未學習）116167/117952、核心2116/3087；加其他四折一致且至少3案之名稱學習117952/117952（核心3087），加入工資/物理量守門116233/117952、核心1915/3087。所有預測與合成代理標籤一致，不聲稱真實精確率。後續實際非核心主檔候選更保守：只允許唯一主檔全名、樓棟樓層尾碼規格與spec相同、明示作業區、正量、單位及原字典衝突守門，不對鋼筋/混凝土/結構鋼骨開放 fallback；SQL近似113799/117952（住宅98021/101166、廠房15778/16786），全部代理一致；非核心113799/113799。SQL同單位比對，C#用既有換算；正規化與規則未逐列比對，不聲稱實際部署數值。首次SQL欄位歧義與一次statement timeout，修正別名/物化distinct鍵後成功。
- 實際產品候選：SafeMaterialDictionary.Load 載入標準主檔，無完整核定別名才走 MatchCatalog；原有完整別名優先，既有衝突、明示工料排除、無規格、單位及數量不變。唯一非核心標準主檔匹配會由 FinalBidImportService 持久化 MaterialId 與 Auto、MatchedKeyword=CATALOG:...，非僅顯示提示；FinalBidQueryService/FinalBidService 使用同 matcher 重查，保留原純材料數量歷史範圍，不自動建立別名、不寫既有歷史、不加入代理標籤學習模型。MaterialDictionaryChecks 增10項守門測試、MaterialDictionaryPostgres 增實際匯入/查詢/發布無核心歷史及字典不變契約。未編譯、CI尚未確認；真實資料未驗收、不得宣稱網站已提高Auto。核心量項95%目標未達，不放寬現行完整別名安全規則。無Migration、Supabase、Linux或9974變更。

## 2026-11-30 — 計價口徑唯讀提示，撤回額外一律排除候選

- 基於78a450e敏感度結果，將98a320b新增的一律排除字樣與其相關測試回復至已通過f8cb608的原狀（保留既有供料施工/非材料守門）。新增 `崴正/Services/BillingScopeReview.cs`，明示純材料、工料合併、純工資、衝突或未確認，否定與分別計價不誤判；不推定未標示為材料費。新增 `FinalBidQueryService.cs` 唯讀 billingScopeAdvice 欄位，`FinalBidView.vue`/`ProjectDetailView.vue` 顯示計價口徑及需覆核提示。不是正式核定，不改Auto/數量/價格發布資格，不新增Migration/寫入路由，不重新判定310筆歷史。
- `MaterialDictionaryChecks.cs` 增9組提示測試及不新增一律排除斷言，`MaterialDictionaryPostgres.cs` 核對既有工料API輸出。CI尚未取得；現有正式網站、Supabase、Linux、9974不變。下一階段需核定真實別名及物理量計量來源，才能安全改善Auto/歷史基準；本次不宣稱提升正式Auto。既有研究結果保留原快照。

## 2026-11-30 — 字典導入前資料來源與既有工料守門缺口

- 以已通過五個CI的f8cb608為基線，現行人工核定本來即可學習完整別名，不另造重複功能。Supabase唯讀確認字典67筆、含完整別名分隔符0；142稽核僅126 PublishHistoryBaseline與16 CreateAnalysisCaseFromUpload，無 UpdateMapping，既有Manual標記不是核定證據。全量核心3087列中，至少3不同案且歷史材料ID一致的未核定候選411鍵/2538列（混凝土241鍵1378列、鋼筋170鍵1160列）；另以明確鋼筋等級、標準kg、非工料、排除合成情境及舊字典歧義保守篩得67鍵347列；混凝土初篩未命中，常見f'c=280未附明確強度單位，不猜測。均非核定真值，不批次寫正式字典。
- 實際發現現行BundledServices未識別明示「含材料工資與施工」。資料庫SELECT：住宅混凝土186列/129案，其中162列連結非刪除非outlier歷史；鋼筋156列/99案，其中148列連結歷史。合計342列、310列有有效歷史連結；不把重疊建案數相加為獨立案數，不宣稱310均是錯誤，須核對計量口徑。新增 `TwoAScopePolicy.cs` 精確含材料工資與/及施工（可有分隔）匹配，沿用既有否定及分別計價例外，不改大項價格範圍。`MaterialDictionaryChecks.cs` 加5個措辭及完整別名不得繞過守門；`MaterialDictionaryPostgres.cs` 加3組實際匯入/核定/發布契約，audit預期9→12。CI尚未執行確認，不宣稱修正已部署。既有Approved歷史保留，未重算或刪除；後續需獨立覆核，若變更基準必須重驗受影響估算結果。此次不改Migration、正式DB、Linux及9974。

## 2026-11-30 — 最終整合驗證候選（受控 C#，待 CI）

- 基線4798eda，新增 `崴正/Services/Research/CoreAcceptanceCandidates.cs`（完整核定別名待審規劃，至少3個不同建案及一致材料/單位/既有字典守門；區間校準候選，至少30個不同校準案、拒絕重疊、保持P50），不註冊DI、不對外提供路由、不寫入字典或調參。
- 新增 `tests/WorkbookParserTests/CoreAcceptance.cs` 及 `--core-acceptance`、`.github/workflows/core-acceptance.yml`，全新隔離 PostgreSQL fixture，336個受控建案、40320筆人造映射契約、5折中獨立校準與測試各1008次正式C#估算service呼叫（合計2016），核對參考ID、Auto預期、上下界、P50、校準案重疊拒絕和資料不變。不把刻意構造的50%預期Auto當實際準確率；不使用企業或既有Supabase資料。未編譯/執行，CI尚未確認。本環境無.NET SDK，搜尋未取得原45住宅+27廠房留出原始檔與manifest，無法宣稱獨立驗收或正式部署。
- 保留現行正式模型與資料庫，既有安全字典實驗不重跑。下一步確認新CI實際結果及取得凍結外部資料，再決定核定別名與校準導入；無Migration、Supabase、Linux或9974變更。

## 2026-11-29 — 公開總覽403修正候選

- 使用者外部瀏覽器已載入 SPA，ss 確認0.0.0.0:9973，惟 /api/one-d/status 403 導致 Dashboard Promise.all 全部不賦值、顯示0。核對控制器 status 只讀本機 HttpClient.BaseAddress 設定，不呼叫外部服務。修正 Program.cs 僅允許 GET 精確 status 路徑；其他1D路徑維持阻擋；DashboardView.vue 對非必要狀態請求提供 fallback；smoke 新增 status 200/configured false 與外部結果及POST阻擋。未修改9974、資料庫或外部1D。CI及部署待驗證。

## 2026-11-29 — 公開互動模式候選

- 使用者確認現有資料可公開且接受匿名永久寫入。新增 opt-in `Standalone:PublicInteractive`、`AcceptAnonymousWrites`、`PublicHost`，保留原模式，公開模式拒絕外部1D整合及異常Host/Origin；請求標記不是認證。HTTP 無 TLS、匿名可任意修改，仍有濫用與資料污染風險。未改資料庫、Linux 或9974。新增 smoke，CI 尚待確認；此提交不代表已部署。

## 2026-11-29 — 免登入完整操作展示候選

- 新增 Standalone:InteractiveDemo，與既有 PublicDemo 互斥；不要求網站登入，維持 loopback 監聽及 SSH forwarding，保留同源／Host／既有 X-2A-Request 請求檢查，不阻擋正常寫入 API。可用 Supabase 連線字串；不得直接暴露未驗證共享資料庫於公開網路。
- 修改 Program.cs 與 smoke-standalone.sh。新增無真實資料庫的 HTTP 路由契約驗證；CI 尚未執行完成，實際資料庫寫入與 UI 尚未驗收。
- 已唯讀盤點 Supabase：住宅210、廠房126，皆 Approved；決標117952、待偵錯16、稽核142。待偵錯15有測試/合成標記，1無；不能推定所有資料可公開。無資料庫、演算法、Migration 或伺服器變更。
- 下一步：CI 驗證後，使用受控 SSH 通道啟動候選、確認資料範圍與完整操作，勿直接公開匿名寫入共用資料庫。原公開唯讀和安全模式保留。回滾使用 908f243 與既有設定。

## 2026-11-29 — 免登入展示發布包主機驗證

依使用者SSH截圖，908f2434d28dad0d566e0d26ae336795ea0d7167 已上傳、sha256sum OK、RELEASE_COMMIT吻合。command -v psql 無輸出，5432未監聽；docker ps 只列圖面比對兩服務。未確認主機已切換新版。下一步可用獨立PostgreSQL16容器（僅loopback）、固定提交既有 MappingReviewFixture 產生合成完整schema及少量示範列、獨立SELECT-only reader，驗證後才啟用免登入展示。既有fixture不含完整歷史樣本，不宣稱正式估算功能驗收。此次僅記錄使用者實測，不執行遠端操作、不修改主機防火牆、正式Supabase或其他服務。

## 2026-11-29 — 依使用者要求支援 IP:9973 免登入展示

研究分支 `research/bid-identity-quantity-20261128`，基線 809052d，程式提交 [908f243](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/908f2434d28dad0d566e0d26ae336795ea0d7167)。使用者確認期望沿用舊版直接IP+Port連線、訪客不輸入網站密碼。原SSH/Basic受保護模式保留備用，新增明確 opt-in Standalone__PublicDemo=true；Program.cs 與 scripts/smoke-standalone.sh 修改。公開模式監聽IPv4 Any、無網站帳密、不啟用CORS，所有非GET/HEAD拒絕403，阻擋跨來源與1D proxy；連線設定必須本機127.0.0.1、資料庫2a_demo、帳號2a_demo_reader，禁止設定1D外部URL。這僅為啟動組態限制，仍必須實際建立隔離、唯讀、無機密的展示DB及核對權限；不等同已完成DB隔離或全部功能。匿名展示不可修改、上傳或回寫；若要全功能免登入需確認受信任網路及資料授權，不自行放開正式資料。

- 實際 [Run 46245070143](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46245070143) job 141290270874 completed/success，logs STANDALONE ACCESS CHECKS PASS、STANDALONE SMOKE PASS、PUBLIC DEMO SMOKE PASS；受保護舊模式回歸、匿名首頁/深層路由/assets、IPv4 wildcard監聽、非展示DB組態啟動拒絕、POST/PUT/DELETE/PATCH403、未知API404。公開模式測試使用port1占位DB，沒有驗證公開資料查詢或真正外部網路可達。[Run 46245070160](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46245070160) 原受保護mapping HTTP回歸 job 141290270868 completed/success。新版發布包已產出。
- 使用者已上傳acfd944並建立0600 access.env（畫面OK），未確認切換systemd；指示停止舊帳密部署流程，不再需要網站密碼供公開模式使用。未執行遠端操作或更改實際服務、資料庫、主機防火牆；正式DB不可連接匿名模式。下一步先確認展示資料庫及主機/校方網路規則，再切換固定版本並驗證外部瀏覽。原正式估算與候選邏輯不變，main/共享分支不變。

## 2026-11-29 — 實驗室 standalone 帳密存取控制及固定發布包

研究分支 `research/bid-identity-quantity-20261128`，基線 d4efccc，程式提交 78b7e99，建置修正 [acfd944](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/acfd9448f8db793f1d3667dcdad7a7c20dcc8d09)。修改崴正/Program.cs、Services/AuditLogService.cs，新增 Services/StandaloneAccess.cs，修改 frontend/src/services/api.ts、scripts/smoke-standalone.sh、scripts/smoke-mapping-review.sh。

- 因時間限制，採單一具名操作帳號、瀏覽器原生HTTP Basic驗證，僅供Kestrel loopback及加密SSH轉送，不做新登入頁或多角色權限。standalone 啟動必須提供 Standalone__Operator、Standalone__PasswordSalt（16 bytes hex）、Standalone__PasswordHash（32 bytes hex，PBKDF2 SHA256 210000 iterations）；禁止System作為登入帳號。密碼至少16字元，固定時間比較，不存明文密碼、不放憑證至repo。除GET /health/live之外，首頁、靜態檔與所有API先通過驗證；限制Host本機、拒絕跨站Origin/Sec-Fetch-Site，非GET/HEAD要求X-2A-Request: 1，Vue共用API client加入header，standalone不啟用CORS。AuditLogService從已驗證principal取名稱，非HTTP/未驗證仍System；無Migration。非standalone舊模式未加此保護，不可用它對外公開。此方案非HTTPS公開站台或RBAC，瀏覽器Basic憑證快取與逐請求KDF成本尚未驗收，沒有完整限速或多帳號撤權；部署必須保持SSH tunnel與操作帳號限授權者。
- 第一輪CI 46242141012/46242140951/46242140988/46242140967 出現 AuditLogService constructor 漏接httpContext 的 CS0103，未發布；acfd944修正可選注入參數以保留既有測試呼叫。修正後 [Run 46242224496](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46242224496) job 141281370930 success，實際無/錯密碼401（含audit、projects、mapping）、錯Host/Origin及缺寫入header403、合法首頁/深層路由/assets、未知API404、loopback與artifact驗證通過。[Run 46242224507](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46242224507) 141281370904 success（隔離PostgreSQL匯入/對應/發布/reopen），[Run 46242224495](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46242224495) contract/release-build兩job success（68項、重播自測、既有Excel解析、前後端build及Compose）。修正後原審核HTTP整合workflow因paths未觸發，不得稱已重跑；未實際HTTP驗證稽核actor寫入、瀏覽器Basic互動、完整UI、真實資料庫或多角色。
- 實驗室仍為398cf2f、假DB、9973 loopback，未修改遠端、正式DB或main/共享分支。下一步優先下載固定acfd944發布包，在同一帳號下建立0600憑證設定檔（僅salt/hash，密碼由使用者私下生成），保留舊release與unit回滾；先假DB部署檢查health/匿名401/授權首頁，再使用授權的隔離資料庫驗收，正式Supabase機密資料與對外開放需另經核准。不得將正式資料庫憑證貼進聊天、公開repo或命令歷史。

## 2026-11-29 — 安全字典正式匯入整合及歷史發布回歸

研究分支 `research/bid-identity-quantity-20261128`，基線 37e6305，程式提交 [3c602e9](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/3c602e93b83a5fbca1994fa68f44a785f8cd3568)，CI觸發範圍補強 [b5d22ac](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/b5d22ac12b0a4a9ca193259d4561ec5f12ccc479)。沿用 PR#4 的既有驗證版本（fix/material-dictionary-safe-match-20261123），先查核主要服務與共同基線2d574e8內容相同，再選擇性移植，未合併PR、未變更main/共享分支。

- 修改崴正/Services/{FinalBidImportService,FinalBidService,MaterialMappingService,ProjectManagementService,TwoAScopePolicy,UnitConversionService,FinalBidQueryService}.cs，新增 SafeMaterialDictionary.cs。原Contains最長詞不再直接授權Auto；完整名稱+規格已核定別名、唯一啟用主檔、正量及可換算單位才可Auto；舊關鍵字僅供候選或衝突否決。人工確認別名不覆寫不同材料ID；既有Draft Auto在發布前重新核對字典。沿用PR#4明示供料施工不進純材料歷史、原結構體價款仍依原條件計算；複合工項的研究數量預覽不等同正式入模資格。不放寬鋼筋/混凝土正式範圍，不重新學習已發布歷史，不做資料Migration或修改正式DB。完整別名不足會降低Auto率，不能將840/844族候選覆蓋當Auto率；備註等工程口徑仍須人工確認。
- 合併原有候選建議至FinalBidQueryService及FinalBidView.vue；保留既有頁面及PR#4本頁同來源候選帶入、逐筆核定，不自動提交；無新頁面或測試憑證。新增/移植 MaterialDictionaryChecks.cs、MaterialDictionaryPostgres.cs、material-alias-panel.json、測試csproj及入口，新增 .github/workflows/safe-mapping-regression.yml；擴充既有研究/standalone CI 對服務及前端變更的觸發路徑。
- 實測 [Run 46241250557](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46241250557) job 141278322760 completed/success，隔離 PostgreSQL16 完整schema，實際匯入/人工對應/學習/再次匯入、單位不符、衝突、歷史發布/重送/reopen、稽核、明示供料施工與分開計價案例、同來源同規格逐筆核定全部通過；[Run 46241250486](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46241250486) job 141278322777 completed/success，原審核HTTP、跨頁重複提示、資料hash不變、SELECT-only寫入拒絕、舊路由404再驗證成功。
- 同程式內容的CI補強提交 b5d22ac 狀態：Run 46241326054: standalone completed/success (Publish same-origin Vue and API package: completed/success; Verify Kestrel route isolation (no database): completed/success; Package verified release: completed/success; Run actions/upload-artifact@v4: completed/success)。Run 46241326062: contract completed/success (Run dotnet run --project tests/BidCandidateContract/BidCandidateContract.csproj --configuration Release: completed/success; Verify offline replay comparison contract: completed/success)；release-build completed/success (Publish full backend: completed/success; Existing workbook parser regression: completed/success; Build Vue production assets: completed/success; Validate Compose configuration without real credentials: completed/success)。未完成者不能視為通過。
- 尚未實測真實Excel新版Auto率、全系統瀏覽器操作、正式身份/角色授權、正式Supabase schema與完整資料；AuditLog既有System actor及普通模式API權限缺口未修。實驗室9973仍維持398cf2f smoke與假DB，不可因時間不足直接對外開放或接正式機密資料。下一步優先驗收現有介面、權限邊界與固定發布包，確認正式資料使用授權後才更新部署；不再擴充臨時介面或研究版本。

## 2026-11-29 — 既有決標審核整合，退役臨時測試介面

研究分支 `research/bid-identity-quantity-20261128`，基線 fa2a952，程式提交 [db8547f](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/db8547face27b74eec29260e11f7d580473eeecd)。使用者確認獨立候選預覽僅臨時用途，正式系統保留原有操作流程。

- 新增 `崴正/Services/Research/MappingCandidateReview.cs`，修改 `崴正/Services/FinalBidQueryService.cs`、`frontend/src/views/FinalBidView.vue`：在原 GET /api/Estimation/mapping-items 加入 candidateSuggestion 與 candidateStatus；既有工項卡片增加辨識建議（工項族、候選材料、與現有對應不同、疑似重複計量）。以完整單一 Draft 建案（最多5000列，來源工作表/列號唯一及同一來源檔）進行候選辨識，先全文件計算再依頁面ID顯示，忽略列不顯示建議但保守納入重複核對；已發布建案不重算建議。舊Note含整列文字，用作保守排除證據，不提供候選換算量欄位、不視為已核定備註，全部CanPublish=false。主檔不可用/來源缺漏等情況不自動補值，回傳狀態保留既有審核流程。候選只是提示，不自動選材料、不覆蓋既有Auto/Manual/Pending、未修改匯入、核定、發布、估算或歷史資料。未變更DB schema，無Migration。未測大量資料效能、並行編輯一致性或真實工程標單端到端辨識。
- 修改 Program.cs、frontend/src/router/index.ts，刪除 ResearchCandidatePreviewView.vue、CandidatePreviewEndpoint.cs、CandidateWorkbookEndpoint.cs、舊smoke腳本與合成兩表schema，移除臨時路由、測試API與Bearer模式；保留核心C#候選服務、離線比較與Excel解析器回歸。先前新增ExplicitNote解析欄位仍保留，但未入庫。此變更不是正式登入或授權的實作；既有API仍缺身份驗證，不能因此對外開放真實資料。
- 新增 tests/WorkbookParserTests/MappingReviewFixture.cs、scripts/smoke-mapping-review.sh，更新測試入口與 .github/workflows/candidate-api.yml。實際 CI [Run 46239816206](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46239816206) job 141273838182 completed/success，logs EXISTING MAPPING REVIEW CANDIDATE INTEGRATION PASS。PostgreSQL16以EF EnsureCreated建立隔離完整模型schema，合成草稿6列/已核定1列，SELECT-only帳號UPDATE實際遭拒。真實HTTP原mapping-items回200，跨頁重複提示、備註不含料無主檔候選、防水族、現有人工材料不被替換、忽略列無建議、全部禁止發布且無換算量欄位、已核定/全案查詢無建議、前後final_bid_item內容hash一致、停用合成主檔仍能讀原明細、三舊測試POST路由404，全部通過。
- [Run 46239816123](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46239816123) contract及release-build兩job completed/success（68項規則、重播自測、完整後端publish、原Excel parser回歸、Vue build、Compose config）；[Run 46239816174](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46239816174) standalone job completed/success（無Nginx發布、Kestrel路由驗證、artifact）。未完成瀏覽器實際操作、正式DB/權限驗收、真實標單新版本對照；未部署，實驗室9973仍為398cf2f smoke/假DB。main、共享分支與PR#4不變。
- 下一步停止新增臨時介面，完成原回寫頁瀏覽器驗收、正式身份驗證與角色/稽核、隔離完整匯入至核定發布回歸，確認原自動字典Contains安全性（PR#4尚未合併）、正式估算入模守門及真實標單對照，再以固定release更新9973。不得將候選提示覆蓋率稱為正式材料自動對應率。

## 2026-11-29 — XLSX 候選預覽與 Vue 測試介面串接

研究分支 `research/bid-identity-quantity-20261128`，基線 e29509c，程式提交 [592a7ea](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/592a7ea398551bb8b736db7dd6c8b2b8b9d63792)。修改 Program.cs、TenderExcelParser.cs、Models/TenderImportRowDto.cs、Services/Research/CandidatePreviewEndpoint.cs，新增 Services/Research/CandidateWorkbookEndpoint.cs（均在崴正/）；修改 frontend/src/router/index.ts，新增 frontend/src/views/ResearchCandidatePreviewView.vue；修改 tests/WorkbookParserTests/Program.cs、scripts/smoke-candidate-api.sh、.github/workflows/candidate-api.yml。

- 沿用既有 Excel 解析器，在原本預設關閉且 loopback/Bearer 保護的 ResearchCandidate 模式新增 POST /api/research/candidate-sheets 與 /api/research/candidate-workbook。先列出可選工作表（排除名稱含總表），再明確指定住宅/廠房與工作表；來源採檔案SHA256、工作表及列號，使用伺服器唯讀主檔和同一候選服務。新增 ExplicitNote 只擷取標頭為備註/備考的第一欄；保留原 Note 整列字串及原匯入行為。未修改原決標匯入/人工對應/發布邏輯，未擴大估算範圍。
- 隔離預覽只支援 XLSX，1800KiB檔案、2MiB請求、ZIP宣告解壓大小32MiB/256 entries、選定工作表掃描500000 cells、最多2000解析明細，超限拒絕。這些是初步限額，不是完整惡意Excel資源耗盡防護。原 parser 仍可能略過無數量/單價/複價的列，未證明實務全列解析覆蓋率；明示備註只認兩種表頭。
- 新 Vue 頁 /research-candidate-preview，憑證僅頁面記憶體、不寫localStorage或打包固定token；檔案選擇、工作表勾選、用途、預覽、分類/主檔ID/數量/原因、50筆分頁與多義/無主檔篩選。前端檢查所有結果CanPublish=false。獨立測試頁並非已取代現有正式回寫頁、尚未做實際瀏覽器E2E或真實標單上傳。未完成正式身份驗證、角色授權與歷史發布限制；正常模式既有API權限缺口仍存在。
- 實際 CI [Run 46237851528](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46237851528) job 141267746784 completed/success，logs WORKBOOK UPLOAD PREVIEW PASS 及 CANDIDATE API ISOLATED READ-ONLY SMOKE PASS。C# ClosedXML 生成兩工作表三列合成 XLSX；未授權列工作表401、合法列工作表200、未選/無效表400、單表解析2列與噸轉kg、真正備註不含材料阻擋、雙表3列重複換算量撤銷、非XLSX400；原隔離JSON/權限/主檔停用/SELECT-only帳號UPDATE拒絕皆回歸通過。無真實資料或完整正式schema。
- [Run 46237851547](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46237851547) contract及release-build兩job completed/success（68項、比較工具、後端publish、既有parser回歸、Vue build、舊Compose config）；[Run 46237851531](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46237851531) standalone job completed/success，Kestrel路由、無Nginx發布包及artifact成功。未部署該包至實驗室，9973維持398cf2f smoke/假DB；未修改正式DB、Migration、歷史、main、共享分支或PR#4。
- 下一步優先完成真正全系統身份驗證/授權與隔離完整schema，然後將同一候選服務接入既有決標草稿審核與前端，候選不能自行變成核定/歷史；取得本機真實Excel端到端解析比較及獨立核定資料。保持C#正式架構、無Nginx、9973、systemd，尚不開放真實資料。

## 2026-11-29 — 隔離 C# 候選 API 與 PostgreSQL 唯讀驗證

研究分支 `research/bid-identity-quantity-20261128`，基線 9e43ad7，程式提交 [8455171](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/84551710db6af91e3184c1cf897a5b30052ad12a)。更新 `崴正/Program.cs`，新增 `崴正/Services/Research/CandidatePreviewEndpoint.cs`、`tests/CandidateApi/schema.sql`、`scripts/smoke-candidate-api.sh`、`.github/workflows/candidate-api.yml`。

- 新增預設關閉的 ResearchCandidate__Enabled 模式，必須搭配 Standalone loopback、64字元hex Bearer token；無效/缺失token回401、常數時間比較、API no-store、此模式不啟用CORS、不映射既有Controllers，僅 POST /api/research/candidate-preview，拒絕其他API。此為隔離測試用單一服務憑證，非正式使用者登入/角色授權。現行正常模式的既有API權限缺口尚未修復。健康檢查及靜態SPA仍可讀；不在共用主機使用真實機密資料。
- 接收單份已解析明細（最多2000列、2MiB body），檢查用途、欄位長度、來源定位及同一文件/用途、重複列；EF Core AsNoTracking 直接查詢三目標材料及單位主檔，客戶端不能傳入主檔ID，主檔不可用/未就緒503，不呼叫SaveChanges；沿用87條候選規則、重複守門及 CanPublish=false。未串接Excel匯入、前端或既有核定回寫，不擴大正式估算範圍。
- 實際隔離 CI [Run 46236605282](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46236605282) job 141263915440 completed/success，logs CANDIDATE API ISOLATED READ-ONLY SMOKE PASS。PostgreSQL16臨時合成兩表三主檔，SELECT-only帳號查詢成功且UPDATE實際permission denied。HTTP缺token/錯token/偽造Forwarded header 401；合法請求200、噸轉公斤、規格排除、鋼骨僅身分、全禁止發布；空/NULL/未知用途/重複列/混合文件用途400；跨工作表重複候選撤銷；四條既有或未知API GET/POST均404；停用合成主檔後503且未授權仍401。未測正式Supabase資料或完整schema，沒有Migration。
- 其他同提交CI狀態：Run 46236605271: release-build completed/success (Publish full backend: completed/success; Existing workbook parser regression: completed/success; Build Vue production assets: completed/success; Validate Compose configuration without real credentials: completed/success)；contract completed/success (Run dotnet run --project tests/BidCandidateContract/BidCandidateContract.csproj --configuration Release: completed/success; Verify offline replay comparison contract: completed/success)。Run 46236605252: standalone completed/success (Publish same-origin Vue and API package: completed/success; Verify Kestrel route isolation (no database): completed/success; Run actions/upload-artifact@v4: completed/success)。未確認項目不視為通過。844筆本機對照結果維持前輪，不重新上傳企業資料。
- 實驗室9973仍運行398cf2f smoke，未部署新artifact，未修改正式DB/main/共享分支/PR#4。下一步確認既有權限與身份設計（正式認證、角色/稽核、TLS及受保護的全部API）、隔離完整schema與匯入/候選預覽串接，正式上線前才接真實資料。保留無Nginx/systemd路線。

## 2026-11-29 — 844 筆私有 C# / V8 實際重播完成

基線 c1f82bd，使用者在本機 detached worktree 1e34df2 執行 ReplayAudit（非雲端CI），提供完整終端統計。資料600/80/164筆，C#候選覆蓋598/78/164，與V8完全一致（840/844）。工項族集合相符599/79/164=842/844；身分狀態與三目標主檔候選ID各844/844；換算量完全相符600/75/164=839/844；所有比較欄位相符599/74/164=837/844。共7個欄位差異，2族與5預覽；C#預覽6/0/6，V8為6/5/6，5筆均由工具標記 REVIEW_LAYOUT_SCOPE_DIFFERENCE，新增預覽0、非預期移除0、違規發布0。31筆三目標主檔候選不變。不將含大量空候選的ID一致率或數量一致率稱為準確率。

- 直接檢查私有fixture與固定版本C#原始碼：兩筆符合獨立「整體粉光」名稱規則、V8建議族為粉光泥作；C#回傳整體粉光工資，原成分證據仍為粉光泥作。V2已保留此獨立工資命名證據，V7僅保留父族。此為兩族差異的可重現靜態診斷，與終端每實務文件一差異的統計吻合；尚未取得實際逐列report核對，不宣稱已讀report。建議保留更細工資候選，仍需人工核定，不為100%字串一致而回退。校對文件非核定決標，不放寬正式結構體章節資格。
- 此輪記錄使用者實測，未修改C#或凍結fixture，未重新執行.NET、正式API、DB、獨立真實盲測。未上傳企業逐列明細或報告，未改main/共享分支/PR#4/估算範圍；實驗室9973仍為398cf2f smoke、假DB。下一步核對report兩筆族差異（使用者可僅提供Family的Expected/Actual），然後進入受保護的唯讀C#候選API及隔離資料庫驗收，並完成身份授權、上線門檻。不得把候選服務CanPublish=false當成現行正式API已具授權。

## 2026-11-29 — V11 私有逐列 C# / Python V8 對照工具

研究分支 `research/bid-identity-quantity-20261128`，基線 10d263a，程式提交 [1e34df2](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/1e34df2f821454284288402295730b1b4323f9c5)。新增 `tests/BidCandidateContract/ReplayAudit.cs`，更新同目錄 Program.cs 及研究候選 CI。以 --replay <private-fixture.json> <new-report.json> 模式讀取私有凍結 V8 結果，使用同一 C# 候選服務按文件整批重播（包括跨頁重複守門）。不讀寫資料庫、無HTTP/網路呼叫、不修改正式候選規則、不覆寫報告。比對族集合、狀態、主檔候選ID、數量（絕對容差0.000001另列完全相同數）、新增/移除預覽、校對章節範圍差異與CanPublish。逐列差異報告留本地，終端僅列各文件統計。一般差異是待審，不以相符率當真值或上線門檻通過；發布違規回傳非零。

- 本地讀取既有三份V8 CSV，製作私有JSON fixture（844筆，600/80/164；參考候選覆蓋598/78/164、三材料ID候選17/5/9、預覽6/5/6）。以原始名稱（合成資料沿用V6去生成尾碼名稱及移除合成情境規格）、單位/量/項次/工程大項/規格備註及原工作表列號輸入，兩實務文件用途沿用住宅假設。原V8發布資格844筆全禁止，列定位唯一，數量用十進位字串，主檔快照沿用V8三筆。未重跑Excel parser，沒有新歷史資料。JSON不包含單價複價，但含合作方名稱及數量，僅對話私下交付，不上傳GitHub、共享實驗室主機或雲端CI。校對表5筆Python預覽來自鋼筋工程/混凝土工程章節，C#正式範圍不同，若因此拒絕獨立分類，不放寬範圍。
- GitHub Actions [Run 46234231204](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46234231204)，contract job 141256563556 completed/success，logs ALL 68 CHECKS PASSED，新增離線比較自測5人工構造列、3刻意差異全部正確報告（包含容差、用途/身分差異、新增預覽與校對章節撤銷）。release-build job 141256563307：completed/success；Publish full backend: completed/success；Existing workbook parser regression: completed/success；Build Vue production assets: completed/success；Validate Compose configuration without real credentials: completed/success。本地工具環境無.NET SDK，不得將CI五例自測視作844列實際C#對照。使用者本機.NET 10環境執行 `dotnet run --project tests/BidCandidateContract/BidCandidateContract.csproj -c Release -- --replay <private-fixture.json> <new-report.json>`，回報統計即可。
- 下一步取得844列實際對照結果後逐一處理差異，再做受保護的正式API接點及權限/隔離DB回歸。實驗室9973維持已驗證的398cf2f smoke服務、假DB及loopback；未遠端操作、未改正式DB、估算範圍、main、共享分支或PR#4。真實工程核定真值不足，未測正式API或對外存取。

## 2026-11-29 — 實驗室發布包完整性與路由實測通過

依使用者終端截圖，實驗室部署目錄 smoke release 的 RELEASE_COMMIT 顯示 398cf2faf960ee2359585641bddf536456602644，sha256sum -c 回傳 2a-standalone.tar.gz: OK；127.0.0.1:9973 首頁 HTTP 200、/projects HTTP 200、/api/not-found HTTP 404。前輪 systemd user active/enabled 與 loopback IPv4/IPv6 監聽、/health/live HTTP 200 亦已確認。這是實際主機部署及基本 HTTP 路由驗收，不是瀏覽器完整功能或真實 DB 驗收；SHA256 驗證為發布壓縮包完整性，不等同逐一驗證已解壓檔案。尚未驗證重啟/登出後存活。

伺服器基礎部署階段至此完成，不需再反覆操作容器或更換port。仍使用假資料庫、僅loopback，未公開服務。下一階段回到研究分支開發：身份驗證及授權、隔離資料庫、844列 C#/Python 本地對照、候選唯讀API整合、回歸及安全驗收，完成後再以固定commit發布包更新systemd。不得在未具身份驗證的共享主機服務接正式資料庫。保留舊版回滾檔及圖面比對服務。此次僅記錄使用者實測結果，未執行遠端操作、修改應用程式或DB。

## 2026-11-29 — 實驗室 systemd user 背景服務啟動通過

使用者提供終端截圖，確認已由前景程序切換至 2a-standalone.service（systemd --user），Loaded enabled、Active active (running)、Kestrel Production、健康檢查 HTTP 200 {"status":"live"}，ss 顯示僅 IPv4/IPv6 loopback 9973。啟動時服務狀態記憶體約35.1MB，非長期負載實測。前輪已確認 Linger=yes；開機自啟已設定，但未重啟伺服器或實際驗證登出後存活。工作目錄為前輪 smoke release；尚未取得 RELEASE_COMMIT 與 SHA256 實際輸出。無Nginx/Docker新版程序，舊容器仍保留。

仍使用假資料庫連線；前景頁面請求曾出現例外堆疊，未取得完整根因，不代表正式API測試通過。下一步先確認瀏覽器首頁與深層路由、未知API 404、發布版本和服務狀態；再完成身份驗證及權限設計、隔離測試資料庫與候選機制整合，不能把正式資料庫憑證放入未受保護的 systemd Environment 或公開repo。共享主機 loopback 並非身份驗證。正式對外開放、TLS、真實資料庫、完整API及研究規則整合均未驗收。此次只記錄使用者執行結果，無遠端操作、程式或DB變更。

## 2026-11-29 — 實驗室 standalone 9973 啟動驗證

依使用者 Windows CMD 截圖，經 SSH local forwarding 呼叫 http://127.0.0.1:9973/health/live，HTTP 200、Server: Kestrel、JSON {"status":"live"}，證明使用者端至實驗室 standalone 服務的連線及程序存活。發布版本依前輪指令預期為 398cf2f，尚未收到實際 RELEASE_COMMIT/sha256 終端證據；不視為已獨立核對部署版本。尚未驗證瀏覽器首頁、實際資料庫、完整 API、權限或 C# 候選功能。

下一步使用 systemd --user 管理獨立 smoke 服務，既有 Linger=yes，保留 loopback 9973，先維持假資料庫設定，停止前景程序後再啟動，驗證 status、journal、health 與監聽位置。不在共享主機未具身份驗證的 loopback 服務接正式機密資料；待權限、TLS及隔離資料庫驗收再推進。未執行遠端操作、未改程式或資料庫、未刪除舊容器，未公開任何主機憑證。

## 2026-11-29 — 無 Nginx 單服務發布包與舊版停止確認

研究分支 `research/bid-identity-quantity-20261128`，基線 fd11363，程式提交 [398cf2f](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/398cf2faf960ee2359585641bddf536456602644)。依使用者終端畫面，已停止舊2A四個容器，9973/9975/9976無TCP監聽，圖面比對9974兩個容器仍運行；未永久刪除舊版、未執行全域清理。

- 更新 `崴正/Program.cs`：新增 opt-in Standalone__Enabled=true，要求發布目錄wwwroot/index.html存在，Kestrel ListenLocalhost（Standalone__Port預設9973），拒絕非loopback遠端、不採用forwarded headers、關閉該模式Swagger。Vue靜態檔與SPA fallback同源服務，/api、/swagger、/health、/assets不存在路徑不落入SPA；/health/live只確認程序存活，不檢查DB。舊API-only模式維持原行為，非完整認證授權。共享主機本機其他帳號仍可能存取loopback，不可用真實機密資料做未授權測試。
- 新增 `scripts/publish-standalone.sh`（Node24建置Vue相對/api、dotnet publish Release、複製dist、記錄commit）、`scripts/smoke-standalone.sh`、`.github/workflows/standalone-release.yml`。CI使用假DB連線，不接資料庫；實測首頁、深層路由、JS、未知API與Swagger/資產/health 404、POST未知API、loopback監聽，成功才打包tar.gz及SHA256並上傳短期artifact。既有Nginx/Docker檔保留作舊方案，不是新版依賴。
- CI [Run 46231685516](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46231685516)，job 141248659201，交接時 completed/success；Publish same-origin Vue and API package: completed/success；Verify Kestrel route isolation (no database): completed/success；Package verified release: completed/success；Run actions/upload-artifact@v4: completed/success。未確認項目不得宣稱PASS。無真實API/DB、C#844列對照或候選整合驗證；未在實驗室部署、未修改正式DB/歷史/估算範圍/main/共享分支/PR#4。下一步取得CI結果及發布artifact，先以loopback 9973和SSH tunnel、隔離測試資料驗證，再配置systemd user。正式存取控制與HTTPS仍是上線門檻。

## 2026-11-29 — 實驗室 SSH 主機部署與舊服務淘汰規劃

使用者確認舊版2A可淘汰，新版沿用既有9973連接埠，不需新增9977。依使用者提供的伺服器終端畫面：Debian x64、.NET SDK 10.0.301/runtime 10.0.9、Node 18.20.4（不適合現行Vite建置）、systemctl --user running、Linger=yes、tar/scp/curl可用；HOME所在SSD剩34GB、HDD根目錄不可寫。故建議在CI或開發機建置Vue及.NET發布包，以SCP上傳並用systemd user管理Kestrel，不使用Nginx、不必使用Docker、不升級共享主機全域Node。主機、帳號、IP、資料庫密碼及私有設定不提交公開repo。

- 使用者授權淘汰舊版2A；建議先停止精確的舊版前後端及測試前後端容器，釋放9973/9975/9976，待新版驗證成功再永久刪除舊容器/映像，保留原部署設定與回滾資料。9974圖面比對及其他服務不動，不執行全域docker prune。尚未收到停止結果，不得視為已執行。
- 新版沿用9973，先綁loopback並透過SSH tunnel測試，舊公開連接埠存在不等於新版已具安全公開條件。正式可公開之前仍須驗證認證授權、HTTPS、網路政策、備份/回滾。新發布包、無Nginx靜態資產與SPA fallback、API 404、候選API整合尚未完成。
- 本次為部署決策紀錄，未執行伺服器操作、未部署、未更動程式、正式DB、Migration或估算範圍；無外部補樣。下一步完成無Nginx發布與隔離CI驗證，確認使用者停止舊服務結果，再交付固定commit的發布包及systemd user設定。

## 2026-11-29 — 部署不使用 Nginx（方向修正，尚未實作）

使用者明確指定正式部署不需要 Nginx，取代 V10 交接中「沿用 Nginx Compose」的部署建議。基線 bba91f0a18360e12fd6b54ca93f66c269870d869；本次文件提交即方向紀錄。已核對 main README、現有 compose.yaml、崴正/Dockerfile、崴正/崴正.csproj 與 Program.cs。

- 建議正式發布由 ASP.NET Core 10 Kestrel 同源提供 Vue dist 靜態資產及 /api，保留 Vue/Vite 與 ASP.NET 開發及程式結構分離，不恢復 Razor。Docker 非必要，依公司伺服器環境決定；不預設外加反向代理、網域或主機。此為建議方案，尚未選定實際主機及 TLS 憑證管理方式。
- 目前程式仍是 API-only，StaticWebAssetsEnabled=false；現有 compose.yaml 與 frontend/Dockerfile/nginx.conf 仍依賴 Nginx。下一階段在研究分支建立獨立的無 Nginx 發布方式：Vue 使用相對 /api，將 dist 納入發布靜態資產，明確配置靜態檔案及 SPA fallback（未知 /api 路徑不可回傳 index.html），驗證首頁、深層路由刷新、靜態資產、未知 API 404 及既有 API 行為。先保留舊部署檔作回滾，不直接刪除或替換共享分支設定。
- 正式上線前仍須完成認證授權、HTTPS、可信代理設定（直連 Kestrel 不信任外部 Forwarded headers）、Swagger 存取限制、最小權限、備份與回滾；不可將未驗收系統直接暴露公網。
- 本輪僅讀取程式及更新研究交接文件；未實作、未執行新測試、未部署，未修改正式資料庫、估算範圍、歷史樣本、共享分支、main 或 PR #4。V10 的 Compose config PASS 屬原 Nginx 架構，不能沿用為無 Nginx 部署通過證據。844列跨語言一致性、正式API候選整合與權限驗證仍待完成。

## 2026-11-29 — V10 工項族 C# 移植及部署前建置驗證

> 同輪 CI 補充核對：Run 46177729083 的 release-build 實際已完成四個關鍵步驟且各自 success（完整 Web Release publish、原 WorkbookParserTests、Vue 正式建置、Compose config）。Job 最終狀態 completed/success；仍非容器啟動或 API/DB 實測。此補充不改變上線安全限制。

研究分支 `research/bid-identity-quantity-20261128`，基線 `3d52f92`，程式提交 [4caff922](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/4caff922f7fdb456b160fe44cebd7cb900628558)。使用者已確認最終需部署至伺服器，但未指定主機、網域、存取方式或授權實際上線。此輪不部署、不變更正式系統。

- 更新 `崴正/Services/Research/BidCandidatePreviewService.cs`：移植凍結 Python V1 35、V2 24、V6 22及V7六條明示子類規則，共87條名稱/單位規則，保留上下位、複合工項與組成證據及身分狀態；不使用合成後綴作分類。仍是隔離候選服務，未註冊DI或接入API；C#未完全等價於Python所有主檔/數量審查（例如校對標單範圍），全844列一致性未測。數量預覽只限結構體鋼筋/混凝土，原主檔守門及CanPublish=false保留；鋼骨僅身分。
- 更新 `tests/BidCandidateContract/Program.cs` 及 `.github/workflows/research-candidate-contract.yml`，新增26項（兩用途各13）候選/複合證據/歧義與非主材混凝土預覽守門契約，並加入完整Web Release publish、原WorkbookParserTests、Vue type-check/build、Compose config（假連線字串，不接真實DB）。實際 [Run 46177729083](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46177729083)，contract job 141080126963 completed/success，logs ALL 68 CHECKS PASSED。release-build job 141080126694：in_progress/尚無結果；Publish full backend: completed/success；Existing workbook parser regression: completed/success；Build Vue production assets: in_progress/尚無結果；Validate Compose configuration without real credentials: pending/尚無結果。以上為本次提交交接時觀察結果，未確認的步驟不得視為通過。
- 既有部署檔 `compose.yaml`、`崴正/Dockerfile`、`frontend/Dockerfile`、`frontend/nginx.conf` 可沿用，Nginx同源/api轉發至backend:8080、前端映射8081:80、DB連線由環境變數DB_CONNECTION_STRING供應。現行Program.cs缺少完整Authentication/Authorization中介軟體，Swagger正式環境也開放，ForwardedHeaders信任清單清除，Compose前端綁所有介面；不得直接暴露公網。應先完成存取控制、可信代理/HTTPS、權限回歸、環境隔離、備份及可回滾發布；確認主機/網路後再決定具體部署方案。尚未測Docker映像建置、容器啟動、實際API或DB連線。未上傳企業資料、未修改正式DB/Migration、共享分支/main/PR#4或估算範圍，外部補樣0。
- 下一步：確認release-build實際結果；在私有本機環境完成844列跨語言重播，驗證正式後端唯讀候選接點及權限隔離、Docker測試環境與資料庫回滾，之後再建立固定commit的可部署版本。真實標單核定/獨立盲測仍不足。

## 2026-11-28 — V9 隔離 C# 候選契約與 .NET 10 CI

研究分支 `research/bid-identity-quantity-20261128`，基線 `67d27a0`，程式提交 [f1eff51](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/f1eff51e7b37802180c83bf5655b169f1f27c382)。新增 `崴正/Services/Research/BidCandidatePreviewService.cs`（WorkItemClassifier、ProjectTypeRuleProvider、MaterialCandidateResolver、QuantityEligibilityPolicy、BidCandidatePreviewService）、`tests/BidCandidateContract/BidCandidateContract.csproj`、`tests/BidCandidateContract/Program.cs`、`.github/workflows/research-candidate-contract.yml`。此為基礎純C#候選契約，非 V1–V8 全工項字典移植；不註冊 DI、不變更既有服務、不暴露 API、不讀寫 DB。候選結果 CanPublish 固定 false。

- 18條基礎工項族規則含三大目標材料、施工服務及跨用途明示工項；用途只作提示，未知用途不給主檔/數量候選。依啟用主檔快照精確名稱、單位及基準係數核對，缺漏、重複主檔拒絕建立服務；鋼骨僅身分候選。只在結構體鋼筋/混凝土且正量、單位相容、非拆/增項、名稱規格備註無衝突時提供待核預覽。所有值未核定，工料合併不得發布。保守規則可能排除本可用工料，尚未與 Python 真實樣本做逐列對照。
- 同文件跨工作表依材料ID、正規化名稱、單位及換算量檢查重複，同組撤銷預覽；拒絕重複來源列、混合文件及 decimal 溢位。不能證明異名或拆分計量無重複。正式價格估算與數量範圍未改。
- 實際 GitHub Actions [Run 46155381227](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46155381227)，commit f1eff51e7b37802180c83bf5655b169f1f27c382，job 141010773094 completed/success。執行 `dotnet run --project tests/BidCandidateContract/BidCandidateContract.csproj --configuration Release`，核對 job logs 明示 ALL 42 CHECKS PASSED；住宅/廠房各17例＋8項共用例（未知用途、用途提示、跨工作表重複、重複定位、混合文件、歧義/缺失主檔、溢位）。CI只編譯連結同一C#原始檔的獨立net10.0 console，不代表正式 Web API 或完整後端已編譯/驗證。GitHub runner 有 Node action deprecation 提示，非測試失敗。本地環境無 dotnet，未本地編譯。測試全為人工構造資料，未上傳企業資料。
- 下一步：先做 C# 與凍結 Python 844列離線對照（僅本地企業檔，不能上傳公開 repo；如環境缺 SDK，需本機驗證或使用去識別合成契約），擴充全工項規則並保留複合、歧義證據，再於隔離環境編譯正式 Web 專案及驗證唯讀預覽接點。企業核定真值、真實廠房盲測、正式匯入/API及發布守門仍未完成。未修改正式資料庫、Migration、估算模型、共享分支、main、PR#4；外部補樣0。

## 2026-11-28 — V8 原始明細核對與大宗材料主檔候選橋接

研究分支 `research/bid-identity-quantity-20261128`，基線 `3b76cd7`，新增 `scripts/replay_bid_candidate_v8.py`，提交 [14af7eb6](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/14af7eb6ab410f1a01bb8283cfb8071fa8afc280)，GitHub blob 99a86e41a1d2c9e15f531bfc7bb9a079f0593618 與本地執行檔一致。V6/V7 blob 分別 73102953f0bef43d96eec112573a4f48f081b7f2、6ef1dc891cd84ab15459af987703ae07003907fc 一致，回歸37/36項 PASS。

- 唯讀 Supabase SELECT 確認鋼筋、混凝土、結構鋼骨分別為啟用材料ID 2/1/3，單位kg/m3/kg亦啟用，標準單位基準換算係數均1。V8以本地唯讀查詢快照依精確標準名稱、啟用狀態、單位與係數取得唯一主檔，若缺漏/重複拒絕處理；不是把整份目錄強行套入三種材料，其他族保留V3/V7證據。快照不提交GitHub。
- 三份原始Excel（兩份實務、一份合成）對既有V7 CSV依工作表及列號核對名稱/單位/數量/項次/工程大項，844/844相符；重量及體積單位原始明細33/5/15，共53筆，另外獨立核對原始工作表範圍無遺漏（未宣稱所有其他單位列完整）。實際結構體或校對鋼筋/混凝土章節10/5/6筆該維度明細。最終標單結構體10筆：6主材計量候選，1材料組成歧義回填，2施工架體積，1鋼柱重量；後四者不進入正式鋼筋/混凝土量。查核依現有原始標單文字，不是企業獨立人工真值。
- 單一V7族＋明示名稱＋單位相容＋名稱/規格/備註無非料或相異材料線索，產生31筆三目標主檔候選（最終17=鋼筋8/混凝土8/鋼骨1，校對5=2/3/0，合成9=3/3/3）。相同三目標V3特徵候選29筆；新增2筆為最終標單拆項身分候選，仍不得加入數量。主檔候選不是核定ID，31/844不得當作全目錄正確率。鋼骨只做身分連結，不擴大正式偵錯範圍。
- V8僅保留或取消原V7換算量，不解除既有拆/增項/工程範圍/重複計量等守門。本批17筆預覽全部逐值一致（6/5/6），立彩2174580kg、11091.42779m3，祐翰3026670kg、14280.29m3（校對非核定決標），合成171638.031kg、6336.708m3（非工程真值）。全844筆原V7欄位逐值不變，禁止發布。12項主檔候選規則測試 PASS；未測主檔服務正式API、CI、核定真值或完整端到端匯入。保守字詞守門可能排除本可用者，原V6/V7候選機制仍非完備。
- 重現：`python scripts/replay_bid_candidate_v8.py --selftest --masters <local-query.json> --final <V7-final.csv> <original.xlsx> --review <V7-review.csv> <original.xlsx> --factory <V7-factory.csv> <synthetic.xlsx> --outdir <new-dir>`；主檔JSON由 material_master join unit_master 取 material_id/material_name/is_active/unit_name/unit_active/to_base_factor。逐列CSV及53筆維度覆核表僅本地對話交付。無外部補樣、正式DB寫入、Migration、估算模型或共享分支/PR#4變更。下一步應請企業確認6筆最終標單工料計量及追加/拆項、取得真實獨立標單；可先做隔離C#候選契約驗證，但不可宣稱正式上線或材料量準確率。全工項標準目錄與主檔連結仍未完成。

## 2026-11-28 — V7 工項上下位關係與跨用途明示名稱

研究分支 `research/bid-identity-quantity-20261128`，基線 `0ebc343`，新增 `scripts/replay_bid_candidate_v7.py`，提交 [99a6004d](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/99a6004d659eb2446c03dcea10d07cff489bea9b)，GitHub blob 6ef1dc891cd84ab15459af987703ae07003907fc 與本地實測完全一致。V6 blob 73102953f0bef43d96eec112573a4f48f081b7f2 一致，重跑37項 PASS。V6不覆寫。

- 6個已明示名稱的用途候選改為統一身份/上下位關係，用途只作提示，避免把廠房衛浴防水或住宅工業捲門當成不可能；防水/衛浴防水、門窗/工業捲門等父子候選不視為互相矛盾。保留全部原證據，僅調整優先顯示的族。多個不可合併候選仍待核；V2複合候選保留，不拆分計量；未知用途仍待核。新增通用連續壁止水名稱+M單位候選。關係為研究假設，並非核定材料ID。
- 人工構造14種工項×住宅/廠房共28例，同一預設葉節點及覆核要求比較，V6 13/28、V7 28/28，具預期族但無任何候選 V6 7例、V7 0例；另8項數量守門/未知用途/複合候選檢查 PASS，共36項V7檢查。用測試預期開發規則，非獨立真值/盲測，不作準確率聲稱。V7不靠用途硬切明示身份，不代表用途特有歧義已有解法。
- 同844列V6 CSV重播：住宅測試資料676/680（99.41%）不變，合成廠房161/164→164/164（100%，3筆連續壁止水）；V6住宅10筆上下位並存提示全部改成單族待核（仍未核定）。V7單族666、複合146、多義28、無候選4，共844；各文件分別460/123/15/2、45/23/10/2、161/0/3/0。候選覆蓋840/844，不是已對應主檔比例。合成去標記沿用V6。未比較獨立真實精確率，未量測人工時間。
- 全844列V6原欄位逐值一致；V7僅能保留或取消既有V6候選量，不能增加或解除原守門。本批6/5/6共17筆換算候選逐值不變，所有列禁止發布。無正式程式、歷史、外部補樣、資料庫、Migration或PR #4變更。V7依賴V6 CSV，非正式Excel/API端到端驗證；尚未執行CI。
- 重現：`python scripts/replay_bid_candidate_v7.py --selftest --final <V6-final.csv> --review <V6-review.csv> --factory <V6-factory.csv> --outdir <new-dir>`。下一步避免再追求已觀察合成資料100%；整理可由規格/備註與工程大項區分的真正歧義案例，查核材料主檔與目錄連結及有效用量，取得未見真實標單及人工核定真值。若依用途分流無獨立證據，不自動選不同標準工項。原始企業文件與逐列結果不提交GitHub。

## 2026-11-28 — V6 建案用途規則分流與共用數量守門

研究分支 `research/bid-identity-quantity-20261128`，基線 `2301317`，新增 `scripts/replay_bid_candidate_v6.py`，程式提交 [a7655acb](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/a7655acb6c0c4121fce64017886b85c6d726304f)，GitHub blob 73102953f0bef43d96eec112573a4f48f081b7f2 與本地實測一致。V1–V5 本地五個 blob 與已提交版本一致，未覆寫。使用既有 V4/V5 CSV 明細而非重跑正式 Excel parser；住宅用途沿用前輪測試假設，廠房為既有合成測試。合成檔去除生成器名稱尾碼與合成情境規格，避免以標籤直接分類；原始欄位保留。

- 22 條共用候選補充規則＋住宅2、廠房4條專屬候選規則。保留原 V2 工項族證據，僅對未分類工項補充共用候選；專屬線索不覆蓋共用候選，異用途線索與不同候選並存須覆核，未知用途不出數量。比較原基線、擴充共用、兩用途混用、依用途分流四方案。680 既有住宅明細四方案均676/680=99.41%；164合成廠房分別48/164=29.27%、155/164=94.51%、161/164=98.17%、161/164=98.17%。新增共用覆蓋107筆、專屬6筆（金屬屋面3、外牆板3），仍有3筆地下室連續壁止水處理未分類。住宅10筆共用與專屬候選並存待核（浴廁防水，非已證實錯配），廠房0筆。分流與混用覆蓋相同，未證明精確率增益；主要改善來自共用規則。已觀察資料上擴充，不是獨立盲測。
- 共用數量守門加入名稱、規格、備註的非料/另計/加工費等線索；精確簡稱「混凝土」通過前置條件後可作待核預覽，不推論為預拌。以同文件（含全部工作表）之聚合鍵、去除合成標記後的名稱及換算數量防重複，同組全移出預覽；不能覆蓋所有異名、區域及拆分計量情境。立彩6、祐翰5筆預覽與前輪一致（校對非決標），合成廠房6筆預覽鋼筋171638.031kg、混凝土6336.708m3，與該既有合成V2變體設定吻合，不是工程真值。原始明細844筆全禁止發布，沒有新增估算類別或外部歷史。
- 本地 `python scripts/replay_bid_candidate_v6.py --selftest`：V5原14案例分別在住宅/廠房重跑28/28 PASS，新增9項覆核、備註、用途分流、共用機電及跨工作表重複守門檢查 PASS，共37項。兩份住宅＋合成廠房 CSV 重播成功；全部明示禁止發布。未測 C# API、正式匯入、CI、真實廠房/第三份真實標單、人工核定精確率。保留 V5 10/14 失敗紀錄；本輪新規則對既有壓力案例修正不等於盲測。
- 重現：`python scripts/replay_bid_candidate_v6.py --final <V4-final.csv> --review <V4-review.csv> --factory <V5-synthetic.csv> --outdir <new-dir>`（先建立空目錄）。本地逐列 CSV 僅對話交付，不提交真實企業檔案或價格。下一輪優先用不同用途同名衝突的獨立案例比較精確率及人工覆核量；統一上下位工項族關係（例如防水與衛浴防水，不宜當完全不同材料），補通用目錄缺口及未見純工資反例。保留鋼筋/混凝土共同估算聚合鍵；不新增正式估算範圍、Migration、資料庫寫入、不合併共享分支或 PR #4。

## 2026-11-28 — 建案類型規則分流提案（尚未實作）

使用者提出依住宅／廠房輸入選擇辨識規則，避免不同用途規則互相干擾。基線 `9883c39260bba298cba1a79d010b6c2cba6d1567`。已讀取 main README/交接及共享分支 `崴正/Services/FinalBidImportService.cs`，確認現行決標匯入已驗證 request.ProjectType 為住宅或廠房，另有獨立 StructureType SC/RC/SRC；此欄位可作分流依據，但尚未加入新研究規則至正式服務。

- 建議共用核心＋住宅/廠房專屬候選規則，輸出統一標準工項目錄。單位、非材料費、規格/備註否定衝突、重複計量防護及估算資格共用且不可被專屬規則覆蓋；專屬規則只擴充/縮小有證據的候選，未知用途、跨規則衝突、型態不一致待審，不按用途直接排除可能共用工項。
- V5 48/164 與 676/680 屬不同資料分布，不能證明用途是唯一差異，也不能證明住宅規則已泛化。廠房目前僅合成測試；先比較共用基線與分流方案在同一批明細的表現，分用途報告候選覆蓋、核定精確率及有效數量擷取；未見真實標單人工真值仍缺。避免將合成命名後綴或情境標籤當成真實分類證據。若分流無增益，不強行分兩套。
- 不新增估算類別、不拆分同口徑材料主檔或為分類補入外部歷史。正式數量仍聚焦結構體鋼筋／混凝土、價格仍為結構體工程；既有唯讀估算保留。分流與既有估算參考建案依用途篩選是不同功能。
- 下一版先修 V5 四項預覽缺口及跨工作表重複檢查，再設計 ProjectType 參數分流與衝突回歸測試，凍結 V5 基線。此節為提案紀錄（本次文件提交即紀錄），未實作、未執行新測試、未修改正式程式、資料庫、Migration、凍結資料或 PR #4。

## 2026-11-28 — V5 凍結規則跨版型稽核：發現泛化與數量守門缺口

研究分支 `research/bid-identity-quantity-20261128`，基線 `9b15e77`。新增唯讀稽核 `scripts/replay_bid_candidate_v5_audit.py`，提交 [9d9a73a2](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/9d9a73a2993ca5b52876c8f8f42083a09b77ace4)。V1–V4 本地與 GitHub 四個 blob SHA 完全一致，未修改分類規則。無正式資料庫寫入、Migration、外部資料補樣、既有歷史或共享分支變更。

- 可存取的檔案中，原擬第三份業主原始標單實為 Synology HTML 連線頁（非 Excel、無表格），另一工作簿是工作分配表；搜尋專案/Library 未找到可用第三份真實標單。故獨立真實盲測阻塞，不能稱為完成。現有兩份仍為規則建立資料。
- 回歸：V1/V2/V3/V4 分別 10/12/12/15 checks，49/49 PASS；用 V3 CSV 與兩份原始工作表重跑 V4，600+80列及61族目錄三份CSV與上次逐位元組一致。
- 跨版型：使用既有 SC 合成廠房 V2 工作簿（非企業真值），新增明確標頭欄位配對，六工作表讀取 9/28/6/27/79/15=164筆，未修改合成檔。規則只取名稱/單位等原有欄位，保留但不使用規格作判斷。45 單族、3 多義、116 無候選，48/164=29.27% 任一族候選（既有兩真實文件 676/680=99.41%，不同資料分布不可當作同母體準確率差）。數量結果3鋼筋候選、3混凝土因名稱沒有「預拌」而待核、158非目標。此稽核呼叫 V4 逐列 quantity_review，未呼叫原 run 的同案重複防護，不能聲稱完整多頁發布或防重複驗證；所有列明示禁止發布。
- 新14個人工構造預覽壓力例 10/14符合期待、4/14不符：簡稱混凝土被過度排除；鋼筋加工費、規格明示純工資不含料之鋼筋、規格明示僅壓送不含料之預拌混凝土仍產生待核預覽量。不是實際歷史污染（全禁止發布），但預覽守門未達要求。測試目前報告失配，不以 exit status 作通過門檻。GitHub 稽核程式 blob e9d29ec5867d841843e1135f9cda9745d5ded47c 與本地實測一致。
- 下一輪：以研究分支另版修正名稱+規格+備註的非料/否定衝突、具上下文之主材簡稱、跨工作表重複識別；保留原14例失敗紀錄及凍結規則以作回歸，新增未見壓力例。將現有機電等目錄家族擴充視為分類工作而非新增估算模型。真正第三份真實 Excel 及人工核定真值仍必要，未執行正式 API/CI。不得上傳原始企業標單或逐列資料；外部樣本0。

## 2026-11-28 — V4 工項族目錄草稿與估算聚合鍵獨立

研究分支 `research/bid-identity-quantity-20261128`，基線 `6e1b951`，程式提交 [74a8442f](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/74a8442f94e76ee0436bf5dafb3a5d2c6289597f)。新增 `scripts/replay_bid_candidate_v4.py`：以 V3 CSV 及兩份原始工作表為輸入，依 Excel 列號核對原名、項次、單位、數量，附加原工料編號、單價、複價、備註（校對檔無價格），工項族草稿及獨立數量聚合鍵/待核狀態，拒絕覆寫輸出及重複來源列。

- 680 列（600/80），651 筆單一或複合工項族整理為 61 個待核分類索引，其中 14 族在兩文件均出現；25 多義、4 無候選保留。651/680=95.74% 是目錄草稿覆蓋，非新核定對應率。V3 任一候選 676/680 仍保留；不將 147 待核群組直接新增為主檔。規格及計量口徑不因目錄聚合而合併。
- 正式估算目標不擴大。最終標單 17 筆鋼筋/混凝土候選相關列：6 工料計量待核、6 結構體範圍外、2 追加待核、2 拆項/服務、1 身分或組成歧義；另583非目標。6筆待核的換算預覽按2個聚合鍵：鋼筋 2174580 kg、混凝土 11091.42779 m3（顯示取兩位小數）。校對標單5筆預覽鋼筋3026670 kg、混凝土14280.29 m3，75非目標，校對資料非核定決標，不合併兩案或發布。全部680列禁止回寫；價格既有路徑未改。
- 重複守門：同文件候選的相同正規化名稱、聚合鍵、標準單位及換算量重複時全部移出預覽；實測合成1噸與1000kg同名案例 PASS。此為保守警示，非完整工程重複判斷；不同名稱、分區及追加拆項仍需核定，不可自動扣除。
- 實測 `python scripts/replay_bid_candidate_v4.py --selftest` 15/15 PASS；兩文件680列原始欄位及 V3 欄位逐值核對，另重跑V1確認工程大項線索/列號一致；全部禁止發布。GitHub blob 90eb082c5bb37d1b032a04896ebf198ca5a1fbec 與本地測試檔一致。本地 CSV 僅對話交付，不提交原始企業資料。未做獨立盲測、核定真值、正式 API/CI、資料庫寫入測試。
- 下一步：集中取得6筆工料計量範圍及同批材料重複與否的企業核定，以未參與規則建立的其他真實標單做人工真值對照；再評估可否將核定的工項身分及數量資格整合到系統。目錄與估算聚合鍵分離，未新增外部樣本、正式估算類別、Migration 或 DB 寫入；共享分支、PR #4、凍結資料及原有唯讀估算均未變動。

## 2026-11-28 — 工項目錄擴充與估算範圍分離（方向確認）

使用者同意擴充標準工項目錄，同時明確要求避免歷史樣本過度稀釋、避免因此依賴過高比例的外部資料。前次研究基線 `fef7703f708fb5708f6ee99475148e784d928f32`。本節為研究方向決策，非新功能或測試結果；本次提交即交接紀錄。

- 整份標單的工項身分對應仍是長期目標，但不等於每個目錄節點都要建立估算模型、單獨材料主檔或歷史基準。保留原始名稱、規格、單位、金額與候選證據；工項族可用於瀏覽及分類，未核定的細項不得直接取得歷史回寫資格。
- 目前正式數量偵錯維持結構體工程之鋼筋、混凝土；價格仍為結構體工程整體金額。已存在的鋼骨、模板、土方等唯讀探索性估算保留原功能及限制，不因本研究新增、移除或升格正式紅燈。核對共享分支 `崴正/Services/TwoAScopePolicy.cs` 的數量及價格範圍相符。
- 147 個待核群組是目錄盤點，不是 147 個新估算類別。目錄可分工項族、標準身分、規格屬性及計量口徑；估算聚合鍵獨立，僅在工程語義及計量口徑相同且經核定時聚合，不因文字/單位相同而混合不同實際用量。純工資、材料及工料合併的身分可留存，價格與數量資格分離，避免重複計量。
- 後續新增正式估算對象前，先檢查企業核定真實歷史的獨立案數、同口徑覆蓋、缺漏及樣本有效性；不足時顯示資料不足，暫不啟用。外部及合成資料只作獨立標記的研究/量級比對，不為湊樣本或提升覆蓋率混入企業歷史；尚未設定固定外部資料比例或新樣本門檻，待實際盤點及業務核定。既有 104 主檔、凍結資料及歷史不覆寫。
- 下一輪：先以現有兩份標單整理可跨案重用的目錄草稿和分類覆核，另行驗證鋼筋/混凝土工料計量候選與防重複規則；以相同分母比較身分對應與數量資格，不把目錄覆蓋率當估算準確率。獨立真實標單人工真值仍缺。本次僅讀取交接及範圍程式、更新研究分支文件；未執行新實驗、未修改程式、正式資料庫、Migration、共享分支及 PR #4。

## 2026-11-28 — 工項身分 V3：主檔近鄰覆核及目錄缺口

研究分支 `research/bid-identity-quantity-20261128`，V2 基線 `69fa4ca4`；新增 `scripts/replay_bid_candidate_v3.py`，提交 [13027902](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/130279028c81edb4cd98fe21b4b0a3b9a2ca2ef6)。重新讀取 V2 兩份本地 CSV，固定分母 680；Supabase SELECT 核對仍有 104 啟用主檔 ID 1–104。依名稱中的門窗型式、施工部位、材質及工法等正向特徵縮小 V2 近鄰清單，保留所有 V2 欄位，不授權 Auto。

- V2 199 筆多主檔候選：7 筆獲唯一特徵候選，192 筆近鄰不足；V2 38 筆唯一候選：20 筆保留、18 筆近鄰不足。V3 合計 27 筆特徵支持唯一候選（混凝土10、鋼筋9、外牆乾掛石材5、結構鋼骨1、雙扇防火門1、推射鋁窗1）；210 筆近鄰不足，439 筆需建立或確認標準工項，4 筆待分類。仍有 676/680 工項族候選；27/680=3.97% 是特徵支持候選而非精確率或核定對應率。原 V2 多候選清單未刪除。
- 將649筆有工項族但無特徵支持主檔的明細，以 V2 身分與標準化單位整理成147個待核群組，僅供目錄盤點，並非147個已核定的新主檔；涵蓋工料合併、施工服務、材料、不同計量口徑。需要再按規格/實際範圍拆合。不得直接用工項族群組創建主檔。
- 本地 `python scripts/replay_bid_candidate_v3.py --selftest` 12/12 PASS；兩份重播600/80列，V2所有欄位逐值一致，V3全部標示禁止回寫；GitHub blob 7a3efbd2998fdf6e01381f65da7cf0d69cacd6f4 與本地測試檔一致。規則為探索性名稱特徵（不代表規格完全等價），無獨立真值、未測C#整合/API/CI/正式回寫。未提交真實標單、逐列CSV或價格。
- 下一步優先建立可跨案重用的細粒度工項目錄草稿，驗證其身分、計量範圍與規格；建立已核定工項別名與可估算資格的獨立資料模型，並以未參與規則建立之真實標單盲測。不得為增加唯一候選率而硬選現有ID。本輪無正式資料庫寫入、Migration、共享分支或 PR #4 變更。

## 2026-11-28 — 整份標單工項族 V2 與既有主檔候選初篩

研究分支 `research/bid-identity-quantity-20261128`；程式提交 [79777888](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/797778885267852d519960c0d17e5b3ae8b162c1)，前次基線 `1f1a2d5`。新增 `scripts/replay_bid_candidate_v2.py`，以 V1 CSV 為輸入，保留原始欄位及數量資格，新增工項身分、組成候選、主檔近鄰 ID 清單。新增 24 條工項族規則（包含既有門窗族補充）；多候選中具特定關聯的裝修及施工架等列改標複合工項候選，非拆分數量或核定單一 ID。單一粉光工資獨立標記；建坪不換算模板施作面積。缺單位及 mm2 不猜測。禁止所有本輪候選回寫。

- 同一 680 列：單一族 505、複合候選 146、多義待審 25、無候選 4。任一工項族候選 676/680=99.41%，對照 V1 540/680=79.41%（+20.00 個百分點）；多義原 170 降至 25，但複合候選不等於單一材料。兩份資料分別 600 列（460/123/15/2）、80 列（45/23/10/2）。
- 唯讀查詢 104 筆啟用材料主檔後，依族及單位建立暫定近鄰清單：237/680 有至少一個既有主檔候選（38 唯一、199 多個），439 有工項族但需另建或確認主檔，4 待分類。清單可能含不相同規格及範圍（包含廠房專用主檔），不可視為已對應 ID 或已核定。先前數量資格完全保留，不擴大歷史回寫或價格範圍。
- 測試：`python scripts/replay_bid_candidate_v2.py --selftest` 12/12 PASS；兩份本地 CSV 重播成功、680 列原欄位逐值一致、全部歷史回寫標記禁止。GitHub blob e0f26029dc82a6c960e1727286efddd2f58cce94 與本地測試檔一致。沒有真值精確率、獨立盲測、C#、API、CI 或資料庫寫入測試。本輪是已觀察資料上的探索，不能聲稱泛化或準確率提升。未上傳實際標單、逐列 CSV、價格或專案名稱。
- 下一步：以工項身分、計量口徑、規格及上下文建立核定主檔對照，先改善 199 多主檔候選並建立缺漏標準工項清單；不要依家族或相容單位直接選 ID。獨立人工真值與未見標單盲測後再決定整合。正式資料庫、既有歷史、共享分支、PR #4 及 Migration 均未變動；研究 V2 不取代既有正式方法。

## 2026-11-28 — 工項身分與歷史用量資格分離：離線候選實驗

研究分支 `research/bid-identity-quantity-20261128`，基準共享程式 `2d574e866aa27d18ec58a0196d5fbda9a7fe600a`，實驗程式提交 [14771579](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/14771579ade266d08730769b7df564cc435aa3a6)。PR #4 `d38209d24e0beadfb756d5510c4ca5f077b61442` 保留未合併。目標仍是整份標單工項對應；材料、工料合併、人工服務等工項身分與估算資格獨立。數量僅先檢查鋼筋、混凝土，價格仍依既有結構體工程口徑，不變更正式程式。

- 新增 `scripts/replay_bid_candidate.py`，Python 標準函式庫，只讀 XLSX 原始 XML 快取值，兩種已觀察欄位版型、35 個工項族的名稱與單位候選；候選族不是 MaterialMaster ID，不授權 Auto 或發布。未做完整材料主檔連結、跨案工料編號驗證、模糊比對或重複計量核定。
- 2026-11-28 Supabase SELECT：當時 item_dictionary 67 筆，均為廠房合成後綴詞，均對應啟用材料，完整名稱/規格別名 0 筆；兩份測試標單明細名稱均無該後綴。不能把舊 193 詞實驗或 PR #4 的凍結合成覆蓋率直接當作本次真實基線，也未執行正式 API 匯入重播。
- 第一輪：兩份實務工作表具可讀數量列 590/76，合計 666；唯一候選 327/39，多候選 137/30，無候選 126/7；533/666=80.03% 候選覆蓋。第二輪把缺數量 12 筆、具追加標記而缺單位及數量的 2 筆列入，修正章節辨識；明細 600/80，共 680；唯一候選 330/40（370），多候選 137/33（170），無候選 131/7（138），缺單位 2（另列），540/680=79.41% 候選覆蓋。分母僅兩份指定明細工作表，不含總表、替代管銷表及未能辨識的其他非明細列。
- 最終標單：17 筆鋼筋/混凝土相關候選（6 結構體工料計量待核，1 結構體回填歧義，7 其他大項工料待核、1 其他大項材料候選超範圍、2 拆項待核）；校對標單 5 筆材料計量候選，非已核定。缺量與非正量不阻止工項候選，但不能成為有效數量。
- 驗證：`python scripts/replay_bid_candidate.py --selftest` 10/10 合成規則檢核通過；本地兩份真實工作表成功產出覆核 CSV。規則以已看過的標單及業務回覆建立，非獨立盲測。未算精確率/召回率/數量誤差，未測 C# 整合/API/資料庫回寫或執行 CI。兩份原始標單、逐列輸出、專案名稱與價格不提交 GitHub。
- 下一步：建立現有 104 個啟用材料主檔及新增標準工項的核定候選對應表，區分服務/工料/計量範圍及單位；針對多候選、未對應列優先核定，取得未參與規則建立的獨立標單人工真值；以同一分母比較舊版、PR #4 及新方案的 ID 精確率、覆蓋率、錯誤納入率與數量誤差。不把唯一候選直接升格 Auto。不更動凍結資料或既有歷史，先隔離驗證，再決定是否整合；本輪無 Migration、正式庫寫入或現行 UI 變更。

## 2026-11-22 廠房實驗審查

識別 `factory-experiment-audit-20261122`。#16 完成 12 次 Top K API 比較，42 個參考案核對為已核准 SC 廠房 train。Python 21/21 通過。見 [實驗紀錄](FACTORY_EXPERIMENT_AUDIT_2026-11-22.md)。多案評估與瀏覽器仍待驗證。

## 2026-11-22 大宗工項判定與參考案

識別 `bulk-quantity-verdict-20261122`，基線 `cc4d119`。鋼骨、模板、土方顯示單位用量、歷史區間正常／偏高／偏低及參考案明細。判定仍屬歷史比較，既有正式規則維持。合成生成器以結構、地上面積、跨距及載重配置鋼骨，以混凝土假設量及結構係數配置鋼筋；#16 無逐構件用量可驗證合理性。vue-tsc 通過，瀏覽器待驗。 下一步驗證 #16 顯示及檢查合成資料的構件範圍。

## 2026-11-22 案件結果顯示調整

識別 `hide-unestimable-case-items-20261122`，基線 `920a8f9`。案件結果僅呈現有完整估算區間的工項。移除占位列及案件內規格試算。vue-tsc、Vite build 通過；待瀏覽器驗證。 下一步以 #16 核對實際畫面。

## 2026-11-22 案件材料規格試算

提交識別 `case-specification-estimate-20261122`，基線 `bb15708`。案件數量結果可展開既有養護劑／脫模劑規格試算，輸入產品與實際施作面積；鋼筋混凝土納入統計改名以免與鋼骨／模板／土方歷史概算混淆。#16 快照無養護劑或脫模劑明細；本機能力 API 兩項均無正式材料或可比歷史。防水仍欠缺施作面積、材料系統及層數／厚度。

vue-tsc、Vite build 通過；待瀏覽器驗收。

## 2026-11-22 統一由參數設定管理 Top K

提交識別 `centralize-estimation-topk-20261122`，基線 `8d4a5d1`。移除案件分析、獨立價格估算及大宗估算畫面的 Top K 輸入，前端不再傳每次覆寫值，統一沿用既有參數設定。種子與 5264 實際初始設定為 Top K 8、最低樣本 5。後端介面仍相容原有呼叫者。

vue-tsc、Vite build 通過；5264 GET /api/settings 已確認目前為 8／5；瀏覽器畫面待驗。 後續用 5184 確認設定說明及案件估算結果。

## 2026-11-22 待偵錯工項字典與大宗實際用量

提交識別 `case-bulk-dictionary-20261122`，基線 `b34b3eb`。一鍵數量估算改從唯讀版本端點使用既有工項字典，依標準材料、工程大項與單位彙總作業區明細，把實際總量傳給歷史區間 API 並顯示於同一張表。無效數量或不相容單位顯示原因。無資料搬遷。

WorkbookParserTests、vue-tsc、git diff --check 通過；5264 仍需更新後驗證 #16 live 結果。

## 2026-11-22 合併數量估算結果表

提交識別 `unified-quantity-results-20261122`，基線 `a92f0b5`。待偵錯案件數量估算的鋼筋、混凝土與其他材料共用同一張表，其他材料的 P15／P50／P85 各自對欄並顯示原因。工項納入範圍移至三個頁籤的內容下方。價格結果照原流程。

vue-tsc、Vite build、git diff --check 通過；瀏覽器待驗。 下一步核對 #16 的畫面與標準材料對應。

## 2026-11-22 廠房歷史基準發布完成與待偵錯驗證

提交識別 `factory-history-publish-20261122`，基線 `dc9e941`。

以 train 名單精確核對 126 案，#256 由 106 筆未分類降至 0，先發布並讀回鋼筋 3／混凝土 3 筆；其餘 125 逐案查 publishReady 後經 API 成功發布，覆核 RC／SC／SRC 各 42 Approved、16,786 決標明細、756 有效歷史交易。獨立測試 #16 V1 未進歷史庫。數量 Run #40 及結構體價格 Run #41 均正常，各項取 8 案。鋼骨、模板、土方的標準材料名稱在 #16 V1 與 options 完全一致的命中均為 0，尚未完成快照工項對應與瀏覽器驗收。

## 2026-11-22 廠房工程大項補齊

提交識別 `factory-major-categories-20261122`，基線 `b7d0920`。

新增 11 個來源工程大項的精確分類，訓練集 21 種大項、16,786 筆全部涵蓋。既有數量及價格模型白名單不變。WorkbookParserTests 通過。待以同一 Supabase 啟動新版 5264 後，重查 #256 及全批並以發布 API 納入合格 train 案，目前未執行發布。

## 2026-11-22 合成廠房獨立測試案件已建立

提交識別 `factory-holdout-case16-20261122`，基線 `1164773`。

使用本機 5264 原有上傳 API，從獨立測試集 FAC-20261122-SC-0052 建立待偵錯案件 #16／V1，讀回 164 筆。第一次未選工作表遭拒，按真值檔指定明細工作表後成功。歷史廠房尚未發布，原始訓練資料含消防、給排水、電氣等現行分類政策未承認的工程大項，#256 仍有 106 筆未辨識。下一步擴充／核對來源工程分類並重新跑發布前檢查，再以既有發布 API 處理符合條件的 train 案。

## 2026-11-22 案件分析一鍵列出工項

提交識別 `case-analysis-one-click-20261122`，基線 `b17e5e4`。案件明細改為兩個按鈕。數量估算列出正式數量偵錯及可按標準名稱確認的歷史概算，缺產品／施工面積者列原因。價格異常執行本版本全部受支援的大項，材料單價項目列出基準缺口。新增歷史數量概算沿用唯讀 API，既有正式 Run 維持保存。

vue-tsc、Vite runner 75 modules、git diff --check 通過；瀏覽器與實際估算待驗。 下一步在 5184 用已知標準工項名稱的案件驗證兩個按鈕。

## 2026-11-22 工項估算整合回原分析區

提交識別 `inline-quantity-options-20261122`，基線 `cc46615`。移除獨立材料能力表與大宗估算卡。原案件分析及試算區以分析項目切換鋼骨／模板／土方歷史數量與養護劑／脫模劑產品規格用量；預設維持既有流程。價格異常沿用大項價格 API，大宗材料單價仍缺一致計價口徑。

vue-tsc、Vite runner（75 modules）、git diff --check 通過；瀏覽器待驗。 下一步用 5184 核對各選項與既有偵錯流程。

## 2026-11-22 廠房發布前檢查與歷史基準標籤

提交識別 `history-baseline-label-20261122`，基線 `a8047e4`。建案管理篩選與標籤、建案明細、決標回寫統一顯示「已納入歷史基準」。前端 vue-tsc 通過，瀏覽器待確認。

本機 5264 API 確認合成廠房 RC、SC、SRC 各 42 案，均為 Draft；126 案發布檢查全數成功回應，0 案可發布、126 案有未辨識工程大項。#256 發布前檢查有 106 筆未辨識工程大項。下一步對照 train 原始分類，走既有審核／發布流程，再用未匯入的 test 標單新增待偵錯案件。這次沒有寫入資料庫。

## 2026-11-22 估算入口與建案條件搜尋

- 提交識別 `case-workspace-search-20261122`，基線 `d7f7eb3e`。
- 估算移入「待偵錯案件 → 工程與材料估算」頁籤，側欄與總覽移除獨立入口，舊 /estimation 導向新頁籤。兩份列表共用關鍵字、用途、結構、縣市及清除；案件另有來源，建案管理另有歷史基準狀態。案件列表移除四張計數卡與重複的暫定流程／歷史基準摘要。
- 程式位於 `frontend/src/views/`、`frontend/src/components/ProjectSearch.vue`、`frontend/src/services/projectSearch.ts`、`frontend/src/App.vue` 與 `frontend/src/router/index.ts`。沿用清單 API，於前端套用組合條件。
- vue-tsc 通過；Vite runner 建置通過（75 modules）；9 項條件比對檢查通過。預設 Vite 設定載入受 Windows 沙箱限制。真實瀏覽器、5184 與雲端資料操作待驗。
- 下一步在 5184 驗證合成廠房的建案篩選、舊估算網址轉導、案件內估算及頁籤試算。

前次資料與研究紀錄見 [主交接](CURRENT_HANDOFF_2026-11-11.md)。
