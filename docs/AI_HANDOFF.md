## 2026-12-28 — D211 固定挑戰集實測及 TF-IDF 比較

- 隔離 test/d211-parser-benchmark-20261228 commit `cc206266511845879b5178a4e003588723bfa264` CI 52267816213/job161637052700 SUCCESS，artifact d211-benchmark ID18038975918（逐列JSON/metrics），詳 tracker fa3856f2deb5b5a34a2965aa1472696f03169df3。tests/D211ParserBenchmark/、.github/workflows/d211.yml；先凍結panel 2b0d8674e7ee805d9e6a65466aa9a23be44cc4f1。自建合成48列/6案/3排列、作者標籤非工程師獨立真值，未調產品規則。
- 實際新版解析/AnalysisCaseService 新標單 scope：七字段各48/48，6案匯入成功。工料28/48（包含7真unknown），26預測unknown、22明確（21正1錯）。24應納入：17正確、6待審、1錯排；20應排除：6正確、2待審、12錯納入；4應待審全部Included。總23明確正確、8待審、17非預期決策，非真實精度。24應納入中17正確family候選、21有人工選項；逐案材料量對已知真值差-25%至+135.29%含未知放行量，非組員模型誤差。
- 核心缺口：工料unknown未必阻擋數量採計，名稱材料候選仍可能放行，含施工/運輸、重複參考、契約變更及未知供料；識別不充分的合列亦漏算；SD490與非核心模板待改善。TF-IDF訓練僅舊D202確定charge 40列，與新集完全相同文字0；26 rule unknown強制Top1 9正17錯，固定cosine .35/margin .10僅3建議3正0錯，覆蓋3/26；H7 charge正確但重複不得採計。不啟用自動放行。
- D212：先治理unknown高風險放行、保持真材料召回及核定途徑，重測D211同集並增加新留出及歷史入口測試；不以全排除解決。仍缺獨立真實/公開標單及工程師標註、歷史重播API/UI等，無正式DB、估算模型、Migration、合併部署變更。

## 2026-12-28 — D210 真實 HTTP／瀏覽器整合驗收

- 隔離 test/d210-browser-20261228 commit `ca5070f8a11b6d426a349b22781f7eba95f9d6e8` CI 52220908983/job161486370692 SUCCESS 實際日誌 D210 HTTP BROWSER PASS；artifact d210-browser-evidence ID18019947420（3畫面截圖，795620 bytes），詳 tracker 4b2c4f6cbbc9d48ccd29df16b30612f34f18ea9b。tests/D210BrowserFixture/、frontend/tests/d210-browser.mjs、.github/workflows/d210.yml；PG16、真實 ASP.NET/Vue build、Playwright Chromium loopback standalone、E04五歷史案種子。無產品碼、估算模型、正式DB、Migration或共享分支合併部署。
- 決標回寫：HTTP匯入6列386000元、備註純工非量候選，普通合列 mapping及提前發布均400；其餘材料 HTTP對應，瀏覽器選鋼筋並接受核定、mapping200、發布按鈕解除 disabled，點發布200且顯示已納入，價格386000、Rebar決策正確。未直接查D210歷史DB總量（D208/209服務DB已驗），初次匯入不是UI操作。
- 新標單：HTTP V1 2000kg/100m3、1未核定，quantity-analysis400零Run，UI提示/禁用數量，點價格產Run；瀏覽器新增版本、選Excel/工作表、inspect及第6列Rebar確認，V2 2200kg/100m3及6列386000，V1仍待核定；點數量分析200並顯示保存，零pageerror。只驗合成管線，不是模型準確率或組員87%驗收。
- D211：集中獨立解析準確率，凍結人工標註、欄位/材料身份/工料/採計及逐案總量誤差、待審比例，公開/合成/授權真實分離；歷史唯讀重播 API/UI、備註欄來源證據、核定理由和重複列關聯仍待完成。不直接改正式資料或估算模型。

## 2026-12-28 — D209 歷史標單唯讀重播及核定回溯

- 隔離 test/d209-legacy-replay-20261228 commit `9ceb33053916e80eb6f089331d9e16fa03787ffc` CI 52213593122 jobs161462941409 legacy PG16/.NET10 SUCCESS31 assertions、161462941799 D208 SUCCESS100、161462941629 parser SUCCESS、161462941634 frontend SUCCESS；詳 tracker eede8fafa93a1820efddb41fde9d633f8fc6d086、tests/D209LegacyReplay/、.github/workflows/d209.yml。
- 崴正/Services/LegacyHistoryReplay.cs 純唯讀 advisory，原始 .xlsx、SHA256、明確選表、同案完整唯一列坐標及工項/分類/規格/單位/量價逐欄比對，任一不符即停止，不採舊整列Note，不重播人工列決策。依新版規則產生純工排除、合列核定、材料或未知候選；既有獨立備註、決策、ignored不自動改。ProjectMaster/AnalysisBidVersion對應模型只存檔名hash不存原檔本體，缺原檔/雜湊不可自動回溯；來源欄位特別是備註欄仍須人工核實（hash/列比對不是欄位證明）。尚無 API/UI/回填或migration。
- 合成六列模擬 legacy（刻意去掉ExplicitNote、種舊Manual映射）實際發布3000kg/200m3；唯讀報告兩純工排除、一合列待核定，量價、歷史交易、Approved不變。測試專用人工回補獨立備註：重開停用歷史、未核定阻擋、確認獨立200kg後發布2200kg/100m3，4有效交易，原價386000元。原檔不符/缺檔/缺hash/漏列/量修改等反例PASS。不是實際歷史標單回補或真實精度。
- D210 優先補完實際 HTTP/瀏覽器端到端驗收（D207後多輪延後），再接人工回溯介面、來源欄位證據、核定理由及重複列關聯，獨立標單真值驗證；不調整估算算法，組員87%未核實。無正式DB、部署或合併。

## 2026-12-28 — D208 明示純工備註、編輯撤核定與解析回歸

- 隔離 `test/d208-parser-regression-20261228` 最終 `ec4a64a06dec7aefe7b757b918ee0f1105774f4d`，CI 52152324213 jobs161265882907 parser SUCCESS（124語意列、D203/D202/D200/D199/D196/default），161265883238 PG16/.NET10 SUCCESS 100 assertions，161265883297 frontend npm/Vite SUCCESS。首輪 CI52152139797 D200 row9 FAIL（兩入口都誤採僅工資備註），PG100與前端PASS。詳 tracker 3113695a5f775d327aa3828a9a87eeaef074da99，tests/D208Regression/、.github/workflows/d208.yml。
- 崴正/Services/TenderChargeEvidence.cs 修復明示「本列僅工資，材料另列」的窄句型，保留衝突及變更待確認；原始 D204 parity 保持不變，D208版本標註兩列更新，其餘122列不變。tests/WorkbookParserTests/Program.cs 按 D206 新口徑逐列核定前後及6邊界、錯類別/stale token、原量價與 legacy 無獨立備註相容測試。D200 未核定2000/2500kg與32/42m3（只差2個合列）；核定後逐列與合成真值一致。
- D208 PostgreSQL 驗證決標回寫核定200kg→已發布拒編輯→重開編輯250kg撤正向核定且保留 ExplicitNote→未核定拒發布及零有效交易→重核定2250kg→復原排除2000kg。保留原D207兩入口服務流程。無正式DB、Migration、部署或合併，未改估算模型。
- D209：Legacy 缺 ExplicitNote 時合成測試確認舊 gate 仍可能納入兩筆備註純工，非已修復歷史；應先隔離重播並設計回溯核定策略，不直接批次改正式DB。實際HTTP／瀏覽器、核定理由/重複列關聯證據及其他不明工料、真實獨立標單精度尚待驗證；組員87%未核實。

## 2026-12-28 — D207 決標回寫核定UI／新標單上傳數量Run閘門

- 使用者術語澄清：決標回寫（已決標標單建立歷史參考，核定後發布）及新標單上傳（供異常比較的目標標單）共用材料量解析原則，不合併功能或估算模型。
- 隔離 fix/d207-review-ui-20261228 `8d21d23be98fb76d9980e34b0a3d794d9b1c6531`，CI 52145867947/job161245232602 89 assertions PG16/.NET10 SUCCESS，job161245232304 npm ci/vue-tsc/Vite SUCCESS；3既有 nullable warnings。詳 tracker 673e2e644762ca9a07e704d098f4a084779491e7，tests/D207ReviewUi/、.github/workflows/d207.yml。
- 崴正/Services/FinalBidQueryService.cs 修正數量候選顯示及新增合列核定提示/狀態/原始備註，frontend/src/views/FinalBidView.vue 接既有 confirmCoreQuantity API flag 與人工排除價格保留；AnalysisCaseService.cs scope unresolvedBundleCount，未核定結構體合列拒絕數量Run且不保存，frontend/src/views/AnalysisCaseDetailView.vue 停用數量分析並提示新增版本，價格分析獨立。未更動估算算法。
- 實際服務/DB：GetMappingItems 合列可核定提示、純工非量候選、核定後正確；V1未核定Run拒絕且零寫入，價格Run成功；V2 2200kg/100m3且實際數量Run成功恰一筆，V3明確排除合列2000kg/100m3，三版各386000元；D206歷史流程回歸通過。
- D208：實際HTTP／瀏覽器、新舊快照及編輯撤核定、核定理由與同批重複列關聯證據、完整parser regression（D200舊禁止合列確認預期須更新）。目前前端僅build，未驗瀏覽器；人工排除非自動判重；其他未知工料未全面防護。未合併部署、無正式DB或migration、未測真實標單準確率或組員87%。

## 2026-12-27 — D206 共用工料核定與歷史發布閘門

- 隔離 fix/d206-quantity-review-20261227 `04bff05caab95dfb5d57886b489d2bcc0b4a5bf4` 最終 CI 52125369112/job161179570385 SUCCESS 72 assertions，PG16/.NET10；初版 52125070387 56 PASS，中間 52125337150 FAIL（摘要匿名投影 CS1061/CS1503，改用 reviewEntities），最終3既有 nullable warnings。詳 tracker b2d06bd3da09d64eced8225ae4c2a67c4af1e83d。測試 tests/D206QuantityReview/、.github/workflows/d206.yml。
- 崴正/Services/TargetQuantityReview.cs 共用判斷及核定存原 SourceEvidenceJson，FinalBidImportService/AnalysisCaseService 儲存獨立 ExplicitNote，TwoAPreprocessService 未核定合列 Pending；MaterialMappingService 拒明示純工，一般對應不能放行連工帶料，須人工 confirmCoreQuantity、正量及相容材料/單位，不學字典；FinalBidService/ProjectManagementService 共用歷史排除閘門，未核定合列阻擋發布，明確排除保價、編輯撤正向核定。舊無備註欄快照不回填，無schema migration。
- 六合成列：純工零交易，獨立合列200kg核定雙入口2200kg/100m3，明確重複排除雙入口2000kg/100m3，原價各386000元；歷史未核定拒發布、Reopen停用、原核定再發布2200、排除後再發布2000、operationId不增交易；Target V1/V2/V3各6列，未核定顯示Pending。人工作業模擬重複，不是自動重複識別，也未證實列間關聯。
- D207：先接通歷史一般UI合列核定候選（目前僅service/API既有flag，未完整HTTP/瀏覽器驗證），加核定理由及重複列證據，檢查目標未核定時 Run 部分量防護、Legacy 資料與編輯撤銷核定、全量回歸（D200舊禁止合列人工確認預期需更新）。未合併共享分支、未部署、未修改正式DB，未驗真實標單或組員87%／模型Run，不宣稱可交付。

## 2026-12-27 — D206 前置口徑澄清

- 使用者再次確認鋼筋連工帶料應納入歷史量：含料且代表獨立實際材料物理量者應納入，純工排除，不明或可能重計待核定；不能因加工／連工帶料字樣直接排除，也不直接自動放行。兩入口同口徑、價格獨立完整。D205 2000kg 為暫排待核定合列的實測基準，不是完整真值；D206 若核定200kg合列為獨立實際材料，預期鋼筋2200kg、混凝土100m3、386000元，另測重複、未核定情境。詳 tracker 56920e837c6671ab5956c2bbf9ebaae16628b36e。本次僅決策文件，尚未改程式、DB或部署，未執行新測試。

## 2026-12-27 — D205 隔離 DB 歷史發布與雙入口審核

- test/d205-history-review-20261227 30c80e78173c04a42cd5eec97c892b56678fa92b，tests/D205HistoryReview/ 和 .github/workflows/d205.yml；詳 docs/2A_EXPERIMENT_TRACKER.md 1b425eb9ed6db1b4c171d6770e6fd6cc7b0d3525。首輪 52121939992 FAIL 經確認 Note 是整列而非獨立備註，修正測試而非產品；最終 52122143054/job161169234209 SUCCESS，32 斷言，隔離 PG16/.NET10。
- 兩個合成歷史案實際匯入／人工對應／Publish：普通6 Manual，5交易鋼筋3000kg/混凝土200m3（純工各誤入1000kg/100m3）；人工排除兩純工與待核定合列後3交易2000kg/100m3，原6列386000元不變；獨立等量鋼筋保留，Draft無交易，重播operationId不增交易。200kg合列仍未核定、不可當純工確定排除。Target V1 2000kg/200m3，V2 明示Exclude後2000kg/100m3，兩版各6列386000元保留。服務層真DB、非HTTP/瀏覽器或模型Run。
- 根因 Manual gate／target名稱規則不同，ExplicitNote未獨立存入快照。D206 設計及隔離實作共用核定契約，獨立保存備註、核定及重複證據，明示純工阻止普通 mapping 誤入；合列核定前不放行；保留原價、舊快照、核定歷史及規格；測兩入口、相容性及Reopen/Publish。D205 僅測試/文件，無產品、DB schema、正式資料或部署異動。未重驗組員87%及真實標單精度。

## 2026-12-27 — D204 工料語意與唯讀預檢

- main tests/D204ChargeSemantics/，詳 docs/2A_EXPERIMENT_TRACKER.md b0816e9bca402f2167fad01b5eb124f72ab3f3f3。D202開發48筆23正4錯→32正0錯16待審；新32筆初版16正1錯15待審（基準9正7錯），看過結果後修正版17正0錯15待審，12額外開發邊界PASS。合成非盲標，不能外推真實精度。固定否定詞、變更及衝突待審；D198反事實漏量下降非正式量精度。
- test/d204-charge-preview-20261227 a75dc4818d495b35166d11087fd7635425a39e24 CI 52120425362 parser/frontend SUCCESS。崴正/Services/TenderChargeEvidence.cs、TenderImportInspectionService.cs、frontend/src/components/WorkbookSheetPicker.vue 顯示唯讀工料候選與理由；124 Python/C# parity、D203/D202/D200/D199/D196/131回歸、npm build PASS；現行數量與價格欄、規則不變，未合併部署或改DB。
- D205 優先隔離DB驗證兩入口人工對應及核定/發布，統一工料審核契約；明確純工、合列、重複及價格保留，用D198核對。尚未測真實精度、瀏覽器操作、完整HTTP及組員模型。

## 2026-12-27 — D203 摘要歧義修正

- fix/d203-summary-review-20261227 93a8e2ef809a1833dbaadd2d8604550338bd9ec1，CI 52119389845 parser/frontend SUCCESS，詳 docs/2A_EXPERIMENT_TRACKER.md 0ffb5452851f7e59404f9d1ced090629e312a98d。新增明細／摘要人工確認，Parser 預檢保留具物理量的鋼筋/混凝土合計歧義列，兩入口未決拒絕，人工 Include 才保留價格來源，Exclude 移除；普通摘要維持排除，工料合計仍不自動入材料量。
- --d203 自動/人工欄位均 PASS，2歧義待審、確認後3列370測試金額且SUM摘要不重計。--d202 48/48，漏列0／值錯0，預檢物理資格仍17差異。D200/D199/D196/131回歸、前端 npm build PASS。舊 token 需重預檢。尚未驗證完整HTTP、DB實際保存/歷史發布、瀏覽器流程及真實標單精度；其他單位/材料/純價摘要歧義尚未擴充。
- 下一步 D204 工料否定詞及變更語意，另做新案驗證；維持分離價格與材料量、人工核定及隔離DB驗證。不改估算模型，未合併部署。

## 2026-12-27 — D202 擴大工料測試與 Excel 漏列

- tests/D202ChargeChallenge/panel.tsv、run202.py 4cb33f4017c659f6810554ece22ae594289586a9，詳 docs/2A_EXPERIMENT_TRACKER.md ceeff51e5af2438c5de7600e8ea6817acae5e06a。6案48列合成挑戰，固定D201/D198，兩輪一致、py_compile PASS。規則23正4錯21待審，備註未增總正確數；「非業主供料」「不包含人工費」兩排除候選會少算2200kg/34m3，須保留覆核。TF-IDF強制Top1 21/48正（含備註），不啟用。
- test/d202-challenge-20261227 986c25eaac36d1c62e740558811ecf875acaa7f3 CI 52111390019，既有D200/D199/D196及131回歸 PASS，D202 FAIL 47/48，漏 A7「混凝土工料合計」22m3，其他值一致。TenderExcelParser 摘要篩選含「合計」即跳過，保留失敗驗證。
- 下一步D203隔離修正摘要歧義，保留真正摘要不重複計價；再修工料否定詞及隔離DB人工核定/發布。未修改產品、正式DB或部署；未驗真實精度及組員模型。

## 2026-12-27 — D201 工料性質證據研究

- tests/D201ChargeEvidence/{charge,panel,run,dev_checks}.py，最終 792874d7f57ebba13c84b0ee6f0fcecf9cff2c64，詳 docs/2A_EXPERIMENT_TRACKER.md d1aeeae53dfbfb9bbbfedac6f9b8999dc58e72bd。Python/sklearn 兩輪一致及12邊界、py_compile PASS；18參考/12驗證/32合成挑戰，非真實精度。
- 規則不讀備註 11正3錯，讀備註17正0錯/15不判；TF-IDF強制Top1 15/32正，驗證選門檻全待審，未有混合提示增益，淘汰小參考池自動/強制Top1方案。明確純工排除候選、含料/合列/重複/否定或矛盾待核定。無自動入量、產品碼/DB/部署修改。
- 下一步新案獨立盲標或合成挑戰及 D198 對帳；隔離 DB 驗證兩入口人工核定與發布，維持 D168/D169 安全限制。未驗組員87%。

## 2026-12-27 — D200 工程大項與工料資格

- test/d200-scope-20261227，tests/WorkbookParserTests/Program.cs、.github/workflows/d200.yml 最終 3107cceaac56969258a41dd3c9d2172f4bf4b688，52083009997 D200/D199/D196/131 回歸 PASS。詳 docs/2A_EXPERIMENT_TRACKER.md 7aa5ec8bdb1f93b0aee9a29db7325383b7f80fa0。無產品碼新增修改、合併部署或 DB 異動。
- 10 筆合成標單正確確認工程大項後結構驗證通過。新案分類少算合列2筆、多算備註純工2筆。人工標記 Manual 的歷史資格檢查可通過名稱及備註純工共4筆、排除合列2筆；非真正人工 mapping API 或發布。人工 Exclude 可保留原量價修正備註純工，合列無法核定納入，舊 token 拒絕。
- 下一步建立共用工料證據／含料合列待核定／明示純工／矛盾待審，沿 D168/D169 不直接放寬發布，與 D198 核對工具及隔離 DB 驗證人工對應、歷史發布。未測真實準確率或組員模型。

## 2026-12-27 — D199 兩入口 Excel 解析

- test/d199-upload-parity-20261227 的崴正/Services/FinalBidImportService.cs 50be4f6 抽出解析方法，tests/WorkbookParserTests/Program.cs 與 .github/workflows/d199.yml 最終 8e9389646c81dcbd7e5cb3071ac991bff0c9cc09。詳 docs/2A_EXPERIMENT_TRACKER.md 8bc17d58e6213f70b9bb631897953b0e8cbf0c19。未合併、部署或更動資料庫。
- 52080024798 預設回歸、--d196、--d199 PASS。合成檔 16 組核對一致，另 4 組歧義拒絕一致。淘汰多量欄自動選最左假設，唯一複價公式或人工指定可定位。先前失敗及修正見實驗紀錄。
- 16 組另測待偵錯結構檢查因未確認工程大項未通過。下一步驗證工程大項確認前後、兩入口實際保存與工料資格。尚未測 HTTP、寫庫或真實精度。

## 2026-12-27 — D198 解析獨立驗證與整合驗收

- tests/D198QuantityRecovery/recovery.py 09ced671fd8b83166c7aaeb96818a1db2c2b75ba，詳 docs/2A_EXPERIMENT_TRACKER.md 8834b2a77fc834a8b99ebf1312e3df68f89c1f8b。D067 固定合成留出 24 案 × 2 材料 × 7 情境，--fixture split.json raw/boq.csv 兩輪一致及 CSV 邊界測試 PASS。漏最大筆較漏最小筆影響大，等量工料錯置可完全抵消。改用分案總量誤差並列逐列漏算、多算，捨棄單一列數或總量驗收。
- 只驗證評分工具。未測正式 Excel、真實準確度或組員 87%。未改產品、資料庫或部署。下一步雙入口同檔對帳，再以獨立核定資料與固定模型配對驗收。

## 2026-12-27 — D197 解析與估算因果對照

- tests/D197ParserImpact/impact.py 727b3950196a21ca9de9dcea9a69d84741b91b98，見 docs/2A_EXPERIMENT_TRACKER.md a8952d45ca117d0d1bc1658996480da624c15656。D067 固定合成資料、簡單基準重跑 PASS。歷史漏列改變預測，新案漏列在固定條件下改變判定，兩邊同漏可掩蓋誤差。測的是下游影響，非正式解析器、組員 87% 或真實精度驗收。
- 維持解析分工，固定獨立核定答案，待確認組員模型輸入及指標再做配對。無產品、DB 或部署修改。

## 2026-12-26 — D196 只聚焦標單解析

- 使用者分工更新：估算交由組員處理，87% 為轉述、未核實，勿視為解析成績。可用模擬或公開資料。docs/2A_EXPERIMENT_TRACKER.md b6d2a7948e6b87f6aade70fb88d683a0875684ab。
- fix/d196-parser-notes-20261226 的崴正/Services/TenderExcelParser.cs 08bc56e 修正已辨識備註干擾摘要過濾。tests/WorkbookParserTests/Program.cs、.github/workflows/d196.yml 於 9da8006 修正測試編譯衝突，CI 51946993032 自動/手動各 7 筆及預設回歸 PASS。尚未合併或部署，無 DB 異動。
- 下一步驗證其他欄摘要、雙數量欄及兩入口端到端同檔一致性，不把合成測試宣稱為真實準確率。

## 2026-12-26 — D195 建案特徵診斷

- tests/D195FeatureSupport/features.py 7039ac2c54b66d2c2fcfe39870aeebae86b1133e，詳 docs/2A_EXPERIMENT_TRACKER.md 2a8e19907907de9b844ee838651e66ed514886da。D077 檢查及兩次重跑 PASS。9 RC 住宅以 D067 固定權重、忽略日期的輸入排序，移除總樓地板面積有 5 案換首位。2 透天均先配集合住宅，硬切則各剩一筆。非模型準確率，未調權、未改產品或 DB。
- 住宅正值章節候選鋼筋 3、混凝土 5，均不足留一案後以 5 筆回測，且缺核定量及可信時點。下一步先釐清可補件優先序，按子型報偏差，不強制分群。既有正式 C# 未重跑。

## 2026-12-26 — D194 施工列上下文

- tests/D194Context/context.py 46c529c387ecfa9f1fd207d764917cdb1a5a8803，詳 docs/2A_EXPERIMENT_TRACKER.md ba844930273b24000f24091fce5ca1dd1d23f2b6。5 詞句斷言及 73/73 原列對回 PASS。1 既有關聯、2 已發包、10 其他提示、60 無指定提示，未新增核定量。章首連工帶料只指續接器，鄰列鋼筋等級有別，禁止跨列套用。
- 需估算部確認鋼筋綁紮、預拌含澆置、業主另發包的供料與計量。D194 已用於上下文，特徵分析另編號。無正式 C# 測試、產品、資料庫或部署變更。

## 2026-12-26 — D193 三層判斷離線驗證

- tests/D193MaterialLayers/layers.py 8c59861b304627f3765463bc1f29266e6ee47c3c，詳 docs/2A_EXPERIMENT_TRACKER.md f751f885cc85c20f71deb12148bed1d227e3cd59。15 斷言及兩輪輸出相同 PASS。117 預選列含鋼筋詞 54、混凝土詞 63，施工線索 73 不等於純工。3 附加項及 1 關聯施工列不直接累加。模板另取 D074 的 23 列。
- 兩入口共用 Excel 解析，材料判斷仍分流。下步先以共用案例驗證兩入口一致性，未核定量不發布。未整合正式程式、未改 DB 或部署，未測正式 C#，無準確率。勿以關聯清冊當自動去重成效。

## 2026-12-25 — D192 離線歷史對帳

- tests/D192HistoryReconciliation/reconcile.py f99f58e928c0c4a6360572d6418282a61a0ab067，執行方法及測試詳 docs/2A_EXPERIMENT_TRACKER.md f12159cb1293b50a331542d601c76885887af064。合成 288 對照列、3168 擾動 PASS。初版配對假設修正後，16 案等量抵消皆識別，8 案無配對。CSV 兩例、兩輪重跑 PASS。
- 保留來源 ID 逐列對帳，不能只核總量、筆數或按等量去重。不同來源列同批量需外部證據，版本需同期快照。尚未取得獨立核定來源和交易對照，無線上資料結論，未跑 C# 或 DB、未改正式系統。
- 下一步 D193 分開驗證材料類別、工料與同批證據。獨立驗證前不可自動補量或刪案。

## 2026-12-25 — D191 大類用量歷史完整性

- tests/D191QuantitySensitivity/sensitivity.py 8be7bfa501e586a6f8dc5140b80ac265ebb52aea，詳 docs/2A_EXPERIMENT_TRACKER.md a141298f16896908baca1d80ee9999eb72606d63。D067 三檔 SHA、既有簡單基準及重跑一致 PASS，已修正首次捨入差異。未安裝 dotnet，未重跑正式 C#，未改產品、參數、DB 或部署。
- 受控合成壓力測試顯示少量重計可能抵消低估，不能僅依 MAPE 評估。下一步先查核定版本應納列和實際歷史交易對帳能力，按案、材料檢查部分漏列和重計；不要憑合成結果直接剔除整案。獨立真實驗證仍待核定資料。

## 2026-12-25 — D190 大類估算仍以降低誤差為目標

- docs/2A_EXPERIMENT_TRACKER.md 820193f96facadfe9cdd7ea1b91f157a9a92cd54。D189 的大類輸出是樣本量與分規格可靠度間的取捨，不放寬精度。沒有證據證明直接估總量必然更準。
- 下一步按材料核對獨立真實案總量，分開診斷資料錯誤與估算偏差，同案比較基準與新方法並報覆蓋率。回查 D067 受控紀錄，未新跑驗證，未替換模型、修改程式或 DB。

## 2026-12-25 — D189 估算目標已確認

- 見 docs/2A_EXPERIMENT_TRACKER.md ec8f84b8e41cde61b91da768a80dc41a791ef668。使用者確認只估材料大類總量，不分個別規格。SD420 與 SD420W 保留不同標記，確認獨立用量後可合計。140 kgf/cm² 約 1991.27 psi，與 2000 psi 僅近似。
- 停止以同規格候選命中作為總量估算目標。下一步核查大類辨識及材料用量納入路徑，驗證工料、單位與重複量。D188 結果不當作大類精度。僅文件及換算查核，未改產品、價格規則、DB 或部署，無新增程式測試。

## 2026-12-25 — D188 無候選查核完成

- tests/D188MissAudit/audit.py dcbe7ac695e33e3a44ad8d3863e2d1a24ab3bf66，詳 docs/2A_EXPERIMENT_TRACKER.md b28923f0ee85669b098848965adf7125cdc4345f。六項斷言、兩輪輸出相同 PASS。D187 原 23 筆分為混凝土強度 16、多等級 5、單一等級缺參考 1、材料費提示 1。
- CM*2 漏讀修正在研究腳本，原有候選 2 列改需覆核。117 列分為 92 嚴格唯一正分、4 僅 PSI 一致提示、21 未匹配。無自動放行或正確率。未改產品、部署、DB。
- 後續先核定強度標示、混合鋼筋等級及工料重複量。缺獨立標註時勿再用本批追求覆蓋率，未做正式 A–E。

## 2026-12-25 — D187 公共規範詞初測

- tests/D187PublicTerms/check.py aa3b37785ce0bfe3ba98ce43652ea6ed084a853d，執行與結果詳 docs/2A_EXPERIMENT_TRACKER.md e5d2d290461c26f4848faefb6f58ea91e0f0d772。重現 D186，D187 兩次輸出相同。14 個人工整理的參考詞，非完整 PCCES。117 列擴詞並重算 IDF 後 16 列首選改變，公共詞居首 15 列，其中 8 缺強度、1 缺 SD。規格風險總數未改善。
- 決策：保留公共詞作分類線索，暫不直接替代材料。SD 與費用提示篩後 7 列無候選，再比強度字串共 23 列無候選。下次分解這 23 列原因，區分單位寫法、規格缺漏及參考不足。另需未見建案與獨立核定。無正確率、未跑正式 A–E，無產品、資料庫、部署變更。

## 2026-12-25 — D186 跨案 TF-IDF 初測完成，正式 A–E 待驗

- tests/D186GroupedRetrieval/pilot.py 31c67d7619a8c8f6f09e1f87856c93815ea4bab8，執行方式與數據見 docs/2A_EXPERIMENT_TRACKER.md d6e9c625c4cabcb7297860145cb38f21f5bbd80b。兩次重跑彙總一致。26 檔暫分 22 組，4 對同組，22 章最終數量欄空白。D076 的 117 列均待確認，僅 19 列連入 D074，勿以交集做測試集。
- 排除同組後 13 列同名、104 列非同名唯一正分。8 列最高分明示 SD 等級不相交，要求等級相同後 7 列有替代候選、1 列保留待審。不能用分數取代規格確認。無獨立正確率、無正式規則替換、部署、DB 或 migration 變更。
- 下一步準備未見建案盲標與公共參考詞，獨立驗證工料和數量。正式 A 仍缺匹配基準字典、核定資料及本機 dotnet，勿將本輪代理結果冒充正式比較。

## 2026-12-22 — D185 原始標單工料線索已盤點，A–E 尚未執行

- tests/D185SourceInventory/inventory.py (30f3f3e16a26b0dc02c0c0e97de13c953f38c0d6)，詳 docs/2A_EXPERIMENT_TRACKER.md D185 (3126aaec78687b18e418f0bf25ade08508090b71)。私有 ZIP CRC、26 檔 129 表文字盤點重跑一致。合成測試初次漏讀 inlineStr，已修復，兩表正反例 PASS。XLS 函數與 XLSX 列印區警告，未核 XLS 公式。原始明細未提交。
- 4 份有說明頁，20 份找到備註表頭文字，3 份有雙數量欄。23 列鋼筋連工帶料含加工集中同一檔。另見加工數量引用兩列材料重量之和。保留排除列做候選，但不可直接補回重量，不按單位或同量自動去重。未改正式規則、DB 或部署，無方案淘汰。
- 下次先用 D073–D077 既有清冊核對建案重複、核定工作表與數量欄是否有獨立確認，保留公式與列群關係。取得標註及匹配基準字典後重現 A。此環境未找到 dotnet，未跑正式 C# 或 TF-IDF，未取得精度。不要重做同一輪文字盤點。

## 2026-12-22 — D184 工項對應研究決策（尚未執行）

- 接手先讀 [D184 決策及 A–E 比較設計](2A_EXPERIMENT_TRACKER.md#d184-工項對應決策與實驗設計2026-12-22)，決策提交 66537c29e2a56fd237816e084f1efdc3fc981d59。比較基準為已驗收 5d7e61d，未重查線上版本。
- 保留內部材料 ID，公共工程名稱及規格作參考，不強制同碼。TF-IDF 先只做隔離候選排名，保留原始排除列以檢查漏判。區分材料、工料組成、數量核定及工程金額。沿用 D124–D126、D165、D168–D169 已知限制，不以相似度直接放行工料合列。
- 下一步先盤點原標單說明與備註、取得獨立標註、按建案隔離並重現 A。未確認合列數量與重複計量前維持現行政策。每輪先核對舊結論，記錄新證據、失敗及停止理由、重啟條件、下一步並提交交接。
- 本次僅改 docs/2A_EXPERIMENT_TRACKER.md 與 docs/AI_HANDOFF.md。已回讀實驗紀錄核對提交。未跑程式、精度比較或部署，沒有新成效數字、正式方案淘汰、資料庫或 migration 變更。

## 2026-12-11 — D183 專題光碟原始碼交付包整理與完整性驗證

- 使用者提供固定正式5d7e61ddf642c4f305c2cfd1cc071da5113fc16b之原始GitHub ZIP；實讀CRC及ZIP註記，480原始檔中438逐檔位元組相同保留，排除42（含舊course-version.zip、內部交接、特定主機重播腳本及舊README），新增交付README、Windows隔離DB安裝說明、合成測試資料、驗證紀錄及SHA256清冊。最終ZIP 451檔、972604 bytes，CRC PASS、450項清冊逐一核對PASS；SHA256 2b36fa456cf281f83a3cf5c109999c5a57ba21f5ba4c02fc20f04575eb4d5203。交付包僅在對話提供，不上傳GitHub。
- 實際重跑原D062生成與驗證PASS（96情境/1536構件組/2688量價列）、D079 Node.js重播與原results.json解析後相等PASS、UI smoke Excel生成/CRC/真值清冊SHA256 PASS。Python啟動附帶非致命環境warmup錯誤，生成器退出0；非正式C#精度新驗收。憑證格式靜態掃描未命中正式憑證，保留本機fixture帳密，不是完整資安/授權審計。
- npm ci --offline 因vue-tsc 3.1.1快取缺失ENOTCACHED停止，未執行前端編譯；環境無.NET/Docker/psql，後端/DB/瀏覽器/新增安裝步驟未重驗。原包有SQL異動及EF模型但無完整EF Migration歷史；說明以既有E04BrowserFixture建立隔離合成DB，非正式336案資料庫。未附私有標單、正式DB、CAD或完整CI artifacts，保密授權及實際燒錄由使用者確認。未修改產品、DB、部署或研究門檻；正式5d7e61d、E01暫緩/E02/E03 BLOCKED、#5 OPEN。

## 2026-12-11 — D182 本組交付書面報告修訂審查副本

- 實取SharePoint 12/10紙本裝訂合併版原始DOCX，另存獨立副本；9段替換、7段補充、2格表格修訂，保留72表，前900段文字一致。更新材料安全對應、工料合列、複價政策、ESS限制、D062/D067/D079/D124及D178/D179證據。DOCX ZIP CRC PASS、重新讀取成功，渲染110頁並目視巡查全部縮圖，非逐頁原尺寸印刷校對；目錄頁碼、外部文獻及授權仍需核定。未覆寫SharePoint原稿，不上傳私有報告或標單至GitHub。
- 正式產品仍5d7e61d，未修改程式、DB、部署、CAD或重跑實驗；E01暫緩、E02/E03 BLOCKED、#5 OPEN。使用者要求今日交付本組版本，下一步為書面最終排版與授權核定、交付包及收件確認，不等待公司三項決策才固定產品版。

## 2026-12-11 — D181 開發端當日交付基準固定

- 使用者明確要求今日交出本組版本，不等待12/15公司規則確認。新增docs/2A_DELIVERY_2026-12-11.md，commit b71c72aa7e65e3719ed77ddb27b4878356bc2696；固定正式5d7e61d、D159/D163及D178/D179驗收證據、本組現行量價規則、研究限制與後續公司事項。未將公司未核定規則當成已同意，未將12/11 UI複驗當成PASS；未傳送給收件方或確認書面最終送印。
- 維持原研究門檻，E01暫緩、E02/E03 BLOCKED、#5 OPEN。無產品/DB/migration/部署修改或新實驗，不碰CAD及9974。後續為授權窗口交付及收件確認；公開庫歷史與私有資料授權未完整稽核，不直接發送整庫或私有資料。

## 2026-12-11 — D180 產學會前成果及決策文件更新

- 實讀main交接、README、2A_INDUSTRY_REVIEW及2A_FINAL_RELEASE；更新docs/2A_INDUSTRY_REVIEW_2026-12-15.md，commit027ed1db220c4d891aa5631a5bcab5a9947b35ac，補D178–D179主機實證、D067基準差異、D079全情境指標與公司三項決議待填。12/04 UI已PASS，12/11 UI複驗仍待明確確認；公司尚未核定，不宣稱結案或精度驗收。未重跑實驗或操作主機。
- 保留正式5d7e61d及原門檻，無產品/DB/migration/部署修改，不碰9974。E01暫緩、E02/E03 BLOCKED、#5 OPEN。下一步會議決議及具體新證據；無新證據不重複調參或測試，若UI有具體故障再處理。

## 2026-12-11 — D179 正式建案筆數及估算準備狀態再次複核 PASS

- 使用者貼回AI-Lab-PC1實際唯讀終端輸出：9973 /api/projects items=337；/api/major-category-price/readiness eligibleMetadataProjectCount=336、availableProjectCount=336、minimumSampleCount=5、missingProjectCount=0、status=ReadyForEstimation，與D178完全一致。筆數/readiness複核PASS；未取得本輪UI預覽及取消操作明確確認，不能推定已執行或無任何DB欄位異動。
- 下一步只需使用者確認決標及待偵錯新增版本預覽、右欄捲動與取消是否成功，若有具體故障再處理。無新產品修改、部署、migration或業務資料寫入，不碰9974；E01暫緩、E02/E03 BLOCKED、#5 OPEN，原門檻不變，待12/15公司確認。

## 2026-12-11 — D178 正式主機會前唯讀健康檢查 PASS

- 使用者貼回AI-Lab-PC1實際終端輸出：2a-split-backend-1及frontend-1均running，image tag分別2a-api:5d7e61d、2a-web:5d7e61d；9973 /health/live status=live；/api/projects items=337；/api/major-category-price/readiness eligibleMetadataProjectCount=336、availableProjectCount=336、minimumSampleCount=5、missingProjectCount=0、status=ReadyForEstimation。與D159/D163基準一致。依使用者輸出核定健康檢查PASS，非助手SSH、非image digest驗證或DB逐列稽核，336仍為合成展示歷史，不代表正式精度驗收。
- 本輪無產品修改、部署、migration、業務資料寫入或9974操作。下一步僅用合成標單確認正式UI決標/待偵錯預覽、最右欄與取消，禁止發布337草稿；取消後核對筆數及readiness。E02/E03 BLOCKED、E01暫緩、#5 OPEN，原門檻不變，待12/15公司核定口徑與獨立資料。

## 2026-12-11 — D177 會前正式估算適用邊界唯讀查核

- 實讀正式5d7e61d之ProjectSimilarityService、MajorCategoryPriceRangeService、DetectionCategoryRangeService及main的D159 cutover腳本；確認同用途/SRC同構造、TopK、最低有效參考筆數、加權分位數、ESS與最大權重僅診斷、價格缺價整案排除及數量無法換算略過。readiness非每個目標足夠樣本或實務精度；時間權重非物價校正。
- 下一步在授權Linux主機唯讀檢查2a-split兩容器運行與image tag、9973 /health/live、/api/projects筆數及價格readiness；基準337/336/5/ReadyForEstimation。未取得本日主機輸出或重跑實驗；E02/E03 BLOCKED、#5 OPEN。無產品/DB/migration修改，不碰9974，不降低門檻。

## 2026-12-10 — D176 紙本研究修訂審查副本（尚非送印版）

- 依正式5d7e61d核對ProjectSimilarityService、MajorCategoryPriceRangeService、BidLineAmountPolicy、HistoricalCloseDatePolicy、ReferenceWeightDiagnostics、DetectionCategoryRangeService、TwoAQuantityAnalysisService、BulkMaterialRangeCalculator、TwoAScopePolicy、TwoAPreprocessService、TargetQuantityReview、FinalBidService。明確複價含零與負數；歷史價格大項缺價排除；量價正式比較兩位小數；補充概算另四位顯示/原精度判斷。數量合列保守排除，target人工不能覆越；歷史量略過無法換算/離群，不保證完整量。時間權重非價格校正，選用歷史時點限制非所有模式，SRC同構造限制，分位區間非信賴區間。
- 本輪實際重新開啟臺南市工務局115/1/22土木預算PDF，成功擷取印刷3、4、8、9頁影像並目視確認D062四價；D175對此查核的記載此前證據不足，今以本輪實際結果為準。原外部工程文獻全部引文仍需逐項核驗。
- 實取12/10最新紙本Word原始檔至本機，建立獨立審查副本，35項修改（含表4-20五格），保留72表、原封面/授權書及CAD內容；原SharePoint未覆寫，未將文件或私有資料上傳GitHub。新增住宅與廠房生成差異、D062/D067/D079/D124及條件式真實價格診斷，非正式盲測；輸出DOCX ZIP CRC及前1006原段落文字一致，渲染112頁，縮圖巡查全部及變更區；非全頁100%印刷校對。仍需目錄頁碼、詳細引文、公式與表格整理、私有統計公開許可/授權書確認，及最終排版逐頁核定。未重跑實驗、未改產品/DB、不改CAD。E02/E03 BLOCKED、#5 OPEN。

## 2026-12-10 — D175 紙本研究證據查核：D062/D067

- 實讀正式5d7e61d tests/TraceableRcBoq/{generate.py,sources.json,README.md}及D067TraceableAccuracy/{prepare.py,metrics.py}。D062矩形地上梁柱板、16構件組/28量價列每案，96情境非實際設計；無基礎、牆、樓梯、錨定/耐震校核或全合約。D067幾何群組固定切分24 train/24 test（12 test groups），24鏡像及24兄弟排除；同用途12參考線性分位數基線，現行Top8；同地同月固定價格故不能證明市場/時間外推。注入8:1的precision非實務；以全部控制/注入分母計recall/FPR，Gray不算正常。
- 本日重新開啟臺南市政府工務局115/1/22土木範例原始PDF並成功擷取印刷頁3、4、8、9影像，核對SD280每1000kg 26769.65、SD420 27818.02、280混凝土3416.50/m3、甲種模板550.50/m2；與sources.json相符。鋼筋材料charge含5/6%耗用因子，非物理用量；模板木料沿111.02物價指數，非住宅決標價。原始PDF查核不等於工程適用性核定。
- 紙本採住宅/廠房/D067分開記載，保留原研究並明示缺點；未重跑生成器或C#、未改Word/產品/DB，不新增資料或調門檻。下一步核對D067實際CI指標及報告3.2公式與正式碼，開始可核對修訂稿。正式E02/E03 BLOCKED、#5 OPEN。

## 2026-12-10 — D173 12/15前既有功能檢討收尾與版本回歸證據核查

- 實際compare固定正式5d7e61d：fix/2a-bundled-quantity-review-20261210 ahead3/behind0，僅三測試/CI檔；research/2a-showcase-acceptance-20261202 ahead4/behind0，僅D161四檔未部署。重新查原六組Actions與八job均success，未重跑；D168新15項契約已PASS。D129 24項為PostgreSQL人工核定契約，D130另為瀏覽器測試。未連主機核對今日運行SHA/DB，不宣稱新live回歸。
- 新增docs/2A_INDUSTRY_REVIEW_2026-12-15.md，commit221f193706b60c3b3577eda5dbdd2786e67aa558，整理現有量價/異常/字典指標及12/15三項待公司決策（工料物理量、歷史工程範圍與真實核定資料、異常及字典獨立真值）。D165既有比例本輪未獨立重讀原始標單，不作正式漏判率。無新程式修改、部署或DB變更，不降低門檻，E01暫緩/E02/E03 BLOCKED、#5 OPEN。
- 下一步僅會前授權主機唯讀健康/版本確認及使用合成標單預覽取消；不發布337或其他草稿、不碰9974。不擴功能，不在同一開發集反覆調參；若公司提供核定規則或新資料，再按具體缺陷啟動最小修正。

## 2026-12-10 — D172 字典改善成果及剩餘阻塞收斂

- 實讀正式5d7e61d SafeMaterialDictionary.Decide/ReviewPendingCoreIdentity/SuggestForReview及D124/D125/D127/D130交接。既有D124授權C#凍結10206列重播Original/R01/R02/D122為19/94/139/144；暫定158 P身份12.03→59.49→87.97→91.14%，增加79.11百分點；50結構P 14→50，226核心詞19→144。144全部IdentityOnly，非Auto、非核定用量、非獨立盲標。剩14 P非新確認錯配，54N/14U零候選不能當獨立precision。
- 正式已接入唯讀候選及逐筆人工確認；D127合成161列API 20預期/20候選/0額外/全Pending，D130隔離24項人工核定契約PASS。此次未重跑私有資料；不把D124候選率視為正式產品Auto率。現行完整工項規格、唯一材料、單位及正量守門保留。沒有新獨立真值支持放寬字典或繼續同集加regex，E01暫緩；不新增功能。下一步對正式固定版本做收尾回歸與12/15待公司確認清單（量價口徑、可信歷史資料、獨立標註），不改門檻。正式DB/9973/9974未操作，#5 OPEN。

## 2026-12-10 — D171 異常判定既有壓力測試情境診斷

- 重新讀取正式5d7e61d tests/D079EvidenceStress/{README.md,results.json}，JS實際聚合原混淆矩陣（每方法2520控制/20160注入、840情境重複非獨立）；A/B/C/D/E Precision 92.55/97.13/93.15/96.38/96.64%，Recall 85.40/64.56/79.96/50.41/81.20%，FPR 55/15.28/47.06/15.16/22.62%，coverage 100/100/85.71/52.38/100%。D已判定正常控制FPR28.94%，未判定正常控制1200/2520，不可稱15.16%是實際決策誤報率。B較A減少1001次FP但少檢出4200次注入；E減少816次FP但少檢出846次注入。
- 新增既有結果情境聚合診斷：C/E在current情境Precision99.61/Recall96.63/FPR3.06/coverage100%，approved_revision_current FPR8.89%，undetected_stale FPR89.44%，C scope_mismatch FPR100%。此為事後分層描述，非新模型、獨立驗收或真實情境發生率；不可只挑current宣布達標。A approved_revision_current FPR70.28%，顯示合理變更在合成假設中也會被歷史區間標紅。
- 決策：無證據支持替換正式算法或再對已見集調門檻；保留現行紅燈作偏離歷史參考的人工複核提示，不宣稱弊端或客觀錯誤。下一專項檢查既有字典對應具體漏配/錯配及可用改善證據，不擴功能。未修改產品/DB/9973/9974、未跑新C#實驗；E02/E03 BLOCKED、#5 OPEN。

## 2026-12-10 — D170 價格低估量化口徑敏感度診斷

- 實讀正式5d7e61d MajorCategoryPriceRangeService：按非ignored且同有效工程大項之完整計價列加總、除總樓地板坪數、相似度排序TopK、相似度及時間權重分位數；不依材料量映射，故合列材料量排除不是價格低估直接原因。main合成生成器UNIT_PRICE_BAND為共用單位價格帶、RC示意核心65kg/m²及0.34m³/m²，非經核定實際成交價模型。
- 沿用D153兩案既有私有數值，本輪JS重新計算（未重開原Excel、未重呼API）：原比較額高於現有上界42.52%/98.04%；即使採上界作估算仍低於原比較額29.84%/49.50%。僅排D145已辨識土方金額後，中位數誤差45.10%/56.47%，MAPE50.78%，相較原51.77%僅改善0.99百分點。這是固定結果敏感度診斷，非同口徑真值或新模型驗收；不能證明其他範圍差異、價格來源或年代等個別根因。不公開原值、密度或名稱。
- 決策：不調TopK、分位數、權重或兩案倍率；僅調區間無法解決目前落差。正式E02仍缺至少5有效可核定同口徑真實參考及獨立真值。12/15前保留證據、將此方向列為資料阻塞；下一步查既有異常校準結果與判定語意是否可在不調參下改善既有呈現（先驗證，不擴功能）。未改產品、DB、9973/9974、門檻；#5 OPEN。

## D169 — D168 基準測試通過，保留工料合列現行規則

- 固定7abd0ad7db2c356797ac617949e6ab8e05bbf7e4之Actions run48548061946/job149157386503 completed/success。現況15項契約通過，非新規則或精度驗收。未有公司核定合列物理量及避免重複計量的證據；不單方面放寬自動/人工及歷史發布規則，將本專項列為待公司確認，避免在12/15前反覆修改。正式5d7e61d不變。
- 下一優先：既有D153價格低估的口徑診斷，沿用已固定兩案及既有實驗結果，不新增功能或依兩案調參；若無同口徑真值則明示阻塞。無產品碼/DB/部署變更；#5 OPEN。

## 2026-12-10 — D168 隔離工料合列基準契約

- 由正式5d7e61d建立fix/2a-bundled-quantity-review-20261210，不混入D161。新增WorkbookParserTests/BundledQuantityBaseline.cs及Program.cs專用入口、.github/workflows/d168-bundled-quantity-baseline.yml，固定commit7abd0ad7db2c356797ac617949e6ab8e05bbf7e4；15項預期斷言覆蓋兩合列目前無自動及人工材料選項、三純服務拒絕、兩純材料與零量。這是現況契約，非修正後驗收。CI結果尚未確認。
- D166/D167實讀正式FinalBidService/MaterialMappingService/AnalysisCaseService/TwoAPreprocessService：目標決策存在SourceEvidenceJson，前處理仍拒絕Excluded，歷史Manual不代表物理量核定；若將來允許合列，需同時綁定材料類別/單位/數量/人工確認、阻擋舊Manual及Auto自動納入、保留價格。未取得公司合列可核定口徑，暫不修改產品規則。下一步查專項CI實際結果，確認是否能沿用既有人工流程而不擴功能；無確認則維持保守規則，轉價格口徑診斷。DB/9973/9974不動、#5 OPEN。

## 2026-12-10 — D165 合併料工數量口徑實際私有文件核查

- 實讀正式5d7e61d TwoAScopePolicy、TargetQuantityReview、TenderImportInspectionService、SafeMaterialDictionary、MaterialMappingService、FinalBidService：明示合併料工目前不僅阻擋Auto，目標人工Options僅Exclude，歷史IsInTwoAHistoryScope亦拒絕，即使人工對應亦不會進量歷史；價格不依此數量資格。D148原本防止未核定混合明細自動流入的安全意圖正確，但無法表達已確認的物理量。
- 本輪本機openpyxl實際重開私有ZIP內D145兩份xlsx，指定結構章節21/34列，讀到名稱、原單位與數量：混凝土7列中6列明示合併、鋼筋5列中4列明示合併，現行regex均命中；各項候選量合計中被合併規則排除比例約98.20%混凝土、88.18%鋼筋（跨兩案僅加總診斷，非獨立精度/正式API輸出，未核對重複或完整物理量資格）。來源名稱/單筆量價不公開。不得以未排除候選直接視為實際核定用量。
- 決策：保留預設排除、自動對應及歷史發布安全規則，不直接刪regex或將候選補回正式資料。下一個必要驗證是確認公司對工料合列物理量的核定口徑，若允許才修正既有人工核定路徑（目標與歷史一致、純工資/配件/重複量仍拒絕、單位與量價不變、無字典自動學習），先用隔離契約測試，避免新增功能或改DB。尚未改產品碼、未跑C#、未更改準確率/門檻，正式5d7e61d/9973/337/9974不動，#5 OPEN。兩案證據只支持排除影響大，不足以認定所有合併量真實有效。

## 2026-12-10 — D164 12/15產學前既有功能及指標改善盤點（不擴功能）

- 使用者確認畢專展示已結束，12/15前只檢查既有功能缺陷及是否值得優化數字，不新增功能。實讀main交接/README/FINAL_RELEASE/EXPERIMENT_TRACKER，正式展示基準仍5d7e61d（依D159輸出，未重查主機）；GitHub compare研究HEAD相對正式ahead4/behind0，僅D161四檔預覽修改，未部署。無新部署/DB操作/模型實驗。
- 實讀正式MajorCategoryPriceRangeService：TopK、ESS僅診斷、最低樣本門檻後P分位直接紅綠；D067受控平均MAPE11.85%與普通密度11.91%無穩定優勢，D079既有替代法皆未達90/90/5，不能事後放寬界限或把灰燈算正常。真實兩案51.77%優先核對同口徑資料，不用兩案校正；無獨立真值則不重跑同族調參。
- 實讀正式TwoAScopePolicy、TenderImportInspectionService、TenderRowClassification、MaterialMappingService及TargetQuantityReview：合併料工明示詞被排除自動量，MaterialMappingService人工量核定亦有ExcludesMaterialQuantity拒絕條件，需優先查核是否與公司可確認實際物理量的工料合列規則相符，以及目標預檢與歷史核定是否同口徑；純工資/重複量不可進歷史，價格仍保留。此為待驗決策非已證實bug，不直接放寬規則。
- 12/15前優先一個專項：以既有核定流程和私有標單查量價口徑/合併料工，必要才修正並回歸；其次核對真實價格比較口徑，再依獨立證據決定是否重啟異常校準；字典只查具體錯配或漏配，不追Auto數字而放寬安全閘門。原門檻維持，#5 OPEN、E02/E03 BLOCKED；正式展示版凍結，9974不碰。不保證五天達標。

## 2026-12-04 — D163 使用者確認全部UI驗收成功，正式展示版本封存

- 使用者明確回覆「驗收都成功了 可以繼續」。D162兩截圖及本輪使用者確認作為人工驗收證據；六項UI清單完成，最右欄及取消操作依使用者確認，非助手獨立重播。正式5d7e61ddf642c4f305c2cfd1cc071da5113fc16b維持不變，重新查六組GitHub Actions均SUCCESS；D158/D159主機stage/cutover實際PASS，337/336/5/ReadyForEstimation一致。
- 新增docs/2A_FINAL_RELEASE_2026-12-04.md（commit346133bb6180c950cf0828b109a0226dc659c6cc），集中固定版本、驗收證據、研究限制及維護邊界。本輪無新程式修改、部署、DB/337/9974操作；D161未部署。回滾未觸發、MTU暫時設定非網路根因永久修復。以固定SHA交付，不直接以main或共享分支替代。
- 依使用者停止擴張要求，展示版功能及部署驗收結束，後續僅具體故障或新授權需求才開發。E02/E03正式獨立精度仍BLOCKED、#5 OPEN；D067受控三項MAPE平均11.85%，D153條件式真實價格51.77%，異常Recall/FPR未達門檻。不可將UI PASS當真實研究達標。

## 2026-12-04 — D162 使用者實際恢復上傳，停止額外修正

- 正式5d7e61d：使用者提供瀏覽器ERR_CONNECTION_RESET、nginx多次preview POST 400空body，後端CPU0.01%/195.1MiB（事後快照）；主機本地CSV preview HTTP200/0.402487s；Windows同xlsx curl reset/19.481567s，SCP及限速SCP均reset、主機收到0 bytes，不能用空檔400判定xlsx解析失敗。Windows DF ping1472 payload全失、1400/1300/1000全成功；實際路由Wi-Fi 2 ifIndex12 MTU1500，以ActiveStore改1400後使用者貼兩處預覽成功截圖並確認好了。強烈支持路徑MTU/傳輸問題，未確認網路設備根因或永久修復。
- 截圖決標及新增版本預覽皆載入161候選、34注意，橫縱捲軸可見；第二張鋼筋48300kg/混凝土392m3（測試標單候選非正式真值），未捲至最右端或人工取消實證。D134自動化契約仍PASS。正式版本維持5d7e61d、9973；D161額外效能修正ea310f3不部署（Docker smoke SUCCESS、E01 identity contract FAILURE R02 case31，專項未驗），不為此擴張研究。Windows ActiveStore臨時設定，重開機後需重查；如需長期解決由網管排查。DB/337草稿/9974不變。正式E02/E03 BLOCKED，#5 OPEN。使用者未要求其他修改，停止本輪開發。

## 2026-12-04 — D161 正式UI預覽等待超過一分鐘，窄幅效能/逾時修正待驗

- 使用者目視決標頁選擇xlsx後持續「正在預覽工作表」超過一分鐘；未取得Network timing、主機log或該檔位元組，根因未證實。實讀5d7e61d：TenderImportController preview逐表重複buffer.ToArray及XLWorkbook開啟（N+1次），前端WorkbookSheetPicker無timeout。
- 研究分支79a732c將原ParseWorkbook抽出，新增PreviewSheets單次開啟、逐表原250000格及錯誤隔離保留、逐列取消檢查；50d3683 controller改呼叫新方法，回應shape不變；9baa2c2 picker使用AbortController，45秒顯示明確錯誤、換檔/離頁取消；ea310f3050de0d47be04572188f45a11d648bb76新增原預覽同名/順序/筆數/樣本、超限隔離、取消測試。未變更正式解析規則、價格/量估算、DB schema；未重新部署。XLWorkbook載入與舊格式轉換本身仍非可中斷，45秒僅前端界限非後端SLA。新CI尚未驗收，不能宣稱卡住已修復。
- 下一步取ea310f3 CI實際結果及使用者Network/容器狀態；僅在通過後做窄幅stage與更新，重試同一檔確認速度。正式仍5d7e61d，337草稿/9974不動，E02/E03 BLOCKED、#5 OPEN，不增加其他功能。

## 2026-12-04 — D160 正式9973切換實際PASS，待使用者UI驗收

- 使用者貼回學校Linux主機D159實際輸出：BASELINE/CANDIDATE均337案、336有效結構價參考/最低5/ReadyForEstimation；兩容器啟動1.3/1.4s、Docker split routing and request guards PASS、D159 CUTOVER PASS 5d7e61ddf642c4f305c2cfd1cc071da5113fc16b。正式版本由a73d6ff更新至5d7e61d，舊compose及images保留，回滾未觸發。無migration/seed/業務資料寫入操作，9974未操作。證據為使用者實際輸出，非自行SSH或完整DB逐表稽核。
- 下一步僅使用者目視驗收既有標單預覽（決標頁及待偵錯新增版本modal，右側末欄、橫向捲動、1024/1366視窗、取消不寫入）；非必要不再修改。勿發布337草稿以做UI測試。預覽尚未由使用者驗收，不能宣布所有需求已完成。D067受控估算達階段目標，D153真實目標條件式MAPE51.77%、異常門檻未達，正式E02/E03 BLOCKED、#5 OPEN；部署PASS不等於準確率PASS。依D156停止擴張，不再開新研究。

## 2026-12-04 — D159 主機stage實際PASS，準備最後切換

- 使用者貼回D158主機實際輸出：5d7e61d兩images建置7.6s、routing/request guards PASS、337案/336可用/最低5/ReadyForEstimation、stage清除及D158 STAGE PASS，正式舊images不變。釘候選目錄由主機輸出取得。非新精度驗收。
- main新增scripts/cutover_2a_final_20261204.sh，commit8e11c89e8a278a01a47e38e5983bcc36308448a4。重用已stage images不重建/拉取、核對兩舊images與四個本機images及舊compose存在、沿用既有public host/連線不輸出憑證；僅2a-split 9973切換、routing smoke、337/336等readiness前後比較、後端無port mapping。失敗trap使用原compose/舊images回滾並查smoke及baseline。請使用者暫停操作後執行，回滾分支尚未實際觸發驗證，正式切換尚未執行；不執行migration/seed/業務資料寫入、不碰9974。下一步取得D159 CUTOVER PASS或失敗實際輸出，再由使用者驗收預覽UI。E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D158 固定最後候選與部署前唯讀stage

- 實際GitHub compare 正式a73d6ff→候選5d7e61ddf642c4f305c2cfd1cc071da5113fc16b ahead41/behind0、23檔，無migration/schema/Program.cs/compose變更。產品差異8檔：WorkbookSheetPicker.vue、AnalysisCaseDetailView.vue、FinalBidView.vue、EstimationController.cs、FinalBidQueryService.cs、MaterialMappingService.cs、SafeMaterialDictionary.cs、TwoAScopePolicy.cs；其餘測試/腳本/CI。實讀候選picker overflow:auto、scrollbar-gutter:auto及末欄wrap，包含已驗證D134修正。重新查六組Actions全SUCCESS（47324540705/735/720/662/698/676），未另重跑。
- main新增 scripts/stage_2a_final_20261204.sh，commit0284f2f3b9bebc975375dbe221938487dd87ad85。釘5d7e61d、核對目前兩a73d6ff images與compose project、沿用連線與public host不印憑證、19973 loopback獨立stage、既有routing smoke、backend無port mapping、projects/readiness前後相等及正式image未改；stage結束移除容器保留候選images/目錄。不含migration、seed、正式cutover或9974操作。共享DB僅既有啟動與唯讀探測，勿在stage做寫入。尚未在主機執行，不能宣稱stage PASS。下一步取得實際stage輸出，再安排回滾可用性/正式切換及使用者目視預覽。E02/E03 BLOCKED、#5 OPEN，不再新增研究。

## 2026-12-04 — D157 既有凍結結果再彙總及停止模型擴張

- 實讀main docs/2A_SHOWCASE_EVIDENCE_2026-12-03.md及研究tests/D067TraceableAccuracy/README.md、tests/D079EvidenceStress/{README.md,results.json}。D067同樣本現行三scope平均MAPE11.85%、普通中位數11.91%，差0.06百分點（四捨五入）；配對區間皆跨0，受控15%達標不代表真實E02達標。保留現行模型，不再同族調參。
- 本輪JS實際重新加總D079既有JSON三scope混淆矩陣（每方法2520控制/20160注入，重複觀測非獨立案）：A歷史近似 Precision92.55 Recall85.40 FPR55.00 coverage100；B校準歷史97.13/64.56/15.28/100；C直接計畫93.15/79.96/47.06/85.71；D證據閘門96.38/50.41/15.16/52.38；E混合96.64/81.20/22.62/100。FPR分母含未判定控制、Recall分母含未判定陽性；C/D不可用低FPR掩蓋灰燈，15組逐scope門檻均FAIL。既有JS代理而非新C#或真實盲測；不採新方法、不更動門檻。D153兩案條件式真實價格MAPE51.77%，獨立真值仍不足。正式E02/E03 BLOCKED，#5 OPEN。
- 依D156停止新生成器、模型搜索及新功能。下一步只整合已驗證預覽UI修正及其他必要既有修正，固定候選、核對相容migration與部署前回歸；正式DB/9973/337/9974不變。本輪只再統計與交接，沒有新模型實驗或部署。

## 2026-12-04 — D156 使用者明確收斂範疇與保留既有預覽UI修正

- 使用者要求停止擴張專案，僅處理既有鋼筋/混凝土數量、結構體工程價格的估算與異常準確率，以及先前已要求的標單預覽UI修正。停止D154/D155擴充完整構件、基礎/地下室生成器、新工項、字典新增規則及非必要介面；不重建336案、不事後校正兩案、不降低門檻、不碰圖面。
- D154靜態稽核main tools/graduation-synthetic/generate_full_project_dataset.py及prepare_training_seed.py、GraduationSeed/Program.cs：共用單位價格帶、示意數量及工項隨機係數、植入數量異常保留BOQ金額；不能推斷低估唯一根因。D155實讀研究tests/TraceableRcBoq/{README.md,sources.json,generate.py}：既有96情境僅局部RC地上柱梁版、公開預算代理、history_eligible=false，不適合作完整結構體價格基準；不再擴展此原型。兩輪未改產品、未新跑生成。
- UI保留D134/D133已驗收修正：研究8d47dc0，CI47299130581/job144925953011實際PASS，決標1366、版本modal1366/1024末欄不截斷、body無溢出、取消不新增版本；後續5d7e61d六CI亦SUCCESS。正式a73d6ff尚未套用，使用者未做最終目視驗收；其他具體預覽需求未取得完整清單，不假定完成。最終部署候選須保留WorkbookSheetPicker.vue修正與既有契約，不重做已PASS測試，除非受影響。
- 下一主要實驗：先以既有凍結D067參考/測試資料及現有估算與異常方法做同樣本比較，不能更動測試集或用兩真實案調參；如無足夠獨立真值，量化限制後停止該方向而不是擴張範疇。E02/E03 BLOCKED、#5 OPEN，正式DB/9973/337/9974不變。本輪僅交接與範疇決策，無新精度實驗。

## 2026-12-04 — D153 正式服務兩真實目標價格條件式診斷（未達研究目標，非正式E02）

- 使用者授權Linux主機實際GET readiness：336/336可用、最低5；POST /api/major-category-price/range 初始403，正式a73d6ff Program.cs要求X-2A-Request:1；補現有前端標頭後兩案成功。使用2026-12-04估算日期、UseCloseDate=false、無ObservedAmount、沿現行TopK，非歷史回溯。兩案各210候選、8參考，ESS 6.57/6.09；參考名稱均明示SYNTHETIC。重新唯讀核對私有清冊兩案城市/結構/面積/基地/樓層與送出值一致，住宅大類合併透天及集合住宅；原章節小計為比較值而非已核定同口徑真值。
- 以原章節總額計算實際API中位數，兩案均低估，有號誤差-47.0744%/-56.4654%，MAPE51.7699%，區間涵蓋0/2。較D150兩案互留密度診斷22.1209%高，但參考集不同不可作同集算法優劣比較。結果顯示條件式合成參考對真實目標的價格落差；不能直接歸因於演算法，先核對合成價格來源及章節範圍、時間與住宅子類型，不用兩案事後校正倍率。原值/名稱不公開。
- 未改程式/正式DB/部署/圖面；正式獨立E02/E03仍BLOCKED，#5 OPEN。下一步優先核查合成價格生成與結構體章節對照，不調模型參數直到辨別資料偏差。證據為使用者貼回HTTP結果及本機原表核對，未自行SSH。

## 2026-12-04 — D150 E02 私有兩案交叉密度診斷（非正式驗收）

- D149固定5d7e61d六組CI均SUCCESS，47324540735/job145012199479實際17 checks PASS；有/無完整別名均兩混合列Pending quantity=False、結構價格348000合成值不變、Draft無active歷史；人工核定/發布及既有Approved影響未驗。收束此候選旁路專項。
- D150本機實際openpyxl重讀兩份住宅RC明細21/34列及清冊面積，兩案原複價加總等於章節小計。以Python做互相留一案的簡單價格密度診斷：預測=另一案原章節金額/另一案總樓地板面積×目標面積，兩案有號百分誤差+24.5384%/-19.7035%，MAPE22.1209%；依D145僅排明示土方兩列後重算兩案，+29.1773%/-22.5870%，MAPE25.8822%。不公開原價格或面積/案名；此為非時間回溯、每次僅1參考、兩案樓層/地下及其他範圍不同的診斷，非實際C#模型、非正式E02、不可據此選模型或宣布目標失敗/達標。移除土方未改善此簡單診斷，不能推論普遍因果。
- 正式E02仍缺至少5有效歷史參考及獨立同口徑真值/可信首次可用日期；目前不以合成336替代真實驗收。下一步優先取得足夠核定參考或在授權環境執行明確標示合成參考的條件式C#診斷；本機無dotnet，未改模型/門檻/產品/正式a73d6ff/DB/337草稿/圖面，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D148 完整字典旁路實證及窄幅守門修正（待回歸）

- D147固定4e00643，CI47320446422/job144998270476實際FAIL：無別名兩列Pending quantity=False；有完整別名兩列Auto quantity=True；兩組原結構價格348000元保留、Draft無active歷史。47320446356 Docker smoke SUCCESS。確認候選旁路，不宣稱已實際錯誤發布或污染正式DB。
- 實讀FinalBidService/FinalBidQueryService/ProjectManagementService/MaterialMappingService：共用TwoAScopePolicy.ExcludesMaterialQuantity，Auto另重查Decide。研究commit f12402cee5e56409a99c2b9320bd0c37d31d9e2e 僅擴充TwoAScopePolicy.cs既有明示供料施工規則，加入混凝土及/與壓送搗築、鋼筋及/與綁紮兩種通用表述，沿既有否定/分開計價例外；不改價格、不全面匹配施工詞。此為沿既有排除政策的保守修正，不等於物理量必然無效；人工核定/發布與舊Approved歷史影響仍待驗。
- commit 5d7e61ddf642c4f305c2cfd1cc071da5113fc16b 在E04BrowserFixture加入正例、否定、分開計價、純材料、單獨工資6項守門回歸，觸發D147及其他既有CI；未確認新CI結果，不宣稱修正已驗收。下一步看實際log，確認2組量價與原有回歸，必要時補發布測試；E02/E03 BLOCKED、#5 OPEN。未動正式a73d6ff/DB/337草稿/圖面，無Migration。

## 2026-12-04 — D147 施工混合工項字典旁路隔離驗證（執行待驗）

- D146實讀SafeMaterialDictionary及E04PrivateReplay，後者僅逐表parser不驗量價歷史。D147研究commit091ef355a3633144f31bfce8bbb95e36d3765bc7新增tests/E04BrowserFixture/Program.cs選用D147_BUNDLED_SCOPE_FIXTURE，以通用施工混合命名及合成數值重建兩組Excel Draft，實際Import/GetMappingItems；第一組無對應完整別名，第二組預置舊版完整工項規格別名。要求兩組均保留四列348000元、兩混合列未確認不得 contributesQuantityHistory，無active draft history。僅測試，不修改產品。未測人工核定/Publish及真實兩案C#。
- commit 4e00643e7688b2ee937768a04cc5eeb140796a69新增.github/workflows/d147-bundled-scope.yml，Ubuntu24.04/.NET10/隔離PostgreSQL16，無私有資料或正式憑證；待核實實際CI結果，若失敗定位（預期舊別名可能繞過守門，不預先宣稱bug）。不改量價規則或門檻直到取得證據。
- 下一步收束同一專項，真實兩案同口徑及日期仍不足，E02/E03 BLOCKED、#5 OPEN，正式a73d6ff、DB、337草稿、圖面不動。

## 2026-12-04 — D145 私有名稱正規化及兩案量價口徑診斷（PARTIAL）

- 本機重讀2A_Real_Bids.zip及建案條件清冊，CRC PASS；沿D144 NFKC/去非字詞及三案名欄、至少4字、前60列40欄，加台/臺正規化，13檔中8唯一清冊ID候選（61.54%，原6/13 46.15%），5未匹配；未核定版本身份，不是材料Auto率。
- 兩已匹配住宅RC之21/34明細實讀：以原複價保存原章節總額，A排明示開挖回填運棄及外購土回填2列後價格降3.591149%，B無此兩類列不變；乘積差>1元1/0。僅條件式比較，其他範圍如地下層、模板/鷹架仍異，不能宣稱已同口徑。材料7混凝土/5鋼筋名稱候選，明示供料且無施工文字混凝土0/1、鋼筋1/0，其餘具壓送搗築或綁紮文字；合併量僅候選、非核定完整真值。實讀研究TwoAScopePolicy.cs：大項按來源/override正規化；BundledServices regex未明列『預拌混凝土及壓送搗築』『鋼筋及綁紮』字串，不得假定已由該方法排除，其他字典/候選閘門尚未逐案C#驗證。
- 下一步優先私有C#實際量價分類與兩案條件式估算資格核對（參考集現有合成336、範圍/日期/獨立真值限制須明示），不可把兩案或合成參考比較當正式E02。未公開私有名稱、原始值/hash，未執行新C#模型/改產品/正式a73d6ff/DB/337草稿/圖面；E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D144 住宅RC兩案結構章節真值候選核對（PARTIAL）

- 本機重讀原ZIP及22案清冊，沿D143同掃描範圍加入清冊資料夾案名與公開案名（正規化後至少4字）仍6檔唯一匹配、7檔未匹配。另人工見一未匹配xlsx的台/臺異體工程名稱與商業候選相符，但尚未核定身份；另一業主預算表不同工程名稱，不因業主相似合併。
- 實讀兩已匹配且特徵完整住宅RC的詳細表與總表：結構章節各21及34明細列，原複價逐列加總、章節小計及總表三方2/2完全一致（差0元），不重複加總總表。各有4/3混凝土供料或含施工候選及2/3鋼筋供料或含施工候選；複合工項依現行政策不可自動納入材料歷史量，候選量不等於核定完整用量。兩案結構章節範圍不同（其中一案含土方，另一案開挖另章；地下範圍亦異），價格不是已確認同口徑獨立真值；製表日期不作結案日。不公開私有金額、案名、原始列或hash。
- 下一步有限核對台/臺等異體名稱與範圍差異；優先以兩案做非時間回溯、同口徑條件式診斷的資格核對，若不足則保持BLOCKED，不以2案宣稱正式精度。未執行C#預測、無產品/正式a73d6ff/DB/337草稿/圖面修改，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D143 建案條件復原與直接工程名稱關聯（PARTIAL）

- 本機實讀使用者新上傳兩xlsx及原2A_Real_Bids.zip，CRC PASS。建案.xlsx五表，首表明示純虛構/純模擬非商業定案，另含測試核對答案，不作真實歷史。最終標單建案條件查核(1).xlsx一表23列含表頭、13欄，22案18基本條件完整、4缺欄；建照年非結案或首次可用日。未外部核實清冊來源。
- 實際OpenXML/FreeXL掃13檔53表前60列40欄，以NFKC及移除非字詞字元比對完整工程名稱包含關係，6檔各命中唯一清冊ID、7檔未命中；6中4基本完整（2住宅RC、2混構造）、2缺欄。未命中不等於無關，未核定版本/最終表/章節或真值。不公開名稱、私有明細或hash。
- 下一步有限核對剩餘7檔名稱變體/分棟版本與量價範圍，保留未知；無新獨立量價/可信日期，E02/E03仍BLOCKED，未執行C#或新估算，正式a73d6ff、DB、337草稿、圖面不動，#5 OPEN。

## 2026-12-04 — D142 私有量價明細嚴格初篩（PARTIAL）

- 實際重讀當前2A_Real_Bids.zip，CRC PASS，OpenXML data_only/FreeXL共53表；採嚴格同列唯一五欄名稱（工項/單位/量/單價/複價），26組表頭，4檔8表取得1090正量價額候選列，893列乘積差≤1元（81.93%），197列超差待查，非解析準確率；小計/合計等名稱排除，未核定章節、雙欄或公式快取，不改原額。掃描上限20000列100欄，本次讀取器未標示超列；與D141較寬標籤初篩不可直接比較。跨檔正量價額五元組集合重疊，至少10筆且交集/較小集合≥50%者0組；不代表獨立工程，未涵蓋無匹配表頭檔案或版本變價。未輸出私有列/名稱/量價。
- 仍未收到建案.xlsx及最終標單建案條件查核.xlsx，無工程特徵/完整真值/可信日期，E02/E03 BLOCKED。下一步先取得兩表及核對章節、197超差候選與版本；不把嚴格初篩當全資料或精度。無新C#模型執行、產品/正式a73d6ff/DB/337草稿/圖面不動，#5 OPEN。

## 2026-12-04 — D141 真實標單部分復原及工作表初篩（PARTIAL）

- 使用者重新上傳2A_Real_Bids.zip，實際ZIP CRC PASS、13份Excel（7 XLSX/6 XLS），13 SHA256各異；同大小兩XLS非逐bytes重複，工程身份/版本仍待核。私有資料不提交GitHub或公開CI。
- 本機唯讀OpenXML讀取/FreeXL初篩13檔53工作表，36表至少一列同時含工項名稱/數量/單位/單價/複價類標籤，0檔讀取異常；掃描上限20000列100欄，1表超限，0指定結案/完工/竣工/決標/驗收/結算日期標籤列命中（不證明無日期、不檢圖片、不重算公式）。標籤候選非已核定最終表或真值，FreeXL越界回傳空值。此輪未取得建案.xlsx與最終標單建案條件查核.xlsx，不能核對工程特徵及獨立量價。
- 下一步接收兩份既有建案條件Excel、核對版本群組及最終章節/數量/價格口徑；保留D072/D033正式入場條件，不以13檔當13獨立工程，不造日期，不重跑同族合成調參。本輪無新模型或C#執行、無產品/正式a73d6ff/DB/337草稿/圖面修改，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D140 私有來源復原路徑確認（BLOCKED）

- 重查歷史對話，D076/D077確有私有下載交付紀錄，原標單檔名標單(2).zip。AI-Lab-PC1曾實證/home/grpe/2A_E01_R04_private_replay.zip及/home/grpe/2a-research/e01-r04/frozen_input.json存在，但兩者為E01身份候選研究資料，不可直接作E02獨立真值。無D076/D077已上傳主機證據。當前容器/mnt/data實際空、無dotnet；無SSH能力。
- 下一步由使用者在Windows下載目錄或AI-Lab-PC1家目錄做唯讀檔名搜尋，找回D076/D077或原始ZIP及補充建案條件Excel；只提供路徑/大小或重新附私有檔案，不上傳GitHub/公開CI、不輸出私有明細。不再重複查無新證據的庫或調同族合成模型。D072入場規則及D033門檻不變。
- 本輪未執行新估算或異常實驗，無產品、正式a73d6ff、DB、337草稿或圖面修改；E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D139 私有核定清冊定位及E02入場阻塞

- 已讀main最新D138，歷史對話定位D076_工程端最小核定清冊_私有.xlsx及D077_建案條件與標單關聯_私有.zip，原為對話私有交付，無已上傳主機證據。當前Project/Library以代號及完整檔名搜尋未取得匹配檔案，工作容器/mnt/data無原始bytes及dotnet。不可據摘要重建個別量價或聲稱新回測。
- 下一步取得既有兩份清冊原檔（若仍在使用者下載目錄，直接重新附上，不要求重新整理26原標單）；按D072/D033逐工程群組核對最終sheet/完整範圍/可信結案及可用日/獨立真值。正式E02各scope MAPE≤20%基本/≤15%進階並比較公平歷史密度中位數，最低5合格參考、同案版本排除；缺日期僅另列非時間回溯診斷，不冒充真實盲測。不改門檻或模型。
- 本輪無新準確率實驗、產品/正式a73d6ff/DB/337草稿/圖面均未改，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D138 同筆併發稽核PASS及準確率研究收束

- 固定383b798，CI47303209456/job144939646842 SUCCESS，實際log [200,409]、逐列原量價不變、D137 AUDIT PASS: one mapping audit for two concurrent requests；47303209398 workbook/metric-unit/smoke均SUCCESS。結束同筆核心核定專項，發布交錯及跨列字典競態仍未驗，不宣稱全面併發安全。
- 重核D033/D067/D072/D073–077/D078–079及REAL_DATA_ACCEPTANCE_PROTOCOL_D072：336皆合成；26真實Excel/129sheet曾私有稽核，補充22案條件中18完整、10現行分類，10有價章節中6具分類/欄位候選（含預算/間接），未核定完整真值及可信可用日期，不能計正式MAPE。D067實際C# 24train/24test MAPE混凝土12.07/鋼筋13.21/指定結構價10.26%，基準12.17/13.20/10.37%，配對區間跨0；FPR50/54.17/50%，Recall85.42/86.46/84.90%。D079仍未達90/90/5。不得把已見合成或原標單校準群當獨立盲測。
- 技術決策：保留E02 20%基本/15%進階、共同樣本優於基準；E03 Precision/Recall≥90%、FPR≤5%。不重跑同族調參；下一步核對D076/D077私有清冊可讀性及已知日期/口徑證據，先完成可核定群組，缺日期可另列非時間回溯診斷但不得冒充正式回測。獨立新真值不足仍BLOCKED；本輪無新模型執行或產品修改。正式a73d6ff、DB、337草稿、圖面不動，#5 OPEN。

## 2026-12-04 — D137 同筆併發修正PASS及稽核專項

- 固定748b857，CI47302427956/job144937041848 SUCCESS，實際log D130原瀏覽器契約PASS、D135 concurrent same-row HTTP statuses [200,409]、D135 CONCURRENT HTTP PASS（原量價逐列不變）。47302428151/job144937042547實際24 checks PASS；47302428046及47302428494三job均SUCCESS，共6 jobs。
- 研究commit 383b798f278603a7787952c81139f442fc055795 擴充frontend/tests/d130-core-review-browser.mjs，使用psql明確連CI本機e04_http_fixture隔離庫，依目標數字ID及UpdateMapping/FinalBidItem計數，要求未核定0筆、並行後恰1筆稽核。尚未取得新CI結果，psql可用性亦待驗。無產品碼變更。
- 下一步核對稽核CI；發布交錯及跨列字典競態未驗，不宣稱全面併發安全。避免無限擴張，收尾後優先E02/E03獨立真實準確率。正式a73d6ff、DB、337草稿、圖面不動，#5 OPEN。

## 2026-12-04 — D136 同筆併發雙200實證及資料列鎖修正

- D135 CI47300529628/job144930647392 FAILURE：實際log原D130暫存/取消/兩筆逐筆核定PASS，新增同筆兩獨立HTTP並行請求回[200,200]而非[200,409]，已重現競態；未到後續量價斷言，尚無重複稽核筆數證據。47300529623 workbook/metric-unit/smoke均SUCCESS。
- 研究commit 748b8573714bc99f35fb05d249a3c6d9ba9e99f4 僅修改崴正/Services/MaterialMappingService.cs，在原交易內、讀取明細之前，以參數化SELECT final_bid_item_id FROM final_bid_item WHERE final_bid_item_id = ... FOR UPDATE取得PostgreSQL資料列鎖。保持原候選重判/409、量價與字典守門；不新增欄位或migration。預期同筆核定序列化，尚無新版CI實測。未宣稱解決發布、其他寫入路徑或跨列字典競態。
- 下一步核對新版D130 HTTP 200/409及原契約，另查隔離稽核筆數和發布交錯；E02/E03獨立真實準確率仍BLOCKED。正式a73d6ff、DB、337草稿、圖面不動，#5 OPEN。

## 2026-12-04 — D135 介面專項PASS及同筆併發HTTP測試

- 固定8d47dc0，CI47299130581/job144925953011 SUCCESS，實際log決標1366末欄1282.5/可視1283，modal1366末欄1290.5/可視1291、body1316/1316，modal1024末欄948.5/可視949、body974/974，取消無新增版本；D133 WORKBOOK LAYOUT PASS。47299130477及47299130491共四job SUCCESS。
- 實讀MaterialMappingService.UpdateMaterialMapping一般BeginTransaction後讀取Pending、確認及SaveChanges，未見同列鎖或版本條件；存在併發競態風險，尚未實證。研究commit 24e7893e29535d808e1d8ef8366baac3bec7ba58 擴充frontend/tests/d130-core-review-browser.mjs，使用兩獨立HTTP request context對剩餘合成核心候選同時POST，要求200/409各一、第三筆Manual、候選清空及逐列量價不變；保留原瀏覽器測試。無產品碼變更。尚未取得新CI結果；非強制交易交錯、無稽核筆數及發布交錯保證。
- 下一步查D135 CI，若雙200或其他錯誤則定位並修正，另考慮確定性交錯與稽核核對。E02/E03獨立真實準確率仍BLOCKED，正式a73d6ff、DB、337草稿及圖面不動，#5 OPEN。

## 2026-12-04 — D134 預檢右欄捲動截斷修正

- D133 CI47297824647/job144921639433 FAILURE：Chromium 1366px，client949/scroll1740/scrollLeft776，末欄右界1282.5、可視右界1268，截斷14.5px；未進入modal測試。47297824484 workbook/metric-unit/smoke均SUCCESS。
- 研究commit 8d47dc041a75f7f8787572734d589bf15e746276 僅 frontend/src/components/WorkbookSheetPicker.vue 將 scrollbar-gutter: stable 改為 auto，保留表格寬度、雙軸捲動及原斷言。預留捲軸空間是待驗證根因。新CI47299130581/47299130477執行中、47299130491排隊，尚無新版PASS。
- 下一步核對新CI實際日誌（決標1366、modal1366/1024、取消不建版本），必要時修正；併發及E02/E03獨立真實準確率仍待驗。正式a73d6ff、DB、337草稿、圖面不動，#5 OPEN。無migration或部署。

## 2026-12-04 — D133 D130實際瀏覽器PASS及介面溢出專項

- 最新D132固定Ubuntu24.04 commit9add2d576e12d05151bf87a74b678e324e068e28及main交接已存在，未重複修改。CI47297457799/job144920414915 SUCCESS，47297457881 Docker smoke SUCCESS；D130合成草稿真實瀏覽器專項通過，逐筆確認及暫存帶入非批次DB寫入，併發仍未驗。
- 6178389e59122d70619cbedb6f2101b1ad1228a2新增frontend/tests/d133-workbook-layout.mjs：真實API預檢決標頁1366px、分析新版modal1366/1024px，檢查11欄/最右注意事項完整可水平捲到、scroller及dialog不超出視窗、modal body不水平溢出，取消不建立新版本。5b049269e045d1b942b8cf6c9b024a91627726c5新增.github/workflows/d133-workbook-layout.yml獨立Ubuntu24.04/Playwright1.56.1/合成PostgreSQL；CI47297824647及47297824484尚執行中，未取得layout結果。未變更產品碼。
- 下一步核對layout實際日誌、必要時修正；確認部署版本及回滾、併發限制，仍須真實估算/異常準確率獨立驗收。正式a73d6ff、DB、337草稿、圖面不動，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D132 固定瀏覽器CI作業系統

- f211014 CI47296957817/job144918753820 FAILURE；實際log合成匯入、五列及金額保留、兩同來源Pending鋼筋皆PASS，Playwright套件已安裝，但 runner Image ubuntu-26.04 不支援 playwright@1.56.1 Chromium；未開始瀏覽器斷言。47296957780 workbook/metric/smoke三job SUCCESS。
- 對照成功E04 job144905557604實際runner Image ubuntu-24.04，同Playwright 1.56.1。9add2d576e12d05151bf87a74b678e324e068e28僅修改.github/workflows/d130-core-review-browser.yml runs-on ubuntu-24.04，消除ubuntu-latest漂移；不改測試斷言或業務碼。新版結果未取得。
- 待D130瀏覽器結果及UI截斷修正專項；併發未驗，尚不可視為完整部署驗收。正式a73d6ff、DB、337草稿、圖面未改，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D131 D130瀏覽器測試環境缺件修正

- bc92cad CI47296358943/job144916770942 FAILURE，實際log D130 synthetic import、five source lines conserved price、two same-source pending steel rows皆PASS，ASP.NET health live；Node ERR_MODULE_NOT_FOUND Cannot find package playwright，尚未執行任何D130瀏覽器斷言。47296358807 workbook/metric-unit/smoke三job均SUCCESS。
- 查已成功E04 job144905557604的實際安裝命令，f2110149543c6ad4a9331df521e6246768424305修正.github/workflows/d130-core-review-browser.yml，在下載Chromium之前加入npm install --no-save --package-lock=false playwright@1.56.1。僅CI環境修正，不改產品依賴、業務碼或測試斷言；新版結果待核對。
- 下一步確認D130完整瀏覽器斷言及先前UI截斷修正專項；併發未驗證，不能宣稱部署驗收完成。正式a73d6ff、DB、337草稿、圖面未改，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D130 D129專項24項PASS，新增實際瀏覽器核定測試

- 71591f6 CI47294069627/job144909190950 SUCCESS；實際log D129 CORE REVIEW POSTGRES PASS:24 checks。含兩身份候選維持Pending、未確認/錯物理單位拒絕且資料未變、兩筆確認Manual保原量價且無字典學習、重複確認Conflict、兩筆工資排除、Draft無有效歷史、正式發布1000kg/100m3及完整348000元、Reopen後原五核准案不變。47294069382 workbook/metric/smoke全部SUCCESS。隔離合成資料服務級測試，非正式資料寫入、HTTP併發或獨立準確率。
- 研究f61f0ac tests/E04BrowserFixture/Program.cs新增D130_CORE_BROWSER_FIXTURE選用合成五列草稿（兩同來源同名規格鋼筋、不同數量，一混凝土、兩工資，總363000），fd9e2e2/446f461 frontend/tests/d130-core-review-browser.mjs新增真實瀏覽器契約：同頁兩筆帶入不寫DB、取消不寫、逐筆確認POST及剩餘候選保留、兩Manual/其餘候選不誤填、價格全保留。bc92cadee423ff3cd40ce92a59518b8641fca0e0新增.github/workflows/d130-core-review-browser.yml（獨立本機Postgres及實際ASP.NET/Vue）。尚待新CI結果，不宣稱批次核定或UI已驗收；同名不同量為合成測試用途，非證明實際工程沒有重複計量。
- 下一步讀D130專項CI，修正實際失敗後再考慮部署。併發及UI右側截斷修正專項仍待確認。正式a73d6ff/DB/337草稿/圖面未改，E02/E03 BLOCKED、#5 OPEN；不發布337。

## 2026-12-04 — D129 既有回歸PASS及核心核定隔離PostgreSQL契約

- 固定d7580a5，CI47292968848/job144905557650、47292968880三job及47292968839/job144905557604全部SUCCESS。實際live browser log確認五個合成建案20列匯入、Draft無量歷史、10筆人工對應與10筆工資排除、五案發布後各1000kg/100m3，正常/異常V1/V2量價、歷次Run及歷史頁HTTP/瀏覽器通過；為既有回歸，非D128新增確認及批次帶入的專項驗收。
- 研究commit db03221b16a4349e9442cafd29419d3afdc0bf36 擴充tests/E04BrowserFixture/Program.cs，僅D129_CORE_REVIEW_FIXTURE=1啟用，固定本機e04_http_fixture新建隔離DB，不使用正式連線。另建四列合成草稿（兩材料、兩工資）；測試唯讀候選、未確認拒絕、錯物理單位拒絕、拒絕不變更、確認Manual及原始量價保留、不學習字典、重複確認拒絕、排除工資數量保留價格、Draft無有效歷史、發布後1000kg/100m3與348000元、Reopen後回到原五核准建案。71591f61c576af48ec0a6c8a410ee3774a757566新增.github/workflows/d129-core-review-postgres.yml。尚未取得新專項執行結果；不是實際HTTP或D128批次帶入瀏覽器操作，併發亦待驗。
- 下一步確認D129 CI真實日誌，若失敗修正；再完成新功能HTTP及瀏覽器測試。正式a73d6ff/DB/337草稿/圖面不動，UI修正待部署，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D128 核心候選同來源帶入與逐筆明確核定

- 研究分支28399e4 MaterialMappingService.cs：現行Pending核心候選於服務重新判讀，要求confirmCoreQuantity=true，候選消失時拒絕確認請求；數量正值、單位相容及既有排除政策守門。此類人工核定不學習字典，稽核記錄coreQuantityConfirmed。一般非候選人工對應既有行為保留。e4bf4fb EstimationController.cs新增選填confirmCoreQuantity表單參數。未變更歷史發布策略；不宣稱解決併發或全部人工對應路徑。
- 3e969d5 FinalBidView.vue新增核心候選同頁同建案/來源檔/工作表/名稱/規格/單位/候選ID的暫存帶入，無規格等來源條件不足時只帶本筆，不覆蓋不同手動選擇；逐筆confirm後才POST。d7580a5修正單筆儲存refresh後保留同頁其他未變更候選選擇（檢查來源、名稱、規格、單位、量價及候選）。非批次寫入，尚未瀏覽器驗收。
- 固定d7580a57066c39117da6dbcbbea3b700d345b5ae，CI47292968848/47292968880/47292968839查詢均in_progress；尚無新實際核定/歷史發布證據。下一步核對CI並在獨立合成PostgreSQL測試未確認拒絕、確認後Manual、無字典學習、Draft無有效歷史、發布後量價資格、排除數量仍保價格、候選失效及UI逐筆流程。不使用337正式草稿作寫入/發布。正式a73d6ff/DB/圖面未改，UI修正待部署，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D127 D126隔離HTTP實際驗收PASS

- 使用者AI-Lab-PC1終端實際執行9dfc6f2腳本、固定046e075候選，兩image 2a-api/web:d126-046e075建置成功、2a-d126-review-stage容器及網路啟動成功，D126 API JSON Rows161 Expected20 Candidates20 Correct20 Unexpected0 Pending161 QuantityHistoryCandidates0 BaselineFieldsUnchanged true；D126 API REVIEW PASS，stage兩容器及網路移除，D126 COMPLETE production unchanged no cutover。
- 337合成開發草稿GET API實際20/20預期身份、0額外、全161 Pending，指定before/stage/after欄位逐列一致；Npgsql預設唯讀設定連線可用但未獨立SHOW確認生效，非全DB無寫入證明。未作實際瀏覽器操作、獨立盲標、人工核定或歷史發布驗收；不能將20/20作真實準確率或Auto率。
- 下一步查MaterialMappingService及現有UI核定/批次流程，建立隔離資料庫人工確認、供料施工/純工/重複計量排除、價格與數量分開的發布回歸；以提示為主不自動寫入，批次需明確逐列確認。337不得發布。正式a73d6ff、圖面未改，UI待部署，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D126 顯示整合契約PASS及本機HTTP驗收入口

- 046e075 CI47288495926/job144890896520 SUCCESS，實際log D125 DISPLAY ONLY CONTRACT PASS:17 checks（5候選、9狀態拒絕、3物理單位/人工/衝突）；47288496328 smoke144890897858/workbook144890898315/metric144890898440全SUCCESS。原Docker smoke用placeholder連線，非實際資料庫候選API驗收。
- 研究commit9dfc6f2acc296fa1f1fb06264fa1f66b544d14eb scripts/run_d126_review_api_stage.sh固定046e075，確認正式a73d6ff，另起2a-d126-review-stage loopback19973，連線加Npgsql Options=-c default_transaction_read_only=on（已有Options則停止；尚未實測Supabase接受及生效），僅GET正式before、候選、正式after mapping-items project337共161列，逐列對照materialId/mappingStatus/updatedAt/qty/amount/價格與數量歷史候選/既有reviewCandidateMaterialId等欄位，預期20正確身份候選、0額外、161Pending、0數量歷史候選。只輸出聚合、暫存自動清理、stage down，不切換正式或做migration。尚未實際主機執行，未驗證DB設定生效；若連線拒絕不得自行移除唯讀設定。此驗收非全DB無寫入證明或獨立準確率。
- 下一步使用者執行D126後，核對API實測與原狀態；再處理明確人工核定及批次確認、隔離歷史回歸、UI驗收。337不發布，正式a73d6ff、圖面未改，UI待部署，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D125 核心身份研究候選接入決標草稿唯讀呈現

- 研究分支b839984 SafeMaterialDictionary.ReviewPendingCoreIdentity：僅Draft、未忽略、Pending、MaterialId null、指定context/no-match/unverified-spec issue；沿用R02、D117及D122累積辨識和原決策守門。只回CoreReviewEvidence，不改Decide、import、人工寫入、學習或歷史發布。
- 78ecedd FinalBidQueryService.cs mapping-items新增獨立coreIdentityReview欄位，不覆蓋reviewCandidateMaterialId或candidateSuggestion、不改量價歷史；cb5a381 frontend/src/views/FinalBidView.vue以materialOptions名稱/ID fallback呈現身份及工料、實量、重複計量待核定提示，不自動預填、不進批次核定。
- 046e075 tests/WorkbookParserTests/ExperimentalIdentityChecks.cs新增17項專項契約（5候選、9狀態拒絕、3物理單位/人工/衝突），尚未取得CI結果；隔離API、瀏覽器及核定後歷史驗證未執行。既有研究144/158及50/50不能視為產品候選率或獨立準確率。下一步查CI及實際API/DB無寫入測試，337合成草稿唯讀驗收後才考慮部署；批次核定另行驗證，不允許身份提示直接發布。
- 正式a73d6ff、DB、337草稿、圖面未改，UI修正待部署、E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D124 D123真實重播達成核心身份候選目標

- 使用者於AI-Lab-PC1執行51c1265固定da886eb腳本，SHA256/10206列/host及container path PASS，D123 REPLAY COMPLETE；私有輸出/home/grpe/2a-frozen-result.30TNWC/result.json，SHA256 59d458c06502e90c0246ec3a9e298d846992d106059a2fafb2d9c8d2d61a39ab，67字典/104主檔。三既有nullable警告，無執行失敗。
- Original/R01/R02/D117/D122匹配19/94/139/139/144；全10206列0.1862/0.9210/1.3619/1.3619/1.4109%；226核心D122 144/226=63.72%；158暫定P 19→144（12.03→91.14%，未辨識14/158=8.86%，增加79.11百分點）；50結構P 14→50（28→100%）；46一般編號結構P 11→46（23.91→100%）。54N及14U始終0候選；全部144 IdentityOnly、NonIdentity=0。D123 INCREMENTAL NewCandidates5 Positive5 Negative0 Unknown0 OutsideReview0 StructuralPositive3 PriorMatchesPreserved true。
- 達到事前D122目標；結束本輪核心名稱規則研究，保留14未辨識暫定P待人工；不再追逐同一開發資料100%。結果非獨立準確率、非正式自動對應率、非量核定，IndependentAccuracy及QuantityApprovalRate=null；9980未審閱列不算負例。下一步整合R02/D117/D122至唯讀候選呈現，核對既有批次及人工核定守門、實際API/隔離DB回歸，再部署。正式a73d6ff、DB、337草稿、圖面未改，UI待部署，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D123 五組比較及18項註記契約PASS

- da886eb CI47287439770/job144887422025 SUCCESS，實際log 1/2/3/4/5 matches and no non-identity authorization；47287439897/job144887422360 SUCCESS，D122 ANNOTATION REVIEW CONTRACT PASS:18 checks（5正向13拒絕）；47287439883 workbook/metric-unit/smoke三job皆SUCCESS。
- 研究commit51c1265036c913d41e03e4443caeb94aaff254e4新增scripts/run_d123_frozen_replay.sh，沿用已主機驗證的D119掛載方式，固定da886eb、核對原10206列及SHA256 59d458c06502e90c0246ec3a9e298d846992d106059a2fafb2d9c8d2d61a39ab，唯讀重播後檢查D117原匹配逐列不變、新候選全部identity/QUANTITY_REVIEW_REQUIRED，輸出新候選P/N/U/OutsideReview/結構P聚合。新版腳本尚未主機執行，144/158及50/50仍預期而非實測。須使用者於既有主機執行一次。OutsideReview新候選需額外人工確認，不視為正確或錯誤。
- 正式a73d6ff/DB/337草稿/圖面均未改；UI待部署、E02/E03 BLOCKED、#5 OPEN。下一步取得實際重播後停止無限追逐狹義規則，優先安全候選呈現與量核定流程。

## 2026-12-04 — D122 剩餘19列原因分類及有限註記候選

- 使用者主機以SHA核對及row key join取得19暫定P未匹配，全部MAPPING_CONTEXT_REQUIRED且規格欄空白，3 exact_structural。文字初步分類：混凝土位置附註2、厚度/施工尺寸6、雙強度3、鋼筋尺寸用途3、等級與位置3、SD280W變體2。原始私有列不提交公開repo。分類是文字診斷，非每列根因實驗。
- 研究4f065ec新增SafeMaterialDictionary.ReviewBoundedCoreAnnotation，僅明確位置括註、箍筋括註及前置厚度，沿用原安全守門；不改Decide、非Auto、非量核定。0881ab8新增18合成正反斷言（5正向/13拒絕）；da886eb擴充FrozenIdentityReplay第五組D122及累積保留/負例契約。預期覆蓋3結構列及2厚度列（待驗證），不承諾剩餘14列；雙強度、SD280W與其他複雜格式暫不放寬。CI及真實重播未完成。下一步一次確認新CI及同份10206列重播；若無明顯實用收益，停止狹義規則追逐並轉候選人工核定整合。
- 正式a73d6ff、DB、337草稿、圖面不動，UI待部署，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D121 剩餘19列定位及候選整合邊界

- D120凍結重播158 P未辨識19（50 exact_structural剩3、其他scope 108剩16）；使用者主機既有frozen_input.json及2a-frozen-result.irbGBR/result.json可依FileIndex/SheetIndex/RowNumber精確join。下一步使用本機Python校驗InputSha256及19列/3結構列，只取名稱規格單位/原因，避免分享工程名、價格、數量等非必要資料；助手無SSH，未取得這19列原文，未推定原因。
- 檢查80b941d FinalBidQueryService.cs既有reviewCandidateMaterialId來自SuggestForReview及candidateSuggestion批次；FinalBidService.cs歷史Auto守門排除IDENTITY標記與原Decide不一致。整合優先以只讀候選，不變更Auto或發布授權；需額外核對批次及人工量核定守門後才修改。此輪未修改產品程式/DB/正式a73d6ff，337不發布、圖面不動，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D120 真實10206列四組重播完成，D117零增益

- 使用者AI-Lab-PC1實際執行72dc366修正版腳本，Host project path PASS、Container project/input/output paths PASS、D118 REPLAY COMPLETE。InputSha256 59d458c06502e90c0246ec3a9e298d846992d106059a2fafb2d9c8d2d61a39ab，67字典/104主檔，私有輸出/home/grpe/2a-frozen-result.irbGBR/result.json；三既有nullable warnings非失敗。D119掛載問題已排除，但UID確切根因未獨立證實。
- Original/R01/R02/D117：全10206列19/94/139/139（0.1862/0.9210/1.3619/1.3619%）；226核心19/94/139/139（8.41/41.59/61.50/61.50%）；158暫定P 19/94/139/139（12.03/59.49/87.97/87.97%）；50結構P 14/35/47/47（28/70/94/94%）；46一般編號結構P 11/32/43/43（23.91/69.57/93.48/93.48%）。54 N、14 U各版本0匹配，全部match為IdentityOnly，NonIdentity=0，IndependentAccuracy及QuantityApprovalRate=null。舊基準統計可重現；D117相較R02零增益。真實凍結開發資料非獨立盲標或原始Excel解析驗收。
- 技術決策：停止針對同類施工位置規則反覆調整，保留D117作合成格式安全候選的回歸證據；優先盤點19未辨識暫定P（其中3結構P）、確認人工量核定及安全候選呈現，再研究非核心材料覆蓋。9980未審閱列不得視為負例或據以計算準確率。原始私有資料不提交公開repo。
- 正式DB及網站a73d6ff未改，337不得發布，UI修正待部署，圖面不動，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D119 私有重播主機掛載讀取失敗修正

- 使用者主機找到 /home/grpe/2A_E01_R04_private_replay.zip 及 /home/grpe/2a-research/e01-r04/frozen_input.json；D118腳本實測 Frozen input row count:10206，後續dotnet workload警告及 provided file path does not exist: tests/WorkbookParserTests/WorkbookParserTests.csproj。未執行實際辨識；GitHub固定80b941d該csproj存在。
- 研究commit72dc366bdae5a0a5dc3ad9b900bfdc6a42b6ed8a，scripts/run_d118_frozen_replay.sh恢復D115成功的SDK預設容器使用者（移除--user及HOME覆蓋），新增主機和容器三路讀寫檢查、絕對專案路徑；輸出檔位於0700私有目錄，檔案644供主機目錄所有者讀取，不公開。UID/權限問題為待驗證假設，非確認根因。新腳本尚未主機實跑。
- 需使用者重跑固定72dc366腳本取得聚合JSON及InputSha256，若掛載檢查失敗依訊息定位，不重建或上傳私有資料。正式DB、網站a73d6ff、337草稿、圖面均不動；E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D118 四組重播契約PASS及私有主機執行入口

- 80b941d CI47284206013/job144876841573、47284206110、47284206095三job皆SUCCESS；實際log PASS frozen replay actual matcher 1/2/3/4 matches and no non-identity authorization; duplicate/invalid/unsupported label rejected。真實10206列尚未重播。
- 研究commit b76e0ad5d7b9052eff60a7b06711ccd0ae798c3d scripts/run_d118_frozen_replay.sh，固定80b941d、要求原10206列JSON、唯讀掛載、既有授權連線不輸出、一次性SDK容器、私有輸出0700本機目錄，無部署或DB寫入。腳本未在主機實跑；使用者先查找舊凍結輸入，不提交原始資料至公開repo；若找不到須恢復私有備份，不能以合成資料替代。
- 下一步取得聚合JSON及InputSha256，確認同分母及與舊基線可比，獨立盲標仍缺。正式a73d6ff、337不發布、圖面不動、UI修正待部署、E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D117 四組累積真實資料重播比較

- 使用者再次貼出D115相同161列結果，數值一致，非新增獨立樣本。
- 找回交接中E01 R04私有10206列實際C#重播既有證據：Original/R01/R02匹配19/94/139，226核心詞覆蓋8.41/41.59/61.50%，158暫定P覆蓋12.03/59.49/87.97%，50結構P覆蓋28/70/94%，54N與14U均0匹配；非盲測準確率。
- 研究commit80b941d79b3e8dc20af2458620d8edc65386ebd6修改tests/WorkbookParserTests/FrozenIdentityReplay.cs新增D117累積比較，保留R02已有match及非NO_DICTIONARY_MATCH/MAPPING_CONTEXT_REQUIRED的拒絕，新增候選僅identity、QUANTITY_REVIEW_REQUIRED；合成契約擴充1/2/3/4匹配、負例及R02保留斷言。尚未執行新契約或真實重播。Project/Library搜尋原標單未找到原始xlsx；舊私有2A_E01_R04_private_replay.zip需在授權主機確認是否仍存在，不上傳公開GitHub。
- 下一步確認CI及原私有凍結輸入是否可用，執行同分母四組重播；仍需獨立盲標，不把開發樣本當獨立驗證。正式DB/部署a73d6ff/圖面未改，337不發布，UI修正待部署，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D116 正式草稿161列唯讀重播成功

- 使用者AI-Lab-PC1終端實際執行固定腳本7d00e69、程式cda0b36，D115 REPLAY COMPLETE。JSON ProjectId337 Rows161 Terms67 Catalog104 StoredAuto0 OriginalMatches0 CandidateMatches20 ExpectedCore20 CoreCorrect20 UnexpectedCandidates0 IncorrectCore0。已知草稿核心組成鋼筋10、混凝土10，因此本開發樣本核心身份候選覆蓋0/20→20/20、全表0/161→20/161（12.42%），正式Auto仍0；標籤依開發樣本規則，非獨立真實準確率、非材料量核定、非正式發布。
- 終端三既有nullable warning：TenderNumericEvidence.cs26 CS8600、TenderExcelParser.cs257/258 CS8602，非此次執行失敗。唯讀交易回滾，無正式DB寫入、無字典新增、無服務切換。
- 下一步優先獨立真實標單驗證及安全候選呈現/人工核定流程，模板8/52歧義不強制映射；勿以提高Auto率為由放寬安全條件。337不發布。正式a73d6ff、圖面不動，UI修正待部署，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D115 重播入口編譯回歸通過、主機唯讀執行腳本

- cda0b36 CI47282602518 identity及47282602658 smoke/metric/workbook三job均completed SUCCESS；重播入口已編譯，但未實際執行337資料。
- 研究commit7d00e691e5aabca8758aca6f819d8cee7e336f6d scripts/run_d114_draft_replay.sh：檢查正式a73d6ff後端，於主機內取現有連線環境變數，不輸出憑證，下載固定cda0b36原始碼，使用一次性.NET10 SDK容器執行337 read-only repeatable-read重播，無port mapping、無compose修改，清除暫存。腳本尚未實際主機執行；目前助手無SSH執行能力，使用者需執行一次並回傳聚合JSON。
- 正式DB未改、337不得發布、UI修正待部署、正式a73d6ff維持，E02/E03 BLOCKED、#5 OPEN、圖面不動。下一步依實際CandidateMatches/CoreCorrect/UnexpectedCandidates決定是否繼續安全候選整合。

## 2026-12-04 — D114 專項65/65 PASS與正式草稿唯讀重播入口

- CI47281239987/job144867083117 SUCCESS，實際日誌 D112 SEPARATED LOCATION CONTRACT PASS:65 checks（20正向、45反例）。仍為合成契約測試，非正式161列重播或獨立準確率。
- 研究commit4ef0f3158f63901aea197740e2300ba9a676264c新增tests/WorkbookParserTests/DraftLocationReplay.cs；cda0b36193888701731244b72823a04bdd10d733新增Program.cs --d114-draft-replay入口。要求授權連線及TEST草稿161列，repeatable-read READ ONLY，讀實際字典/主檔/UnitConversionService，輸出聚合OriginalMatches/CandidateMatches/CoreCorrect/UnexpectedCandidates等，rollback。未執行或驗證新入口，無正式DB寫入；需在有授權連線的主機執行，勿將密碼傳入對話或CI。
- 下一步查編譯CI，於既有主機以安全環境變數執行重播，再比較結果；正式Auto未改，337仍不應發布，UI修正待部署，圖面不動，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D113 分欄規格與施工位置專項測試

- D112 CI47280819238 identity-contract completed SUCCESS，既有R01/R02測試通過，但未直接覆蓋新方法。
- 研究commit5ee5c42a639d9232b3e7d96eed4e800ac51edf53，tests/WorkbookParserTests/ExperimentalIdentityChecks.cs擴充65個D112專項斷言：20核心材料正向身份候選（10位置各鋼筋/混凝土）、30工資及續接器拒絕、12規格/單位/數量/其他工項反例、3字典衝突/主檔歧義/停用反例；正向同時確認原Decide不變。使用合成fixture及測試單位函式，非正式全量重播或獨立準確率。新CI尚待實際結論。
- 下一步以337實際161列及完整正式字典/主檔/單位快照進行隔離唯讀重播，比較原Decide及候選身份，另做真實獨立樣本；未改正式DB、未發布337、未部署，正式a73d6ff不變，UI修正待部署。E02/E03 BLOCKED、#5 OPEN、圖面不動。

## 2026-12-04 — D112 材料對應基準盤點及隔離候選規則

- 正式草稿337 TEST－決標回寫驗收仍Draft；161 Pending、0 Auto/Manual，158 NO_DICTIONARY_MATCH、3 MAPPING_CONTEXT_REQUIRED。唯讀查證60結構列：鋼筋材料10（SD420 D19/D22、kg/噸）、預拌混凝土10（3500psi、m3/立方公尺）、純工資20（不含材料）、續接器10、普通模板10；其餘101。主檔104全有效、字典67；鋼筋2/kg、混凝土1/m3；模板8與52不同主檔，出口標示燈無同名主檔（不代表無同義詞）。核心主檔字典僅廠房作業區舊詞，未涵蓋此次規格組合；噸1000kg、立方公尺與m3係數1已核實。
- 研究commit00bcb1d020cab02e3f9bd8d04463213376f02eda，SafeMaterialDictionary.cs新增隔離ReviewSeparatedCoreLocation，僅明確施工位置後綴、材料專名、完整分欄規格、正數、原安全主檔/衝突/單位條件；回傳CoreReviewEvidence非Auto、不改Decide、不進歷史、不新增字典。尚未執行針對此方法的回歸或實際重播，20列只是待驗證候選上限，不是已提升率。下一步新增測試（正向20及工資/續接器/異規格/單位/歧義反例）、正式草稿唯讀重播及獨立真實樣本驗證。先解決核心歷史量與人工負擔，再其他材料。
- 正式a73d6ff維持，337未改/未發布，UI候選9057b9e未部署。E02/E03 BLOCKED、#5 OPEN、圖面不動。

## 2026-12-04 — D111 正式決標回寫唯讀預檢驗收

- 使用者正式final-bid截圖：3張表選2，60+101=161候選，鋼筋48300kg/10列、混凝土392m3/11列、34警示，與待偵錯預檢一致；T10唯讀預檢PASS，T01–T10基本功能清單完成，不等於正式發布流程或真實準確率驗收。
- 使用者回報仍有7項需人工對應；截圖為上傳預檢工程大項確認/需要檢視，非匯入後材料字典對應結果。現有Review篩選依warnings>0，已確認列及純工資/配件排除仍可能顯示。七項身分與原因未逐列核對，不計154/161材料自動對應率。需明確區分工程大項衝突、材料字典Pending、數量排除。未發布合成標單，未執行正式資料庫寫入。
- 下一步針對D105/D106共用表格及新增版本modal做專門viewport驗證後部署；正式a73d6ff未變、圖面不動，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D110 正式歷史建案查詢驗收

- 使用者確認查詢正常，正式projects/336截圖顯示廠房SRC臺中市、樓地板1926.57m2、基地4143.16m2、結案待補登、已納入歷史基準；結構價6536135.49元、鋼筋72914.281kg、混凝土651.365m3、有效歷史交易6筆。決標工項頁102筆及材料對應資訊、發布後編輯鎖定顯示正常。T09基本查詢PASS（使用者回報與截圖；未獨立逐一驗證全部篩選筆數或模型歷史頁籤）。
- 下一步T10決標回寫唯讀預檢，沿用01_base 161列，勿建立歷史建案或發布；再確認兩項UI修正9057b9e的實際捲動及部署。正式a73d6ff不變，未修改DB或圖面，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D109 正式歷次偵錯重開驗收

- 使用者正式case17截圖：V1至V4各161列，8次Run全Completed（各版本Quantity及MajorPrice）；實際重開第1次V1數量，48300kg正常、392m3偏高、各8參考；第2次V1價格4703118元、每坪15547.5偏低、8參考、ESS5.81，均與D105原結果一致。V4仍標目前，舊Run重開PASS；T08完成（使用者畫面證據）。
- 下一步T09建案管理查詢及T10決標回寫唯讀預檢，不發布合成測試歷史。D105/D106 UI修正9057b9e回歸通過但尚未針對右欄可見性驗證及部署，正式a73d6ff不變。未修改正式DB、產品或圖面；E02/E03真實準確率BLOCKED、#5 OPEN。

## 2026-12-04 — D108 正式V4價格控制變因驗收

- 使用者case17 V4上傳03_price，161列，鋼筋48300kg正常、混凝土367m3偏高、結構體價格18592472元/每坪61462.72偏高；各8有效參考、區間與V2/V3一致，價格ESS5.81、最大權重24.59%。V1/V2/V3仍可見。相較V2價格4倍而數量不變，價格變動不干擾數量判定方向PASS；連同D107雙向控制變因功能PASS，非獨立真實準確率證明。
- T01-T07基本功能驗收完成；下一步歷次Run重新開啟、歷史建案查詢、決標回寫唯讀預檢。尚需正常全綠與其他真實標單驗證，不能宣稱全面準確率達標。D105/D106 UI修正尚未部署，正式a73d6ff維持；不發布測試歷史、無正式DB變更、圖面不動。E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D107 正式V3數量控制變因驗收

- 使用者case17 V3上傳02_quantity，161列，鋼筋193200kg偏高、混凝土1468m3偏高；結構價4648118元/每坪15365.68偏低；各8有效參考，P15/P50/P85與V2相同，價格ESS5.81。V1/V2仍可見。相較V2兩材料4倍、價不變，數量變動不干擾價格判定方向PASS（使用者截圖，非獨立準確率）。
- 下一步V4上傳03_price、分類維持V2，預期鋼筋48300正常、混凝土367偏高、結構價18592472偏高；再查歷次Run重開與決標唯讀預檢。D105/D106介面修正尚未正式部署，正式a73d6ff不變，無DB寫入或產品修改；E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D106 正式V2人工分類驗證、版本視窗溢位修正

- 使用者正式case17截圖：V2重傳相同01_base標單，V1仍存在，各161筆；V2鋼筋48300kg正常、混凝土367m3偏高、結構體價格4648118元偏低，各8參考，歷史區間與V1一致。相較V1正確減25m3與55000元，人工分類範圍及版本建立功能PASS；尚未驗證歷次Run重新開啟及量價控制變因。
- D105 CI47276604889 live-browser及47276604899 smoke/workbook/metric全部SUCCESS，但未專門斷言最右欄可見。使用者另回報新增版本整個modal水平溢位；研究commit9057b9e70aceb5339a98addfbdb0d188fa117ab1修改frontend/src/views/AnalysisCaseDetailView.vue，modal-xl寬度min(1440px,viewport-48px)、body只垂直捲動、table獨立水平捲動、小螢幕8px邊距。尚未驗證新版實際版面及部署。
- 下一步case17新增V3數量偏高02與V4價格偏高03，維持與V2一致分類（墊層混凝土土方及基礎工程），驗量價獨立及歷次偵錯。不發布測試歷史。正式a73d6ff未變，E02/E03 BLOCKED、#5 OPEN、圖面不動。

## 2026-12-04 — D105 正式待偵錯V1、分類差額查證及預檢表格修正

- 使用者正式截圖：case17 V1，3工作表選2，60+101=161列，34警示、6範圍衝突攔截；預檢鋼筋48300kg/10列、混凝土392m3/11列。人工確認後建案成功，正式數量納入21/排除140/待確認0，鋼筋48300正常、混凝土392偏高，兩組各8參考；結構體價格4703118元/每坪15547.5偏低、8參考、ESS5.81，與免上傳區間一致。
- 正式Supabase唯讀SQL join analysis_bid_item/version，case17 V1其他工程明細第13列墊層混凝土：source_category1=土方及基礎工程、major_category=結構體工程、quantity25、amount55000，實證保存分類差額；不推定是何人/何操作造成，未改任何正式紀錄。下一步新增版本時明確確認該列為土方及基礎工程，預期結構體367m3/4648118元（仍需驗證其他列）。保留V1快照及Run。
- 使用者指出上傳預檢最右注意事項被截斷；研究commit76f3c23d2223b32f62cdd63a15b9688ba1a12159，frontend/src/components/WorkbookSheetPicker.vue共用預檢元件：外框min-width0/max-width100%、明確獨立雙軸捲動、可鍵盤focus、提示水平捲軸、表格1740px最小寬、最後欄270px最小寬及換行。CI47276604889 E04及47276604899 Docker in_progress；尚無新版畫面/捲動實證，不宣稱已修復正式站。正式a73d6ff維持；無schema/演算法修改、未操作圖面。E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D104 正式免上傳估算功能驗收（使用者截圖）

- 正式9973 estimation，今日2026-12-04模式，使用者依統一住宅RC條件測試；價格候選210/有資料210/有效8，總價下4895913.06、中5009289.17、上8678471.13；鋼筋210/148/8，下27836、中30584.14、上58852.44 kg；混凝土210/193/8，下234.16、中245.8、上265.92 m3；柱梁模板78/64/8，下409.6188、中529.7649、上663.9655 m2，待比500在區間。模板8案均有合成標記，核心材料也提示含合成資料；此為使用者截圖功能證據，非真實準確率。
- T01/T02/T03基本估算功能PASS；過往日期嚴格模式與未知結案資料可出現0案，先前截圖另有超大面積條件，不將其視為單一因素隔離驗證。價格參考有9000m2案，相似度58.5%，待核對而非已判定錯誤。
- 下一步T04待偵錯上傳161列擬真標單，先唯讀預檢再核對來源/分類/數值。既有基準標單聲稱鋼筋48300、混凝土367、結構價4648118，對本次區間分別內/高/低，不能稱正常對照；後續可另做依模型區間構造的功能對照，不能當獨立準確率證據。不得發布測試歷史。未修改產品、DB或部署；E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D103 正式9973切換成功（使用者主機實際終端證據）

- 正式候選 a73d6fffdce993fb15e085b4cc528b479e7dab96，使用者執行固定腳本 d81b5d3。實際2a-web:a73d6ff及2a-api:a73d6ff build成功；loopback staging routing/guards PASS、PROJECT COUNT:336、ANALYSIS POLICY PASS、STAGING PASS；stage兩容器及network已移除。
- 正式2a-split-backend-1及frontend-1啟動，routing/guards PASS、PROJECT COUNT:336、ANALYSIS POLICY PASS，最終2A UPGRADE PASS a73d6fffdce993fb15e085b4cc528b479e7dab96；RELEASE_DIRECTORY=/home/grpe/2a-split/update.CU8SoE。腳本未要求DB寫入，未操作9974；9977亦不在範圍。原Supabase、公開入口http://140.125.111.220:9973不變。此為使用者終端證據，尚未由助手獨立查主機/外網。
- 前一階段正式migration成功、336核定/117952歷史明細/9789分析明細/101922交易筆數一致；備份及020a40c舊映像保留，回退應用優先、保留nullable欄位，不做破壞性還原。
- 下一步正式網站使用者驗收：免上傳估算（結構價格、鋼筋/混凝土、大宗材料）、歷史建案參考、既有待偵錯及歷次結果、人工審核與上傳以受控資料驗證；避免將測試資料發布入正式歷史。外部瀏覽器與實際正式量價/異常結果仍未驗收；E02/E03真實準確率BLOCKED、#5 OPEN，不得將部署PASS視為準確率達標。共享分支與main產品碼未整合，正式版本以此SHA為準。圖面系統不變。

## 2026-12-04 — D102 正式DB migration PASS、固定部署候選

- a73d6fffdce993fb15e085b4cc528b479e7dab96 CI47172970985三job及E01 CI47172971003 identity全部SUCCESS；前端/量價先前54e7111等產品一致，後續僅測試與CI修改。
- 正式Supabase已於2026-12-04執行 migration two_a_close_date_and_source_evidence，工具success=true，獨立SQL確認3欄nullable型態正確；前後project336/approved336/final117952/analysis9789/transaction101922，三新欄非NULL皆0。僅新增欄，無DML/回填；計數非逐列hash。既有備份6,899,724 bytes，SHA256 2a1d729e096681837051bb1a6e1ec27598c03ce0de65f1af6a384bd12fbcb371，未做正式還原。
- main部署腳本commit d81b5d3ee8dc13d2d8ea6dd31cb345019484adbf固定a73d6ff，新增原備份SHA守門；既有2a-split 020a40c/9973、原compose及回滾映像、loopback staging與回退保留。尚未實際在主機執行，需使用者SSH下載固定腳本執行；原站migration後HTTP未驗，先GET確認。若失敗回退舊應用保留新欄。9974/9977不動，E02/E03 BLOCKED、#5 OPEN。無新演算法。

## 2026-12-04 — D101 標單回歸剩警示數量舊契約

- CI47171763014 smoke144486717339、metric-unit-postgres144486717379 SUCCESS；E01 CI47171762963 identity144486716719 SUCCESS；workbook144486716913 FAILURE，已執行通過公式解析與缺快取拒絕等前段，停Program.cs416舊15列fixture要求所有WarningRows=4。
- 實讀TenderImportInspectionService及StandardWorkCandidate：新版另有工程大項範圍歧義警示，原四筆量排除仍須獨立計數。研究commit a73d6fffdce993fb15e085b4cc528b479e7dab96只改測試，要求四筆排除警示、兩個額外指定工項歧義及總六列（依規則推導，待CI驗證），保留原鋼筋/混凝土量與價格精確斷言。無產品行為修改。
- 最新CI未驗收，正式Migration及切換仍未執行，原9973 020a40c、9974/9977不動；E02/E03 BLOCKED、#5 OPEN。下一步核對實際回歸、必要入口與正式升級腳本。

## 2026-12-04 — D100 測試fixture編譯修正（待CI）

- CI47170625725 smoke144482680716 SUCCESS；workbook-contract144482680174、metric-unit-postgres144482680838與E01 CI47170625679/job144482680001均FAIL，實際日誌同三編譯錯誤：Program.cs128/134 CS0136 input/output與top-level變數衝突，131 CS7036未匯入LINQ XML Remove extension。非三個產品執行失敗。
- 研究commit6d2ae20a291ff11c755fb1b075f0f960f8728967只改測試Program.cs，改cacheInput/cacheOutput及ToList後逐XElement.Remove。未解除公式快取防護、未改產品或正式DB。最新CI需取得實際結果，仍不宣稱標單回歸PASS。
- 原9973保持020a40c，9974/9977不動；正式備份已完成、migration未執行。下一步確認修正CI與必要入口，再正式migration及固定版本部署。E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D099 Docker及單位PASS；舊標單fixture缺公式快取修正

- CI47169312564：smoke144477962645 SUCCESS（routing guards、無後端host binding、無前端bundle、restart後路由）；metric-unit-postgres144477963297 SUCCESS；workbook-contract144477963365 FAILURE，Program.cs:115 自訂總表明細G2，TenderNumericEvidence.cs:45拒絕缺數值快取。實讀舊測試generic/formula workbook SaveAs未要求evaluate；新版明確使用CachedValue，不應解除防護。
- 研究commit8268535ac4a1e894b09e9227ae64cf0b94873e42僅改tests/WorkbookParserTests/Program.cs：三處正向formula fixture明確EvaluateFormulasBeforeSaving=true；額外從隔離fixture XML移除G2 v，要求來源格缺快取明確拒絕。產品不變，待重新CI，不宣稱修正已驗證。
- 已核對兩原migration SQL只增nullable欄、無回填。正式DB未寫，舊9973仍020a40c，9974/9977不動。待全套回歸成功及剩餘入口確認再切換；E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D098 日常量價整合與缺結案日瀏覽器PASS；分離Docker回歸啟動

- E02 Run CI47168987188兩job completed/success：144476814905實際10/10（現有核定六案、量排工資/價含工資、舊Run保留、新Run存檔、原建案日期不變）；144476813882四個前端情境PASS（混合有效與灰燈、無歷史不編估、PascalCase舊Run、追加Run採今日）。D089 CI47169025110/job144476948697 SUCCESS，隔離PG UPDATE 5清除結案日，實際免上傳價348000元/鋼筋1000kg/混凝土100m3各5參考，過往日期排除、不寫入case/project、無browser errors。
- 研究HEAD51640e47c40c04136ab760a39ab31d3ca833d7d4，相對54e7111僅.github/workflows/docker-split-smoke.yml新增研究分支push觸發；CI47169312564三job（smoke144477962645、metric-unit-postgres144477963297、workbook-contract144477963365）仍in_progress。既有D068 migration rollback 32/32 PASS僅隔離舊版0db9b48，不等於正式020a40c已遷移。下一步確認Docker回歸，核實必要歷史/大宗入口、執行兩nullable migration及獨立欄位/筆數/原站API核對，再更新部署腳本固定候選。正式DB未寫、9973仍020a40c、9974/9977不動。E02/E03正式BLOCKED、#5 OPEN。

## 2026-12-04 — D097 日常核定歷史與嚴格回測分離（CI待完整結論）

- 使用者終端確認正式Supabase public schema pg_dump成功，6,899,724 bytes，/home/grpe/2a-split/backups/2a-before-upgrade-20261204-014854.dump；登入、TOC及SHA產生PASS，未做完整還原。使用者確認業務上僅最終標單入歷史，結案日期可選填；不再推算或回填336案日期。
- 研究HEAD54e7111232f9675d9a968edbc69aa9de2e9aacc0；HistoricalCloseDatePolicy、ProjectSimilarityService、AnalysisCaseService、MajorCategoryPriceRangeService、EstimationView、ProjectFields、BulkMaterialEstimatePanel。日常使用現有Approved、排除刪除/自身、已知未來核定排除；已知結案日期優先，未知使用開工日期作時間權重（非結案補值）；兩日期皆缺仍可能無法估算。前端今日走日常，過往日期走原嚴格回測；大宗面板傳遞模式而非強制true。保留原公式/參數與嚴格UseCloseDate，無新增schema。
- CI47168839364（中間commit ff736d3）SUCCESS；最新規則調整後E02 Run CI47168987188及D089瀏覽器CI47169025110仍in_progress。D089隔離fixture五案清除結案日期、保留開工日期，驗日常量價及舊日期不足；正式資料無DML。尚未完成新版全部回歸（含大宗、歷史估算、Docker），未宣稱新候選可部署。
- 下一步查CI實際日誌、必要回歸、備份後兩nullable migration、固定正式分離部署腳本與主機唯讀staging，再切換9973。正式020a40c/DB/共享分支/9974/9977均不變。E02/E03正式BLOCKED、#5 OPEN。

## 2026-12-04 — D096 備份認證診斷（原站讀取PASS）

- 使用者主機fresh GET /api/projects實際PROJECT COUNT:336；既有連線字串Password欄存在且QUOTED PASSWORD:True。上次簡單split解析未解除外層引號，為高度可能認證失敗原因，尚待修正版pg_dump實證。
- 下一步使用支援單/雙引號、引號內分號及成對跳脫的解析，既有project/session連線私下重試；先psql唯讀SELECT 1，成功才pg_dump public、TOC/SHA，失敗停止並移除本次暫存檔。不重設密碼、不重啟舊容器。仍無成功備份或完整還原證據。
- 本輪未改正式DB、產品或部署，9973仍020a40c；9974/9977圖面不變。E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D095 正式備份首次失敗（待修正連線解析）

- 使用者主機備份腳本確認Supabase project ref與連接器一致、session pooler 5432；postgres:18 pg_dump回傳FATAL password authentication failed。BACKUP PASS未出現，可能留下空或不完整dump，不得視為備份；未執行Migration或切換。
- 原Python以分號split及strip解析Npgsql連線字串，可能未解除密碼引號/特殊字元，但尚無證據確認根因。下一步先fresh GET /api/projects（health僅process live），再以正確處理引用的解析、同一既有帳密私下驗psql及pg_dump；失敗即停，不重設密碼、不輸出秘密。成功才保留dump及TOC/SHA證據，未做完整還原不得宣稱。
- 正式9973仍020a40c，舊映像與Compose已確認；未修改產品、正式DB或圖面9974/9977。E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D094 正式主機回滾前置確認（使用者終端輸出）

- 實際Compose working_dir /home/grpe/2a-split/docker.TB9gyL/deploy/docker，config_files同目錄compose.yaml；舊映像2a-api:020a40c ID23ea47e14f8b、2a-web:020a40c ID5f5dafa78e1d均存在。9973 /health/live回傳live；容器連線字串遮蔽分類Supabase，尚未核對具體project ref。
- main scripts/deploy_verified_2a_update.sh仍釘0db9b48，不可直接執行作最新版。下一步由主機以現有容器連線私下確認project ref與備份public schema/data（私有檔案、不可上傳GitHub），核對備份清單與SHA，再處理日期資格與兩nullable migration、更新固定版部署腳本及loopback staging，通過才切換9973。未取得備份結果、未執行DDL/DML、未切換容器；9974/9977及圖面不變，E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D093 實際主機埠與版本確認（使用者終端唯讀輸出）

- AI-Lab-PC1 實際 docker ps/ss：2a-split-frontend-1 2a-web:020a40c 對外0.0.0.0:9973→80；2a-split-backend-1 2a-api:020a40c 內部8080。9974屬drawing-diff-web，9977屬drawing-diff-school-web；兩圖面API內部8000。另2a-demo-postgres18僅loopback5432；未證明2A實際使用哪個DB。systemctl user服務grep無匹配。更正D092埠分工假設，沿用既有2a-split同源Nginx代理、兩個獨立容器，絕不動9974/9977或其他容器。
- Supabase唯讀連線PG17 ACTIVE_HEALTHY、336非刪除Approved；close_date及兩source_evidence_json仍缺。既有D014來源分類住宅210/廠房126，住宅生成器有工期公式、廠房無完整工期；未逐案核定來源或新增日期。未執行DDL/DML。主機DB連線目標尚待遮蔽憑證核對。
- 下一步查2a-split compose working_dir/config_files、兩映像ID與實際DB host分類（不輸出密碼）、本機health/API及前端路由；確認回滾映像/備份、資料日期資格與授權後才部署829777e或後續驗證候選。保留舊服務；本輪只讀，無產品或部署變更。E02/E03 BLOCKED、#5 OPEN。

## 2026-12-04 — D092 正式分離部署方向修正（唯讀程式查核）

- 使用者要求沿用原伺服器與Supabase、9974獨立Vue SPA、9973獨立ASP.NET API；畫面由前端提供，業務資料經API取得。D090整合包僅驗證證據，不作正式部署、不在Windows新建展示庫。
- 實讀829777e Program.cs、csproj、vite.config.ts、.env.example、compose及nginx：非standalone模式支援CORS；Standalone ApiOnly需PublicInteractive且Origin有同源限制。既有deploy/docker/compose.yaml只公開前端、API容器8080，README舊cutover指向9973且不得動9974，與此次指定的埠分工不同，不可直接執行。先查實際主機配置與代理再選相容方式；未確認主機版本/SSH。
- 2d574e8→829777e compare ahead222/behind0（共享基準非實際主機版本）。兩SQL migration 20261202_research_close_date.sql、20261203_research_source_evidence.sql僅增nullable close_date及兩source_evidence_json；回滾先退應用、保留欄與資料，不猜結案日。正式DB未執行SQL；上一輪336合成歷史日期資格問題仍阻塞，需確認可信生成來源/日期與資料授權，不以假日期填真實資料。
- 下一步唯讀主機服務、映像版本、埠及Supabase schema/日期資格；備份及回滾後才切換。免登入不等於可公開真實公司資料或無限制寫入；維持已授權展示資料邊界。E02/E03 BLOCKED、#5 OPEN，未改產品、正式DB、共享分支或圖面；無新增測試或淘汰技術。

## 2026-12-04 — D091 展示候選固定（D090雙CI PASS；主機預演未驗）

- 修正eb3d8c4 CI47151843670/job144415122796 SUCCESS，含操作說明的829777e4b475985efafe8a8cda4eca11eb38083c CI47152397222/job144417106777 SUCCESS。固定後者為展示候選，不合併共享分支。實讀最新job日誌：24合成核定歷史/672明細/288有效交易；四情境正常全Green、僅量Red、僅價Red、資料不足全Gray；前三各8參考、灰0。D090 PASS restored public table counts and fingerprints identical；D090 PASS package SHA256 verification and archive listing。
- 最終artifact15750235571 d090-isolated-showcase-release，10657186 bytes，GitHub報告ZIP digest sha256:d0fad7391469679642c0dd63f308aa4f1abeba4e11d79eda5b88c63c406929fa；證據artifact15751205227。未另下載解包或獨立驗算；CI內驗證已通過。D089免上傳已PASS（90116b1）。展示包只含合成資料，非真實驗收或正式Supabase遷移。
- 下一步操作員於隔離PG16及.NET10主機依docs/D090_SHOWCASE_PACKAGE.md實際解包驗SHA、還原及localhost:19973預演，確認舊服務不受影響。未有主機操作結果，不宣稱部署完成。正式DB/共享2d574e8/9974/圖面不變；E02/E03 BLOCKED、異常90/90/5未達、#5 OPEN。不再新增研究或調參，無新技術淘汰。

## 2026-12-04 — D090 重驗啟動、操作文件一致化（尚未完成）

- 修正commit eb3d8c4f598c23c4903decae26b98f5e9d74d125 已觸發 CI47151843670/job144415122796；隔離PG、固定資料與實際C#匯入、Release publish成功；截至查核npm ci仍執行中，瀏覽器/restore/package尚待結論。
- 研究commit 829777e4b475985efafe8a8cda4eca11eb38083c 更新 docs/D090_SHOWCASE_PACKAGE.md 第3步：僅專用新建空白PG16庫先確認public無使用者物件，再DROP SCHEMA public（不加CASCADE，失敗停止），同一明確連線目的地restore，禁止覆寫正式庫或Supabase。文件已提交，會依既有path trigger再驗，首次查尚無新run。無新產品功能、無新測試PASS宣稱。
- 下一步確認兩CI結論，以包含文件修正的commit產出包為候選，核對還原指紋及SHA，必要時實際主機隔離預演；正式DB/共享2d574e8/9974/圖面不變。E02/E03 BLOCKED、#5 OPEN；不降門檻、不新增研究或淘汰方案。

## 2026-12-04 — D090 還原修正（D089 PASS；D090重驗待結論）

- D089 CI47149522908/job144406777403 SUCCESS，實際日誌：免上傳價格348000、鋼筋1000、混凝土100，各5參考；舊日期排除、不寫入case/project、無瀏覽器錯誤；artifact15748284642已上傳，未下載目視。
- D090 CI47149350853/job144406158915 FAILURE，24合成核定歷史/672明細/288有效交易及四個實際UI情境全部PASS（正常全Green、僅量Red、僅價Red、資料不足全Gray）。最後pg_restore因新庫預設public schema已存在失敗，未產出展示包；證據artifact15748484037。
- 研究commit eb3d8c4f598c23c4903decae26b98f5e9d74d125，scripts/research/d090_package_showcase.sh僅在既有CI guard及固定新建restore庫內移除空public schema（不使用CASCADE），保留--exit-on-error及逐表fingerprint比較。workflow已有該路徑push trigger；首次查新commit尚無run，未宣稱重驗成功。下一步查新CI、核對package與還原指紋，再固定展示候選；不更動模型、正式DB、共享分支、9974或圖面。E02/E03正式BLOCKED、#5 OPEN，無淘汰新技術。

## 2026-12-04 — D089/D090 凍結功能、免上傳估算與獨立展示包（D088 UI PASS；最後兩CI待結論）

- 核實D088三入口及材料量確認UI CI47148156101/job144401850261 SUCCESS：V1結構1100、V2修分類1190，量100kg/10m3不變；V3人工排除鋼筋不判定（非0），原100kg/300元與V2快照、價1190保留。舊回歸47148141977缺cache重試、47148141979正常/異常紅綠燈、算式獨立及歷次Run還原/歷史映射均SUCCESS。必要人工備案凍結。
- D089免上傳估算frontend/tests/d089-standalone-estimation.mjs + workflow，首輪47148817548/job144404229146因測試基地面積label缺（m²）在送估前逾時；90116b1修定位，重試47149522908 in_progress。預期5案參考/348000元/1000kg/100m3、舊日期0案不足、無案/歷史清單寫入；尚待實際結果。
- Supabase唯讀schema查詢[]，三必要欄仍不存在；不直接升級正式DB、兩nullable migration留未知日期不假填。D090 scripts/research/d090_package_showcase.sh、docs/D090_SHOWCASE_PACKAGE.md、擴充既有E05 R02 workflow，8d76481 build；最新CI47149350853/job144406158915 in_progress。先最新版本D070受控三scope紅綠灰回歸，再24案SYNTHETIC標記、獨立PG16 dump/空白庫還原逐表指紋、Release .NET10/Vue及Excel/證據/SHA打包。不可覆蓋正式DB，主機與Supabase restore尚未驗；未取得artifact。研究HEAD90116b1（與build僅D089測試定位差異）。詳tracker 5dc5441cbdfcca7401f2a0b650bfb0f82b4e737d。
- 下一步只查兩CI實際結果、必要阻塞修正、固定候選及展示步驟；不再開新研究/分類/Auto/LLM。D067階段性估算達標，異常90/90/5未達，真實E02/E03 BLOCKED、#5 OPEN；正式DB/共享2d574e8/9974與圖面不變，未同步私有工作頁。

## 2026-12-04 — D088 待偵錯材料量人工備案（C#42/42 PASS；新UI待結論）

- D086/D087 CI47145843715/job144393502536 SUCCESS：三入口實際Vue/HTTP/PG，9明細總1270、V1結構1100/V2及歷史草稿1190、100kg/10m3、供料施工5m3保價100排除量，衝突未確認拒建、原始及歷次快照保留。舊回歸47145637983 SUCCESS。非真實準確率。
- D088 TargetQuantityReview及TenderRowClassification/Inspection/TwoAPreprocess/AnalysisCaseService/FinalBidImportService：target-only row-token確認Exclude/Rebar/Concrete、限結構體、正量/安全單位、明確非材料/模板/供料施工不強行納入；人工決策存既有SourceEvidenceJson獨立屬性，原始量價不變，scope與量Run共用。歷史入口拒target-only，沿既有草稿審核；無schema變動。共用picker只在待偵錯兩入口顯示，修改採新增版本，預覽仍自動候選、正式scope核對。
- CI47147949693/job144401095397 SUCCESS 42/42：29+13，拒不相容量、排除V3及原100kg/300元、價1000保留、原數值證據/舊scope/Run保留；Other僅選項驗證。研究HEAD8be7af5e786b9bd3eb90474fe877b91c2ec26852，新材料量UI測試47148156101/job144401850261及回歸47148141977/47148141979截至記錄in_progress，先查實際結果。詳tracker 7f0a67be93fde0f785d662263352626368dc8dde。
- 兩小時收尾優先：新UI無阻塞即凍結功能，免上傳估算、異常展示與必要回歸、展示資料資格/版本部署前核對。保守複合量口徑、跨表防重及真實驗收仍有限，#5 OPEN、E02/E03 BLOCKED，不降門檻、不重跑MAPE、不擴Auto/LLM。正式DB/共享2d574e8/9974/圖面不變；未同步私有工作頁。

## 2026-12-04 — D086/D087 兩小時收尾：待偵錯分類安全（後端29/29 PASS，瀏覽器未結論）

- 使用者要求兩小時內收尾，以可展示版本為目標；停止估算再優化、同族模擬、全面字典/Auto/LLM擴充。優先待偵錯人工備案、量價口徑、異常/不足提示、免上傳估算、必要回歸、展示資料/版本與交接；不降正式門檻或假稱真實驗收達標。
- 研究HEAD48e60c00392d5c7339e004414f47cfaecbaa27da。80d0b1f TenderImportInspectionService共用歷史ExcludesMaterialQuantity，明示供料施工/非材料量排除而價不變；36f5d9c AnalysisCaseService上傳未知/明確工程範圍衝突須人工確認（不全部強制），f546827/2a72bf0政策/UI提示。無schema、歷史資料/模型參數變動。待偵錯人工量資格include/exclude仍未完整，1D未改，防重僅提示。
- D085受影響C#測試0d0a77c，CI47145759694/job144393205356 SUCCESS 29/29（原28+衝突拒絕）。D086三入口Chromium前兩次47143674992/47145325145因測試表單locator失敗，未進匯入；48e60c修相對定位。最新47145843715/job144393502536及舊回歸47145637983/job144392774837截至記錄in_progress；先查實際結果，不預報PASS。合成新版9列總1270，預期V1結構1100/V2及歷史1190、量100kg/10m3、供料施工5m3排除保價100；均待實際瀏覽器確認。詳tracker ef6a98854ce72d6ece732cd5439c8e5057be320a。
- 免上傳EstimationView靜態存在；下一步必要人工量資格/防重安全與最新CI，展示資料資格D071/D072（336合成、必要欄缺）及部署前回歸。不重跑MAPE。E02/E03正式BLOCKED、#5 OPEN；共享2d574e8、正式DB/9974、圖面不變，未同步私有工作頁。

## 2026-12-03 — D085 標準工項建議及人工分類確認整合（後端28/28 PASS；新UI操作待驗）

- 研究HEAD aa515ad063d24dd993eef77ef3513a9d125291da（0e677cd後16 commits/12檔）。TenderRowClassification、TenderColumnSelection、TenderImportRowDto、TenderExcelParser、TenderImportInspectionService、AnalysisCaseService、FinalBidImportService及共用WorkbookSheetPicker/types：D083分類候選預檢、人工逐列/批次確認、sheet/row+原始內容token核對、跨表完全相同量價警示。自動欄位仍可用；保留來源、歷史真正人工確認寫既有MajorCategoryOverride，待偵錯分類保存版本。未確認的已知來源沿舊行為；未知來源仍需確認。無schema、材料字典、既有核定資料或演算法修改，非完整主檔/自動分類/全面防重。
- CI47141500936/job144377948243 SUCCESS，PG16/.NET10 28/28、3既有nullable警告。7表選6/8列總1170；7列人工確認，6結構體1000、1基礎80、1衝突90保留來源分類。歷史Draft與待偵錯同價1000、模板未映射仍計價、1 Auto/7 Pending與原字典一致；拒過期/非法/重複確認、CSV、未知來源拒絕/確認後成功、V2與V1/舊Run保留、無歷史Gray、0材料交易。前四失敗均保留：47140683982 console encoding、47140941129測試錯假定全MaterialId null、47141220211/47141303202測試內部方法編譯；修正測試後全通過，未放鬆分類。詳tracker 653e9e729724bee04039145e4b0e06175ee2f9c5。
- 必要舊選表/匯入/缺cache/重選V2回歸CI47140476416/job144374252036 SUCCESS（Vue build/Chromium/HTTP），新確認UI點擊及核定後完整歷史估算、真實標單重播仍待驗。下一步只做必要新UI及量價完整性/防重整合，然後核心異常與展示資料可用性；不再優化MAPE。D080暫不合併正式、E02/E03正式BLOCKED、#5 OPEN、Auto/LLM/部署暫緩；共享2d574e8、正式DB/9974與圖面不變。未同步另行私有工作頁。

## 2026-12-03 — D084 使用者時間限制：凍結估算優化，核心使用優先

- D067受控C# MAPE混凝土12.07%、鋼筋13.21%、指定範圍價10.26%，各24留出/100%覆蓋，三scope等權平均11.85%；接受作展示階段成果、不降20%/15%正式門檻、不宣稱真實驗收或基準優勢。停止再優化估算、同族新增模擬及小幅調參。異常D067 FPR50/54.17/50%、Recall85.42/86.46/84.90%，原90/90/5未達；D078/079不採額外設計清單前提。
- P0必要匯入與分類/量價口徑整合、來源/總明細防重、人工確認；不擴全工項分類或Auto研究。另核對展示資料資格（D071/D072 336合成、必要schema未具備，不能硬補日期）；P1實際異常/不足提示缺口與必要端到端回歸；P2固定展示候選及使用者審查。Auto/LLM/部署後置。不重填全量清冊、不反覆新估算實驗。D080與D083僅研究候選，實際compare ec457b1→0e677cd產品差異僅兩價格服務及研究分類原型。詳tracker 29295cd04874304101d592cccb9c013bdacbcf92。
- 本輪僅決策與靜態核對，無新增程式或測試；下輪直接必要整合驗證。研究0e677cd、共享2d574e8、正式DB/9974不變；E02/E03正式BLOCKED、#5 OPEN。

## 2026-12-03 — D083 標準工項分類原型／多表解析（C# 39/39 PASS；尚未接入正式流程）

- 實讀現行分類影響範圍：匯入、預覽、待偵錯驗證、歷史查詢SQL、人工override、核定與交易資格、readiness/價格與批量估算。不可只改單一路徑或把自動分類偷存人工override；不可直接重分類已核定歷史。
- 新研究原型崴正/Services/Research/StandardWorkCandidate.cs（ddca0d1、164fed8），FORMWORK/REBAR_WORK/CONCRETE_WORK，名稱規格→標準工項→施工範圍候選，無sheet名稱/MaterialId依賴，普通無範圍為Provisional、基礎/結構分開、歧義Review、人工有效分類優先。候選分類及基礎範圍為研究規則非已核定主檔。尚未接入現行服務、不改schema/DB。
- 研究HEAD0e677cd5293c04016a042552ac60a1e63d63ca74，tests/D083StandardWork、.github/workflows/d083-standard-work.yml，CI47116362051/job144288315191 SUCCESS（.NET10/ClosedXML實際parser，39/39，3既有nullable警告）。合成7表選6，8列唯一來源，已知總表1000及未選舊版9000不計，原7列null；新6結構候選Provisional價1000、基礎1價80、衝突1價90保留待審，總1170。核心量候選100kg/10m3，純工150及模板350保價。模板單表350、總表單選0；非完整跨表防重、非正式歷史/待偵錯服務或DB/API/UI/真實標單測試。詳tracker 876ed06325b667e053033430f95fa8594abe8660。
- 下一步D084共用分類入口與核定流程：來源/系統候選/人工分類及版本快照分離，舊歷史原核定保持、必要nullable migration與回滾，預覽/兩匯入/查詢/價格與材料資格一致，未知明細不丟價不當0，跨表防重測試。D080不合併正式、Auto/LLM/部署暫緩，#5 OPEN、E02/E03正式BLOCKED，正式DB/共享2d574e8/9974不變。

## 2026-12-03 — D082 標準工項及大項由系統分類（決策；未實作）

- 使用者澄清：模板等歸納依系統標準工項/工程大項，非原標單或sheet名稱；來源分類僅證據，保留追溯。價格按標準大項納入材料及工資/加工施工，不依材料字典命中；數量獨立供料/規格/單位規則。跨範圍工項須辨明施工範圍或人工確認，不一律模板=結構體。
- 實讀研究7552d9c：ItemDictionary→MaterialMaster→MaterialCategory並非完整標準工項分類；TwoAScopePolicy依來源Category1/2/3已知大項/別名，待偵錯MajorCategory由此決定，歷史價格另採有效MajorCategoryOverride優先。因此標準工項統一歸類仍有缺口。詳tracker d6f769d80b6e3f3fd888799042ec31ccf132ca98。
- 下一步共用分類入口/既有人工修正稽核及多表同義/衝突/純工價格/防重驗證，先最小修正，不重建字典、不引入LLM，D080暫不合併。此次無新功能/測試/DB變更，研究7552d9c、共享2d574e8、9974不變；#5 OPEN、E02/E03正式BLOCKED。

## 2026-12-03 — D081 使用者澄清多工作表明細優先；選表狀態核查

- 大項是彙總分類，不是工作表限制；總表未明示模板等價格應從已選正式明細工作表取得，多表分類合計且避免總表/明細重複。D080只檢查已匯入列是否有可採計金額，不證明全工程完整，暫不合併，先查多表流程。
- 實讀共享2d574e8、研究7552d9c的共用picker、parser及三入口；均已有列出工作表、多選、0筆可選、inspect與includedSheetNames，研究另有逐表人工欄位及錯誤恢復。parser逐選表解析且不按名稱排除，但分類context每表重置，依表內分類欄/標題，跨表自動關聯及防重未完整驗證。D060 CI47034708792/job144007895395再次核實SUCCESS，非全部真實檔或正式主機。詳tracker 293c6bc19b569c47135a92517b866209d1d19a63。
- 下一步優先多工作表明細／總表防重／跨表分類受控C#與UI測試及必要修正，三入口一致，不要求只看工程大項表。此次無新測試、產品/DB/部署變更；研究HEAD7552d9c、共享2d574e8，#5 OPEN，原目標不變，Auto/LLM暫緩。

## 2026-12-03 — D080 價格完整性閘門（研究候選C# PASS，尚未合併）

- 產品ec457b1原Resolve(...)??0m可能將部分有價總額與歷史比較，readiness/歷史估算亦同。研究ce557a3 AnalysisCaseService阻止缺可採計金額的目標Run（筆數提示，不新增完成Run）；3bd8e4d MajorCategoryPriceRangeService排除同大項非ignored列有不可採計金額的歷史案（readiness/Estimate一致）。保留明示零/有號值與正量價補算，不改量分析、時間資格、參數、schema/既存資料。UI error處理僅靜態核對。
- 研究HEAD7552d9cf2ac0a3716dcb2efc8ef69c13e1f58bea，tests/D080PriceCompleteness、.github/workflows/d080-price-completeness.yml。CI47109070748/job144262603062 SUCCESS，隔離PG16/.NET10 18/18斷言、3既有nullable警告；6核定合成案僅5完整，估算110 Green、忽略/其他大項不影響；實際缺價目標拒絕不新增Run、前次快照不變、補值後120；4完整歷史Gray。0材料交易。直接EF fixture，非Excel/HTTP/UI/Publish，無另存artifact，CI日誌已讀。詳tracker 662ad1ce2faca20f53fbe8ba6a9523f3abd1c509。
- 消除部分總價誤判路徑，不宣稱真實FPR/Recall改善；不辨識明示零實為未定價/整章缺漏/錯範圍。歷史資格收緊可能降低coverage，採用前私有唯讀量化；下一步必要Excel/HTTP/UI回歸及量價範圍提示。E02/E03正式BLOCKED、#5 OPEN、不降門檻，Auto/LLM/部署暫緩，不碰圖面，正式DB/共享分支/9974不變。

## 2026-12-03 — D079 獨立設計證據壓測（受控執行PASS；原目標未達）

- 事前凍結fb0a480f、結果5bb71d6、研究HEAD035b9087c87ba48deced2647c631b7f77b4ad79c，tests/D079EvidenceStress。原D078門檻不變、新seed840案（7情境各120），240原歷史重建、1080唯一ID/原幾何；每scope840對照/6720注入。版本/缺失/範圍/變價等已知缺陷由生成器標記，未知舊版另測。V8實際執行/重新fetch完整JSON與門檻比對、15矩陣計數PASS；非C#/CI/真實工程。
- A FPR53.93/51.67/59.40%、Recall82.19/85.48/88.53%；E門檻固定的證據閘門+歷史回退全覆蓋，FPR22.74/23.10/22.02%、Recall82.47/84.67/76.46%，未達90/90/5。D證據閘門coverage57.14/57.14/42.86%，含棄答Recall56.44/56.83/37.96%，已判定FPR26.67/32.92/26.67%；棄答不當正常。未知舊版誤標新版120對照誤報120/120/82；正常更新版120對照仍1/22/9誤報。資料可靠性比單純調門檻重要。詳tracker 658fc22724191bb1159ac3f01af63f8c135974bd。
- 停止同族反覆調參，下一步以實際產品/可得資料界定歷史偏離與獨立文件核對的功能邊界，保留歷史風險提示/人工複核與不足，無版本化同口徑獨立清單不採用C/D/E。E02/E03正式BLOCKED、#5 OPEN、不降門檻；Auto/LLM/部署暫緩，產品ec457b1、共享分支、正式DB/9974不變。

## 2026-12-03 — D078 異常研究回到演算法：獨立設計量價證據（受控執行PASS；目標未達）

- 事前凍結0aeb64f後V8實際執行，研究HEAD9e9a85902b25915f25c4d6984c86420ced2ca070，tests/D078IndependentEvidence/{experiment.js,results.json,README.md}。新RC非等跨/連續幾何，D062公開預算代理價，240 train/240 cal/480 test，960唯一ID/完整幾何；計畫先固定，實際以小尺寸擾動與0.92–1.08變價重算，假設非工程/市場核定。每scope480控制/3840注入；A原Top8 JS近似，B校準歷史log偏差，C校準獨立計畫log偏差，固定第115/120分位，不使用D067或私有資料調參。
- 混凝土/鋼筋/價FPR：A41.04/38.54/44.58%、B6.46/5.42/2.92%、C5.42/7.29/7.08%；Recall A82.40/86.04/88.57%、B59.32/63.13/66.04%、C100/100/91.30%。C人工樣本precision99%以上但10%假定盛行推算67.23/60.38/58.88%，非真實精度。重新fetch程式V8重播、完整結果JSON一致、九組計數/分方向/分用途核對PASS；非C#/CI/DB或實務泛化。無方案達90/90/5；C依賴額外可靠且高度相關的計畫量價，非現有標單即有，不能自我比對。詳tracker a77ff011ccc7b0bca6416f1a3b8d7836e9a3e5c6。
- 下一步新情境壓測設計變更/過時缺證據/範圍及價格口徑，記錄棄答/回退，再評估獨立證據功能。E02/E03真實BLOCKED、#5 OPEN、不降門檻，Auto/LLM/部署暫緩，產品ec457b1、共享分支、正式DB/9974不變。

## 2026-12-03 — D077 使用者補建案條件，原始標單關聯（PARTIAL）

- 實讀補充xlsx A1:M23，22案件列；18具完整用途/縣市/構造/面積/層數/初領建照年，4缺項；其中10符合現行分類（9住宅RC、1廠房SC）、6混構造、2商業不強制轉類。未外部驗證逐欄來源，建照年非結案日。
- 原ZIP CRC/26SHA PASS，20案23檔直接工程名稱比對相符，2案3檔間接候選待核；22章節關聯19同表/3僅檔案層，10有價章節中6具可用分類/欄位（5住宅/1廠房，其中1預算候選、1間接關聯）。非完整工程真值，不計全案密度或MAPE。私有ZIP5367 bytes，4 payload CRC/SHA PASS，不公開私有內容。詳tracker 5c1fae960b3095aca5d92af29b24a95c18347576。
- 無新正式歷史資格、未改DB或跑模型/C#，產品ec457b1、研究HEAD6cf7add不變。不再要求重填D076；下一步確認同口徑範圍及日期，研究優先改善異常誤報/Recall並用獨立新資料驗證；E02/E03 BLOCKED、#5 OPEN、不降門檻，Auto/LLM/部署暫緩，未改共享分支/9974。

## 2026-12-03 — D076 最小工程端核定清冊私有交付（正式真值BLOCKED）

- D073–D075三ZIP CRC、24內容檔SHA/解包副本及原26Excel SHA實際核對通過。整理22章節944不重複來源列、19原檔（P1有價9檔10章節；P2零空價10檔12章節；其他7檔P3）、76料工待核、41材料量候選（29多欄不同/12正值一致或單一）、66章節×範圍真值空白候選、4版本關係、37特徵證據、10重複量證據；117待審來源列互異。先章節共通欄/例外，非22獨立工程、未填異常UNKNOWN、不補0。
- 私有D076 xlsx 9工作表、30080 bytes；OOXML CRC/工作表列數及錯誤型儲存格檢查通過，guide渲染已查。未提交原檔/私有名稱/量價/hash，無實際新真值、無C#原檔重播（runtime無.NET），未改產品或DB。詳tracker 9c8748231c328aa6520532d9eb4289c1dec6a8be。
- 下一步最少人工核定P1最終表/數量欄、含料或純工、建案特徵、可信日期及獨立量價/異常真值；先完成可核定部分，不再無限掃同批標單。E02/E03 BLOCKED、E05未結案、#5 OPEN，Auto/LLM/部署暫緩，研究HEAD6cf7add、產品ec457b1、共享分支/9974不變。

## 2026-12-03 — D075 真實標單材料量、未計價章節及建案特徵（私有稽核完成；正式真值PARTIAL）

- 原ZIP CRC/26原Excel SHA、D073/D074各7 SHA PASS；OOXML/FreeXL重讀129表。D074 21 REVIEW重核，2分列混凝土施工量與材料量合計相同/差0.1m3，僅排除重複材料彙總，價格不變，19仍待審。35原材料候選不變。新增10檔/11表/12章節或子章節（增項不併總）591列：41材料文字候選、8明示工資/不含材料、57待審、38非核心、447其他；148零額、443空額、無非零額。41中29多欄正值不一致、12僅一正值或正值相同，全部最終量未核定。另兩檔10個同欄料工數量核對差≤0.02原單位，明示不含材料章節不當供料。
- 129表37特徵詞候選格/13檔14表，包含放樣、清潔、含陽台或室內面積及樓層位置，不直接當同口徑建案特徵。0份完整核定特徵/歷史資格，不補值。私有D075 ZIP 10 payload+manifest（54527 bytes），兩次原ZIP重播5 CSV+summary逐bytes6/6一致、CRC/10 SHA PASS。未公開私有明細、名稱、hash；未查圖片/嵌入物件，無.NET未跑正式C#。詳tracker 0bb73576bf81c5aade7416be78734995856a17f0。
- 下一步收束最少工程端核定事項及必要私有C#重播，避免同批無限擴掃；未取得獨立真值仍BLOCKED。E02/E03正式BLOCKED、#5 OPEN，Auto/LLM/部署暫緩，產品ec457b1/研究HEAD6cf7add、正式DB/共享分支/9974不變。

## 2026-12-03 — D074 真實標單章節量價參考清冊（私有稽核PASS；正式真值PARTIAL）

- 原ZIP及D073 CRC/26原檔SHA/D073 7 SHA通過，實際OOXML/FreeXL重讀129表。人工查章節/欄位/小計，9檔10章節（含預算候選及分棟，非9獨立工程）353列，311非零/33零/9空額；10/10章節原明示複價加總=原小計，差0。非零310/311在1元內容許差由唯一數量值×單價重現，1不符、另1零額有單價缺量；不覆寫原額、無跨表/版本加總。雙量欄不能固定選左/右。未核定全部生效表。
- 35列條件式材料量候選，9章節混凝土、4鋼筋、4皆有；21核心相關待審，2明確純工、8非核心量排除，價格保留。僅已計價範圍文字/單位候選，非完整工程量、實際決標價或獨立真值；無日期/建案特徵/異常核定。私有D074 ZIP 7 payload+manifest CRC/SHA PASS（40586 bytes），重新讀原ZIP重播3 CSV+summary逐bytes4/4一致；私有檔名/價格/hash/列不提交公開repo。詳tracker 445fedba48ad335b6b2fea8982d00f1d079be3e9。
- 無.NET環境未跑真實C#，研究HEAD6cf7add、產品ec457b1不變。下一步確認待審料工/雙量欄及其餘生效表、工程特徵，缺日期不假造。正式E02/E03 BLOCKED、#5 OPEN，Auto/LLM/部署暫緩，未改正式DB/共享分支/9974。

## 2026-12-03 — D073 原始標單重新可讀；私有日期/工作表/版本稽核完成（真實驗證BLOCKED）

- 使用者重新上傳ZIP，本機CRC PASS、26 Excel（21 XLSX/5 XLS）、129工作表、170919非空格、0讀取錯誤。OOXML/FreeXL唯讀，87張表/26檔五欄名稱候選（包含總表/舊版等，不是核定最終表）。77日期候選格/17檔（含算式誤匹配及1900占位），緊湊民國格式另保留標籤；廣義狀態詞176格/24檔，未找到可信結案/首次可用日；0明示結案等日期標籤（掃描規則範圍），不檢圖片/嵌入物件、不重算公式。製表/編製/估算/報價/盤價日期不可冒充結案。
- 26檔hash互異，三對表頭工程名稱相同，其中兩對工作表內容列交集353/385（91.69%）及249/256（97.27%）；另1對共同工作表名稱/身份待核，部分檔多工程名。群組未核定，不把26檔或扣重後數量當獨立工程。使用者已聲明原始檔為最終標單，仍需核定生效sheet與範圍。
- 私有本機ZIP已交付（7內容檔+manifest，CRC/全SHA PASS），含逐檔/sheet/群組清冊、日期證據定位及腳本，禁止公開。詳tracker 1ba81fa3d98b3df42ace4b3e32017aea0d0c8cb7；未提交原檔/名稱/hash/私有真值。無.NET環境未跑D060私有C#。下一步按私有清冊確認工程群組、生效sheet、可信日期/真值及獨立標註，E02/E03正式BLOCKED、#5 OPEN，Auto/LLM/部署暫緩。研究HEAD6cf7add及產品/正式DB/共享分支/9974不變。

## 2026-12-03 — D072 現有336案來源唯讀稽核完成；真實驗證BLOCKED

- 實際Supabase查詢及已提交SQL聚合SELECT重播成功：210住宅SYNTHETIC_V2/126廠房FACTORY_20261122、other0；101166/16786列均同來源，101166/756交易同案FK有效且唯一、0缺交易日，5564/0有效outlier。全117952列缺完整sheet/row locator；住宅210缺imported_at、廠房2026-11-22匯入，核定11/21與11/22；台灣日期匯入/核定≤start_date皆0。來源標記與既有D014/015/D061生成紀錄一致，不是逐列原始檔比對，336不屬真實獨立工程。
- 研究HEAD6cf7add42da4a67af044516ea62ed67c9e39b953，scripts/research/d072_provenance_readonly.sql（5e17bbf）及docs/REAL_DATA_ACCEPTANCE_PROTOCOL_D072.md。私有來源/真值/日期/群組/異常標註規格及樣本數示例，不降門檻。詳tracker f755845721a0debbc8276b028a0460c0dec0dfd1。
- Library已定位原標單ZIP/D065證據ZIP及個別xlsx，raw materialization兩ZIP及一xlsx被拒，日期索引無結果不證明無日期；本輪無原始bytes或.NET環境，不能私有C#重播/核定日期。D065 26檔129sheet、10檔價格候選/9群僅歷史證據。需重新提供原ZIP當前附件或授權可讀路徑；不傳公開CI。E02/E03正式BLOCKED、E05未結案、#5 OPEN，Auto/LLM/部署暫緩，未改產品/正式DB/共享分支/9974。

## 2026-12-03 — D071 / E05-R03 固定展示包（受控PASS）及現有資料資格唯讀稽核

- 產品ec457b1不變，D070 d9d5099後只增封裝測試，研究HEAD52cd4e524011789d8f46f24a61262bed1d195d32。CI run47093707830/job144209006953 SUCCESS，814/814 C#離線檢查、24重建歷史+4原D070目標xlsx共784列、288核心歷史材料列、45 payload加manifest，全SHA與ZIP CRC通過；artifact15712267441（4028832 bytes，2027-03-03到期）已上傳未另下載/截圖未人工視覺審閱。3既有nullable warnings；無DB、未重跑模型/瀏覽器。SYNTHETIC/history_eligible=false，非部署包或真實精度。詳tracker f98918e36eae5e9a45b678707c7f453b61b9b2a3、展示清冊 4faa66ab215960bb0890a3a6e94f7169f8826a20。
- 已連接Supabase唯讀SELECT實測336 active全Approved/0 Draft、117952標單列、96358未刪除非outlier交易；住宅RC78/SC55/SRC77、廠房RC/SC/SRC各42，336基本欄完整、start_date有值且核定日在台灣今日前。三表存在但close_date與兩source_evidence_json缺；僅新增nullable欄預期0案可用，非已遷移實測，未核實主機實際DB指向。不可由核定/開工日期冒充結案日期、不可認定336全真實；無正式DB寫入或migration。
- 下一步優先真實來源分類/可信結案與首次可用日期/標單真值及獨立異常標註缺口，必要私有環境C#重播；使用者展示審查/部署另列。E05未結案、E02/E03正式BLOCKED、#5 OPEN，不降門檻，Auto/LLM/部署暫緩，不改共享分支、正式DB、9974。

## 2026-12-03 — D071 / E05-R03 現有資料資格唯讀稽核；離線封裝執行中（PARTIAL）

- GitHub共享2d574e8→產品ec457b1 ahead138/244檔；產品→D070 d9d5099僅9 commits/7測試及CI檔。現有連接Supabase實際SELECT：336 active全Approved、0 Draft、336核定日早於台灣今日且有start_date，117952標單列、96358有效非outlier交易。住宅RC78/SC55/SRC77、廠房RC/SC/SRC各42，基本資料完整。三表均存在但close_date、兩source_evidence_json均缺；只新增nullable欄預期336均失估算資格，非已遷移實測；現展示主機連線指向尚未核實。未寫入、未migration、未假造日期。
- 研究HEAD 52cd4e524011789d8f46f24a61262bed1d195d32，tests/E05ShowcasePackage及workflow，D062凍結24歷史xlsx重建+4份D070目標原檔、實際C#解析784列、審核清冊/來源/9截圖/ZIP SHA。無DB/模型/瀏覽器重跑；CI run47093707830/job144209006953 下載成功、封裝in_progress，尚未核實ZIP。詳tracker 5227dd96611cdf3998c00c1113259bd8384ce95f。
- E05未結案、E02/E03正式BLOCKED、#5 OPEN；Auto/LLM/部署暫緩，未改產品/共享分支/正式DB/9974。下一步核實封裝CI與使用者審查，取得真實可信日期及標註。

## 2026-12-03 — D070 / E05-R02 獨立量價紅綠灰、版本保存（受控PASS）

- 研究測試HEAD d9d50991980b09ca95961491704509036dd15f9e，產品候選ec457b1不變。首輪run47090391423前三情境九scope成功、灰燈因測試誤用案件日期失敗；既有E02-R20新Run使用台灣估算當日，案件日期不改寫，不修改產品。修正後run47090947690/job144199410933 SUCCESS；必要歷史重建1467/1467、3既有nullable warnings、前後端build及真實Chromium/HTTP通過。
- RC-001 V1 GGG、V2 RRG（125.346m³/19628.8485kg/970728.55元）、V3 GGR（83.564m³/13085.899kg/1456092.83元），九scope分位/8參考案集合固定。隔離12住宅close_date暫清、12廠房保留，另案三Gray、0參考、無分位區間；8保存Run JSON相等、V1 UI恢復、日期復原/readiness 2類24價案均通過，零捕獲pageerror/API≥400。artifact15711855043已上傳未另下載或人工視覺審閱。12/12是受控功能情境非真實準確率。詳tracker 4001a14f76f3c580ed6b6f0ffe87603a7e33e3eb、展示清冊 eee236ef935b0cba819b0c2267aaa298d55b8e65。
- 下一步E05-R03固定展示包與實際資料資格缺口、使用者審查；不重跑已通過且未受影響實驗。E05整體未結案、E02/E03正式BLOCKED、#5 OPEN，不降門檻，Auto/LLM/部署暫緩；未改產品/共享分支/正式DB/9974。

## 2026-12-03 — D070 / E05-R02 九組紅綠PASS，灰燈前提修正重驗中（PARTIAL）

- 首輪run47090391423/job144197477658 FAILURE：RC-001 V1 GGG、V2 RRG（125.346m³/19628.8485kg/970728.55元）、V3 GGR（83.564m³/13085.899kg/1456092.83元），九scope觀測/三分位/參考集合與預期相符，V1歷史UI恢復步驟通過。第四案預期灰實際綠；實讀AnalysisCaseService.ToSimilarityTarget及E02RunCloseDateChecks，既有新Run用Taiwan Today，案件ProjectDate為基本資料，不是as-of override。測試前提錯誤，非已確認產品bug。
- 修正測試commit d9d50991980b09ca95961491704509036dd15f9e，固定GitHub Actions隔離DB暫清12住宅close_date（留12廠房），灰燈/保存結果/復原readiness及實際asOfDate斷言。第二輪run47090947690/job144199410933 歷史/變體與後端build成功，前端/瀏覽器待結果。清冊修正8dbb633，tracker 90554f1。E05仍PARTIAL；E02/E03正式BLOCKED、#5 OPEN、Auto/LLM/部署暫緩，產品ec457b1不變，未改共享分支、正式DB、9974。

## 2026-12-03 — D070 / E05-R02 獨立量價紅綠灰展示（執行中）

- 研究測試HEAD ffbbe82e456c0d7ade4542e2e3f8e4ea135b96bc，產品候選ec457b1不變；tests/E05ShowcaseScenarios/variants.py、frontend/tests/e05-showcase-scenarios.mjs及workflow。RC-001 V1原值、V2核心量×1.5保價、V3單價×1.5逐列重算保量、另2026-01-21估算日期早於歷史；預期GGG/RRG/GGR/三灰，8保存Run及V1復原。隔離歷史必要重建，不重跑D067。CI run47090391423/job144197477658 歷史/變體及後端publish SUCCESS，前端in_progress，尚未取得真實瀏覽器結果。詳D070 tracker commit 6cf46256bcfdc14a7c182eab8bca1fb3392c9987。
- 新增 docs/2A_SHOWCASE_EVIDENCE_2026-12-03.md（3f90c81）完整揭露D067混淆矩陣、基準、FPR/Recall未達、模擬與量價範疇。下一步核實CI最終日誌與清冊，不把展示燈號作真實精度；E02/E03正式BLOCKED、#5 OPEN，Auto/LLM/部署暫緩，未改共享分支、正式DB、9974。

## 2026-12-03 — D069 / E05-R01 凍結可追溯Excel完整量價展示（受控PASS）

- 產品候選ec457b1，研究測試HEAD ccb256ed5f735baced31f11a8f8f68cf8e08edd9；tests/E05TraceableShowcase、frontend/tests/e05-traceable-showcase.mjs及workflow。首輪run47077605265附件多根路徑失敗，修正後run47077660980/job144153008683 SUCCESS，1467/1467 C#斷言，24實際Excel Draft/人工審核/Publish、672價列/288有效材料交易、384排除量仍保價；3既有nullable warnings，後端及Vue build成功。詳D069 tracker commit 9a104a95bf97cce748b4180db43bc2511e146d6e。
- 固定最小ID住宅RC-001/廠房RC-049各28列，真實HTTP multipart+Vue點擊，4 Completed Run，零捕獲pageerror/API≥400；六scope觀測/三分位/8參考案集合/燈號與D067 factor1完全一致。住宅83.564m³/13085.899kg/970728.55元，廠房28.948m³/4519.999kg/336994.82元，六項Green。artifact15703289556已上傳，未另下載或人工視覺審閱。人工映射依合成來源，日期僅隔離測試；非Auto/新盲測/真實準確率/全工程價，兩案例全綠不能掩蓋D067高FPR。
- 下一步E05-R02固定展示清冊與證據揭露、必要正常/異常/不足資料展示驗證，避免重跑既有實驗；E02/E03正式BLOCKED、#5 OPEN，不降門檻，Auto/LLM/部署暫緩。無產品/算法/SQL修改，未改共享分支、正式DB、9974。

## 2026-12-03 — D069 / E05-R01 歷史Excel整合PASS；瀏覽器待驗（PARTIAL）

- 第二輪run47077660980/job144153008683 實際C#歷史流程及dotnet publish步驟SUCCESS，24 Approved/672價列/288有效材料交易、384排除量但保留價格的工項；凍結D062/D067同分割/價格，按來源人工映射非Auto，隔離fixture日期非歷史事實。完整job尚未結束；npm/前端建置及瀏覽器安裝中，六scope真實Vue比對未取得結果。詳tracker commit 68517193cce8e0ba95d63a22e0637c32e9df77ee。
- 下一步核對該run最終日誌、六scope參考集合與三分位/燈號及4個Run，必要時修正測試，不重跑D067。E05 PARTIAL、E02/E03正式BLOCKED、#5 OPEN，Auto/LLM/部署暫緩；研究測試HEAD ccb256ed，產品候選ec457b1，未改正式DB/共享分支/9974。

## 2026-12-03 — D069 / E05-R01 凍結可追溯Excel完整展示（執行中，非PASS）

- 產品候選固定ec457b1，新增測試/CI至ccb256ed5f735baced31f11a8f8f68cf8e08edd9。tests/E05TraceableShowcase、frontend/tests/e05-traceable-showcase.mjs及workflow；24 D067 train實際Excel Draft→按凍結來源人工映射/數量排除→Publish，預期672價列/288交易；隔離fixture核定日調回D067假設。住宅/廠房test各最小ID，28列HTTP multipart、真實Vue點擊量價，與凍結D067六scope比較觀測/三分位/參考集合/燈號及4Run。不是新盲測或Auto成績。詳D069 tracker commit 6f63b76b1820dd5decbd960fb9bf83b5f0b1ffab。
- 首輪run47077605265/job144152810461 FAILURE：D062 SHA/D067 split成功，D067附件路徑失敗未進C#；已修正唯一檔名定位。第二輪run47077660980/job144153008683 in_progress，未取得匯入或UI結果。下一步核實日誌及必要修正，E05未驗收；E02/E03正式BLOCKED、#5 OPEN、Auto/LLM/部署暫緩，不改產品、共享分支、正式DB、9974。

## 2026-12-03 — D068 / E04-R06 有資料 migration、readiness、回滾（受控PASS）

- 研究commit ec457b1f43e505729649c781fc656441cf2c1318，tests/E04MigrationRollback及workflow，凍結舊版0db9b489實際EF建schema，隔離PG16/.NET10，6案/5核定/6標單180000元/5交易/2版本2明細2runs。CI run47075978597/job144147200073 SUCCESS，32/32斷言，全部public表舊欄SHA/筆數、重試/舊版唯讀完整SHA、獨立備份還原diff通過；舊版EF改一案城市，重新升級仍保留5測試日期與兩JSON sentinel。舊2/新3既有nullable warnings，0 errors；artifact15703389285已上傳未另下載。詳D068 tracker commit 9971a28e387140e7a904e20d7640a5bb207784f2。
- 實際五階段HTTP projects及量價readiness：before 1 ready category/5價案、unknown 0/0 HistoricalDataRequired、enriched 1/5、rolledback 1/5、restored 1/5；其餘ReadyForEstimation。缺可信結案日保留原資料但不具新版歷史資格，非資料遺失；合成日期/JSON非真值，未驗全部舊寫入、正式336可用數或正式DB備份。回滾保留欄位，舊版不保證新版防洩漏。
- 下一步E05固定展示候選、揭露限制及必要驗收；E02/E03正式BLOCKED、#5 OPEN，不降門檻，Auto/LLM/部署暫緩。無產品/SQL/演算法修改，未改共享分支、正式DB、9974。

## 2026-12-03 — D068 / E04-R06 有資料 migration 與舊版回滾（執行中，非 PASS）

- 研究commit ec457b1f43e505729649c781fc656441cf2c1318，tests/E04MigrationRollback 與專用 workflow；實際凍結舊版EF schema、6建案/5核定/6標單/5交易/2版本/2runs，兩支原SQL、全表雜湊、實際新舊API readiness、舊EF更新、保留新欄回滾及獨立備份還原。詳D068 tracker commit 95cca727b9aa3a9de521d5870d00887fdc636339。
- CI run47075978597/job144147200073 已啟動，查核時in_progress；容器及環境已成功，build中，尚無正式測試結果。固定合成日期/JSON sentinel，非真實資料或完整舊寫入保證；預期缺可信結案日即無新版估算資格，禁止捏造回填。
- 下一步核實CI結果/必要修正後再E05；E02/E03正式BLOCKED、#5 OPEN，不降門檻，Auto/LLM/部署暫緩，未改共享分支、正式DB、9974。未變更產品、SQL或演算法。

## 2026-12-03 — D067 凍結可追溯RC資料受控估算／異常評估（執行PASS；正式準確率仍BLOCKED）

- 研究commit e834756e99cb4df92ec565116f2cdc73d036ff5b，tests/D067TraceableAccuracy及workflow；D062公開價三CSV SHA核對，未調生成器/模型。96案固定分割24 train（24 geometry group各1變體）、24 test（12 group A/B）、24鏡像與24 train兄弟不使用，住宅/廠房各12 train/test；無群組交集。隔離PG16直接seed 672價列/288材料交易；2026-01-22/23/25 eligibility日期僅測試假設非歷史。D063基地幾何，固定同月份公開預算價；不使用私有價、未計價及地下工項。詳D067 tracker commit e69528b5a102a4fee7df460fd185acd3d4e37e13。
- CI run47058382548/job144087426110 SUCCESS，648實際C#呼叫（72 control/576單scope倍率注入），無Gray、參考範圍不隨觀察變、無holdout洩漏；3既有警告，artifact15695234822已上傳未另下載。現行Top8 MAPE混凝土12.07%/鋼筋13.21%/指定結構價10.26%，100%覆蓋；同用途12案密度中位數12.17/13.20/10.37%，三組paired bootstrap差異95%描述區間皆跨0；P15–P85涵蓋50/45.83/50%，數值≤15%不代表實務達標或優於基準。
- 每scope 24控制/192注入，Precision93.18/92.74/93.14%、Recall85.42/86.46/84.90%、FPR50/54.17/50%、Accuracy81.48/81.94/81.02%，±50%各48全檢出，注入8:1，無真實異常標籤，90/90/5未達。保留現行A，紅燈僅複核，不再同族調參。
- 下一步回E04-R06有資料隔離migration（source_evidence_json/close_date）、readiness/舊app相容與回滾，再E05展示候選固定及揭露限制。正式E02/E03 BLOCKED、#5 OPEN；不替換原336，不改共享分支/正式DB/9974，不降標準，Auto/LLM/部署暫緩。

## 2026-12-03 — D066 私有價格敏感度與實際C#量價口徑（受控PASS；正式準確率BLOCKED）

- 本機D065 ZIP及五SHA核對、1752組；96案D13量/原成本/288成本與既有CSV吻合，新增普通模板替代及原位土方開挖各288成本，共576新增，非匹配核定價、不併總價。SD420W及不同強度混凝土等拒用；日期地區/工料口徑仍不足。私有價格敏感度XLSX及另獨立RC001公開參考價28列匯入樣本在對話交付（詳D066 tracker commit 2b1ca71d76cc53ab1b43a8a7236d11de3af1ef91），公式錯誤掃描0/ZIP CRC PASS，未上傳私有資料；本機樣本未直接跑C#，CI用ClosedXML重建。
- 研究commit 7092ffeef14903368125734c500961cfab3e6f0f，tests/D066BoqContract及workflow；下載凍結D062三CSV SHA核對。CI run47048883419/job144055445814 SUCCESS，322/322斷言，96份實際C#解析2688列、RC001/049各2版本隔離PG16持久化102列及8 runs，全Gray無歷史。RC001分列13085.899kg/83.564m3/970728.55，D13合併版只見3815.10kg（排除9270.799），價不變；RC049分列4519.999kg/28.948m3/336994.82，合併只見1368.90kg/336994.81（捨入0.01）。既有複合量排除而價格採計，合併不可當完整材料量。未計價及地下範圍不入sheet。3既有警告、artifact15691829009已上傳。
- 下一步有限收束D067：分列料工及地上指定範圍可做展示受控估算/異常口徑、A/B組不跨分割；若仍無獨立真實資料，不反覆同族調準確率，接E04-R06資料遷移及E05驗收。正式E02/E03 BLOCKED，#5 OPEN，不降門檻，未改336案/正式DB/共享分支/9974；Auto/LLM/部署暫緩。

## 2026-12-03 — D065 真實標單條件式價格參考（本機驗算PASS；正式校準PARTIAL）

- 按使用者要求重讀私有ZIP，CRC PASS，21 XLSX/105 sheets及5 XLS/24 sheets（FreeXL），9641候選、2339正量價額、2335乘積差<=1元，10檔；一對229/230去重明細重疊99.57%，保守合9來源群。1752同名/規格/單位分組、102組>=2群、56組>=3群；群內不同單價中位及跨群等權，非獨立建案/正式盲測。未確認最終sheet、日期/地區/完整口徑；無C#實測。本機私有資料與價格/明細不公開。詳D065 tracker commit ab4aa7663109c828190b5abff969372281e513e2。
- 96個D062相同幾何重建，SD280 D13指定範圍以3群實際候選連工料價取低中高敏感度，只取代D13料+輔成本不重加工資；其他鋼筋、混凝土/模板/四種D063項不硬套。RC001總重核對既有例、獨立逐根96量與288成本PASS；未逐檔核對全部D062 CSV。私有ZIP含1752清冊、96案情境、摘要/實際掃描校準腳本/SHA，CRC/hash PASS，透過對話下載、未上傳GitHub，禁止公開分享。原D062–064資料不變、history_eligible=false/full_contract_total空白。研究HEAD仍5a0ffbb162cf04639ab36f3bf22d5a790e424827。
- 下一步有限延伸可匹配實際價格並檢查日期/工料/規格，無匹配保持未計價，校準不當獨立測試；D065 Excel/C#口徑整合尚未執行，再接E04-R06/E05。E02/E03正式BLOCKED，#5 OPEN，未替換336、正式DB/共享分支/9974，Auto/LLM/部署暫緩。

## 2026-12-03 — D064 基礎/土方/外牆指定範圍算量（受控PASS；價格校準PARTIAL）

- 研究commit 5a0ffbb162cf04639ab36f3bf22d5a790e424827，tests/FoundationEvidence/{sources.json,generate.py,verify.py,README.md}及workflow。下載凍結D062/D063 artifacts核對三SHA，不重跑舊研究。D063 336列價格仍空白：查臺南重劃計畫乙種圍籬及舊補償手冊門窗/捲門/落水管，規格年代/口徑不合，記錄拒用原因。詳D064 tracker commit ea83bb3b24418753ddf7d82855eca19203cada91。
- 同2026-01-22臺南公開土木預算175混凝土2482+568.50=3050.50/m3（壹.35）、280 2775+641.50=3416.50（壹.37）；文字核對成功、截圖失敗，非私案市場價格。96個格網假設獨立基腳/墊層/地下柱墩/矩形坑/原位回填/側模，外牆清跨梁下扣開口及單面防水；無地質或結構核定、非開挖施工方法，基礎配筋/地梁/地坪/擋土降水/運棄/填土採購/過梁錨定/屋面防水/其他工種明列未估非0。只計三混凝土分項，地上D062不變。
- CI run47042616661/job144034474845 SUCCESS，13776配置、1056彙總列（576有價、480未計價）、864排除紀錄，獨立閉式彙總/全部來源ID、價格拆分、金額及SHA核對。RC-001 73.008m3挖方、3.600墊層、14.580基腳、1.094柱墩、53.735回填、42.120m2側模、270.120m2牆/單面防水，僅三混凝土分項64532.02元。artifact15689346011五檔已上傳未人工下載。
- 下一步D065有限收束D062/D063/D064證據包，對齊產品料/工及結構價口徑；有價且同範圍可作受控資料，未計價獨立揭露不得送R08補算或視為全工程金額。優先新Excel及實際C#解析/估算口徑測試，非真實準確率；再E04-R06遷移/E05整合，不無限擴充104碼。E02/E03正式BLOCKED，#5 OPEN，未替換336案/正式DB/共享分支/9974，Auto/LLM/部署暫緩。

## 2026-12-03 — D063 全工項證據清冊及實體配置（受控算量PASS；價格與工程核定未完成）

- 研究commit b744fd8b6b7e62c6bf096a7eed8b18bfcbb461ba、欄名修正c076ed54afc229179afbba58a5a081bfba67a2a8，tests/BoqEvidenceRegister/{rules.psv,build.py,verify.py,README.md}及workflow。住宅100/廠房67實際碼，104唯一型錄碼、204 cohort記錄（167有觀測、37廠房未觀測）、167680舊列；每碼個別算量輸入、規格/價源需求、避免重複警語。舊資料WORKFLOW_ONLY，不升格，8 cohort×code局部D062、6 pilot、153待證據（非工程完成數），清冊非全面實作。詳D063 tracker commit f9f048386fb60a733b2b30f3950c40da3ebf05a7。
- 96案新實體配置4176紀錄、336彙總（96圍籬、96固定窗、96立管、48捲門），指定基地外擴、門窗逐開口、四角垂直立管；計件整數、圍籬門含一次、住宅留入口不估，配置及水力/防火/結構未核定。RC-001圍籬65.80m、窗23樘、立管39.6m；新價格/金額全部空白，0 priced、history_eligible=false、未併入D062金額。參考臺北01564與水利署02300、南投預算原則；D062臺南PDF文字再次核對但截圖失敗，保留原樣，土木模板/結構細部/幾何面積非核定。
- 首輪run47041350351 FAILURE（驗證欄名KeyError），修正後run47041419378/job144030417826 SUCCESS，清冊/4176配置/336量彙總、唯一ID、價格留空與3 SHA核對，artifact15688373669上傳未另下載。無C#模型或DB修改。
- 下一步D064補4項pilot匹配規格、地區/日期/口徑的單價，無證據保持未計價；再有依據擴充基礎/土方、牆體、防水等，優先核心完整指定範圍及展示所需多工種，不無限擴充。新資料未外部核定，不替換336或宣稱真實準確率；E02/E03正式BLOCKED、E04-R06暫後、E05未驗收、#5 OPEN，Auto/LLM/部署暫緩，未改共享分支、正式DB、9974。

## 2026-12-03 — D062 可追溯RC指定範圍BOQ原型（生成及獨立算量PASS；工程/價格校準PARTIAL）

- 研究commit d9dd0d1bffc81c4a556372437da2a1e6abddb4d5，tests/TraceableRcBoq/{generate.py,verify.py,sources.json,README.md}及workflow。96格網情境（住宅/廠房各48）、1536構件分組、2688明細，零亂數，全量來源/規格/單位/公式/料工計量口徑；SYNTHETIC、history_eligible=false、engineering_validated=false，無假歷史日期。詳D062 tracker commit 6272871b79a5e1dd96f31bae1a04e7f2aab85980。
- 同臺南2026-01公開土木預算代理（1/22表、1/23發函）：混凝土280 2775+641.50/m3，SD280(#3~5) 17.25465+9.515/kg，SD420(#6~9) 18.30302+9.515/kg，甲種模板550.50/m2；鋼筋材料charge含參考耗用因子非實際採購量，施工/輔助不重複量，模板合併價一次。1月表文字成功、截圖失敗；另4月表截圖成功未使用。鋼筋台北參考圖截圖確認D13=.994、D19=2.250kg/m，03110模板接觸面計量。價格不是民間決標、市場分布或建築模板校準。
- 矩形地上RC板梁柱及模板交接扣除，D13板雙向雙層及簡化箍筋、D19梁柱直段，板筋搭接及箍筋彎勾是假設，梁柱錨定/搭接/耐震細部及荷載未校核；基礎/地下室/牆/樓梯/開口/其他工種未涵蓋，非完整合約或可施工圖。CI run47039677218/job144024555444 SUCCESS，獨立逐構件枚舉Decimal核對1536/2688及SHA、兩次diff一致；artifact15688182148（四CSV/來源/manifest）上傳未另下載。RC-001 327.6075m2、83.564m3、13085.899kg、601.140m2、指定範圍直接費970728.55元。無新C#模型/匯入驗證。
- 下一步D063先審查新RC原型設計假設及價格適用性，列完整明細適用範圍與證據清冊（舊住宅100/廠房67碼），優先以可追溯算量/實體件數及匹配價源擴充；無證據保留OutOfScope/workflow-only。尚無外部工程核定，禁止替換原336資料/舊實驗成績或直接發布為歷史。E02/E03正式BLOCKED、E04-R06暫後、E05未驗收、#5 OPEN，Auto/LLM/部署暫緩，未改共享分支、正式DB、9974。

## 2026-12-03 — D061 模擬標單逐明細可信度稽核（來源及算術可重現；未通過工程校準）

- 使用者要求包含所有明細的生成可參考性，暫緩E04-R06 migration；研究commit 37042a695a0192aeae4a32a1373e2b22a5b69bf8、稽核trace修正 fc4a08d60cb56f3cf9b994e732465dc3fb77bc5d，tests/SyntheticBoqAudit及workflow。首輪run47036678783 FAILURE（trace KeyError），最終run47036796086/job144014913504 SUCCESS，artifact15686227530（summary/item-audit/component-audit，未另下載）。詳D061 tracker commit 1bccf9a5bf68153a979b61713fd1024ae7d77100。原生成器/模型/DB不變，無C#估算重跑，無私有資料上傳。
- 住宅300案143700列/100工項碼、train210案101166列、5564 train注入，manifest與既有hash CRLFEquivalent。58089計件單位候選列中58026非整數（train40780），359列Decimal金額差0.01；全量lineage/單位/分割核對。住宅核心密度及其他通用單位係數、模板位置、隨機分配與共用單價區間非工程量價依據。廠房180案23980列/67碼，train126案16786列，9來源hash 8 exact/1 CRLFEquivalent；10000計件全整數、適用性及量價核對；仍為假設代理及共用單價，核心料價未明列相應工資，不是完整結構價。現有DB未逐列對照，不得稱真實工程。
- R28 480情境1920列、4320構件獨立Decimal算量核對、4 CSV exact hash；簡化RC板梁柱/縱筋及板筋，排除基礎/牆/樓梯/箍筋/搭接/錨定/模板等；價格為假設。原鋼筋.995/1.580/2.230 kg/m，若視為D13/16/19，台北工務局2021.10參考圖為.994/1.560/2.250，需新批次明列規格及標稱質量，不覆寫舊結果。已查水利署03210/03110、南投預算書編列規則、主計總處CCI（詳D061來源），未取得實際逐工項行情/完整圖量，不能宣稱校準。
- 下一步優先可追溯BOQ生成規格：每項適用條件、實物量公式/設計來源、規格單位、工料口徑/可核對價源日期地區、整數計件、分攤與重複控制、未配置/缺資料區分。先核心RC指定範圍含模板/料工，未有證據項workflow-only/OutOfScope；新批次獨立驗算，保留舊資料/成績，不以改善MAPE為生成目標。E02/E03正式BLOCKED，E04-R06暫緩、E05未驗收、#5 OPEN；Auto/LLM/部署暫緩，未改共享分支、正式DB、9974。

## 2026-12-03 — E04-R05 匯入錯誤恢復及私有重播工具（受控PASS；真實C#相容性PARTIAL）

- 研究功能commit 951eb0288ed8519a16173001676a3727828328c6；TenderImportError.vue、WorkbookSheetPicker.vue、AnalysisCasesView.vue、AnalysisCaseDetailView.vue、FinalBidView.vue修正提示與重選流程，不擅改未知值、不跳過明細；tests/E04PrivateReplay唯讀真實parser逐sheet（250000格/張、100MiB/檔），匿名彙總無DB/API。原私有ZIP CRC PASS 26檔（21 XLSX/5 XLS），本機無.NET且下載DNS失敗，未實際C#重播真實資料，勿上傳公開CI。詳D060 tracker commit 4e32492e59275657ca01ec84e5d46453e0e37373。
- 首輪CI run47034252351/job144006372555 FAILURE（重播/API先PASS，新增版本瀏覽器response超時，根因未完全確認）；modal限高、body捲動/footer及診斷修正 e53724a0b550d0aa43834da8c6d7a77c421ed711。最終run47034708792/job144007895395 SUCCESS：合成ZIP 2檔4 sheets（1有4列/2空/1缺cache拒絕），新案件及歷史草稿400清單不變，修正歷史Draft四列522000；preview/inspect定位G2，實際Chromium選檔/選sheet/inspect/submit拒絕且modal顯示修正指引、V1與run不變；重新選檔、inspect及提交200、恰2版本V2 current/V1保留、零pageerror。artifact15685194169兩PNG及log未人工審閱；新案件/歷史草稿為HTTP非瀏覽器測試。R04必要回歸最終run47034708732/job144007895066 SUCCESS、artifact15684932334。3既有警告。
- 下一步E04-R06隔離有資料schema的R09來源證據/close_date migration及rollback、既有核定/行數/雜湊/readiness，禁止操作正式DB；真實C#重播仍PARTIAL，工具已在合成ZIP實測，可信私有.NET10可使用。E05固定展示版，E02/E03正式BLOCKED、原門檻不降，Auto/LLM/部署暫緩、#5 OPEN，未改共享分支、正式DB/9974。

## 2026-12-03 — E04-R04 算術複核前端及真實HTTP整合（受控PASS；正式未合併）

- 研究commit 19061f4dc7dc47b94146fcd0a1a6e3e28c269227，新增ArithmeticReviewCell.vue及types/arithmeticReview.ts，AnalysisCaseDetailView.vue版本工項三態及全版本筆數，FinalBidView.vue歷史卡顯示原金額與同一複核。差額=標單－公式，與統計燈號獨立、不改核定/寫入/演算法/DB schema；缺舊API欄位顯示未評估（靜態核對）。詳D059 tracker commit 92420b6f64cf8a795db2c619cc90333e72152125。
- CI run47022010991/job143965792423 SUCCESS，隔離PG16，.NET10 publish、vue-tsc、Vite、真實Chromium/HTTP，5合成核定案20明細10交易、模擬前日核定。V1 1一致/1待複核/2未評估（純工資cache8000對公式9000、差-1000），1000kg/100m3/348000 Green；V2 2一致/0待複核/2未評估，1500kg/150m3/522000 Red。兩版本四Run、各5參考、舊V1結果恢復，歷史All實際顯示2一致/2未評估，零捕獲pageerror/HTTP≥400。3既有警告，artifact15680431519三PNG已上傳未人工視覺審閱。實際multipart非瀏覽器檔案選擇器；非真實準確率或展示主機驗收。
- 下一步E04-R05優先缺cache恢復與真實匯入相容性，原始標單仍在本機但無dotnet/psql/docker，勿上傳公開repo/CI；建立私有C#重播工具，若不能執行標PARTIAL；再做已有資料migration/回滾及readiness必要驗證。E02/E03正式BLOCKED、原門檻不降，Auto/LLM/部署暫緩、#5 OPEN，未改共享分支、正式DB、9974。

## 2026-12-03 — E03-R12 真實樣式適用率及研究收束（本機代理查核完成；正式E03 BLOCKED）

- 研究commit ecff32ed919df31b23e7e99762d5909e8c61c572，tests/E03SourceApplicability/{scan.py,README.md}，提交程式blob cc458c618f7fdbfa1fad018923248a707854d072與本機實際執行檔一致。私有ZIP CRC PASS，21 XLSX/105 sheets；39唯一欄位表、35有候選列、24歧義表頭事件、17檔7438候選列（含模板，分母不同R08/R10）。展開20744共享公式格，未解0；金額公式5171、數字cache5110、無61。R11 OOXML Decimal代理1052一致/0不一致（14.14%候選列、20.34%公式列、7檔），6386不適用：單位1541、缺有效數字/非正4170、公式/輸入673、其他/精度各1。非C#實際匯入、非核定工作表、非工程真值/精度；不含5 XLS。詳D058 tracker commit ffccfc37c6a2b3e4e8ab4a1aaed8b8675adb0dbf。原始檔/識別明細未上傳；無新CI/C#或產品修改。
- 實際數量、變更、核定、決標/結算、單價分析及面積關鍵詞上下文為契約、現場需求、局部估量/備註或應附文件，未取得獨立核定量價與正常異常標註成套證據，部分契約明示標單量僅供參考；不外推公司所有資料。E02/E03正式BLOCKED，原門檻不降，停止同族合成調參，保留現行A與研究對照；R11僅輔助複核、不可當主分類器或宣稱整體100%。
- 下一步E04/E05有限展示整合：私有環境C#真實樣式重播/缺cache恢復，UI分開顯示算術複核與統計結果、HTTP/版本/readiness必要回歸、有資料migration及回滾演練；只重跑受影響項目。尚未合併共享分支或部署，未改正式DB/9974，Auto/LLM暫緩、#5 OPEN，不視為整體結案。

## 2026-12-03 — E03-R11 保守來源算術複核（受控回歸PASS；正式E03未達）

- 功能commit eb076653cb20a4ba2018168a691af7bd8f0af78c、Models using修正ded436c6fbe03868f894ff28d147824a53b7d25d、CI trigger修正47a3ce74995178bc2f67c7e5a1887c5222ae4801。BidArithmeticReview/BidArithmeticReviewDto、AnalysisCaseDto/AnalysisCaseService.ToItemDto及FinalBidQueryService新增唯讀arithmeticReview。僅未改值WorkbookCells v1、數字Qty/Rate及同列乘法/ROUND 0..8、正量價非負金額非總價列舉單位；容忍max(1e-8,abs(expected)*1e-12)，>1e12及不確定近中點不判。Consistent僅算術、NeedsReview非弊端、NotEvaluated非正常。快照僅比對三數值，不代表所有人工文字/單位變更可識別。無新migration但仍需R09，未改燈號/核定/DB資料，未接UI。詳D057 tracker commit aa8d2a559d1ad78c0aa70afda174457e557095b0。
- 首輪CI run46934860991/job143653609359 FAILURE（缺Models using CS0246，未執行）；修正後run46934923326/job143653838170 SUCCESS，隔離PG16 256/256斷言、3既有警告。240新合成列、實際雙匯入與查詢各240（不是480獨立列），60正常公式、60cache+10、60同步變動、60固定金額/折讓/式。120 Consistent/60 NeedsReview/60 NotEvaluated，適用180/240=75%設計值；局部算術TP60/FP0/TN120/FN0，若同步變動亦算注入異常則僅60/120=50%召回，不是真實工程精度。人工改Qty保留快照並不評估，legacy/invalid/converted/不同列不判，無交易/分析Run寫入；artifact15637054964已上傳。
- 下一步R12有限收束：本機量化真實樣式可適用公式覆蓋、確認獨立量價核對證據是否可得；必要整合唯讀複核提示及統計結果但不混同語意。真實標註不足則正式E03 BLOCKED，原90/90/5不降，停止重複合成調門檻。真實C#匯入相容、XLS/XLSB、HTTP/UI、readiness、已有資料migration及完整發布回歸仍待。E02正式未達、Auto/LLM/部署暫緩、#5 OPEN，未改共享分支、正式DB、展示主機、9974。

## 2026-12-03 — E03-R10 比較精度與匯入相容性（受控回歸PASS；真實相容性PARTIAL）

- 研究commit ff2e94af3f2666b5d21f7cab3f6e87c06c4bbe70；MajorCategoryPriceRangeService及TwoAQuantityAnalysisService觀測值採Math.Round(value,2)與既有兩位區間比較，ToEven，raw觀測/分位/權重/guard不變。無新migration，仍需R09遷移。詳D056 tracker commit 1642b7f9d90b468dc1f4fd0d4ef033a779c0804a。
- 重新本機讀使用者ZIP 21 XLSX/105 sheets，37唯一欄位表、7107候選列，R09嚴格規則OOXML代理檢查57列（0.802%）/5 sheets/3 files可能拒，64格（amount缺數字cache55、rate缺數字cache7、amount/rate非數字各1）。非實際C#真實匯入成功率，不含5 XLS、未核定最終工作表。維持嚴格拒絕，未上傳原檔。
- CI run46934434641/job143652059062 SUCCESS，123/123斷言、隔離PG16，3警告仍存在。實際5歷史Draft/人工對應/工資排除/Publish、同日Gray前日Green、1.5倍Red、版本及歷史不變；新增6版本三scope原值和燈號18/18，偶數尾位點區間±.004/.005 Green、±.006 Red，非通用±.005規則。CSV實際保留1.234/10.123/12.491782且ConvertedValuesOnly；多欄唯一ROUND及人工指定值一致、來源I2，非選定欄可非數字、選定F2非數字拒。artifact15636406671已上傳。
- 下一步R11保守算術複核候選：來源同列乘法或明確ROUND、快照與現值一致；未知/固定總價/折讓/舊格式/人工變更不直接判錯，分開統計可適用、檢出、誤報及不適用。真實標單相容性PARTIAL、XLS/XLSB未測、UI/HTTP/readiness/人工修改/有資料migration待驗證，缺cache需確認流程及私有環境真實C#重播。E02/E03正式未達、原門檻不變、Auto/LLM/部署暫緩、#5 OPEN；未改共享分支、正式DB、展示主機、9974。

## 2026-12-03 — E03-R09 原始數值與公式證據（研究候選回歸PASS；正式未合併）

- 功能commit 19f204b3759d6e5c5ac15ea0f72bffd3c436e32d；測試編譯修正 c213d637296c216548e41254ed245d8147d3e7c5。TenderExcelParser/TenderNumericEvidence讀選定欄typed numeric或合法數字文字、公式只採儲存數字cache，不重算；非空無法解析/無cache拒絕並指出儲存格。來源JSON保存地址/種類/讀值/公式/格式/觀察文字，舊格式ConvertedValuesOnly，非cache正確性保證。DTO、FinalBidItem、AnalysisBidItem、DbContext、兩匯入服務保存快照。scripts/migrations/20261203_research_source_evidence.sql新增兩表nullable text、可重試；舊資料null不回填，先migration後app，回滾app先保留證據。詳D055 tracker commit e302d669e252573d729a5427ccf39dbddcb50ff0。
- 首次CI run46933762561/job143649596051 FAILURE（測試XML Remove CS7036），修正後run46933822649/job143649825485 SUCCESS，隔離PG16 127/127，2既有CS8602＋新增格式可能null CS8600警告。artifact15635521307已上傳。兩路徑12列及快照、公式、精度核對；1.234/10.123/12.491782，總1066.491782（摘要1066.49），五歷史參考及已四捨五入觀測Green。raw觀測與rounded範圍邊界尚未測，勿聲稱完全一致。模擬舊schema migration兩次，直接建立60筆legacy-like null，不是真實有資料遷移。cache改25保留25；缺cache拒絕兩路徑無新增；「未定」拒絕，真空白可補算。未全套回歸、未測舊格式及UI/人工修改。
- 下一步R10先驗證真實樣式相容性（R08掃描55候選公式缺cache，嚴格策略可能拒絕）、量價區間比較精度，再限定算術適用（同列乘積/明確ROUND，固定金額、折讓、未知、人工改值需確認），以合法及錯誤例受控驗證。不以快照當真值。合併前需舊格式、人工修改、readiness/明細/UI/發布回歸及有資料schema演練；E02/E03正式未達、Auto/LLM/部署暫緩、#5 OPEN。未改共享分支、展示主機、正式DB、9974。

## 2026-12-03 — E03-R08 明示金額採計修正（研究候選回歸PASS；正式未合併）

- 研究commit 2df23f7fefee8794986a5f3985ddb75fdd233305；新增BidLineAmountPolicy，Amount非null保留含0/負值、null且正量價才補算、不可補算null；套用AnalysisCaseService、MajorCategoryPriceRangeService、FinalBidImportService、ProjectManagementService、FinalBidQueryService。僅已納入明細，非核定負值合法；不改Publish gate、量資格、非正工程總額防護、前端/DB。舊聚合無法補算仍貢獻0，摘要可識別未定價。詳D054 tracker commit 4ef0d715e16f130b0bbc819c607a418e8d9e7259。
- 本機重掃使用者ZIP內21 XLSX/105 sheets，37張唯一量價欄、7107候選列、0金額3213、負2、公式1128（ROUND253）、式1434、無金額無公式2014；零/負未見同時正Qty/Rate，另5 XLS未掃。非正式解析/核定明細，不推論實際受影響率；原檔未上傳。
- CI run46933325301/job143648055349 SUCCESS、83/83斷言，隔離PG16；R07十二列已填1036.49，舊採計1141.49→新1066.49（僅補算30、消除非正值額外75）；實際匯入及建案摘要一致、分析Gray、另5個直接建立的隔離核定歷史各1066.49，中位同值Green，無材料交易改動。artifact15634756378已上傳。GetReadiness/明細價格貢獻僅編譯靜態，未單獨執行；未全套UI/Publish回歸。R07舊行為預期須固定舊commit。
- 下一步R09原始數值精度與公式/計價來源證據（區別顯示與原值、空白與解析失敗、特殊計價待複核），評估新增欄位migration/相容/回滾；合併前核實舊值口徑、Qty/Rate人工修改與Amount保留、readiness/UI/發布一致性及真實影響，勿批次改原資料。現有R08無migration，回滾研究commit。E02/E03正式仍未達，Auto/LLM/部署暫緩、#5 OPEN；未改共享/展示主機/正式DB/9974。

## 2026-12-03 — E03-R07 實際解析及金額採計稽核（OPEN）

- 研究commit 4e59cbe68afa96ed0073ea86a859347bb8fd3e1c；CI run46932936536/job143646616661 SUCCESS，隔離PG16，實際Excel解析、歷史Draft/待偵錯匯入、兩金額resolver反射與實際價格Run，69/69行為斷言，12明細存兩表、排除1小計、無歷史交易、無核定歷史Gray；artifact15634985566已上傳。詳D053 tracker commit a4aafe338f7f157f7409d13aefa33ba8780f1804。
- 研究、展示候選0db9b48、共享開發2d574e8靜態核對皆有顯示值解析與正金額優先邏輯。R07實測：固定不一致25→25無DataIssue、ROUND整元4→4、九折27→27、議定800→800、負折讓−10→0、零0→30、缺值null→30、負金額−5→30；原量1.234/單價10.123解析1.23/10.12。已填金額1036.49→採計1141.49，差105含缺值補算30及非正值處理75；非真實工程差率。未保存專用原始值/公式/金額來源欄位，不宜全表直接套算術檢查。
- 下一步R08優先確立金額來源/口徑：顯式有效金額（含0與經確認有號調整）、空白補算、語意不明人工複核；歷史/待偵錯採一致規則，先核對真實樣式與發布/更新/分析受影響範圍，再研究分支修正和回歸；migration/相容/回滾若需新欄位必須處理。不重寫正式資料或部署。E02/E03正式未達、Auto/LLM暫緩、#5 OPEN；本輪未改正式產品/DB/部署/9974，行為PASS非修復PASS。

## 2026-12-03 — E03-R06 算術一致性獨立證據診斷（OPEN）

- 研究commit b31c13441f02d0177984464d19b5e08ca2a4946c；CI run46930200965/job143636392512 SUCCESS，重用R28 artifact15632114247，四CSV hash及480範圍/960原C#紀錄核對，無新C#或DB。每scope 160未擾動控制、160合法重新計價算術控制、1280算術不一致及1280同步修改注入，共8640觀測，非獨立工程。artifact15631797880已上傳。詳D052 tracker commit 02c7a55148f28ad46e28113ded6cb0a975be787e。
- 算術檢查僅適用明確Qty×UnitPrice明細、小數2位四捨五入及>.01差異，三項各1280/1280不一致查出、同步修改0/1280、原控制及合法重新計價各0/160。A Top8配R04紅燈規則OR算術，Recall 42.50/42.97/43.44→71.25/71.48/71.72%，控制紅燈率6.25/8.125/23.125%不變；黃紅OR算術Recall78.98/79.73/78.91%，控制複核31.875/25.625/36.875%。E0價校正探索紅燈OR算術Recall71.41%、控制紅燈率3.125%，非新獨立驗證。樣本注入:控制16:1；假設10%盛行率A合併Precision僅55.88/49.43/25.63%，不是實際精度。原90/90/5未達，不能判定責任欄位或確定弊端。
- 下一步查正式Excel解析原始金額是否保留、公式與固定總價/折讓/小數政策及算術適用列，再研究可信獨立核對資料（設計/核定量清單、單價依據、來源版本與人工確認）以辨識coherent錯誤，不再同集調門檻。E02正式BLOCKED、E03仍OPEN且真實標註不足，Auto/LLM/部署暫緩、#5 OPEN；算術為Python研究原型，未改正式產品/DB/部署/9974。

## 2026-12-03 — E02-R28 最終固定候選驗證（受控研究完成；正式E02 BLOCKED）

- 研究commit a58b513571dfa293b96e5fb7d403dfe354529a27；CI run46928955349/job143631758491 SUCCESS，160歷史/160新留出情境（80群組），960/960實際C# A/C、100%覆蓋，480組C三分位Python重現最大差0；artifact15632114247已上傳。seed2026120302同R26族加±8%合成單價波動，歷史640明細年度中位log-linear OLS價校正E/E0 Python原型先固定預測才讀留出真值，無留出單價，非市場驗證。詳D051 tracker commit 5aa403521a8ef811b5060c39bf0f1faf1f96f730。
- MAPE混凝土/鋼筋/價：A19.91/16.94/18.61%、C18.96/16.19/18.36%、D18.76/16.25/19.66%、Dstep18.41/16.18/19.76%；E價18.32%、E0價17.91%。C−D個別95%配對CI[.0013,.3757]/[−.1786,.0519]/[−1.7223,−.8866]百分點；E−E0價差+.4048 CI[.1970,.5969]，E−C CI跨0，未多重校正。C/E/E0價偏差−14.89/+8.37/+6.06%，區間涵蓋60.625/73.125/68.75%，改善非真實泛化。候選未全面優於公平基準，15%未達；不以事後最低值當正式模型。
- 依D033/D049/D050停止原定R26–R28同族估算調參，維持20%基本/15%進階，正式E02仍因真實獨立日期/真值及比較不足BLOCKED。保留A現況及研究對照，不換產品模型。下一步轉E03：讀R02–R05實證、以R28區間為診斷參考，事前固定重大異常分級與人工複核/標註、分母及可辨識資訊，原Precision≥90/Recall≥90/FPR≤5%不降，無真實標註則BLOCKED，不能把黃燈當確定異常。Auto/LLM/部署暫緩、#5 OPEN；正式產品/DB/部署/9974未改。

## 2026-12-03 — E02-R27 相同可見輸入經驗誤差下限（OPEN）

- 研究commit 8b581d04dc8455dffd332ca689592c0d69030987；CI run46923495134/job143611545652 completed/success，重用R26 artifact15625234819，3 CSV hash核對、160留出/80工程配對、480 scope與960原C# A/C結果核實、240配對相同8可見特徵及四方法三分位。不重跑C#，artifact15630730907已上傳。詳D050 tracker commit 08ff43c8582469ecf871a5547588a80cf5c1d0c1。
- 正值a≤b且相同輸入只能共同預測，知悉兩真值的最佳MAPE預測為a，下限50(1−a/b)%。R26混凝土/鋼筋/價格oracle均值15.6621/13.2104/14.5658%，個別群組bootstrap 95% CI[14.8956,16.4285]/[12.4169,14.0056]/[14.0287,15.1177]；下限>15%配對45/26/34、>20%配對7/2/1（各80）。C距下限3.90/3.70/5.32百分點。固定合成組混凝土不能達15%，但CI跨15%，非真實普遍下限、非可部署預測器，不能用oracle作達標證據。
- 下一步R28凍結C/A/D比較及若有可信估算時點價格資料則另列價格校正候選，合成指數明示外生假設或只用歷史已知資料，不可讀留出真值/單價。20%基本/15%進階不變；完成後轉E03或明示真實驗收BLOCKED。正式產品/DB/部署/9974未改，Auto/LLM暫緩、#5 OPEN。

## 2026-12-02 — E02-R26 新設計分布及價格趨勢驗證（OPEN）

- 使用者同意續行D033：20%基本研究目標、15%進階，不降低正式獨立真實驗證及優於簡單基準條件；E03門檻不變。R26/R27/R28集中驗證，不無限調參。
- 研究commit f96460cd09663dbf891dee4c751fa4459ee5a3c5；CI run46919526651/job143596769003 completed/success，隔離PG16，160歷史/160新留出情境（80群組），960/960實際C# A/C估算、固定8/80參考、100%覆蓋；D/Dstep為Python基準。seed2026120207改幾何分布，合成材料年增4%/6%、工資3%、2021起材料12%衝擊，非實際市場。artifact15625234819已上傳、未另下載；詳D049 tracker commit a25d5a75e89e5d1251dfcaeaa2791786fe975d69。
- 整體MAPE混凝土/鋼筋/價格：A21.39/17.65/19.28%、C全歷史加權19.57/16.91/19.88%、D普通中位19.64/17.22/20.15%、Dstep等權階梯19.45/17.13/20.21%。C唯一三項≤20%，未達15%；C−D個別95%配對CI[−.188,.041]/[−.492,−.156]/[−.350,−.197]百分點，混凝土未證明優於D、無多重校正。C住宅混凝土20.96%、廠房價21.66%。價格偏差A−14.84/C−17.45/D−17.87/Dstep−17.97%，合成價趨勢下系統性低估，時間權重非價格水準調整；A價MAPE較C低但差異CI跨0。不能據此宣稱混合策略優越。
- 下一步R27用已見R26 artifact核對相同可見輸入，推導配對真值知情最小MAPE（非真實普遍下限），不重跑R26；R28另凍結候選驗證。E02正式BLOCKED、E03未達、Auto/LLM/部署暫緩、#5 OPEN。未改正式產品、DB、部署、9974。

## 2026-12-02 — E02-R25 固定選案/加權因素診斷（OPEN）

- 研究commit 677362070c0bd8f51824a75f93a31af230dc4f97；CI run46914175478/job143577446560 completed/success；直接下載R24 artifact15624410914，3 CSV hash一致，480組實際C#三分位重現零超容差、最大差.01；Python診斷不重跑C#，artifact15622663046已上傳。詳D048 tracker commit 0808b670c9fdcb52b7ce124c5d1460abea01bd6c。
- MAPE混凝土/鋼筋/工程價：A Top8加權19.13/17.24/18.26%、B Top8普通中位18.91/17.02/18.04%、C全80合格歷史加權18.20/16.25/17.29%、D全歷史普通中位18.24/16.45/17.40%；固定階梯分位等權Bstep18.26/16.60/17.50%、Dstep17.37/16.20/16.86%。C區間涵蓋73.75/72.5/73.75%、Dstep70/69.375/69.375%，A61.25/60.625/61.875%。兩因素在已見合成族整體有改善空間，未拆相似度與時間各自影響，無新CI或泛化證據；均未達15%進階。
- 下一步事前凍結C/Dstep候選與A/D比較，新群組不同設計分布及非固定價時間趨勢受控驗證，避免重調R24或立即改產品；真實資料日期/真值仍缺，E02正式BLOCKED、E03未達。Auto/LLM/部署暫緩、#5 OPEN，正式產品/DB/部署/9974未改。

## 2026-12-02 — E02-R24 新種子配對基準比較（OPEN）

- 研究commit af46e5d16e33321eeccdc393e88a8fa563e82fe3；CI run46913064663/job143573471949 SUCCESS，隔離PG16，160歷史/160留出情境（80工程群組），480/480實際C#估算、100%覆蓋、零棄答。新seed2026120205同R10合成族，3 CSV本地與CI hash一致，NumPy基準複核一致。artifact15624410914已上傳、未下載逐案檔。
- 現行→全部日期合格同用途同RC普通密度中位數基準MAPE混凝土19.13→18.24%、鋼筋17.24→16.45%、工程價18.26→17.40%；配對差0.886/0.794/0.853百分點，個別95%群組bootstrap CI[.098,1.667]/[.098,1.508]/[.115,1.596]，未多重校正；區間涵蓋61.25/60.625/61.875→70.625%，MAE/RMSE均改善。兩方法未達15%，現行未優於基準，差異不能歸因單一權重，非真實工程精度。詳D047 tracker commit 0fa63d7c7fc4edc20eacb53d08dbd65f875a7b08。
- 下一步用已見R24資料做選案/加權固定因素診斷（不重跑已完成項、不將診斷冒充獨立驗證），新候選另凍結驗證集；真實結案日期/真值仍缺。未改產品、正式DB、部署、9974；Auto/LLM/部署暫緩、#5 OPEN。

## 2026-12-02 — D046 核心研究優先，展示部署暫緩

- 使用者指示先盡可能達到專案目標、不急部署。E04-R03現場版/預演暫緩；已完成E04-R01/R02不重跑。E02/E03門檻不降、Auto/LLM仍暫緩、#5 OPEN。
- 新上傳ZIP CRC PASS，26 Excel（21 XLSX、5 XLS）；未證明與舊檔hash一致。補查此前未讀5 XLS：FreeXL 5/5開啟，24 sheets全欄、18416文字/日期格、42日期樣式/格式日期命中、讀取錯誤0；結案/核定文字0，製表/估算/聯絡等日期不等於結案，施工條款不是真實核定日期，2樓地板面積文字未證明整案特徵。新增可核定完整獨立時間回測工程0。僅提交匿名統計，未上傳原始檔；詳D046 tracker commit c22a9d5ebc23b9486e317f2d5dc490a34fb235b4。
- 下一步E02事前固定新受控留出，對比簡單歷史密度中位數及現行C#；並建立真實標單可核對真值清冊，明示基本特徵/日期缺口。E03研究降低誤報及改善召回的可辨識資訊，不追同集參數或降門檻。未改產品、正式DB、部署、9974。

## 2026-12-02 — E04-R03 展示部署相容性唯讀查核（PARTIAL）

- D045 tracker commit 36b2341a5dc9e4018576d34b5776d46b05771889。即時Supabase唯讀：336非刪除Approved（住宅210、廠房126），開工/核定日皆336/336、皆早於今日核定；project_master 17欄無close_date。研究9ac4f13 EF映射及嚴格政策、nullable Migration不回填，直接部署有schema錯誤風險，僅加欄後現有日期資格0/336，可能全灰（推導非正式執行）。R17已驗隔離Migration，不重跑。
- 9973已開啟的參數管理頁面快照可見146標準單位，非fresh HTTP或版本確認；最後已知020a40c，0db9b48既有候選未確認切換。腳本會自動cutover，暫不執行。無主機SSH；下一步唯讀取得兩映像標籤、Compose目錄、回滾映像、GET health/projects/policy，再決定展示候選及預演。暫保留現場運作版，不猜日期、不執行Migration；新日期政策需可信日期或隔離明示合成fixture。Auto/LLM暫緩、#5 OPEN；未改產品、正式DB、部署或9974。

## 2026-12-02 — E04-R02 實際HTTP/Chromium整合（受控PASS）

- 研究commit 9ac4f13d90c6e0b5aab4008230cfcd2a3e4bd974；CI run46902767116/job143536596539 SUCCESS，PG16/.NET10隔離資料、dotnet publish及vue-tsc/Vite成功；五合成核定案（fixture模擬前日核定）、multipart真實HTTP上傳兩版本、實際Chromium數量/價格按鈕及歷次結果復原，無mock API。正常1000kg/100m3/348000 Green、1.5倍1500kg/150m3/522000 Red，皆精確五參考案；兩版本四Run、V1復原。三情境PASS，截圖artifact15616662149已上傳、未目視檢視。詳D044。
- 下一步確認9973實際版本、可信歷史結案日及展示相容性；研究版不能直接部署（缺日期可能全灰）。未驗證全部管理UI或正式主機，未改產品/正式DB/部署/9974；Auto/LLM暫緩，#5 OPEN。

## 2026-12-02 — E04-R01 Excel至量價異常後端整合（PASS，受控）

- 研究commit bad2f5ca791d03f83fb3701ed08b720c8d122d1e；CI run46901688330/job143532718645 SUCCESS，80/80 PASS。首次run46901646718因測試讀錯MajorPrice RunType失敗，修正後通過。隔離PG16，5合成歷史XLSX/20列，10材料人工對應/10純工資排除數量，實際發布5案、10有效交易。待偵錯Excel同日核定Gray；隔離fixture模擬前日核定後1000kg/100m3/348000均Green，1.5倍新版本1500kg/150m3/522000均Red，精確5參考案，6 Run及舊版本保留、歷史不污染。詳D043。
- 實際後端service，非HTTP/UI或真實準確率；下一步展示候選HTTP/瀏覽器及結案日期部署風險，正式DB/產品/部署/9974未改，Auto/LLM暫緩，#5 OPEN。

## 2026-12-02 — E03-R05 同觀測異真值反例（OPEN）

- 研究commit 8c025f5be75604977f7a98d15b156ad25abaae8a；CI run46900579787/job143528710591 SUCCESS，直接分析R04 artifact，40配對80控制×3scope，240交換觀測與另一控制具相同可見特徵/量價及固定參考。偏差中位35.77/32.38/34.23%，原召回=控制紅燈率38.75/41.25/38.75%，分級紅燈同為5%。刻意配平反例非真實普遍精度上限，不重跑C#或調參。詳D042。
- 不再調同族資料或擴充規格，建議轉E04展示完整流程及必要回歸；E03正式驗收未達、真實標註仍缺，分級未正式採用。依D038字典/LLM暫緩；正式DB/產品/部署/9974不變，#5 OPEN。

## 2026-12-02 — E03-R04 固定分級警示新種子受控驗證（OPEN）

- 研究commit 060ac74996a4e7d7c417d5cfdc52993e72c88fc8；CI run46898613573/job143521705843 SUCCESS，新seed 2026120204同R10合成生成族、80歷史/80留出、2160實際C#分類零失敗/棄答。事前固定10% P50超界分級，僅測試後處理。黃紅合計Recall64.69/66.41/65%、控制紅燈原38.75/41.25/38.75%；分級紅燈控制率均5%（配對CI1.25–10%），紅燈Recall48.44/49.69/49.06%。黃紅合計等同原警示，不提升辨識能力，僅分流；非真實工程驗收。詳D041。
- 不再調警示幅度追數字，不採正式規則。下一步確認風險提示展示定位、必要E04整合驗證；字典/LLM暫緩，正式DB/產品/部署/9974未改，#5 OPEN。

## 2026-12-02 — E03-R03 固定區間誤報召回診斷（OPEN）

- 研究commit 51219d18ed0977fec01b6de7c81be2527ad10af0；CI run46897775027/job143518736694 SUCCESS，直接核對R02 artifact2160筆，不重跑估算/C#。額外容許10% P50時三項控制紅燈率3.75/5/5%，召回50/50.47/50.31%；原37.5/36.25/38.75%與64.06/67.50/65.31%。±10% AUC約.61–.62，±50%約.90–.94；原區間上下不對稱及A/B控制方向詳D040。均為已見合成集描述性診斷。
- 不採正式閾值、不調參。下一步聚焦偏離風險與人工複核的判定定位，若新分級方案須先固定規則、再用新受控集驗證；真實標註仍缺。字典/LLM暫緩，產品/DB/部署/9974不變，#5 OPEN。

## 2026-12-02 — E03-R02 實際C#異常偵測受控驗證（OPEN）

- 研究commit f30ae3fa339510895ef71d685978366ac71169fc；CI run46896558260/job143514425075 SUCCESS，2160次實際量/價分類（80目標×3scope×9倍率含原樣），零失敗/棄答；80歷史案、40配對80目標，R10/R21既有合成資料、非獨立工程。Accuracy混凝土63.89/鋼筋67.08/工程價64.86%、Precision93.18/93.71/93.10%、Recall64.06/67.50/65.31%、控制紅燈率37.50/36.25/38.75%；8:1注入比例使Precision高，控制正常性未經專家核定。±50%召回89.38/95/91.88%，±10/20%約51–53%。詳D039含混淆矩陣/配對CI/方向及artifact。
- 未達Recall/FPR研究目標；下一步只診斷已有結果的區間與方向/誤報召回取捨，不擅自放寬門檻或同集調參，新規則另需凍結驗證。E02/E03真實證據仍缺；字典Auto/LLM依D038暫緩。未改產品/正式DB/部署/9974，#5 OPEN。

## 2026-12-02 — D038 自動對應率改善重啟條件

- 依使用者指示，核心估算、異常偵錯及必要展示驗收告一段落，或使用者確認已達所需成果後，才重啟字典自動對應率改善；LLM同樣延後。核心資料完整性仍須人工核對，僅必要安全修正例外。
- 下一步E03-R02；本輪只更新優先順序，不改門檻、產品、DB或部署。詳D038，#5 OPEN。

## 2026-12-02 — D037 人工審核替代字典自動化（展示優先）

- 實查研究HEAD 2e66544：Manual與合格Auto皆可建立核定歷史用量；未對應真材料可能漏量且不一定阻止發布，批次數量亦依材料ID。故延後Auto率提升、保留完整量價人工核對；價格核心不直接依Auto。近期E02主要阻塞是真實日期/真值/獨立驗證及相對基準表現。
- 下一E03-R02用已核對固定量價，LLM僅列未來候選推薦、不實作。此次程式查核非新E2E，D037詳見tracker；門檻/產品/正式DB/部署未改，#5 OPEN。

## 2026-12-02 — D036 專題展示優先（使用者指定）

- 先證明核心量價估算及異常偵錯；字典Auto改善延後，除非影響核心輸入。查核研究HEAD：量歷史依核定Auto/Manual材料及換算，漏對應會影響總量/覆蓋；價按FinalBidItems工程大項金額，不直接依MaterialId/Auto，整案發布仍有間接依賴。目標量另有預處理分類，不能把字典Auto率當估算精度。
- 展示與正式真實驗收分開：保留R21/R22結果，下一輪優先E03-R02固定真值受控異常測試，按幅度/混淆矩陣/棄答報告；必要時才做字典漏量影響對照，再展示回歸。未改門檻或產品、DB、部署；E02真實BLOCKED，#5 OPEN。詳D036。

## 2026-12-02 — E02-R23 獨立真實驗證資料資格查核（BLOCKED）

- Project/Library及Drive定向查找，三候選文件之一校對XLSX回傳119行，有核心材料但未見必要日期/面積/價格文字；配套說明為校對，兩舊XLS未解析、另一原始標單回傳HTML存取頁。原ZIP檔名不重合不足證明不同工程；本輪可核定新獨立工程0，非公司無資料證明。
- D035詳見tracker；需可信結案與可用日期、完整基本特徵、獨立工程群組及最終量/價真值。未跑新預測、不調參或重跑已驗證項目；E02 BLOCKED、#5 OPEN、正式DB/產品/部署/9974未改。

## 2026-12-02 — E02-R22 簡單歷史密度基準診斷（OPEN）

- 實際讀R10凍結合成ZIP並驗證四CSV雜湊；R21相同80歷史/80目標、同用途同RC及日期分組，Python普通密度中位數基準MAPE混凝土18.29%、鋼筋16.45%、價17.44%，低於既有C#18.57/16.84/17.77%；覆蓋均100%、基準區間涵蓋68.75%且三項RMSE較低。已見集描述性比較，未取得逐案C#值計差值CI，不宣稱顯著或真實增益。不重跑C#、不調參、不換模型。
- D033新目標20%初步/15%進階及相對簡單基準增益未獲獨立驗證。D034詳見tracker；缺可信結案日期與真值，E02 BLOCKED，E03-R02/E04/E05暫緩，正式DB/產品/部署/9974未改，#5 OPEN。

## 2026-12-02 — D033 E02 分級研究目標（使用者同意）

- 數量/工程價格MAPE≤20%為初步、≤15%為進階目標；新增同用途同結構、同可用日期與同案排除、最低5案的歷史單位面積普通中位數基準，正式未見資料須優於基準，同報覆蓋/MAE/RMSE/區間及配對不確定性。其餘門檻與安全契約不變。R21已見結果不追認達標，非業界標準，E02仍BLOCKED。
- D033詳見tracker。下一輪只做一次既有受控結果的簡單基準診斷，不重跑C#或調參；缺可信真實日期/真值仍阻塞。正式DB/產品/部署/9974未改，#5 OPEN。

## 2026-12-02 — E02-R21 凍結受控資料實際C#估算（OPEN）

- 研究commit 2e6654467f98ae2ad0bc9bbc4fd64713825a9597；R10三CSV hash 3/3 PASS，80歷史案、40對80留出情境、合成結案/核定日，隔離PG16/.NET10 CI run46836961444/job143307681311 SUCCESS，240次量價呼叫全部完成、40對預測一致、三項覆蓋100%。MAPE混凝土18.57%、鋼筋16.84%、所選工程價17.77%，均未達15%；區間涵蓋62.5/63.75/61.25%。配對bootstrap區間及逐案artifact詳D032；非真實工程精度或正式驗收。無權重/產品修改。
- D031 Chromium run46836285138已完成4/4 PASS（mock API）。下一步聚焦可信真實結案日期、獨立材料量與大項價真值及分組驗證；不調已見合成集、不擴充規格或功能。E02 BLOCKED，E03-R02/E04/E05暫緩，正式DB/設定/部署/9974未改，#5 OPEN。

## 2026-12-02 — E02-R20 分析Run整合與結案日來源（研究候選）

- 研究commit 6ab8ea0fb0c05b45d5139457eb48b1905bff0b18；CI run46836285138後端job143305425041 SUCCESS，10/10 PASS：新量價Run精確五案、量1000kg/價38000元含工資、舊Run/案件日期保留。Chromium job143305424491 查核in_progress/pending；mock API非完整HTTP端到端。
- 原始ZIP 21 XLSX105表前100欄定向搜尋結案/完工/竣工/決標/驗收等日期文字0命中，5 XLS未掃，不能推斷全部無資料；不偽造日期。D031詳見tracker。正式DB/部署不變，缺可信結案日與真實盲測，E02 BLOCKED，#5 OPEN。

## 2026-12-02 — E02-R19 匯入驗證及結案日估算介面（研究候選）

- 研究commit eb56185988ddf48b24edfe3124577711b83249bb、1e323760529be52fc5f687bf0ed7376a07ef3ddd：估算頁/批次/新分析Run/ID相似查詢與量價readiness使用結案日及實際估算基準日；舊建案基本日期/歷史Run不改寫，舊直接DTO保留相容模式。匯入回應結案日。
- 初次CI46835252905前端成功、後端11斷言後缺fixture設定中止；補齊後CI46835316479兩job SUCCESS，IMPORT CLOSE DATE PASS 15/15及前端build通過，2既有CS8602 warnings。真實執行合成XLSX匯入與日期資格測試；未驗證新Run/瀏覽器E2E或全回歸。D030詳見tracker。正式DB/部署不變，缺可信歷史結案日，E02 BLOCKED，#5 OPEN。

## 2026-12-02 — E02-R18 管理/匯入結案日期欄位（研究候選）

- commit fa8fc3fb3be04508a2b5c28c82e1ea84a7482b53：建案管理DTO/儲存/稽核、決標匯入欄位及Vue管理/詳細/匯入頁；結案日格式/未來拒絕、未知留白、舊請求省略保留、Approved鎖定、開工選填。未切換估算畫面或readiness/ID查詢。
- CI run46834522531 兩job SUCCESS，管理服務11/11 PASS、vue-tsc/Vite build PASS；兩項既有CS8602。新匯入欄位僅編譯未做實際匯入，無HTTP/瀏覽器端到端測試；正式DB/部署不變，無可信歷史結案日期可自動回填。下一步匯入回歸與估算UI切換、readiness一致性；D029詳見tracker，E02 BLOCKED，#5 OPEN。

## 2026-12-02 — E02-R17 批次估算與Migration隔離演練（OPEN）

- 研究commit ef42c549b008f35485254883ec38a027087beb97，新測試tests/E02BulkCloseDateChecks及專用CI，驗證原SQL migration保留舊案/重複執行、批次結案日/權重/缺日棄答/舊模式。Run46833577380/job143296387579 completed/success，11/11 PASS，2既有CS8602 warnings；Migration保留舊資料及重跑安全、批次結案/舊模式均通過隔離驗證。
- 詳見docs/2A_EXPERIMENT_TRACKER.md D028。下一步管理API/UI及結案日期補登；正式DB/設定/部署/9974未改，E02真實驗收仍BLOCKED，#5 OPEN。

## 2026-12-02 — E02-R16 結案日期模式候選（研究分支，OPEN）

- 研究commit 5f44ef00ceb7e8d1fcbdef6ab1fa040d33017677：nullable close_date、UseCloseDate opt-in/ExcludeProjectId、HistoricalCloseDatePolicy、相似度/量/價/批次估算接線；台灣日界嚴格較早結案及核定、缺日/同日/未來/同案ID排除，開工不再影響新模式。原模式預設保留，非正式切換。
- 實核CI run46832886647/job143294086456 completed/success、隔離PG16/.NET10，15/15 PASS（2既有CS8602 warnings）。14案中精確5案參考，年份/衰減取結案日，量1000kg/價38000元各分位相符；缺一案日期後4案棄答。批次接線僅編譯、未獨立驗證；SQL Migration未實跑（CI EnsureCreated）、前端/管理API/readiness/ID版尚未切換，未重建歷史版本或同案異ID防洩漏。
- 詳見docs/2A_EXPERIMENT_TRACKER.md D027；下一步隔離Migration相容性及批次/舊模式缺口，再規劃日期補登與產品切換。E02真實驗收仍BLOCKED，E03-R02/E04/E05暫緩，正式DB/設定/部署/9974未改，#5 OPEN。

## 2026-12-02 — D026 歷史標單統一結案日期原則（待實作）

- 依使用者決策，以最終標單正式確認且可作參考的結案日作歷史時間基準，年份相似度及時間衰減不再以開工日為目標設計；新案以估算基準日比較。嚴格歷史回測仍需確保當時可取得、排除同案，不以結案日當市場成交日期。
- 實讀0db9b48 model及唯讀正式schema：project_master日期只有start_date/imported_at/history_approved_at，無獨立結案日，不能用匯入/核定日無證據替代。詳見docs/2A_EXPERIMENT_TRACKER.md D026；下一步隔離日期契約與Migration/資料相容性設計，未修改產品、DB、設定或部署、未新跑測試。E02 BLOCKED、E03-R02/E04/E05暫緩，#5 OPEN。

## 2026-12-02 — D026 歷史標單以結案日期為統一時間基準（決策，未實作）

- 使用者指定歷史標單一律看結案日期，避免不同工期造成開工日期不可比。擬統一歷史參考資格、年份分數及時間衰減使用結案日對估算/回測日期；只用當時已結案且最終標單已核定可用的不同建案。結案、決標、核定、匯入日期不得互相冒充；缺可信結案日不得以假定工期回填，不新增工期校正或規格模型。
- 實讀0db9b48 ProjectMaster.cs，目前無結案日期欄。詳見docs/2A_EXPERIMENT_TRACKER.md D026；下一步確認真實結案來源、資料相容及最小變更與隔離測試，未實作或回測新規則。正式DB/設定/產品/部署/9974未改；E02 BLOCKED、E03-R02/E04/E05暫緩、#5 OPEN。

## 2026-12-02 — E02-R15 實際C#歷史可用性診斷（OPEN）

- 實讀現行量價及相似度服務：Approved現況候選無as-of核定日期過濾，時間權重用開工日期絕對差；歷史回測與今日可用歷史比較需區分。研究分支e715ea135742982f21585bd3fb4c22a7e3e1504b新增tests/E02AsOfDiagnostic及獨立workflow，8案最小受控RC fixture（非R10全量重播），5先前核定、3未來/晚核定/未知；隔離PostgreSQL16、.NET10 CI run46829596627/job143283072970 completed/success，15/15診斷PASS，2既有CS8602 warnings。
- 實測兩服務皆引用全部8案，反事實將3案改Draft後各5案：量P15/P50/P85 1000/1000/9000→1000/1000/1000 kg；價38000/38000/342000→38000/38000/38000元（含工資）。PASS表示重現現行行為，嚴格as-of資格仍未通過，非產品修正或真實精度。詳見docs/2A_EXPERIMENT_TRACKER.md E02-R15/D025。
- 下一步定義獨立回測AsOf日、可信首次可用日期/版本與同案排除，不直接改現況估算；E02仍BLOCKED，未跑R10全量C#及真實盲測，E03-R02/E04/E05暫緩，正式DB/設定/產品/部署/9974未改，#5 OPEN。

## 2026-12-02 — E02-R14 固定參考集合的權重診斷（OPEN）

- 唯讀336展示案、固定R02同結構較早日期Top8/min5、同一參考集合及加權分位定義；原S*T/等權/僅S/僅T，後段235/209/250共同目標MAPE混凝土14.10/13.82/13.93/14.61%、鋼筋16.78/15.57/16.82/16.75%、價15.08/14.80/14.75/15.31%。價格RMSE1839.88/2275.92/2280.55/1838.72萬元，涵蓋62/54.8/55.2/62.4%；無全面勝出者，保留正式規則。年份仍在S與選案，不能證明完全重複。
- 詳見docs/2A_EXPERIMENT_TRACKER.md E02-R14/D024；停止同展示集權重探索，下一步整理E02證據與最少必要獨立驗收，優先核對既有受控C#口徑/防洩漏契約缺口，不新增材料規格/構件模型、不重跑通過項目。缺真實真值/首次可用日，E02仍BLOCKED；JS非正式C#，無群組CI或獨立重播檔。E03-R02/E04/E05暫緩，正式DB/設定/產品/部署/9974未改，#5 OPEN。

## 2026-12-02 — E02-R13 範疇控制與固定單因子消融（OPEN）

- 依使用者範疇關切，保留規格身份/單位/工料閘門，不研究個別規格用量或市場價格預測、不新增構件特徵；數量按現有材料家族，價格按完整工程大項。核對舊144組非逐因子消融，不重跑。
- 唯讀336展示案，R02固定同結構較早日期/Top8/min5，逐項去分數並正規化。後段235/209/250共同目標基準MAPE14.10/16.78/15.08%，去樓地板面積15.69/17.99/16.13%，去基地14.44/17.50/15.42%，去樓層14.46/17.67/15.17%；去年份14.27/16.63/14.79%，去城市14.25/16.99/14.93%。去結構分數不改參考集合，不能取消硬篩選。早晚/用途差異及區間/RMSE取捨見D023，不採正式修改。
- 詳見docs/2A_EXPERIMENT_TRACKER.md E02-R13/D023。下一步留E02固定參考集合檢查時間/相似度權重的邊際作用，不掃參數或新增規格模型；JS展示診斷非C#或真實驗收，缺獨立真值/首可用日/群組CI/獨立重播檔。E03-R02/E04/E05暫緩，正式DB/設定/產品/部署/9974未改，#5 OPEN。

## 2026-12-02 — E02-R12 樓板厚度來源與欄位可用性（OPEN）

- 原始標單ZIP CRC PASS，重掃21 XLSX：廣義121格16檔28表；R11的42格未保存精確清冊，不能逐一重現。10格重點線索含局部加厚建議、層間塞、間距、止水墩、碎石、鋼承板及同案DS多規格，0可核定全案單一樓板厚度；5 XLS未重掃內容。尚無核定圖說、完整分區及投標前可用日。
- 不新增厚度必填欄、不以目標總量反推設計特徵。詳見docs/2A_EXPERIMENT_TRACKER.md E02-R12/D022；下一步先核對既有研究、僅做尚未完成的固定單因子消融，分群/配對診斷，不重掃參數或急推E03。R12只來源審查，無新模型/C#或真實驗收，正式DB/設定/產品/部署/9974不變，#5 OPEN。

## 2026-12-02 — E02-R11 設計資訊可辨識性與取得性（OPEN）

- 重新讀取並核對R10附件四CSV hash，固定2018–21歷史80群組各選一案、2022–23留出40對80情境，反轉歷史A/B作敏感度；研究C基準與假設已知厚度整案篩選均80/80可估。MAPE19.27/17.23/18.32→3.99/4.48/4.21%，反轉18.57/16.84/17.77→3.94/4.43/4.16%；原模型40/40對預測一致，厚度篩選40/40對不同。刻意聯動厚度與配筋等設計、非獨立投標前資料或真實精度；廠房區間涵蓋部分退步。
- 真實ZIP定向掃21 XLSX105 sheets：厚度文字42格8檔、梁柱尺寸2格2檔、跨距/載重0、圖說引用7格5檔；非核定全案特徵，5 XLS本輪未掃。附件2A_R11_feature_audit.zip可重播，未上GitHub/CI，非正式C#。詳見docs/2A_EXPERIMENT_TRACKER.md E02-R11/D021。
- 仍留E02，先核實厚度文字及特徵投標前取得性/計量口徑與真實配對，不能直接新增必填欄或宣稱達標；E03-R02/E04/E05暫緩，正式DB/設定/產品/部署/9974未改，#5 OPEN。

## 2026-12-02 — E02-R10 真實標單單價與可驗算RC受控配對情境（OPEN）

- 重新唯讀21 XLSX105 sheets，嚴格唯一欄、材料特徵/相容單位/正值算術篩得28候選（11混凝土/17鋼筋，5檔6表），0明示純材料費，單價觀察範圍均在原住宅示意band內但非校準證據；原始價格只留私有對話，5 XLS本輪未重解析。
- 建立獨立RC-PAIRED-CONTROL-1，120配對240情境、2160構件/960 BOQ/240 truth；固定可見特徵、改變假設構件及鋼筋支數長度，材料/工資獨立。Fraction生成/Decimal驗算、4 CSV hash、重新生成逐位元一致及ZIP CRC PASS。聊天附件2A_R10_controlled_fixture.zip含可重現程式及資料，未提交程式到GitHub/CI，不匯入正式庫。配對共同預測的理論最低平均MAPE15.13/13.78/14.51%，只為刻意設計反例，不是真實或正式模型MAPE，未校核工程設計安全及外部代表性。
- 詳見docs/2A_EXPERIMENT_TRACKER.md E02-R10/D020；仍留E02查真實特徵/核定真值/可用日，無真實盲測、C#新驗收或正式調參；E03-R02/E04/E05暫停，正式DB/設定/產品/部署/9974未改，#5 OPEN。

## 2026-12-02 — E02-R09 生成器內部一致性及真實標單可信度（OPEN）

- 使用者重新上傳標單ZIP，實際26檔（住宅15/工廠11，21 XLSX/5 XLS）各不同hash，與現時project_master來源精確配對0。21 XLSX105 sheets面積上下文含陽台/扣樓層/計價公式及0/空值，尚無核定同案完整特徵；5 XLS本輪僅核對hash，既有掃描保留，不當新獨立集。
- 實讀住宅與歷史廠房生成器，唯讀336展示案：住宅非離群混凝土193/193、鋼筋148/148落在生成公式理論上下界；住宅反推基地比例5/210出界（原因未核定）；廠房126/126比例相容，鋼筋/混凝土中位93.68/72.18/110.47 vs設定95/70/110，log residual SD約.09–.12。只支持內部一致性，非真實工程代表性、無逐列CSV核定。
- 詳見docs/2A_EXPERIMENT_TRACKER.md E02-R09/D019。仍留E02優先查核真實工程資料口徑與核定面積/最終表，不能用反推生成器或容易預測的新合成集冒充精度。E03-R02/E04/E05暫緩；正式DB/設定/產品/部署/9974未改，#5 OPEN。未新增正式C#驗收/群組CI/獨立重播檔。

## 2026-12-02 — E02-R08 暫停E03、回查相似度選案有效性（OPEN）

- 依使用者要求先解決前置問題，暫緩E03-R02/E04/E05。唯讀336展示案固定R02候選池，直接比較單位面積log差異及等權中位預測；2019起235/209/250組，六因子直接差.1870/.2114/.2017 vs隨機期望.2125/.2386/.2225。等權六因子MAPE14.01/16.06/14.37%，僅面積14.50/17.05/14.54%，隨機100次16.82/18.98/16.39%。2019前六因子三項均不及隨機；後段住宅目標內平均Spearman約-.03/-.04/-.04，廠房-.25/-.16/-.18，證據有局限，不核定全部因子。
- 詳見docs/2A_EXPERIMENT_TRACKER.md E02-R08/D018。仍缺資料可信度、獨立真值、首次可用日期及群組CI；JS診斷非C#盲測、未保存獨立重播檔。下一步仍留E02審查來源與特徵可辨識性，必要時固定消融，不再掃權重或急推異常門檻；正式DB/設定/產品/部署/9974未改，#5 OPEN。

## 2026-12-02 — E03-R01 異常偵測代理與受控基準（展示資料，OPEN）

- 唯讀336展示案，固定R02同結構較早日期/Top8/min5/P15–P85，住宅575組代理目標。混凝土/鋼筋/價格TP/FP/TN/FN/正棄答/負棄答17/75/103/0/0/15、6/56/82/0/1/10、19/58/88/30/4/11。Precision18.48/9.68/24.68%，全Recall100/85.71/35.85%，已判斷FPR42.13/40.58/39.73%。
- 未標住宅498組均保留（不按區間選正常），±10/20/30/50%共3984注入+498未修改=4482情境；Precision92.79/92.62/92.57%受8:1人工正負比例影響，全Recall62.50/59.38/57.56%，FPR同前。JS數值重現非正式C#、非獨立真實精度；旗標非工程真值、未計群組CI，重複情境非獨立樣本。詳見docs/2A_EXPERIMENT_TRACKER.md E03-R01/D017。
- E03仍BLOCKED；下一步R02固定早期/後段、區間寬度與方向取捨診斷，保留真實驗收門檻及全分母，不重跑舊實驗或調同集冒充盲測。E01/E02保留OPEN，正式DB/設定/程式/部署/9974未改，#5 OPEN。

## 2026-12-02 — E02-R07 完整價格整案旗標篩選（展示資料，OPEN）

- 唯讀336正值價格目標、53住宅帶flag；固定R02同結構較早日期/Top8/min5/加權中位，A原參考→B排除帶flag整案、不扣明細金額。可估306→302，MAPE17.26→16.87%，共同302案17.07→16.87%、RMSE1870.58→1996.09萬元，4失估案原MAPE31.42%。住宅未標共同142案19.48→18.91%，住宅SC共同50案24.91→25.99%，2019年起住宅144案17.97→17.83%但RMSE增加；不採用正式修改。
- 詳見docs/2A_EXPERIMENT_TRACKER.md E02-R07/D016。JS展示資料診斷非C#或獨立真實驗收，未取得CSV/真實核定真值/首次可用日，未計獨立CI或保存重播檔。E02仍BLOCKED，不再重調同展示集；缺新真值時可進入獨立E03受控異常研究，不結案。正式DB/設定/產品/部署/9974未改，#5 OPEN。

## 2026-12-02 — E02-R06 住宅代理標籤及價格參考污染（展示資料，OPEN）

- Project/Library/Drive未找到原CSV/manifest，實讀prepare_training_seed.py及GraduationSeed/Program.cs證實synthetic_label→is_outlier及manifest hash/FK匯入；唯讀210住宅hash全與既有seed紀錄相符，101166交易5564旗標（5.50%），原CSV未逐列查核，廠房756交易0旗標不代表真實正常。
- 完整正值目標混凝土336、鋼筋281、價格336，原319/274/336；17混凝土及7鋼筋全組離群被排除。住宅未標/帶flag可估178/17、138/6、146/49；MAPE15.21/69.06、16.67/89.08、19.81/23.31%。住宅價格195可估中187引用至少一個帶旗標結構體價格參考案（95.90%）；非已證實誤差原因。
- 詳見docs/2A_EXPERIMENT_TRACKER.md E02-R06/D015。下一步R07整案參考篩選配對比較，保留完整價格及min5，不扣除單筆工程金額；真實獨立工程資料仍缺，不作正式修改。JS診斷非C#，未計獨立CI/未保存重播檔，正式DB/設定/產品/部署/9974不變，#5 OPEN。

## 2026-12-02 — E02-R05 高誤差來源診斷（展示資料，OPEN）

- 唯讀336案來源住宅V2 210、廠房V1 126；C基準289/249/306與MAPE14.64/17.24/17.26%重現。實讀住宅生成器隨機量倍率.76–1.24、5.5%群組注入.45/1.8、未納入六因子的基地/裝修特徵；歷史廠房生成器結構量lognormal sigma=.10，示意年價2%，尚未逐列核定DB lineage。
- 後段ESS約7.10、與APE Pearson -.016/.064/-.068，未見普遍權重集中。住宅SC價格20.13%/密度CV24.62%、廠房SRC鋼筋19.72%/CV23.32%，價格各群year/log密度Pearson .216–.375，非因果、不可約誤差或真實通膨證據。全部336核定日均不早於最新start_date，真實首次可用日期仍缺。
- 詳細見docs/2A_EXPERIMENT_TRACKER.md E02-R05/D014。下一步找凍結CSV/manifest與注入標籤並核對來源、尋找獨立真實資料；缺則E02保持BLOCKED，可另做E03受控驗證，不重調同展示集。未計獨立CI/未保存重播程式，正式DB/設定/產品/部署/9974未改，#5 OPEN。

## 2026-12-02 — E02-R04 穩健密度與樓層特徵校正（展示資料，OPEN）

- 唯讀336展示建案929正值目標，固定同結構較早日期、Top8/min5及既有權重，七方案比較（中位、算術、縮尾、幾何、地上、地下比例、雙特徵）。依2019年前滾動MAPE選地下比例/幾何/幾何，三項全樣本MAPE14.19/16.38/16.38%，覆蓋289/319、249/274、306/336不變。後段相對R03 14.24→14.02、16.59→16.07、14.75→14.80%；價格與鋼筋後段RMSE增加，部分結構分組退步，不採用正式修改。
- 詳見docs/2A_EXPERIMENT_TRACKER.md E02-R04/D013，JS工具內數值重現、非C#或真實盲測，未保存可重播程式及獨立CI。下一步R05定位高誤差來源與真實資料缺口，不再無限制調同展示集。正式DB/設定/產品碼/部署/9974未改，研究版本最後已知c26e93f，#5 OPEN。

## 2026-12-02 — E02-R03 面積縮放診斷（展示資料，OPEN）

- 唯讀336展示建案929正值目標，重現D011基準。固定同結構、較早start_date、Top8/min5，beta 0.85/1/1.15各搭配中位數/平均數；以2019年前MAPE選擇，三項均選beta=1/mean。2019年起混凝土235組14.10→14.24%、鋼筋209組16.78→16.59%、價格250組15.08→14.75%。全樣本選定14.55/16.87/16.43%，覆蓋289/319、249/274、306/336不變；不採用非線性縮放，不修改正式中心值。
- 詳細六方案、分母及限制見docs/2A_EXPERIMENT_TRACKER.md E02-R03/D012。JS數值重現、已見展示資料非真實工程盲測，未計獨立CI。下一步R04穩健密度/工程特徵校正；真實首次可用日期及核定真值仍缺。正式DB/設定/程式/部署/9974未改，研究HEAD c26e93f，#5 OPEN。

## 2026-12-02 — E02-R02 配對比較及棄答成本（展示資料，OPEN）

- 同D010唯讀336展示建案、929正值目標組，重取快照B/C聚合吻合；未證明逐列快照完全一致。共同目標混凝土289、鋼筋249、價格306；B較早且可跨結構→C較早且同結構，MAPE 15.13→14.64%、17.28→17.24%、17.75→17.26%，僅改善0.49/0.04/0.50百分點。B-only 12/8/12組的B MAPE38.30/55.86/77.01%，顯示不同覆蓋的表面改善很大部分來自高誤差目標棄答。
- 相同C參考案與權重，中位數→加權平均MAPE14.64→14.55%、17.24→16.87%、17.26→16.43%；鋼筋與價格仍未達15%，不採用正式修改。JS數值重現非C# API、同已見展示資料非真實工程盲測，首次可用日期仍缺。詳細分組與配對結果見docs/2A_EXPERIMENT_TRACKER.md E02-R02/D011。
- 下一步R03研究量價各自的穩健密度/面積縮放修正，維持min5、共同樣本及全分母棄答，凍結方案時間後段診斷；真實驗收仍缺資料。研究HEAD c26e93f、正式DB、設定、部署及9974未改，#5 OPEN。

## 2026-12-02 — E02-R01 時間順序及結構篩選診斷（展示資料，OPEN）

- E01獨立驗證與用量核定仍OPEN；開始獨立E02，實讀現行六因子/Top8/min5/P15-P50-P85/時間半衰期3年，唯讀336展示建案，正值目標混凝土319、鋼筋274、工程金額336。實際JS數值重現C#規則，不是API/C#或真實工程精度。
- A不限日期→B較早start_date→C較早且同結構：混凝土MAPE13.97→16.05→14.64%、覆蓋100→94.36→90.60%；鋼筋16.66→18.48→17.24%、覆蓋100→93.80→90.88%；價格16.25→19.99→17.26%、覆蓋100→94.64→91.07%。各自已估樣本非配對；A 850/929組引用至少一個較晚start_date；嚴格history_approved_at早於目標start_date時0/929可估，MAPE null。首次可用日期未證實。
- 詳細數值、方法、失敗修正、限制與下一步見docs/2A_EXPERIMENT_TRACKER.md E02-R01/D010。E02-R02共同目標比較/按結構誤差與棄答、真實來源核定；不重跑舊144參數、不修改正式設定/DB/網站/9974。#5 OPEN，研究HEAD c26e93f不變。

## 2026-12-02 — E01-R05c 實際C#逐列身份核對完成（開發集，正式E01仍OPEN）

- 使用者主機既有結果唯讀比對66結構體候選，輸入hash及10206來源鍵核對通過。原/R01/R02 Correct14/35/47、Missed36/15/3、Abstained各16、WrongMaterial/UnexpectedMatch均0。暫定身份precision均100%，recall28/70/94%，F1 43.75/82.35/96.91%。16棄答含2未知，不當正式負例。47/47 Wilson下界約92.44%僅獨立二項假設示意；同開發集非泛化證據。
- E01開發集身份改善與C#逐列查核完成；正式適用量Auto、獨立正確率、用量核定及原始最終工作表驗證仍未完成，不重跑、不再調同集。詳細見docs/2A_EXPERIMENT_TRACKER.md D009；下一步尋找未見資料/核定證據，若阻塞則保留E01 OPEN並可安排獨立E02研究（非E01結案）。研究HEAD c26e93f、正式DB/網站/部署/9974不變，#5 OPEN。

## 2026-12-02 — E01-R05b 核心詞遺漏診斷與既有C#逐列核對準備（OPEN）

- 已實查9980未審閱列中171常見重量/體積列（128組），回查5筆省略/錯字/縮寫身份候選、另1混合單位水泥診斷；均未核定，不事後改原分母。5舊XLS均有同stem XLSX，未證實新增獨立工程；本輪未解析5 XLS。Project/Library未找到新可核定來源。
- 唯讀主檔確認混凝土1、鋼筋2、結構鋼骨3；R05 66文件列與凍結列鍵/身份分類一致。既有主機replay.private.json尚待聚合；compare.py對合成正確/錯誤/棄答PASS，可直接用私有Python指令讀既有檔，不重跑或連DB。私有R05b證據ZIP留聊天附件；詳見docs/2A_EXPERIMENT_TRACKER.md D008。正式逐列正確率、獨立真值、用量核定仍未取得；#5 OPEN，研究HEAD c26e93f、正式DB與部署不變。

## 2026-12-02 — E01-R05 66筆結構體文件證據查核（部分完成，OPEN）

- 實際回查9檔10表原始公式與快取，66列文件分類：混凝土31、鋼筋19、獨立施工服務4、非核心配件10、不明2。50材料候選39量價算術一致（含5自估）、11缺完整量價；2明示混合/臨時範圍需查，3列崴正與二變欄數量不同。2壓送公式直接加總材料、1工資量數值等於材料合計、1綁紮量等於材料合計加額外量；另有材料名稱但單價沿用工料單價。不能將服務重複進材料數量或憑名稱判純料價。
- R03近似逐列對照39正量價候選36匹配（92.31%），34非自估正量價31匹配（91.18%），事後分層而非正式驗收；R04實際C#聚合已通過，不重跑。R05私有證據ZIP含原表查核及compare_existing.py，可對既有replay.private.json取得類別×MaterialId聚合，真實聚合尚未執行。獨立正確率/核定用量仍未取得；詳細docs/2A_EXPERIMENT_TRACKER.md D007。研究HEAD c26e93f不變，正式DB/網站/9974不變，#5 OPEN。

## 2026-12-02 — E01-R04 正式 C# 凍結真實列重播 PASS（E01整體仍OPEN）

- 使用者於授權主機執行私有run.sh，提供完整日誌：build 0 errors、2項既有CS8602 warnings，E01 R04 PRIVATE REPLAY PASS。67字典/104主檔同一唯讀快照；10206列實際C#原/R01/R02身份19→94→139，226核心詞8.41→41.59→61.50%，158暫定P 12.03→59.49→87.97%，50結構體P 28→70→94%，46一般編號結構體P 23.91→69.57→93.48%。54 N/14 U均0匹配；全部身份待核定，NonIdentity=0。各分層統計與近似研究一致，非逐列一致驗證。
- IndependentAccuracy/QuantityApprovalRate仍null；凍結開發集不是原始Excel解析或獨立未見測試。R04實際C#匹配執行阻塞解除，下一步R05獨立核對66結構體列優先、最終表/實際用量/父子列及未見樣本；不重跑已成功測試。詳細見docs/2A_EXPERIMENT_TRACKER.md E01-R04/D006，私有來源hash與結果檔不公開。#5 OPEN，研究HEAD c26e93f不變，未改正式DB、9973/9974與部署候選。

## 2026-12-02 — E01-R04 凍結真實列正式 C# 重播工具已就緒，執行仍阻塞

- 研究commit c26e93f48d27ac0144f03b0d48e371b6bbe72287，新增FrozenIdentityReplay及兩個CLI入口；同一唯讀PG快照比較正式原規則/R01/R02與實際UnitConversionService，輸出全明細及分層統計、準確率和用量核定保持null。CI [46804830293](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46804830293) 新契約PASS，[46804830248](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46804830248) 58項相關回歸PASS。
- 私有2A_E01_R04_private_replay.zip（聊天附件，禁止公開）含10206凍結正規化明細（226暫定標註、9980未審閱）、無預測的226列審閱清單及run.sh（bash -n PASS）。現有環境無.NET、下載DNS失敗；已準備授權2A主機一鍵唯讀重播，尚未實際執行。不能將凍結列replay當原始標單parser或獨立正確率。
- 下一步於授權主機執行私有ZIP內run.sh、回傳summary.json，核對最終工作表/數量欄及實際用量資格，66結構體列優先獨立審閱；保留未見驗證與資料來源問題。詳細見docs/2A_EXPERIMENT_TRACKER.md E01-R04/D005。#5 OPEN，正式網站、DB、部署候選、9974未改。

## 2026-12-02 — E01-R03 真實原始表上下文及用量資格查核（OPEN）

- 固定原R02相同226核心詞列，逐列回查原Excel名稱、單位、量及最近中文編號明細區標題；明確結構體66（暫定P50/N14/U2），其他134、待確認26。明確結構體P身份14→35→47/50（28→70→94%），一般編號P11→32→43/46（23.91→69.57→93.48%），事後分層開發集近似重播，非獨立真值或正式C#。
- 139身份列僅47明確結構體、84其他、8待確認；42拆項/追加/變更、1缺編號。47中43一般編號（混凝土28/鋼筋15，9檔10表），31明示工料服務文字、2明示材料無服務字、10不明；33量價算術一致。139全無明示核定/決標/最終/合約數量欄；6另有非空說明欄。實際用量核定0（缺證據，非數量全錯）。詳細見docs/2A_EXPERIMENT_TRACKER.md E01-R03/D004，私有證據ZIP留聊天附件。
- 不新增規則；研究HEAD仍724b3d5，既有58項受控測試不重跑。本機仍無.NET，正式重播與獨立真值未解；下一步在授權環境執行唯讀C#重播及核定最終表、同案/父子列、43列用量與未見資料。#5 OPEN、正式DB/部署/9974不變。

## 2026-12-02 — E01-R02 有界工程位置及名義規格研究（身份初步超80%，正式驗收未達標）

- 固定R01相同真實開發集10206候選、226核心詞、158暫定P及90獨特P組。近似重播19→94→139筆身份（R02新增45/32組；暫定P 12.03%→59.49%→87.97%；獨特P 16.67%→45.56%→81.11%）；N54/U14仍未命中。完整核定用量仍0，不能當正式Auto率/獨立正確率。詳細見docs/2A_EXPERIMENT_TRACKER.md E01-R02/D003。
- 研究commit 724b3d5e942e61eed65558cbdafd625333cfd796，新增獨立DecideExperimentalIdentityV2及replay欄位，正式Decide不變；不推定FY物理等值或批准用量。CI [46789967909](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46789967909) 實際R01 30 + R02 28項全PASS。私有證據ZIP保留聊天附件。
- E01尚未達標，停止在同開發集反覆調規則；下一步轉真實C#重播、獨立未見樣本及用量核定/最終sheet/範圍/防重複，若無授權.NET環境則明示阻塞。#5 OPEN、正式DB及部署候選不變、不碰9974。

## 2026-12-02 — E01-R01 字典身份辨識改善（研究分支，未達標）

- 已讀取臨時專案與實際基準。重新掃描真實21 XLSX/105 sheets：10206候選、226核心詞、153獨特組合。初步語意審閱158 P（單一材料身份、非用量資格）、54 N、14 U。近似重播同分母19→94身份（新增75；核心詞8.41%→41.59%；暫定P 12.03%→59.49%），完整核定仍0，並非正式C#重播或獨立正確率。
- 研究commit 2742c54623f25a5eb5c918163180995d43169e69，新DecideExperimentalIdentity只供研究replay，正式Decide不變，新增身份必須待核定。CI [46782040898](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46782040898) 30/30 PASS。詳細決策、分母、限制、檔案及下一步見main docs/2A_EXPERIMENT_TRACKER.md E01-R01/D002；私有證據ZIP留於聊天附件，不放公開repo。
- E01未達標仍OPEN；下一步檢查未辨識64個暫定P、範圍/重複/核定及獨立驗證，解決授權.NET真實重播。正式DB、網站、部署候選、9974未改。

## 2026-12-02 — 臨時實驗改善專案已啟動（OPEN，不得提前結案）

- 使用者要求持久保存每一步決策與結果，所有數值達到可接受程度前不得關閉。已建立獨立研究分支 `research/2a-showcase-acceptance-20261202`（基準 0db9b489b6617923c379d11bbd36ae41505e49b5），GitHub [#5](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/issues/5) 為 OPEN，main [docs/2A_EXPERIMENT_TRACKER.md](./2A_EXPERIMENT_TRACKER.md) 為唯一跨對話研究索引，含暫定門檻、E01–E05、D001 與紀錄規則。
- 下一輪「繼續」先讀研究索引與本文件、README，再查實驗分支最新commit及實際測試；先E01真實字典重播，不重做已驗證的功能、不把量價估算混為一談。全部指標有足夠證據達標且使用者明確核准才結案。缺真值則blocked，不能以合成結果冒充真實。每次決策/測試追加可追溯記錄並提交GitHub；私有工作頁同步，原始合作方資料不上公開repo。
- 本輪只建立研究管理與交接，尚未執行新實驗；正式部署候選、DB、9973/9974不變。

## 2026-12-02 — 真實字典實驗擴至數量可判定明細，校正 Auto 口徑

- 使用者要求繼續三項真實實驗且最後評估滿意度；暫不再修改UI/部署/單位。核對main與部署候選0db9b489b6617923c379d11bbd36ae41505e49b5之TenderExcelParser、SafeMaterialDictionary、FinalBidImportService、ProjectManagementService。重要更正：FinalBidImportService.cs約329–338行以MaterialId是否存在決定mappingStatus=Auto或Pending，identity-only也會標Auto並計入autoMappedCount；QUANTITY_REVIEW_REQUIRED及IDENTITY:仍禁止直接核定用量。因此前輪所稱「非Auto」應精確理解為「非可直接核定的Auto」；正式Auto狀態率、核定對應率、身份候選與review evidence必須分開。不要把本輪0直接核定報成所有Auto為0。
- 本地唯讀原始標單.zip新數量分母實驗（21 XLSX、105 sheets；openpyxl read_only/data_only，前100欄，使用現行表頭近似NFKC/空白正規化，名稱/數量/單位需唯一，規格取首個含規格/工料編號/材料編號欄，排除總表/小計/合計/總計及現行分類名稱；不要求價格；未解決多欄選擇及最終sheet核定，非正式C#解析）。61 sheets遇表頭，23次歧義表頭事件，16檔有可用列，共10206正數量候選、2053有唯一正值單價/複價，獨立且不同於名稱之規格0。226核心關鍵詞列（80完整價格）；186常見物理單位相容（70完整價格），40未通過本次常見單位白名單，147相容且有施工/服務/配件等描述，39未見這些描述，其中5明示材料（4獨特名稱/規格/單位組合，全鋼筋，4具完整價格）；其餘34不能因此自動判為純材料。這些是診斷分組非核定真值，不將單位白名單不符一概視為C#無法換算。
- 以現行合欄regex、單一有界token、排除規則及當前唯讀材料目錄（核心混凝土m3、鋼筋kg、結構鋼骨kg）/單位類別近似重播同10206列，19 identity-only（混凝土12、鋼筋7，13具完整價格），依匯入語意為Auto候選19/10206=0.1862%，核心關鍵詞分母19/226=8.4071%；獨立規格門檻使直接可核定非identity match=0/10206。無正式C#執行、未核實所有單位因子/字典衝突/真值，非正式Auto率或precision；未涵蓋5舊XLS與多欄歧義，不與前輪3382完整量價不同分母直接比較。當前容器無dotnet/mono/docker，公用dotnet/nuget/github下載DNS失敗；未把公司資料放公開CI。新掃描方法僅本地Python探索，未保存逐列資料至GitHub。
- 正式Supabase新唯讀來源核對：336 active/Approved/具完整基本特徵均有明示展示/合成標記；336筆Project DemoRename20261201稽核舊值及新值也全有synthetic/demo/模擬/測試/controlled標記。final_bid_item 117952列（16786 Auto、101166 Manual），非可證實的真實工程驗證來源；狀態不是正確率。前輪26原始檔hash與庫內0精確配對仍有效。查Project/Library及Google Drive估算大數據/建案/標單，E崴正.xlsx首表確認為專案工作進度表；已找到原始資料提供區及估算總表(快易新).xls但舊XLS文字擷取無法解析，未證實它含可跨案連結的基本資料。仍缺獨立核定建案特徵/同案ID/首次可用日及真實異常標籤。前輪嚴格分組單價探索16組、MAPE21.94%、coverage0.87%，正式5參考門檻0組，不能作正式模型或偵錯準確率。
- 本輪研究判斷：不滿意；首要改善是真實標單規格合欄的核定映射與盲測標籤/來源建案資料，非調低門檻或補造真值。下一步可在有授權的.NET主機執行既有RealWorkbookReplay (inventory→明確最終sheet/欄位→唯讀replay)，並用核定樣本量及Auto/identity/非identity/正確率同分母評估；沒有正式模型可用歷史即如實報告覆蓋率與不可計算。正式DB、單位、網站、9974、部署候選未改。

## 2026-12-02 — 固定前端通過驗收的部署候選

- 核實候選 0db9b489b6617923c379d11bbd36ae41505e49b5（0db9b48）：Chromium run [46716222501](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46716222501) completed/success，job142888905817實際日誌三情境PASS：混合正常及灰燈用量、無歷史價格不產生估算、PascalCase歷史紀錄保留綠灰燈。初次Ubuntu26.04相容性失敗已用24.04解決。Docker run [46716222460](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46716222460) 三Job completed/success。前輪32項隔離Postgres服務契約PASS，這版僅前端和測試環境變更，不另跑研究。瀏覽器以mock API測試，不是正式環境HTTP端到端驗收。
- 更新 main scripts/deploy_verified_2a_update.sh 釘0db9b48，保留已知舊020a40c及/home/grpe/2a-split/docker.TB9gyL檢查、核對Compose project與rollback images，重用既有連線與公開host、不輸出連線字串；先讀取舊站projects/policy，loopback 19973建置/路由/唯讀DB/後端不映射port檢查，清除stage後切換9973，失敗嘗試回復舊映像。已查compose.yaml、nginx設定、Program.cs無啟動migration/seed，API projects/items及policy回應欄位；未在學校主機實際執行腳本，主機狀態若不同前置檢查停止，須依實際輸出調整，不宣稱已部署或回滾已驗證。保留既有公開匿名可寫模式（非登入或資安驗收），正式DB/單位/9974未操作。不得再用舊釘b16729b的更新腳本。
- 下一步使用本次main commit的腳本於AI-Lab-PC1執行，確認STAGING PASS、2A UPGRADE PASS、兩容器新tag、projects/policy讀取及正式網頁操作。真實估算準確率與異常真值不足仍獨立保留，不宣稱已完成實證。無遠端shell可直接切換。

## 2026-12-02 — 前端灰燈原因顯示與瀏覽器驗收

- 先核實e288669的32項服務契約及3項Docker回歸成功；不重新執行研究。前端原visibleQuantityItems/visiblePrices會隱藏無完整區間結果。候選88ec8c8ebeb8a9107323af0a8ba79bc272a7cd81修改frontend/src/views/AnalysisCaseDetailView.vue：保留原估算表的完整區間條件，另設「未產生估算區間的項目」表，顯示後端工程大項/偵錯細項、參考案數、繁中狀態及原因；不作偏高偏低、不補造數值。空狀態同時檢查未產生區間項目。額外鋼骨/模板/土方估算的既有條件不變。
- 新增frontend/tests/analysis-browser.mjs及.github/workflows/analysis-browser.yml，以Chromium執行真實Vue build/preview，攔截API使用受控fixture（非真實後端HTTP/生產寫入）；測量價混合正常/灰燈、無參考價格灰燈、歷史PascalCase結果回放。初次run46716035245：npm ci、npm build、Playwright安裝套件成功，但install chromium因ubuntu-latest已為26.04且Playwright 1.56.1不支援而FAIL，未執行瀏覽器。Docker run46716034648三Job completed/success。修正0db9b489b6617923c379d11bbd36ae41505e49b5僅將瀏覽器runner固定ubuntu-24.04，應用碼無變更。重跑browser [46716222501](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46716222501) chromium in_progress/尚無結論；Docker [46716222460](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46716222460) metric-unit-postgres in_progress/尚無結論；smoke in_progress/尚無結論；workbook-contract in_progress/尚無結論。瀏覽器成功日誌尚未取得，不宣稱已通過。
- 本輪未修改正式DB、網站、單位、演算法、9974。最後已知9973仍020a40c；舊部署腳本釘b16729b不可直接使用，待瀏覽器及新版Docker結果確認後更新固定版次與部署腳本；無遠端shell，需主機實際執行驗證，不能稱已部署。真實工程模型誤差及異常核定標註仍缺。

## 2026-12-02 — 材料數量異常完整服務流程驗收

- 核實前版78853bc的17項價格/數量range契約及三Job均成功，不另跑研究回測。候選 e28866913c999e5def34645ee5ad26068e05c677：崴正/Services/TwoAQuantityAnalysisService.cs 拒絕負數觀測用量，整個群組不計部分總和，ObservedQuantityUnavailable/Gray；明確0保留舊Low判定，不把缺值當0。frontend/src/views/AnalysisCaseDetailView.vue 補NotApplicable及RangeOnly繁中標籤；既有無完整區間明細過濾保留，未修改版面。核對AnalysisCaseService.RunQuantityAnalysisAsync實際以TwoAPreprocessService.Build→TwoAQuantityAnalysisService.AnalyzeAsync→AnalysisRun儲存結果，前端透過quantity-analysis API；本輪直接服務測試，不是HTTP寫入/瀏覽器驗收。
- tests/WorkbookParserTests/RangeBoundaryChecks.cs 增15項隔離PostgreSQL16實際服務測試（正常/偏高低、0、上下界、缺數量/單位、錯量綱或未定義單位、負數、部分合計拒絕、純工資排除、不足5案、不適用、未設定分類、空來源）。.github/workflows/range-boundary.yml增加數量服務變更觸發。Run [46714316726](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46714316726) job142882074743 completed/success，實際日誌QUANTITY ANALYSIS CONTRACT PASS: 15 checks及RANGE AND QUANTITY ANALYSIS CONTRACT PASS: 32 checks（前17+新增15）；固定1000/3000/5000 kg邊界，0/999 Low Red、1000/3000/5000 Normal Green、5001 High Red；缺值/負數/錯單位整組Gray且不輸出部分數量或range。合成受控契約非真實估算準確率/Precision/Recall。
- 同commit Docker回歸 [46714316744](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46714316744) smoke、metric-unit-postgres、workbook-contract 全部completed/success。未修改正式資料庫、網站、單位、權重或門檻，9974不動。候選固定e288669，下一步驗收前端實際操作與部署（目前最後已知9973正式版020a40c、無遠端shell；舊main更新腳本釘b16729b不能當最新候選）。既有UI會隱藏無完整range的項目，若需顯示個別灰燈原因應另確認展示規則；不能稱瀏覽器驗收已通過。真實量價核定metadata及外部異常標註仍缺，不重跑已完成的研究或回到單位。

## 2026-12-02 — 估算區間及價格異常邊界整合驗收

- 先核對 main 交接與 deploy/docker-split-20261201 14be176。既有研究回測與單位測試不另行重跑。發現 MajorCategoryPriceRangeService.EstimateAsync 在沒有相似建案或無可用工程大項金額的提前回傳，AnalysisStatus 留空；候選 78853bc697780a1495fe454e27b25b58b832882d 已改為 InsufficientData/Gray，保留原訊息、空區間及全部既有權重、TopK、最低5案與分位數。
- 新增 tests/WorkbookParserTests/RangeBoundaryChecks.cs、Program.cs --range-boundary-postgres、.github/workflows/range-boundary.yml。固定隔離 PostgreSQL16 fixture，5個合格SRC住宅參考與4個排除建案（廠房、RC、Draft、deleted），另測無歷史候選；實際呼叫 DetectionCategoryRangeService 及 MajorCategoryPriceRangeService，不連正式DB。Actions [46712529961](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46712529961) job142875624741 completed/success，實際日誌17項PASS：價格/數量符合參考群組、排除ignored/其他大項與deleted/outlier；價格區間100000/300000/500000、數量1000/3000/5000；價格RangeOnly灰、99999偏低紅、100000/300000/500000正常綠、500001偏高紅；4案/0案/有建案無歷史皆棄答、無估算值。這是受控功能契約，非真實估算準確率或異常Precision/Recall；尚未單獨執行TwoAQuantityAnalysisService的紅綠燈端點驗收。
- 同commit自動Docker回歸 [46712529807](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46712529807)：workbook-contract、smoke、metric-unit-postgres 全部completed/success。正式DB/主機無改動，9974不動。下一步只補TwoAQuantityAnalysisService數量異常端到端及缺量/錯單位/不適用灰燈，核對API與UI狀態後固定部署候選。真實工程模型誤差與異常真值仍缺核定metadata，不重做已完成的探索性價格分組回測，也不再增加單位/碎片字典規則。

## 2026-12-02 — 同案分組防洩漏回測完成（探索性價格基準）

- 承接上一輪中斷的同案檢查。實際重新讀取原始標單.zip，以本地修正 title 抽取（允許標籤內空白）、NFKC/case/空白正規化、原始列值集合及相同檔名配對的內容重疊核對。26檔中22有非空工程名稱、17單一名稱、5多名稱（修正前輪16/6分類）、4無名稱。5組同stem的XLS/XLSX中4組列值集合交集/較大集合>=90%，另1組同名但工程名稱與列內容均不重疊，未合併；1組各485不同完整量價tuple全相同。以相同明示名稱交集或上述同stem高內容重疊建立22暫定防洩漏群組（4雙檔），不是核定的獨立建案數。
- 同前3373算術一致列的exact key、群組/key不同價格中位數及群組等權；整個target群組排除參考。保守分組2626組合、至少3其他群組36組（8工項、5群組、全住宅）、coverage1.3709%、中位MAPE15.4925%、平均MAPE16.5364%、MdAPE12.6984%、P15–85涵蓋63.8889%、±20%內72.2222%、按群組宏平均MAPE15.0790%；至少5參考0。再排除任何成員名稱非唯一或缺失的6群組（含無價檔，先向群組傳播狀態），strict分母1836、有效16組（4工項、4群組、全住宅），coverage0.8715%、中位MAPE21.9429%、平均24.4456%、MdAPE19.4444%、涵蓋50%、±20%內50%；至少5參考0。兩門檻/子集分母不同，不作算法改進推論。原跨檔120/24組含疑似同案洩漏，只保留診斷，不作獨立驗收。無首可用日期、最終表與工程metadata未核定，非六因子模型、非純材料價或真實工程泛化。
- 新增 main tools/real-holdout/grouped_price_holdout.py 及 test_grouped_price_holdout.py（僅通用評估器/虛構測試，無公司明細、檔名、hash、憑證）。本地實際從原始工作簿重建群組及priced records後執行同一evaluate，4個上述分組/門檻結果一致；四項本機assert契約PASS（同群副本不增樣本、樣本不足、名稱缺失群組排除、同檔矛盾分組拒絕）。GitHub獨立unittest檔對應同四契約；尚未跑GitHub CI。輸入為經人工/暫定群組審計的private JSON，呼叫者需將所有成員（含無價檔）的不明確狀態傳播；工具不自行核定來源。候選部署分支14be176仍未改，正式DB/網站/9974未動。
- 下一階段：真實建案資訊與最終量價的人工核定為正式六因子回測必要前置；不以合成資料或重複檔補足參考數，不再調整單位或碎片規則。可在取得核定metadata前進行隔離的模型契約驗收，但不能稱真實估算準確率。保留正式最低5樣本及權重，不以這批16組調參。

## 2026-12-02 — 真實標單跨檔單價留出回測與正式估算真值缺口

- 核實 14be176c596cfe1b9cde0ebcbc6b75ada2ffe79f run46697244275 三Job completed/success。此次直接本地唯讀重開原始標單.zip，重現26份不同SHA256、19874候選、3382正值完整量價、3373算術一致。以這3373列做探索性 leave-one-workbook-out 單價基準：完整NFKC/case/whitespace正規化工項名稱、規格、原單位、住宅/廠房類型完全相同，未刪除服務或規格詞、不做跨倍率單價換算。每檔每key的不同單價取中位數（避免完全相同值重複權重），共2478 keys、3074 file-key targets（住宅2137、廠房937），11個檔案有可用算術一致列。每個target排除整份檔案，參考各檔中位數等權，P50為普通中位數，P15/P85為nearest-rank經驗分位；未調參、未寫DB。檔案不等於已核實獨立建案，可能有同案不同版或不同報價表；無首可用日期，不稱時間預測、獨立盲測、核定純材料單價或正式模型驗收。
- 至少3份其他檔案：27 keys、120 target組合（6檔、全住宅），覆蓋120/3074=3.90%，MAPE35.2958%、MdAPE14.6429%、P15–85涵蓋75.8333%、±20%內62.5%、按檔宏平均MAPE31.3714%。同120分母普通平均MAPE39.1030% vs 中位35.2958%。至少5份其他檔案：4 keys、24 target組合（6檔、全住宅），覆蓋24/3074=0.7807%，MAPE14.4018%、MdAPE14.2857%、P15–85涵蓋70.8333%、±20%內75%；同24分母平均16.0747% vs 中位14.4018%。3與5門檻的樣本不同，不因MAPE降低宣稱提高門檻有效；5門檻只有4種工項、6檔，禁止泛化；廠房均0可估，棄答留在覆蓋率分母。未調整正式參數。真實材料總量、整案/結構體總價、Precision/Recall/FPR仍無核定真值。
- 讀取 ProjectSimilarityService.cs、BulkMaterialRangeCalculator.cs、BulkMaterialEstimateService.cs：正式六因子需要工程類型、結構、城市、總樓地板面積、基地面積、地上/地下樓層、日期；以相似度和權重分位的單位面積材料用量估算，非本次單價中位數基準。此前2026-11-22合成holdout已完成，不重跑。正式DB唯讀核對336/336有來源hash、核定狀態與核定日期，與26原始標單SHA256精確比對0匹配，不能混用現有建案metadata。26檔所有工作表文字標籤掃描：工程地點/地址8檔、樓層1、總樓地板/放樣面積2、基地面積1、明示構造標籤0、開工/決標/核定/合約日期標籤0；無檔具備全部六類標籤。這是明示標籤盤點，不宣稱沒有其他隱含資料。正式量價回測需真實建案ID/合併同案檔、已核定最終工作表與實際物理用量、工程特徵與首次可用日期；不可將檔名或合成資料冒充真值。不再增加零碎關鍵字或單位。未改正式程式/資料庫/部署，9974不動；本輪程式僅本地Python唯讀分析，原始檔/逐列價格/hash未提交公開GitHub。交接commit以本次提交為準。

## 2026-12-02 — 含施工材料的跨表數量佐證與重複計量檢查

- 核實 c5d5f3d run46695090007 三Job SUCCESS。實際重新讀取26檔，統一Python近似掃描重現19874候選、3382正值量價、3373算術一致。針對69 service-scope候選（42混凝土、27鋼筋，8檔9 sheets），以同檔所有初篩明細（含缺價及歧義列的正值數量欄）、唯一強度/牌號token及單位正規化比對；69/69算術一致，46同表有同強度/牌號其他明細，但同表相同數量0；12在同檔其他表發現相同token及數量，57未發現。token相同不代表完整規格或工項相同。未找到重複不代表可發布。
- 12筆全部集中同一XLSX，估算數量表與作業標單逐筆原始儲存值核對：項次/工項名稱/單位/數量完全相同12/12，另一表單價複價皆空白12/12，10/12另有數量計算式文字與數字計算結果（未獨立重新求值/核定）。是原始數量計算佐證、疑似同一工項不同工作用途，不視為兩筆材料用量，也不能據此宣稱決標或純材料價。現階段69仍未核定發布，未取得盲測真值。
- commit 14be176c596cfe1b9cde0ebcbc6b75ada2ffe79f 修改 tests/WorkbookParserTests/RealWorkbookReplay.cs：每檔已明確選定且成功解析的sheet中，以相同項次/名稱/規格/單位/正數量分組，僅唯一算術一致的有價列+唯一完全缺價列且不同sheet才附QuantityEvidenceSheet/Row；重複群組、同表、不同欄位、零價拒絕；只提供佐證統計，不自動選sheet、刪除、核定或發布。新增虛構正負測試。CI [46697244275](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46697244275) smoke completed/success；metric-unit-postgres in_progress/尚無結論；workbook-contract in_progress/尚無結論，新契約尚未確認。完整C#真實重播仍缺本機dotnet，不能把原始全表12筆直接當成C# selected-sheet結果。無正式DB/單位/部署改動，9974不動。下一階段重點是核定最終表與跨案材料數量/價格回測，避免重複研究單位或僅增加關鍵字；含工總價不當純材料單價。

## 2026-12-02 — 合欄規格 token 辨識與非發布性材料/施工證據

- b7254df run46692843584 三Job SUCCESS。重掃原始26檔129 sheets，重現19874候選、3382完整正值三欄、3373乘積一致。136核心材料關鍵詞列之Python近似比較：原23 identity-only（混凝土17鋼筋6），token語法新增2混凝土，25/136=18.38%；額外74非發布性review evidence（混凝土43鋼筋31），69涉及施工/計量口徑待確認、5其他材料範圍待確認；合計99/136=72.79%為身份+待覆核證據涵蓋率，37無足夠證據。非Auto或準確率。規則由同批資料探索，非獨立盲測；未核定最終sheet、未完整C#真實重播。不得把服務候選作人工預填或數量/價格發布。
- 候選 c5d5f3db845a497f8f17f343613d97c88a59f692：SafeMaterialDictionary.cs 增有界強度/牌號/尺寸/TH厚度token，剩餘完整材料名稱才走原identity-only守門；ReviewCoreEvidence獨立非發布性證據，要求唯一核心主檔、物理單位相容、規格token唯一，排除純工資/衝突/續接器/拆除/純施工等。MaterialDictionaryChecks.cs 增虛構正負契約；RealWorkbookReplay.cs 增獨立review計數，Candidate=token-core-v4。Actions [46695090007](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46695090007) 三Job completed/success；workbook-contract實際日誌確認token order及non-publishable evidence PASS。未改正式DB、網站、單位、9974。下一步核定計價/材料數量口徑及最終工作表，執行C#真實重播、估算誤差；不混淆review coverage與Auto，不再停留單位。

## 2026-12-02 — 統一26檔初篩、完整量價證據與材料身份候選擴充

- 核實 bc4d17e run46691320365 三Job SUCCESS。重新開啟原始標單.zip，21 XLSX用OOXML cached值及共享公式展開，5 XLS用CFB/BIFF8值解析，以統一近似當前TenderExcelParser表頭/排除規則掃描（含名稱.規格、ROUND/SUM、數值文字、分類與式摘要排除；不是完整C#，未精確重現所有格式/摘要細節）。26檔129 sheets；19874候選列、15584可初判欄位（其中3042唯一公式引用）、4290歧義、12177缺三欄之一、25非正值、3382完整正值三欄；3373/3382=99.73%乘積一致（容許max(.5元,複價*1e-9)差），9不一致。住宅XLSX 9725候選/1810完整、住宅XLS 2528/520、工廠XLSX 5716/1052、工廠XLS 1905/0。新共同掃描器分母不同，不拿前輪不同規則當before/after。未核定工作表、可能含重複方案；算術一致不是估算準確率。
- 正式Supabase唯讀目錄核對104 active master/67 dictionary terms（全為廠房作業區文字別名、無名稱|規格），核心id1混凝土m3、id2鋼筋kg、id3結構鋼骨kg。3382完整候選的獨立規格欄全空白，136列核心名稱關鍵詞（混凝土81/鋼筋54/鋼骨1，非標註真值）。以原始值、現有正規化+核心regex/物理單位及字典衝突條件近似檢查：凍結a00d062因缺規格0、bc4d17e擴充合欄核心身份20（混凝土17鋼筋3）、新規則23（新增3明示鋼筋材料及尺寸上下界，全部算術一致）；同3382分母0.59%→0.68%，核心關鍵詞136分母14.71%→16.91%；都是identity-only候選、非可直接發布Auto，未完整C#重播、非真值精度或產品泛化。不可把全部核心詞當作純材料，服務/供料施工/續接器/其他單位仍需核對。
- commit b7254dfee6b62a28a600de9f3daad0f3e05a3702：SafeMaterialDictionary.cs 增錨定MaterialRebarSizeBound（明示材料、SD牌號與尺寸上下界，拒絕服務/錯量綱/缺材料）；MaterialDictionaryChecks.cs 2正4負合成測試；RealWorkbookReplay.cs 增PositiveTriple/AmountConsistent和子集前後match/identity計數、四算術契約，原始列不改，accuracy/publication仍null。CI [46692843584](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46692843584) workbook-contract completed/success；smoke completed/success；metric-unit-postgres completed/success；新測試日誌已確認PASS。未改正式DB或主機，單位124筆不動，9974不動。下一步以可核定最終工作表、確認材料含工或純材料的標註，執行實際C#重播及估算誤差；本機無dotnet，不上傳公司原檔/明細到公開CI。未取得真值，不填造準確率。

## 2026-12-02 — 首次完成5份真實XLS二進位資料盤點與舊表頭修正

- 依使用者要求轉離單位。核實上一候選 b16729b run46686915681 三Job SUCCESS。重新讀取本對話上傳標單.zip，直接以Python唯讀CFB FAT/MiniFAT、BIFF8 BOUNDSHEET、SST/CONTINUE、LABELSST、NUMBER、RK/MULRK、FORMULA快取解析5個XLS，5/5結構及值掃描成功；共24 worksheets（全可見）、4456公式紀錄。與前輪21 XLSX共105 sheets合計26檔129張工作表。未將原始檔、檔名、逐列資料或原始量價公開，也未寫DB。
- 依當前C# IsHeaderRow/IsNameHeader/量價欄定義近似掃描：11張有表頭，4216候選明細，3547無多欄歧義、669在同一多數量欄sheet。新發現「名稱.規格」未被識別，加入精確欄名後新增3 sheets、233候選列，XLS候選4449、無多欄歧義3780、歧義669，+5.53%相對候選列；其中僅520無歧義列具三欄數字且量價正值。非完整C#、非最終sheet核定，未測實際材料Auto或估算精度；不直接與前輪xlsx15168不同近似掃描器分母混作總精度。XLS核心名稱關鍵詞112（混凝土56、鋼筋56），僅關鍵詞，非材料對應成功。
- 669歧義中652缺單價及複價（270雙數量正值、其中130相同140不同；192僅第二正值、190僅第一正值），17有複價公式紀錄且只有第二數量及單價/複價正值。17 formula tokens為5 bytes（疑共享公式引用，未解碼），不能當成已核定最終量價。實際TenderExcelParser.ConvertToXlsx以ExcelDataReader.GetValue轉成文本，失去舊XLS公式來源；不能猜測多欄或從空白當成0。下一步聚焦有完整核定三欄的資料及人工確認欄選，實際C#重播、同分母字典覆蓋/正確率；未有核定真值不宣稱準確率。当前容器無dotnet，BIFF本地初篩不等同正式解析器。
- 候選 bc4d17ecc08102193809b69e041c8f69574e024b：崴正/Services/TenderExcelParser.cs IsNameHeader新增名稱.規格；tests/WorkbookParserTests/Program.cs 增虛構fixture保留數量、單價、複價。Actions [46691320365](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46691320365) metric-unit-postgres in_progress/尚無結論；smoke completed/success；workbook-contract completed/success；新fixture實際PASS日誌已確認。未部署、未更動正式DB/124單位/9973/9974；勿重跑已通過研究或回到單位擴充。

## 2026-12-02 — 正式資料庫直接清理字形

- 使用者要求不需部署，直接改資料庫。從 b16729b 的 scripts/migrations/20261201_canonical_unit_cleanup.sql 擷取 NFKC/case 正規化後不同的22個字形，保留不同倍率及中文/英文文字同義詞（尤其噸、公噸），不執行全部54個別名刪除。使用原交易鎖、基準與係數一致、無材料/偵測分類引用等守門。ROLLBACK預演124筆後正式COMMIT成功；獨立SELECT確認146→124、22字形剩0、82類別不變、14既有標準物理單位完整保留、6抽查中文寫法仍存在、材料104/歷史101922/建案336筆數不變。未改程式碼、未重新部署，9973/9974均未操作。舊020a40c對已刪字形原文的精確辨識可能失效，新版正規化尚未部署；mm系列仍未加入，既有換算係數不變。若要回復可從既有相容SQL擷取22列重新建立（勿重跑全量seed；新ID需確認引用）。完整清理文字同義詞及毫米安全閘門仍須新版，但依使用者要求不再停留於單位，優先進入標單解析、材料對應、估算驗證。上一回合提供的主機更新腳本不再是本次字形清理前置步驟。

## 2026-12-01 — 使用者確認單位字形要求與固定版本切換

- 使用者截圖確認 ID285（㎏）與286（ｋｇ）為不必要字形變體，原ID8 kg保留；僅刪除同義／字形冗餘，不刪除不同倍率的g/kg/t、mm/cm/m/km、mm2/cm2/m2/坪/ha、mm3/cm3/m3/ml/l及獨立計量。正式唯讀再次確認146筆，ID285/286仍存在；材料104、歷史交易101922。現行020a40c只辨識實際主檔，因此尚未執行DELETE，避免已要求的噸與真實M³等失效。清理+毫米腳本先前已通過隔離驗收，預期95筆，待正式新版實際上線證據後執行。
- b16729b固定候選run46686915681三Job已completed/success；新增 main scripts/deploy_verified_2a_update.sh：以既有020a40c映像與原部署目錄為前置守門、從舊backend私下讀取環境變數、下載固定b16729b完整源碼、獨立project 127.0.0.1:19973預演、路由和唯讀projects及容器隔離成功才切換9973；失敗使用原compose及舊映像回退。未直接登入主機，腳本尚未於實際主機執行；不自動執行資料庫遷移、不動9974、不輸出連線字串。使用者執行並回傳2A UPGRADE PASS及release path後，核對正式DB清理，再繼續真實重播。

## 2026-12-01 — 單位收斂驗收結束，轉入真實標單重播

- 使用者要求保留一種字形、不要再停留在單位。候選 e17d394604686d8e014181a308e31edcc8b3fa0b：UnitConversionService.cs 完整明確 canonical alias map（54個既有物理單位冗餘寫法，正規化後case-fold，仍拒絕內部空白及衝突），保留g/kg/t/m/cm/km/m2/cm2/ha/坪/m3/l/ml/cm3與不同計量維度。scripts/migrations/20261201_canonical_unit_cleanup.sql 交易鎖、同類別/正係數一致、非基準、無material_master/detection_category引用才刪除；不改引用或原始標單；其他FK由DB約束守門。正式DB唯讀檢核各物理alias無上述引用，ROLLBACK預演146→92，未正式DELETE；因舊020a40c不辨識所有alias，需先部署通過版後再執行此腳本及mm後置腳本，預計95筆（含mm、mm2、mm3）。不能直接在舊版刪除噸等。CI run46686563388 三job SUCCESS、metric-unit-postgres日誌187 PASS（含移除後54種寫法仍對應及冪等測試）。不再擴充或重複單位研究；目前唯一部署阻塞為學校主機無SSH能力、需實際切換驗證。正式DB仍146、9973仍020a40c，9974不動。
- 已進入下一任務：實際重新讀取原始標單.zip的21 xlsx/105 sheets，以ZIP/XML讀取前60列的表頭，較寬鬆的header盤點（不等同前次工項候選/65 parser近似表頭），80 sheets有量價/單位表頭、83表頭，27多欄位表頭；其中數量/崴正14、數量/崴正數量7（複價）、2（金額）、數量/崴正+總價2、數量/崴正+金額1、單一數量三單價三複價1。27表頭沒有唯一明示決標/核定/最終/實際數量且唯一價額欄，也無明示最終單價。因此不能憑欄名或右欄猜最終值；既有唯一同列公式通過的範圍保持，剩餘歧義必須以真正最終報價/量價證據核對。
- b16729babcdf5ead900ebe92fa17ffcebacfc241：tests/WorkbookParserTests/RealWorkbookReplay.cs inventory遞迴讀住宅/工廠資料夾（忽略reparse point與Excel鎖檔），每張sheet用實際TenderExcelParser獨立probe（5M掃描上限），紀錄ParsedCandidate/NoParsedRows/NeedsColumnReview，SelectedSheets仍空白、不得將所有sheet視為最終。新CI run 46686915681 in_progress/尚無結論；workbook-contract in_progress/尚無結論；smoke in_progress/尚無結論；metric-unit-postgres in_progress/尚無結論，未核實真實C#重播。當前容器仍無dotnet及XLS讀取依賴；26原始檔仍私有，5 xls尚未讀；不得上傳原始檔或明細到Public GitHub。下一步用正式C# runner完成26檔inventory、確認最終sheet/量價後同分母重播與核定真值驗證。無新增正式DB或主機寫入。

## 2026-12-01 — 單位安全辨識及 Docker 全部候選驗收通過

- 固定候選 commit e783515d13ab2e0ec7e14fe35e1add9e35073ea4（deploy/docker-split-20261201）。上一版5da12d5 run46684506919實際metric-unit-postgres 107 PASS、workbook-contract SUCCESS（ROUND/SUM正向、複雜公式拒絕）、Docker路由PASS但舊隔離組合指令失敗。此次 .github/workflows/docker-split-smoke.yml 改用docker inspect的HostConfig/NetworkSettings實際埠綁定、獨立後端index存在檢查，不放寬隔離條件；MetricUnitPostgresChecks.cs 增146正式相容列的同型測試（隔離初始5基準故143列含毫米、非正式149），重跑冪等、一基準、17量價守恆、6模糊拒絕及錯噸係數拒絕。
- Actions [46685383370](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46685383370) 三Job均completed/success：metric-unit-postgres job142777806980實際日誌132 PASS；workbook-contract job142777807261 SUCCESS；smoke job142777806524 SUCCESS，實際NetworkMode=2a-split-ci_app、PublishAllPorts=False、PortBindings={}、EffectivePorts={'8080/tcp':None}，後端無wwwroot/index.html、前端在API restart仍成功，完整routing/request guards通過。舊compose port字串檢查由實際結構檢查取代，不能據此斷定先前失敗具體是哪個命令。候選可進正式主機loopback staging，未使用正式DB執行CI。
- 正式目前仍為020a40c、146啟用單位；此次無正式DB或主機操作。學校主機無SSH連接能力，需使用者執行固定commit部署：保留原目錄 /home/grpe/2a-split/docker.TB9gyL 與舊2a-api:020a40c/2a-web:020a40c；從既有backend環境私下讀取連線與public host，不輸出憑證；以新Compose project/127.0.0.1:19973先建置、smoke、唯讀/api/projects、隔離驗證，通過才切換2a-split的9973，失敗使用舊compose及tag回滾。不得動9974。正式版本切換及HTTP驗證有實際證據後才執行scripts/migrations/20261201_mm_after_safe_backend.sql，預計146→149，再檢核；不重跑最早2個單位migration。真實標單完整C#重播及估算真值尚未完成。

## 2026-12-01 — 正式常用單位相容擴充及毫米系部署閘門

- 使用者要求常見單位全部處理，舊正式020a40c只查實際主檔、無alias resolver。為立即支援噸/公噸等，在現行資料結構下採同物理類別非基準相容列（會顯示於單位主檔，並非146個不同量綱/標準單位）；不將個/只/支等任意互換。候選腳本 scripts/migrations/20261201_common_unit_compatibility.sql commit f8dbfc36319dbe0ae39dc2e13d52c29a9126bcbf，交易鎖與正確基準係數守門，原58筆快照前置查詢，預演ROLLBACK 146筆後正式COMMIT，獨立SELECT確認146筆/146啟用，82類別/82基準，68物理單位及相容寫法、78獨立計量（新60物理列、28獨立計量）；SYN 0，正規化重複0、不唯一基準類別0。25組正式DB唯讀SQL係數/同量綱/啟用檢核25/25，包括噸、公噸、T、Ｔ、㎏、平方公尺、㎡、立方公尺、㎥等；SQL近似舊正規化，非網站HTTP或正式C#端到端實測。材料104、建案336、歷史交易101922筆數不變，原始資料未修改。原主檔ID保留；未完整DB備份，回滾前檢查新增單位引用，不能盲刪。原兩個初始migration不再重跑（現有別名會觸發guard）。相容列待未來安全部署後檢視引用，再決定是否統一至標準別名表，未自動合併或刪除。
- af51c74 run46674146394 workbook-contract 實際日誌顯示正向ROUND/SUM PASS，後續 ObjectDisposedException（ClosedXML重複SaveAs已關閉stream）；smoke因Ubuntu apt連線逾時失敗，非已確認隔離守門。ec92a48b85f61c47777791919c21a39f467cfebb 修正每組公式使用全新workbook/stream，前次run46684345176 smoke completed/failure；metric-unit-postgres completed/success；workbook-contract completed/success。
- 5da12d5cc5dcb8a99dcfb5f0cb1b3d9d2497c380 新增 scripts/migrations/20261201_mm_after_safe_backend.sql，嚴格要求新版拒絕內部空白已部署才補mm=.001m、mm2=.000001m2、mm3=.000000001m3，與既有資料相容且不重跑原migration。UnitConversionService.cs 增毫米/公厘等明確別名，MetricUnitPostgresChecks.cs 增8換算與3空白拼接拒絕測試。候選run [46684506919](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46684506919) metric-unit-postgres in_progress/尚無結論；smoke completed/failure；workbook-contract in_progress/尚無結論；新測試未核對日誌，不宣稱通過。正式舊版未部署更新，未執行毫米SQL，台/臺同義仍須新版resolver；才/尺、ton、複合/不明確單位保留人工。無直接學校主機SSH權限，不宣稱已切換9973或驗證UI；9974完全不動。

## 2026-12-01 — 正式 Supabase 單位主檔第一階段已提交並驗證

- 使用者同意正式遷移。以候選 af51c74ae9a578b20514db2aef4cba875a8d5cf1 的 scripts/migrations/20261201_metric_tonne.sql 與 20261201_all_tender_units.sql 為來源，合併單一交易，鎖定單位兩表，檢查原11筆SYN類別/基準係數1快照，5秒lock timeout；因正式020a40c舊NormalizeUnit會去除內部空白，本階段排除mm2新增項，避免M M2誤判。前次相同交易預演ROLLBACK得58筆，今次正式COMMIT成功，獨立SELECT確認58單位、54類別、58啟用、SYN-及2A-unit:臨時類別0。原有ID保留，重量/長度/面積/體積與獨立計量中文類別命名。實際係數t=1000kg、cm=.01m、坪=3.305785124m2、l=.001m3，四物理類別開啟換算；其餘獨立計量不可互換。
- 前後計數相同：材料104、建案336、歷史交易101922。SQL未修改上述三表或任何標單、歷史量價，非逐列hash驗證。原11筆單位及類別快照已於前次對話唯讀取得，無完整DB備份；如需回退，先查新單位依賴及新交易，不能盲刪；恢復原類別名稱/allow_conversion須另經核准。此次未部署後端或前端、未動9973/9974，正式版本仍020a40c；新版別名及空白拒絕尚未正式生效，mm2留待部署後新增第59單位。正式網站UI尚未實測，請重新整理單位管理頁核對。
- 前次查詢run46674146394：metric-unit-postgres SUCCESS、workbook-contract FAILURE、smoke FAILURE；仍須查實際失敗日誌並修復，不直接上線候選。下一步修復量價公式回歸及Docker隔離驗收，再部署並完成mm2和完整真實標單重播。

## 2026-12-01 — 量價公式測試編譯修正

- 8e68410 run46673933717 workbook-contract/metric-unit-postgres 均在測試專案編譯失敗，實際日誌 CS0136：Program.cs 新測試 headers/rejected 與 top-level 區域變數命名衝突，並非公式演算法或SQL驗收失敗。已於候選 af51c74ae9a578b20514db2aef4cba875a8d5cf1 修正兩個區域變數名稱，無其他行為改變；run 46674146394 in_progress；metric-unit-postgres in_progress/尚無結論；workbook-contract in_progress/尚無結論；smoke in_progress/尚無結論。不得將新候選宣稱PASS，先前6767ae0的96條PASS仍是已完成之獨立單位候選證據。正式未遷移/部署，無DB寫入及9974操作。

## 2026-12-01 — 全單位候選主檔及安全量價公式辨識

- 使用者要求所有單位對應建好，繼續量價欄位。再次讀取26原始檔中的21 xlsx，使用前一輪相同 Python ZIP/XML初篩與共享公式展開，15168候選列/111原始單位寫法。原DB唯讀核對11單位（皆SYN獨立類別、基準factor1且不允許換算）。現況支持12863列（84.80%）、新增同義別名430、新物理單位217、新獨立計數單位1474、複合或不明確184（38原始寫法）；方案14984/15168=98.79%、+13.98pp，屬可辨識來源單位試算，非材料Auto、真值精度或已確認最終sheet。其餘5 xls仍未讀。
- deploy/docker-split-20261201 commit 6767ae003b50b8225e0f8c010837fd625bdc09b4：崴正/Services/UnitConversionService.cs 擴充 SI/全形/米、m2、m3、公升、台/臺等明確別名，保留內部空白並拒絕（M M2不得合併成mm2）；scripts/migrations/20261201_all_tender_units.sql 在前一公噸遷移後執行，新增cm=0.01m、mm2=0.000001m2、坪=3.3057851240m2（依主檔小數精度）、l=0.001m3、43個獨立計數或時間等單位（個/只/支等不可相互換算）；合計含t新增48主檔、現有11保留、預期59。原始詞才/尺/建坪/頓/%及多單位混寫不強行建立可換算關係；不同量綱不得換算，已存在衝突設定中止；不改材料ID、原始標單、歷史量價。正式未執行migration，需依前述備份、停寫及回滾規則。勿把資料庫已建立與候選已建成混同。
- 新 CLI --all-unit-postgres 同一隔離 PostgreSQL16 job 驗證兩個migration重跑、物理量價守恆、43獨立單位拒絕跨單位、空白拼接及複合拒絕。Actions [46673441573](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46673441573) job142734660455 SUCCESS，實際日誌96條PASS；workbook-contract SUCCESS；本次查詢 metric-unit-postgres completed/success；smoke completed/failure；workbook-contract completed/success。未執行正式Supabase遷移或候選真實完整C#重播。
- 量價欄位同分母Python初篩：原4507歧義，按header組合為數量/崴正1619、數量/崴正數量+複價1383、三單價三複價1339、數量/崴正數量+金額128、數量/崴正+金額36、數量/崴正+總價2。檢查公式結構後，單乘積ROUND(+q*p,n)與SUM(q*p)可安全去除包裝/一個正號；保持唯一引用，拒絕多組或算術巧合。相同15168候選分母：10661→11508列初步可判欄位，4507→3660歧義，+847列；多欄位已辨識且三欄原始快取數字齊備812列（不是847新增列全部有最終價），核心新格式+單位候選25→31；整張sheet無歧義子集仍8554列/16核心，17張仍有歧義；不是完整C#、核定實際價或Auto。不得僅依欄名崴正、右欄或乘積碰巧相等判斷最終決標。
- 候選 commit 8e684106d20f015a6eef2929e7c71d3b40043b18 修改 TenderExcelParser.cs 與 WorkbookParserTests/Program.cs，新增上述兩個公式格式與4種複雜公式拒絕、多組有效公式拒絕測試，沒有變更人工選欄。新CI [46673933717](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46673933717) in_progress/尚無結論；未核實實際C#結果。下一步驗證CI，針對17張歧義表確認最終欄位/快取、5 xls、正式DB migration及Docker isolation驗收，然後完整真實重播。未修改正式DB、部署020a40c、9973/9974或提交任何真實明細/檔名/量價/hash。

## 2026-12-01 — 公噸換算候選實際隔離 PostgreSQL 驗收

- 固定 commit de9af24f527624f9e6bb61f7809f6723f7bf971c，Actions [46669671018](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46669671018)，metric-unit-postgres job 142721118822 實際 dotnet step SUCCESS，日誌共 32 條 PASS：未建立t拒絕、原始kg基準遷移重複執行只新增一筆t=1000、6種公噸寫法量價守恆及base conversion、6種體積寫法、kg逆向t、7種不相容/不明確單位拒絕、跨量綱拒絕、材料身份仍需核定、既有錯係數遷移拒絕、停用來源/目標拒絕。workbook-contract job 142721119571 SUCCESS，日誌確認 expanded generic PSI... 與 WorkbookParserTests: all checks passed。此次查詢 metric-unit-postgres completed/success；workbook-contract completed/success；smoke in_progress/尚無結論。這是隔離 PostgreSQL 16 受控測試，不是正式 Supabase 遷移或26份標單實際Auto重播。
- 正式資料庫維持不變；正式部署020a40c、9973/9974未動。下一步：量價欄位驗證與XLS資料讀取、候選Docker isolation完整驗收、真實標單同分母重播；正式遷移須遵守上一條備份及回滾約束。

## 2026-12-01 — 公噸換算與明確單位別名候選（正式DB未遷移）

- 唯讀 Supabase 確認 kg (id8/SYN-kg) 及 m3 (id11/SYN-m3) 都是有效基準、factor=1、category active、allow_conversion=false，無 t/噸/公噸/m³/立方公尺。舊 database/20261009_seed_2a_detection_units.sql 曾寫 t factor=1 且依舊類別名稱，禁止沿用於當前kg基準。上一輪真實XML近似反事實：單位補齊前21、後25個列級核心身份候選（+4），全表無歧義子集12→16；未執行正式C#重播、不代表已發布量或整體精確率。
- 候選 deploy/docker-split-20261201 commit de9af24f527624f9e6bb61f7809f6723f7bf971c：崴正/Services/UnitConversionService.cs 增明確來源別名（t/T/全形T、噸、公噸、tonne；kg/公斤/千克；m3/M³/全形、立方公尺/立方米），保留原始字串、依實際主檔換算、不猜ton或跨量綱、不建立虛擬單位，已定義別名與canonical衝突時拒絕，停用單位/類別拒絕。數量乘係數、單價除係數的原契約不變；核心身份不直接發布。
- scripts/migrations/20261201_metric_tonne.sql：獨立交易+鎖，驗證唯一有效kg基準及factor=1、類別不得有未知其他單位、既有t須同類別且factor=1000/非基準/啟用，拒絕舊錯誤t與衝突別名；新增t=1000，僅開啟kg類別換算，重跑不新增重複。無變更主檔ID/歷史資料/標單，未執行正式SQL。正式套用前需凍結寫入、備份unit_master與unit_category及DB快照、核對現況及FK/新歷史依賴；若未新增使用紀錄可依備份交易回復新增t與原category設定，若已使用不得盲刪或把正確歷史量反向乘1000，應保留資料以相容版本向前修正。不得使用舊seed作回滾。
- tests/WorkbookParserTests/MetricUnitPostgresChecks.cs、新CLI --metric-unit-postgres、候選Docker workflow獨立PostgreSQL16 job：測試遷移重複、量價守恆2.5t×24000=2500kg×24、反向、別名、跨量綱/模糊單位、停用、錯係數拒絕、身份需核定。新run [46669671018](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46669671018) 查詢 metric-unit-postgres in_progress/尚無結論；workbook-contract in_progress/尚無結論；smoke in_progress/尚無結論；尚未核對新job實際日誌，不宣稱PASS。上一候選279af83 run46665432068 workbook-contract SUCCESS，Docker smoke FAILURE。正式仍020a40c，無DB寫入、無部署、9973/9974不動。下一步核對新CI，確認最終量價欄位及完整C#重播；新重播工具會共用新版換算服務，不可將該比較稱為舊單位政策與新版政策的對照。

## 2026-12-01 — 真實標單 ZIP 已取得；合欄規則實測近似與第二版候選

- 使用者上傳標單.zip，解壓成功26份（住宅15：12 xlsx/3 xls；工廠11：9 xlsx/2 xls），SHA256皆不同。已解除檔案存取阻塞。容器無dotnet/docker，無xlrd/calamine且離線安裝xlrd失敗，5個xls未讀，未取得人工最終sheet/欄位manifest；本輪用Python ZIP/XML原始快取值、共享公式展開及近似C#欄位/排除守門掃21份xlsx全105工作表。非ClosedXML格式化、非完整選定標單重播，原始資料/檔名/明細/量價/hash均未提交。
- 65表頭、43工作表有候選列，15168候選（住宅9639/工廠5529），規格空或同名15075，核心文字且規格缺漏498（鋼筋225/混凝土270/鋼骨3，依關鍵詞優先分類）。10661列量價初步無歧義、4507未取得唯一量價公式；17張有歧義。全表無歧義子集8554候選、核心192；非人工確認最終工作表。f47969e合欄錨定特徵僅7（皆鋼筋），全7量價歧義，新增合格0。舊a00d062在缺規格/同名gate本來拒絕；0不是整體自動對應率。
- Supabase唯讀單一SELECT快照：核心主檔鋼筋id2/單位kg、混凝土id1/m3、結構鋼骨id3/kg，均啟用；67字典詞皆帶廠房作業區尾詞；unit_master 11單位各自獨立類別、不允許換算，無t/噸/m³。225鋼筋相關列原文單位噸91、T62、kg/KG15、其他57；混凝土m3/M3共214、M³12。不可將材料相關列當材料用量真值。下一步需分離別名正規化、重量類別/係數安全遷移，不直接寫DB，原始單位與量價保留。
- Python反事實：保守純材料錨定PSI、千分位/括號/前置強度、kg/cm2、鋼筋明確等級/尺寸範圍，排除任意施工費尾詞。77特徵命中（混凝土65/鋼筋12），47量價歧義、5無正量、21符合既有單位（全混凝土）；假設明確t/噸及m³換算後25（增4鋼筋T）。全工作表無歧義子集12/16；皆為初步身份候選，非精確率、可發布量、正式網站對應率。因原始欄位格式、表範圍及真值未核定，不宣稱實測整體Auto或估算MAPE。不得為追覆蓋率放寬施工/純人工及混合材料守門。
- 已提交候選 deploy/docker-split-20261201 commit 279af83091c9195c60ba365a49410c5f1a3d377b：SafeMaterialDictionary.cs 增 ExpandedConcrete/ExpandedRebar 錨定泛用規則（保留原規則、IDENTITY及QUANTITY_REVIEW_REQUIRED、主檔/字典衝突/單位/數量守門）；MaterialDictionaryChecks.cs 增5正向7拒絕虛構測試；RealWorkbookReplay.cs 修正候選標識 expanded-embedded-core-v2，避免硬寫f47969e。新CI run 46665432068 in_progress/尚無結論；已核對提交3檔。前一輪3fbc083 run46662876728 workbook-contract SUCCESS，Docker build/routing PASS，隔離檢查FAIL/restart skipped。本次未實際執行新C#、未更動正式DB/schema、部署020a40c/9973或9974；下一步完成單位與量價解析改善、真實C#重播及工程真值驗收，未重跑無關研究。

## 2026-12-01 — 真實標單前後對照重播工具（資料原始位元組存取阻塞）

- Library /產學合作 已重新列出最近26份最終標單（21 xlsx、5 xls）；本次全部26份 materialize 回傳無授權原始位元組路徑，另以單筆 canonical Library ID 確認亦拒絕；容器無原始檔且無 dotnet/docker。不能使用檔案索引、報告或舊XML聚合替代真實重播。工作表與最終量價欄位 manifest 仍缺，不宣稱實測覆蓋率、精度或誤差。下一步需在當前對話提供原始檔（可單一ZIP），或授權可讀本機路徑，保持原始資料不進公開GitHub。
- 候選 deploy/docker-split-20261201 commit 3fbc08397649d4d3c4ad6e50aa74e75992bc0150；新增 tests/WorkbookParserTests/FrozenA00d062Dictionary.cs（a00d062 原始 matcher test-only 凍結，僅改類名及共用 record 宣告）、RealWorkbookReplay.cs，Program.cs CLI。--real-workbook-inventory <資料夾> <新JSON> 使用原 C# parser 列 sheet+SHA256、SelectedSheets 留空；--real-workbook-replay <選定manifest> <新JSON> 使用相同解析列、相同 PostgreSQL repeatable-read/read-only 交易字典與主檔、正式 UnitConversionService，前後版本逐列對照，分列身份與非身份覆蓋、增減/異材料、失敗及零列；同內容hash不得重複、明確選sheet、hash核對、掃描上限、拒絕覆寫輸出、無 SaveChanges/Migration。輸出含 sheet/row/material ID，僅供本地私密核對，不提交 GitHub。未核定真值的 Accuracy/QuantityPublicationRate 為null。檔案級解析失敗不納入成功列分母且非完整驗收。
- 舊 f47969e run 46660463870 最終 workbook PASS、docker build/routing PASS、API isolation failure、restart skipped；新工具 run [46662876728](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46662876728) 查詢 in_progress/尚無結論。目前僅GitHub提交與差異確認，未執行真實重播或新工具的DB路徑。正式020a40c不動，無正式DB、9973或9974操作。已通過的研究不重跑；本次新增受控凍結基線契約由候選CI驗證。

## 2026-12-01 — 合欄核心身份候選 C# 回歸 PASS

- 固定 f47969e4f0e35c24261e6f8d82fa01ac0635a459，Actions run [46660463870](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46660463870)，workbook-contract job 142688309557 SUCCESS。實際日誌兩次 PASS: combined field preserves source quantity and unit price、兩次 PASS: combined workbook maps core identity without fabricating a qualified alias（自動／人工選欄各一次），PASS: combined name/spec core identity only; no fabricated alias or publication authorization，最後 WorkbookParserTests: all checks passed。新增正反及安全契約確實執行，非真實標單精確率，未測真實資料、隔離PostgreSQL發布或正式UI。
- Docker smoke job 142688308976 查詢狀態 in_progress/尚無結論。正式仍020a40c。未變更部署、正式DB、9973/9974。下一步用隔離真實標單重播計算實際提升與人工標註精度；保留已通過的受控測試證據，不重跑無關研究。

## 2026-12-01 — 名稱規格合欄核心身份辨識候選（已提交，未驗收）

- 使用者核准接續真實標單自動對應前置條件改善。候選 deploy/docker-split-20261201 commit f47969e4f0e35c24261e6f8d82fa01ac0635a459，基線 a00d062。修改 崴正/Services/SafeMaterialDictionary.cs：只在規格空白或與名稱正規化相同且原 QualifiedKeyword 無效時，新增錨定名稱特徵核心身份路徑；鋼筋明確 SD 等級/D或#尺寸、混凝土明確 f'c 或強度單位、結構鋼骨明確鋼材級別。非核心、含其他描述的未覆蓋格式、裸材料名稱、非空且不相同的缺乏資訊規格仍不走新路徑。沿用主檔唯一、啟用、字典衝突、正量、物理單位、供料施工及排除詞守門；IDENTITY: + QUANTITY_REVIEW_REQUIRED，原 FinalBidService/FinalBidQueryService 已有防止身份Auto成為數量歷史的守門，未變更正式發布條件、QualifiedKeyword、學習別名及原始規格。
- tests/WorkbookParserTests/MaterialDictionaryChecks.cs 增加18個正向組合、18個負向組合、5項衝突/停用/缺主檔/物理單位守門；Program.cs 新增合成工作簿自動選欄與人工選欄兩路解析再比對契約。保留現行解析器同欄結果、不偽造規格，未更改解析欄位優先序；未擴張非核心Catalog規則。所有新增測試使用虛構泛用案例，未提交真實標單。
- 重新取得 GitHub commit 確認3檔存在；Actions run [46660463870](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46660463870) 查詢狀態 in_progress/尚無結論。目前無新增實際C#驗收結果，不把測試撰寫或CI排程當PASS。舊a00d062 workbook PASS僅適用該版；Docker隔離失敗仍待診斷。無正式DB寫入、Migration、部署、9973或9974操作。下一步檢查新CI，補真正標單隔離重播及人工真值，確認實際增量、精確率與估算誤差；不可將前次XML初篩候選直接視為新增Auto。

## 2026-12-01 — 候選 a00d062 CI 實際結果（部分 PASS，禁止直接切換）

- 固定候選 a00d0625391c24f507c7afc8fd49b296ea68f1d1，deploy/docker-split-20261201。Actions run [46638926968](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46638926968) completed/failure；workbook-contract job 142612666091 SUCCESS，實際日誌末尾 WorkbookParserTests: all checks passed；smoke job 142612665741 FAILURE，前後端映像建置及 scripts/smoke-docker-split.sh 路由/請求守門 PASS。
- 失敗步驟 Verify API is private and contains no frontend bundle exit 1；同一步驟依序檢查 backend 8080 無 host port 及 /app/wwwroot/index.html 不存在，日誌未指明哪一條失敗，不可逕稱 API 已外露或殘留前端。Compose 原碼 backend 僅 expose 8080，無 ports；Dockerfile 使用一般 dotnet publish；候選 Git 路徑崴正/wwwroot/index.html 查無。下一步分開檢查實際 Docker port bindings 與映像內容，取得失敗證據後再修正，API restart 測試尚未執行。
- 受控 workbook 回歸 PASS 不等於26真實標單重播或正式瀏覽器驗收；下一步另行完成名稱規格合欄的保守身份辨識、凍結資料及核定真實量價盲測。正式 020a40c 不變，無程式/DB/正式網站/9974 操作，本次僅核實 CI 並更新交接。

## 2026-12-01 — 真實標單自動對應前置條件稽核（實測；非 C# 重播）

- 基線候選 a00d062。依實際 TenderExcelParser.cs / SafeMaterialDictionary.cs，使用本機 Python ZIP/XML 全工作表掃描 21 份 xlsx、105 工作表，65 個辨識表頭（58 張），44 張有候選列；5 份 xls 未讀。未指定最終工作表、未人工標註，不計為完整有效工項或精度。初篩：已辨識表頭後具有名稱、單位及任一數字量價欄，排除常見摘要及中文分類碼；不等同 C# ClosedXML 格式化、合併格處理或完整排除規則。
- 15,384 候選列中規格空白/未辨識 14,252、名稱與規格相同 1,039、名稱與規格基本格式符合 93（0.60%）；499 列含鋼筋/混凝土文字皆遇規格缺漏/相同。SafeMaterialDictionary.Decide 的 QualifiedKeyword gate 先於 exact alias 和 catalog fallback，兩者不能靠擴充字典單獨修好。DetectColumns 另有規格與名稱可能同欄的問題。多欄候選 6,863 列，XML 直接乘法/ROUND 唯一公式 583，6,280 未取得唯一證據（未展開共享公式、未用算術猜測）；非上一輪較窄取樣的分母，不能直接比較。
- 探索性核心材料條件：499 列中簡單明示排除詞 50、混合材料 1、物理單位未確認 57、數量欄/正值未確認 226、通過上述初篩 165；其中既有狹義身份名稱格式 57，另有鋼筋直徑/等級或混凝土強度文字 92，無上述格式16。這僅是候選身份證據，不是實際 Auto、數量可發布、準確率或人工核定。建議下一輪優先驗證名稱規格合欄的保守身份辨識，保留單位、重複、供料/施工及歧義守門，不放寬正式數量發布。
- Supabase 唯讀 SELECT：67 個字典詞、0 完整名稱|規格別名、67 個字典啟用材料、104 啟用主檔；336 核准建案 117,952 既有明細全部具有非空且不同名稱規格，歷史儲存 Auto 16,786 / Manual 101,166，不是本版自動重播結果；exact active qualified alias 0。336 建案有來源雜湊及基本條件，與26份原始檔 SHA-256 完全相符數為0，不能因此斷言無同案或不同版本重疊。真實估算 MAPE 尚無可核定配對及實際總量標準答案，待建案基本條件與標單明細範圍確認，不以歷史模擬回測冒充。
- 本次只有原始檔唯讀掃描、資料庫唯讀聚合及交接紀錄，無真實文件/工項名/量價/雜湊提交；未修改程式、正式部署、資料庫或9974。CI push run 尚無實際結論，人工欄位固定選擇仍待驗收。

## 2026-12-01 — 候選版 CI 驗收啟動設定

- a00d0625391c24f507c7afc8fd49b296ea68f1d1：原 Docker split smoke 已設定候選分支 push 觸發，本次加入獨立 workbook-contract job，使用 .NET 10 執行 WorkbookParserTests（包含人工選欄合成測試），與雙容器 smoke 並行。已提交分支，尚未取得 run ID、實際執行結果；連接器查 commit workflow runs 只涵蓋 PR，45fd9b4 回傳空陣列不代表沒有 push run。需核對 Actions 頁面實際日誌，禁止將設定視為 PASS。
- 真實標單不能提交公開 repo；仍須隔離讀取、確認建案基本資料及同案排除後才計算真實估算誤差。未部署、未操作9974、未寫DB。

## 2026-12-01 — 人工欄位指定候選已接通三個匯入入口（未驗收）

- c80340e62c0c9a73e534bc7577e2ec4e8ea1c851：新增 TenderColumnSelection（每張工作表獨立、1-based欄位及表頭列、0為選填不用），TenderExcelParser 明確欄位模式、範圍/重複/工作表檢查；TenderImportController inspect、EstimationController/FinalBidImportService/FinalBidImportRequest、AnalysisCaseController/AnalysisCaseService 傳遞相同設定；WorkbookSheetPicker.vue 及 FinalBidView/AnalysisCasesView/AnalysisCaseDetailView 共用人工指定 UI 和 form payload。手動起始值只是編輯預設，需核對原Excel；並非自動偵測。決標audit記錄選擇，解析Note附欄位資訊。
- 45fd9b47ba9e5a7269154f1eb18bbdb6e815369c：增加人工選欄及重複索引拒絕合成測試。未實際建置/執行，無dotnet/docker於目前容器。未完成26真實標單重播；下一步集中建置、測試、修復失敗，驗證候選後才部署。手動單表固定欄位不適合混用數量欄的列，仍須核對，未加強制預覽鎖。正式020a40c不變，無真實資料提交、DB寫入、Migration或9974操作。

## 2026-12-01 — 獨立鋼筋與混凝土估算入口候選

- 17ab7aab7fd1c25259d49d8c7786c0fa17ef13f4（deploy/docker-split-20261201）：frontend/src/views/EstimationView.vue 增加「鋼筋與混凝土數量」頁籤。已核對 DetectionCategoryController、DetectionCategoryService、DetectionCategoryRangeService、TwoAQuantityAnalysisService；前端 GET /api/detection-category 找出結構體工程下唯一啟用的鋼筋及混凝土類別，分別 POST /api/detection-category/{id}/range，沿用待偵錯數量分析所呼叫的同一個區間服務，不建立假標單、不新增Run、不寫入歷史。顯示上下界、中位、單位、有效參考、來源案及合成標記提醒；條件變更清除舊結果並忽略過期回應。缺類別/樣本不足/請求失敗明示，不偽造估算。
- 未修改演算法或後端資料庫，未部署，尚未執行前端建置/實際API驗收。人工欄位指定、真實標單重播及解析回歸尚未完成。正式仍020a40c，未操作9974。下一步補匯入備援並集中驗收；若複雜欄位無法確認，維持拒絕回寫，不用猜測替代。

## 2026-12-01 — 展示修正候選第二批（未建置、未部署）

- ad9b0775f71def98c89184b44ada564e26a7523f：TenderImportController 預覽逐張工作表隔離解析錯誤，名稱清單不因單張歧義消失；每張預覽250000掃描格上限，總表僅提醒。現仍可能因重複開啟大型工作簿造成耗時。
- 7673e59fafd8f5cde5a5325f228559199837f0d2：EstimationView 移除產品規格試算入口，後端未刪除。
- dbe9f9bbdc24852ed77c66f94849f2b34dccd4ae：TenderExcelParser 支援 ROUND(同列數量*單價,非負整數)，修正絕對位置標記，無名稱/單位不進入量價歧義判斷，已知式計摘要不當明細，部分分類編號正規化，舊格式轉換保留掃描上限。舊格式轉換仍只保留值不保留公式；多量價無唯一公式仍須人工確認/另存，人工欄位指定未實作。摘要防重複、分類及欄位相容性需回歸，無單位原本可能允許的列也需檢查。
- 本次未實際執行C#測試（目前容器無dotnet），未完成真實標單重播；不得宣稱通過。下一步先建置測試及補齊獨立鋼筋/混凝土估算；正式020a40c不動，無DB寫入或Migration，不操作9974。

## 2026-12-01 — 展示修正候選第一批（未部署、未驗收）

- 使用者核准所有工作表可選、依內容解析，最終實際量價優先。正式仍為020a40c。候選分支 deploy/docker-split-20261201：e579720cceee802e9d42d0530f7b39f43a0343c3 修改 TenderExcelParser.cs（移除工作表名稱總表硬排除、共用名稱表頭辨識、擴充量價欄、NFKC、逐列簡單同列乘法唯一引用；多欄無唯一公式拒絕）、WorkbookSheetPicker.vue 提示、AnalysisCaseDetailView.vue 案件內按全域ID相對順序編號但API仍用原ID、BulkMaterialEstimatePanel.vue 依結構篩選。
- 527372d6703b9f2ea729b2a091f37b82d7de4aff 新增 WorkbookParserTests 泛用人工合成測試（含總表名稱的明細、兩列引用不同數量欄、無唯一公式拒絕）。尚未實際執行建置/測試，不能視為PASS。尚需檢查 preview controller 是否仍排除工作表、既有摘要與工程階層分類、多層表頭及 ROUND 等公式、人工欄位指定端到端、真實標單隔離驗證、獨立鋼筋混凝土估算與產品入口。使用者提供26份原始標單，不可上傳公開GitHub或公開Supabase。未改資料庫、9974、正式容器。先驗證再發布，不重跑無關研究。

## 2026-12-01 — Docker split 自動啟動設定驗證 PASS

- 使用者終端實際回傳 systemctl --user is-enabled docker.service = enabled；loginctl show-user "$USER" -p Linger = Linger=yes；docker inspect 2a-split-frontend-1 與 2a-split-backend-1 的 RestartPolicy.Name 均為 unless-stopped。設定檢查 PASS，預期登出及主機重新開機後自動維持/恢復（非手動停止的容器）；未實際重開主機或測試登出，避免影響9974與其他組別。
- 正式部署仍為020a40c64172f812b1955656a08ff6897143c5c7，9973 Docker 雙容器，舊 Standalone 已停用且保留回滾。主機建置、切換、唯讀API及自啟設定均通過；外部瀏覽器操作、正式寫入與實際重開機尚未驗收。下一步使用者確認公開頁面及新估算入口/案件版本，真實資料研究待資料提供。本次只更新交接，不修改應用、容器、資料庫或9974。

## 2026-12-01 — Docker split 正式 9973 切換 PASS

- 使用者終端證據：候選 /health/live 成功、舊 2a-standalone.service 原為 active；停止舊服務後僅重新建立 frontend，沿用 020a40c 已建置映像，backend 未重啟（Up 2 minutes）。smoke-docker-split.sh 明確 PASS，/api/projects GET 成功，舊 unit 開機啟動 symlink 已移除，輸出 PRODUCTION CUTOVER PASS。
- 正式容器 2a-split-frontend-1 / 2a-web:020a40c / 0.0.0.0:9973→80；2a-split-backend-1 / 2a-api:020a40c / 8080/tcp 未對外發布；專屬網路 2a-split_app。部署目錄 /home/grpe/2a-split/docker.TB9gyL，程式固定 020a40c64172f812b1955656a08ff6897143c5c7。ss 顯示 9973 由 rootlesskit PID 3727752 fd22 監聽，9974 原 rootlesskit 同 PID fd17/18 仍監聽 IPv4/IPv6；未操作圖面比對服務。未執行資料庫寫入或 Migration。舊 unit/release 保留作回滾，必要時先停止新 frontend 再 enable --now 2a-standalone.service。
- 主機本機切換、路由防護與唯讀 API PASS；外部瀏覽器 UI、正式寫入、Docker user service/linger 及主機重啟持久性尚未驗收。HTTP 無 TLS、匿名互動及寫入風險仍存在。下一步 Ctrl+F5 檢查公開9973總覽、獨立估算頁、待偵錯版本、歷史建案；唯讀核對 rootless Docker 自啟與容器 restart policy，不必重開主機或影響9974。此提交僅交接紀錄。

## 2026-12-01 — Docker split 主機候選環境 STAGING PASS

- 使用者提供 Linux 終端完整建置輸出：固定提交 020a40c64172f812b1955656a08ff6897143c5c7，目錄 /home/grpe/2a-split/docker.TB9gyL。前後端映像 2a-web:020a40c、2a-api:020a40c 均 Built，網路 2a-split_app 建立，2a-split-frontend-1 綁 127.0.0.1:19973→80，2a-split-backend-1 僅8080/tcp，均 Up。smoke-docker-split.sh 明確 PASS，後續 curl -fsS /api/projects 成功才輸出 STAGING PASS；故主機實際建置、SPA/路由、請求守門及既有DB讀取已通過。尚未取得 projects 回應筆數、正式外部瀏覽器驗收、重啟/開機驗收，未測正式寫入；不重跑已通過研究。
- 下一步沿用相同映像與目錄，驗證候選及舊unit後，停止舊 2a-standalone.service，只重建 frontend 的 port mapping 至 0.0.0.0:9973→80，保留 backend 不重啟；驗證 /health/live、SPA、projects、one-d status、公開Host/Origin，確認後 disable 舊unit但保留檔案與release；任一切換失敗即停止新frontend、enable/start 舊unit。Docker rootless service/linger 重啟持久性仍需核對。未操作9974或寫入DB。正式切換尚未執行。

## 2026-12-01 — 2A Docker 前後端分離部署候選（使用者核准）

- 使用者已取消平行對話任務，本對話接手程式、部署及資料庫。功能決策修正：保留獨立工程與材料估算（無標單時概估），待偵錯案件（有標單時比較歷史區間）另行保留；產品規格用量試算仍待收斂，本輪不變更功能。
- 使用者 Linux 實測：9973 由 dotnet PID 2711095 對外監聽；9974 由 rootlesskit 對外監聽，drawing-diff-web 9974→80、drawing-diff-api 內部8000，另有2a-demo-postgres18，全部不得操作。圖面比對採雙容器，代理細節未讀取。平行分支 deploy/split-20261201 HEAD ede5a411 已有主機 Nginx、具名登入、獨立API部署及隔離測試記錄，release 794da700 Actions 46474851093；不直接合併，因使用者指定 Docker 雙容器且沿用原公開互動免登入模式。
- 新分支 deploy/docker-split-20261201 自 ce40bf80（獨立估算UI候選）建立，程式提交 020a40c64172f812b1955656a08ff6897143c5c7。修改 崴正/Program.cs：Standalone:ApiOnly 僅允許明確公開互動模式，去除 Vue 靜態檔/SPA fallback 依賴，保留 Host/Origin/marker、1D阻擋及health。新增 frontend/Dockerfile.split、nginx.split.conf.template、.dockerignore、deploy/docker/compose.yaml、README.md、scripts/smoke-docker-split.sh、.github/workflows/docker-split-smoke.yml。沿用後端既有 .NET10 Dockerfile；Compose 2a-split 專屬網路，API僅內部8080，前端先127.0.0.1:19973→80，驗證後才0.0.0.0:9973→80。Vue以同源/api，Nginx保留Host含port且不信任客戶端forwarded headers，動態Docker DNS、100MB上傳限制及SPA/錯誤路由區隔。正式資料庫連線只在執行時從既有私密env注入，不提交憑證、不建置進映像。仍有HTTP無TLS及匿名永久寫入風險；不宣稱企業正式安全。
- 已重新抓取 GitHub commit 差異，8檔存在；新版CI狀態未取得（combined statuses空），本環境未直接建置或SSH。舊分支測試不能當此版PASS。無資料庫寫入、Migration、Linux切換或9974變更。下一步使用者終端 git clone 固定SHA，保留舊systemd服務、取得既有service.env連線設定且不輸出、Compose loopback build與smoke、唯讀projects/one-d/status及案件核對；通過後停止舊2a-standalone.service、僅重建web至9973，失敗即停止新web及啟動舊服務；成功後停用舊unit開機啟動但保留檔案及release，核對Docker重啟/開機持久性。禁止全域prune、down -v、改圖面比對容器。
 
## 2026-12-01 — Supabase 展示名稱及版本整理完成（資料庫限定）

- 使用者另行進行前後端分離，本對話只操作資料庫，不修改應用程式、Schema、Migration、Linux或9974。Supabase sbykuwypriudrgurmssb 實際盤點336個歷史案（住宅210、廠房126，來源分別SYNTHETIC_V2_PROJECTS.csv、FACTORY_20261122_V1_TRAIN），16個待偵錯案各V1。兩批原子DO交易：第一批更名336 project_master及16 analysis_case，audit_log action_type DemoRename20261201 保存各352筆完整舊/新名稱。歷史新名稱依現有縣市/用途/年度/唯一ID組成，尾端保留SYNTHETIC:來源代碼；現有BulkMaterialRangeCalculator、MaterialCapabilityService及前端來源提醒依名稱辨識合成資料，不可刪除該識別直到另一方改為可信來源欄位。原始檔名、來源hash不改；歷史案336名稱皆唯一。
- 第二批新增10版、3707列、174筆相對上一版量價差異；case 5 V2/V3 m3數量×.85/.90，7 V2 kg×.85，9 V2 kg×.92，11 V2/V3/V4 結構體正量正價列單價×.94/.95/.97，13 V2 m3數量×.90及單價×.95，16 V2 kg數量×.96、V3 kg單價×.98。只依既有結構體大項及單位做合成展示修訂，並非工程師確認各列材料或真實議價；source_note明記非實際上傳、parent ID、係數、未工程核定，source_file_name/hash為NULL，因既有source_type約束僅Upload/OneD而沿用Upload相容值。audit_log action_type DemoRevision20261201記錄10筆新增版本ID、parent ID、case、列數與理由。created_at使用實際時間，不偽造歷史時間，未建立AnalysisRun。首輪交易因舊source_sequence全NULL而差異核對失敗，整筆回滾；改用已證唯一(sheet_name,row_number)核對後成功。序列可能跳號，不重設。16案均恰一current且為最大版本號，共26版。
- 修改前後逐列JSON MD5聚合校驗完全一致：final_bid_item 117952列 46ed8f523807f358e5e6cc00a9eb99a0；historical_transaction 101922列 9796faca88b7997f7be1e04c4d1ac184；analysis_run 54列 22b818750b718dd177cd00f1704fad5d；原V1 analysis_bid_item 6082列 19463e42a4f695ba50f368498af887db。新版本未進歷史基準。原分析Run內嵌舊名稱仍保留，不修改研究證據。資料庫驗證PASS，尚未在公開9973瀏覽器實測新版本分析；真實資料尚未收到。未另作完整DB dump；名稱可依audit old_value恢復，新增版本可依audit parent/version ID逆序回滾（須先確認無後續版本或分析，還原V1 current及依原稽核時間檢查updated_at；不刪稽核紀錄）。本次僅資料操作及交接文件，不修改程式分支。

## 2026-11-30 — 使用者確認功能收斂、真實資料驗證與展示案件規劃

- 使用者認為現階段產品用量試算缺乏實用性、獨立工程估算與待偵錯案件重複。確認收斂方向：取消獨立估算前端入口、移除產品用量試算前端入口，保留後端以免破壞既有研究及整合；鋼筋/混凝土/結構體價格集中於待偵錯案件，鋼骨/模板/土方保留案件內延伸參考，依驗證決定正式支援程度。全系統UI重新設計（所有頁面、表格、表單、結果、modal、操作流程），非只改導航。尚未實作。
- 使用者將稍後提供真實建案原始檔。優先隔離唯讀檢查、確認授權、來源與工程量價口徑，按建案和時間隔離測試，驗證解析、對應、估算、合成/真實分布、基準比較；不把無人工標籤當異常真值，不把企業原始資料放公開GitHub或公開9973資料庫。先前已通過研究不重跑，最新C#全量對應、時間前推與基準、多倍率壓力補強視資料條件進行。未收到真實檔，未執行新實驗。
- 新展示需求：選擇部分待偵錯案件增加合理的V2/V3等修訂版，使用自然且不冒用真實企業/地址/實際工程名稱的中性工程名稱，建立合理修訂理由、量價變動與版本差異，呈現正常的標單修訂流程；不在每一案名稱反覆加「假建案」字樣。展示資料仍須保留可追溯合成來源、與真實資料分離，並以整體展示資料說明/報告清楚揭露，不把模擬版本當真實企業紀錄或研究真值，不移除既有研究資料的來源標記。實作時僅針對確認為展示用的案件，避免修改未確認來源案件；使用正常版本API、隔離驗證及可回滾方案，不直接改正式歷史或偽造稽核時間。此輪只記錄需求，沒有新增/更名任何案件、沒有修改程式/DB/Linux/9974。正式9973仍e8f6a23；ce40bf8部分UI候選未部署。

## 2026-11-30 — 全系統 UI 範圍與研究證據重新審查

- 使用者要求重新評估獨立估算及延伸功能必要性、整個系統UI（非僅選單），以及實驗數據是否足以支持結論。查核研究分支 ce40bf80a3c256eeff7f2a9d8bae945531c5bb0d、README/main交接及HOLDOUT_EVALUATION_2026-11-22.md，並讀取使用者提供之原估算SVG示意（非實際畫面）。此輪設計決策建議：核心保留結構體價格、鋼筋/混凝土數量、標單異常、決標回寫、歷史建案、參數及稽核；獨立估算有前期預算用途但非必須，若保留以三核心估算為主，鋼骨/模板/土方概算及養護劑/脫模劑產品規格工具降為進階/次要入口，非刪除後端或正式異常範圍擴張。此功能範圍尚未實作。全頁面重整範圍：App/global components、Dashboard、Estimation、AnalysisCases、AnalysisCaseDetail、FinalBid、Projects、ProjectDetail、Settings、AuditLog；含表格、表單、結果、篩選、版次、操作按鈕、modal、錯誤/空狀態、桌面/窄畫面，保留數量核定、資料來源、限制及發布警示，詳細統計/權重可折疊，不將無正式紅燈的新材料視為正式偵錯。現有ce40bf8只部分頁面調整，CI未查得、未部署；正式仍e8f6a23。
- 研究證據複核：336案117952列的98.76%是SQL合成代理身份覆蓋、非最新版C#全量重播/真實精確率；核心2116/3087僅身份、非量項自動核定，剩餘971示意不代表皆無實際數量，需來源確認。929建案×scope LOO MAPE13.97/16.66/16.25為同生成器回溯，非時間盲測；216組參數比較及校準597→660/929、±50%條件檢出1120→1097/1194只支持取捨，非真實Precision/Recall/FPR。不混用：11/22確為237組、474次API、300案210/45/45，留出中3案曾診斷；45住宅+27廠房凍結來源尚缺，真實工程核定仍缺。11/25既有量級診斷RC混凝土0.2631m3/m²（67案）較既有文獻參考0.54–0.66低；工料/範圍/年代不可直接相比，不能認定合成資料代表性通過。大宗工項僅既有受控功能驗證，非獨立準確度。舊C#受控40320契約、2016服務呼叫及e8f6a23 CI通過不代表上述數字真實泛化。
- 結案判斷：受控可行性與演算法比較足夠，企業工程精確率/異常準確率及最新C#全量等價性不足。下一批優先固定目前模型/資料快照，C#全量身份重播與安全拒絕分項，時間前推+簡單基準公平比較（禁止使用目標後資料，分層及棄答率、MAPE/MAE/涵蓋），受控多倍率雙方向壓力及真實核定標籤（若可得）分開報告；獨立工程資料缺口不可用更多合成行填補，不重跑舊已通過項目或調參挑test。以上為審查及建議，未執行新數值測試、未修改應用、正式DB、Linux、9974；本輪僅提交交接。

## 2026-11-30 — 前端專業版面與獨立估算入口

- 使用者核准版面整理，研究分支提交 `ce40bf80a3c256eeff7f2a9d8bae945531c5bb0d`，基線 e8f6a23 已在9973運作。frontend/src/router/index.ts 將 /estimation 獨立並兼容舊 /analysis-cases?tab=estimate；App.vue 與 assets/main.css 重新分組總覽、工程作業、資料管理及系統管理，統一深藍白灰、替換空白圖示與頭像、合併頂欄。AnalysisCasesView.vue 案件改表格，保留查詢/新增/查看及來源、地區、面積、樓層、年月、目前版本；EstimationView.vue 寬版表單與三模式（結構體價格、大宗工項數量、產品規格試算），規格模式隱藏無關建案條件，保留結果與參考案；DashboardView.vue 精簡開發說明，新增估算、偵錯、決標快捷入口，保留基準狀態。未增加鋼筋混凝土獨立估算API；原案件功能不變。
- scripts/smoke-standalone.sh 增公開模式 /estimation 與舊網址SPA回應檢查（伺服器fallback，不等同瀏覽器實際跳轉測試）。已核對提交差異及必要元件/路由靜態檢查；未取得新CI與瀏覽器實測，不宣稱已通過建置或部署。無後端、Migration、正式DB、歷史資料、估算參數或9974變動。下一步確認Standalone release smoke、新舊網址、三模式、案件清單、手機/桌面布局及9973部署。不重跑既有研究。

## 2026-11-30 — e8f6a23 正式9973部署成功（使用者終端驗證）

- 使用者終端顯示舊版4798eda active、既有service.env權限600、新ZIP 6633014 bytes已上傳。初次部署因Linux缺unzip及殘留新版目錄中止，舊版保持正常；改用Python 3 zipfile解壓並沿用既有設定後成功。
- 實際終端輸出：`2a-standalone.tar.gz: OK`、`{"status":"live"}`、`DEPLOY SUCCESS`、完整 `e8f6a23d65f50a8b11ce990f34cb1700ba3ada6f`、`active`、`WorkingDirectory=/home/grpe/2a-bid-estimation/releases/e8f6a23/app`。部署命令set -Eeuo pipefail且成功前執行GET /health/live、/api/projects、/api/one-d/status（後兩者輸出丟棄，未取得實際筆數）。第一次啟動探測curl7後重試成功。原service.env複製至新release（600），備份原unit `2a-standalone.service.before-e8f6a23.<epoch>`，保留原4798eda release。未直接檢視主機/憑證或獨立執行部署；證據為使用者貼出的終端輸出。
- 四項新版CI先前通過。部署後本機讀取驗證PASS；公開瀏覽器新版本UI、受控寫入操作及重開機尚待驗收，不宣稱正式網站98.76%實測。無Migration、未修改原歷史/字典/估算參數，未操作9974。下一步Ctrl+F5確認9973總覽/決標回寫及新版提示，正式寫入驗收使用獨立測試資料並明確隔離，勿重匯入已核定歷史。研究結論仍受合成代理真值限制。

## 2026-11-30 — 最新核心身份Auto與發布安全 CI PASS（使用者截圖）

- 使用者提供 Actions 清單截圖，研究分支固定 `e8f6a23d65f50a8b11ce990f34cb1700ba3ada6f`，四個工作流程全部成功：Research candidate contract #15（50秒）、Standalone release smoke #16（41秒）、Isolated candidate API #14（46秒）、Safe mapping and publication regression #8（51秒）。已核對研究分支HEAD及該版測試程式、發布workflow。依成功狀態及強制斷言，非核心主檔Auto持久化、不自動寫入核心數量歷史或字典、核心衝突拒絕、IDENTITY: Auto待數量核定、未核定發布拒絕及人工核定後發布均通過隔離PostgreSQL契約。Standalone workflow包含.NET/Vue建置、無DB路由smoke、tar.gz及SHA256、artifact上傳；預期artifact `2a-standalone-e8f6a23d65f50a8b11ce990f34cb1700ba3ada6f`，保留7天。尚未取得run ID/逐項日誌/實際artifact bytes；截圖證據不等於全量C# 117952筆重播或正式網站部署。前次Core acceptance #1於f8cb608通過，本次未重跑；研究結果保留原快照。98.76%為SQL代理標籤身份回測，不是獨立真實標單精確率或自動量項核定率。
- 下一步：下載固定SHA的Standalone #16 artifact、驗SHA256、依既有systemd服務設定建立獨立release與回滾點，確認9973公開網站及隔離驗收。不得覆寫正式資料庫/歷史、不得碰9974；不再重跑已通過研究。本次僅更新交接文件，無程式/DB/Linux修改，尚未部署。

## 2026-11-30 — 核心身份自動對應與數量資格分離候選

- 研究分支 e8f6a23d65f50a8b11ce990f34cb1700ba3ada6f。唯讀全117952列，核心鋼筋混凝土3087列中971示意（500混凝土、471鋼筋），鋼骨1066列中494示意。保守主檔/SD等級/預拌與f'c/結構鋼骨特徵及既有字典、單位等守門 SQL近似新增2688筆身份（核心鋼筋混凝土2116/3087，非示意2116/2116，鋼骨572/1066），所有預測合成代理標籤一致；與非核心113799互斥合計116487/117952，住宅99701/101166、廠房16786/16786。不是C#逐筆測試/真實盲測，不強行辨識1465示意，不把身份Auto視為量項核定。
- 實作SafeMaterialDictionary核心後備，Auto持久化IDENTITY:及QUANTITY_REVIEW_REQUIRED，FinalBidService禁止身份Auto納入材料數量歷史（即使事後學到精確別名），FinalBidQueryService相同守門及草稿重審篩選，ProjectManagementService發布提示，FinalBidView/ProjectDetailView明示身份已辨識但用量待核定。保留完整核定別名優先及非核心CATALOG路徑。新增MaterialDictionaryChecks及隔離PG匯入、衝突、發布拒絕、人工核定後發布契約；未確認CI/未部署。實際核心自動數量核定率尚未提升，不能宣稱95%目標達成；未動既有310歷史、正式DB、參數、Linux、9974，無Migration。下一步一次確認最新CI及實際C#驗證；真實用量與外部盲測資料仍缺。

## 2026-11-30 — 多階段對應突破，實際非核心Auto程式候選

- 研究分支提交 f6aefe930c2ffed210803ad7c7d922cfaa745dd0。唯讀全量336案117952列104材料；標準主檔正規化名稱＋單位匹配114807/117952，加入鋼筋/混凝土特徵（不學習）116167/117952（核心2116/3087），其他四折一致且至少3案的名稱學習後117952/117952（核心3087/3087），保守量項守門116233/117952（核心1915/3087）。全部成功預測符合合成代理標籤；非真實精確率，合成命名位置尾碼已觀察，非盲測。
- 實際產品候選採用不學習的唯一非核心主檔全名及明確位置正規化、樓層尾碼規格與spec一致、保留字典衝突/單位/正量/既有工料守門，不開放鋼筋、混凝土、結構鋼骨fallback；SQL近似113799/117952=96.48%，住宅98021/101166、廠房15778/16786，113799非核心列全數代理一致。核心守門1915/3087=62.03%，95%目標未達，不將100%身份辨識當量項發布資格。
- 已修改崴正/Services/SafeMaterialDictionary.cs、FinalBidImportService.cs、FinalBidQueryService.cs、FinalBidService.cs；完整核定別名優先，後備非核心匹配實際儲存MaterialId、MappingStatus Auto及CATALOG:標記，不是只提示，原核心數量歷史規則不變。新增MaterialDictionaryChecks及MaterialDictionaryPostgres實際匯入/查詢/發布隔離契約。SQL同單位、C#用既有換算，尚未逐列等價驗證；已提交，CI未確認、尚未部署；不灌入合成學習標籤、不修改正式字典/歷史、Migration、Linux、9974。下一步確認新CI、真實獨立資料；不得宣稱正式網站96.48%。原先f8cb608已通過CI不等於此版通過。

## 2026-11-30 — 計價口徑與數量資格分離提示候選

- 研究分支 `research/bid-identity-quantity-20261128` 提交 `97da71c42106d9e541fd4d566f9092c2dad1f135`。依78a450e敏感度結果撤回未部署98a320b新增一律排除規則，回復f8cb608既有守門；新增 `崴正/Services/BillingScopeReview.cs`、`FinalBidQueryService.cs` 欄位billingScopeAdvice、`frontend/src/views/FinalBidView.vue`/`ProjectDetailView.vue` 計價口徑提示。明示材料費/工料合併/工資/衝突/未知分開；不推定未知為純材料，不把kg/m3或計價文字當數量核定。唯讀提示不新增發布權、不修改Auto、數量、價格、歷史或資料庫schema。
- `tests/WorkbookParserTests/MaterialDictionaryChecks.cs` 新增9組文字判讀及一律排除回復斷言；`MaterialDictionaryPostgres.cs` 新增既有工料API提示契約。核對提交差異成功，CI未確認，尚未部署。正式字典仍67舊項、核定真值缺口未解，正式Auto未提升。先取得工程核定真實別名/材料數量來源，勿直接灌入合成標籤；不重跑已通過研究或改310筆交易。未修改正式DB、Linux、9974。

## 2026-11-30 — 工料字樣歷史敏感度完成；不直接排除歷史或部署守門候選

- 固定98a320b550c5cb401dc55ef3125a448f4154e9b3候選；GitHub連接器僅查PR工作流程/combined status，未取得新push CI，98a320b未驗收。先前f8cb608五項CI仍有效於原版，不重跑。
- Supabase SELECT CTE：336 Approved案有效metadata；593建案×材料正觀測（混凝土319、鋼筋274）。固定現行settings及留一參考池（同用途、SRC嚴格同結構、六因子排序Top8及加權P15/50/85）；原始歷史交易總量固定為測試觀測。三策略A原樣、B參考池中排除連結同案final_bid_item名稱或規格含「含材料工資與施工」交易後聚合、C有該交易之整個參考建案×材料排除；三者皆排除目標自身。非C#逐案呼叫，非真實/外部盲測，未確認其他工料語詞、計量口徑或正確真值。第一SQL欄位重複lower_quantile失敗，改explicit projection成功。
- 住宅混凝土193組中116受影響、162筆交易、占住宅總量13.07%（受影響組平均21.10%）；鋼筋148組中93受影響、148交易、占總量16.02%（平均24.23%）；均無整案材料總量歸零。不能把209材料×案組當209獨立案。三策略593/593皆可估，廠房各126組不變。全體A/B/C：混凝土MAPE13.97/15.17/14.19%，MAE408.31/494.30/415.88m3，涵蓋205/204/214除319；鋼筋16.66/18.26/17.35%，MAE70235.70/89054.81/74499.47kg，涵蓋167/175/181除274。住宅A/B/C混凝土15.43/17.43/15.80%、涵蓋118/117/127除193；鋼筋17.27/20.22/18.55%、涵蓋88/96/102除148。無該字樣的住宅目標子集混凝土77組MAPE17.02/19.08/16.99%、鋼筋55組18.86/21.06/21.04%。無字樣不代表工程真值。價格不受本次參考池量項策略影響，未重跑價格。
- 決策：不刪除、不重算正式310筆歷史、不直接部署98a320b新守門；工料合併之價格含工資不必然使kg/m3材料數量失效，應分開判斷計價口徑及數量計量口徑，完整材料+工資且物理量可信者與單純工資/不可換算者分離。先取得估算/採發核定與來源證據，避免訓練資料和目標口徑不一致，既有合成資料不視為工程真值。正式字典仍缺核定別名，無正式Auto提升。本輪未改應用、正式DB、Linux、9974，只提交交接。下一步核定材料量口徑與新CI；不得自動清除歷史或宣稱研究模型已部署。

## 2026-11-30 — 補上明示工料合併守門，待回歸CI

- 研究分支提交 `98a320b550c5cb401dc55ef3125a448f4154e9b3`，修改 `崴正/Services/TwoAScopePolicy.cs`、`tests/WorkbookParserTests/MaterialDictionaryChecks.cs`、`tests/WorkbookParserTests/MaterialDictionaryPostgres.cs`、分支交接。依既有供料施工排除純材料數量政策，新增精確「含材料工資與/及施工」字樣，保留否定與分別計價例外；結構體金額仍保留。新增5種措辭、完整別名守門及3組隔離PostgreSQL匯入/人工核定/發布回歸。提交成功、CI尚未核實，不宣稱部署或通過。正式系統現行規則不變。
- SELECT 發現此字樣342列（混凝土186、鋼筋156），其中162+148=310列連結有效歷史交易；應先覆核材料計量口徑，不能直接認定全部錯誤或刪除。已凍結既有研究數值作原基準，若調整歷史必須重測受影響估算。未修改正式DB、Migration、Linux、9974。
- 正式別名：未核定核心候選411鍵/2538列中，另以明確材料級別、標準單位、排除工料/生成模板、舊字典歧義作保守優先審查，鋼筋67鍵347列；混凝土初篩0（常見f'c=280缺明確強度單位）。非正式Auto提升。沒有任何UpdateMapping稽核，尚缺工程核定別名，不能把合成代理標籤自動灌入字典。下一步先確認新回歸CI及核定計量口徑，再正式導入。

## 2026-11-30 — 正式字典導入前來源稽核（阻塞：無人工核定真值）

- 基線程式 f8cb60808f0421b19fcd50b13ea0bca65762549b，五個既有CI通過不重跑。核對 MaterialMappingService.UpdateMaterialMapping / UpdateDictionary：現有人工核定即可學習合格完整別名，衝突保留不覆寫；不需要重新實作此功能。Supabase 唯讀確認67字典、0合格分隔符；audit_log 僅126 PublishHistoryBaseline 與16 CreateAnalysisCaseFromUpload，0 UpdateMapping，住宅101166 Manual標記不能當作人工核定來源。嘗試稽核關聯查詢時 entity_id 字串與 bigint 型別不符，未執行成功；直接action_type聚合已足以確定無映射日誌。
- 全量3087核心材料代理標籤：混凝土475不同名稱/規格、鋼筋318；各至少3案且所有歷史同鍵材料ID一致者241/170鍵，覆蓋1378/1160列（合計411鍵2538/3087；住宅1782列、廠房756列）。此為未核定候選，不是可直接Auto，廠房明確包含合成情境/作業區生成模板，不應納入真實字典。先以企業確認/真實規格及材料用量為核定來源，正式Auto仍未提升。未修改正式字典、歷史資料、模型、Linux或9974。

## 2026-11-30 — 最終核心 C# 受控整合與回歸 CI PASS（使用者截圖）

- 使用者提供 GitHub Actions 清單截圖，固定程式提交 `f8cb60808f0421b19fcd50b13ea0bca65762549b`，研究分支 `research/bid-identity-quantity-20261128`。五個 workflow 均綠色成功：Core acceptance controlled integration #1（56秒）、Research candidate contract #11（32秒）、Safe mapping and publication regression #4（51秒）、Isolated candidate API #10（57秒）、Standalone release smoke #12（56秒）。證據是截圖，尚未取得 run ID、逐項日誌及 JSON 數值輸出。
- 核對該 commit `.github/workflows/core-acceptance.yml` 與 `tests/WorkbookParserTests/CoreAcceptance.cs`：CI 單一受控整合執行命令 `dotnet run --project ./tests/WorkbookParserTests/WorkbookParserTests.csproj -c Release -- --core-acceptance`；成功退出須通過 336 人造建案、40320 筆預期映射契約（20160允許、20160拒絕）、2016次 C# range service 呼叫、五折參考ID隔離、校準案重疊拒絕、區間合法與P50不變、零別名持久化及fixture筆數完整性。依成功狀態及程式斷言確認受控契約 PASS；非40320真實標單、非實際50%正式Auto、非正式網站效能；未取得受控fixture各scope涵蓋率的實際JSON，不能推算或冒稱。
- 三項研究性大樣本實驗及候選受控C#整合/回歸驗收已完成；不重跑通過項目。研究候選尚未註冊正式API/DI或部署，正式字典仍缺核定完整別名，現行Auto理論上界仍為0%（先前快照）；真實工程盲測、原45住宅+27廠房留出檔與manifest仍缺。下一步以核定別名及凍結資料作隔離獨立驗證後才決定正式導入；不得以合成標籤直接填正式字典，不把校準折參數直接當正式設定。此輪僅提交交接結果，未修改程式、Supabase、Linux或9974。

## 2026-11-30 — 最終整合驗證候選已提交，尚未完成 CI

- 研究分支 `research/bid-identity-quantity-20261128` 提交 `f8cb60808f0421b19fcd50b13ea0bca65762549b`。新增 `崴正/Services/Research/CoreAcceptanceCandidates.cs`（核定別名待審規劃、區間校準候選）、`tests/WorkbookParserTests/CoreAcceptance.cs`、Program.cs `--core-acceptance` 與 `.github/workflows/core-acceptance.yml`。未接入正式API/DI、不新增正式字典、不調整正式模型。受控全新PostgreSQL fixture預定336案、40320筆字典契約、2016次實際C# range服務呼叫，五折參考/校準/測試分離、P50不變與校準案重疊拒絕。刻意構造的Auto預期非真實效能。
- 現環境無.NET SDK、原始45住宅+27廠房獨立留出及manifest未取得，新增CI尚未確認，不能宣稱編譯或測試通過、獨立工程驗收或正式導入。原網站/正式Supabase/9974不變。下一步核對Core acceptance controlled integration工作流程，再取得凍結留出資料與核定別名，以隔離實驗驗收後才考慮正式導入。

## 2026-11-30 — 估算216組參數比較及70%區間校準（五折隔離回溯）

- 固定程式參考4798edaee2d23fd977d0f37df83f2127022d9146，核對ProjectSimilarityService、DetectionCategoryRangeService、MajorCategoryPriceRangeService；Supabase唯讀提取336案、929正觀測建案×項目（混凝土319、鋼筋274、結構體價格336），現行19項設定核對一致。六分層按md5('2a-range-20261130:'||project_id)排序輪流分5折70/70/66/65/65案。每輪外測試折f、驗證折(f+1)%5、其餘3折參考；參數選定後用四個非測試折作正式回溯參考。候選與現行同樣參考池，排除測試折。非先前LOO同分母參考池、非獨立外部或時間盲測。以JS重現C#六因子、兩位分數、時間權重、排序、離散加權分位數；浮點/同分tie與正式API未逐案核對。首次資料回傳過長、第二次空住宅SC鋼筋分組彙整失敗，改六分層取數與null處理後完成；無寫入。
- 216組=3權重（現行25/30/10/15/10/10、結構40/25/10/15/5/5、面積20/40/15/15/5/5）×TopK8/16/24/32×半衰期1/3/6×現行SRC限定或全部同結構×分位數P10/90、P15/85、P20/80。最低5、指數1固定。依驗證折、每scope住宅/廠房宏平均選擇相對絕對誤差+0.5×名義70%相對interval score，棄答罰10；15組選定參數各異（並非單一固定可部署模型）。所有929測試組合有預測。現行→候選：混凝土MAPE14.78→14.12%、MAE449.62→432.43m3、涵蓋209→184/319、寬度36.65→30.39%；鋼筋16.66→15.91%、67814.51→67235.57kg、178→163/274、41.36→36.55%；價格17.06→16.73%、10368006.57→10350817.48元、218→199/336、39.98→36.41%。住宅SC價格27.00→25.05%，廠房價格10.91→11.34%（退步），廠房SC14.39→15.68%。共同落入區間523組、1046個±50%受控情境，現行低518高474，候選低523高497；不能稱真實precision/recall。因涵蓋率下滑及部分組退步，不採用全面替換。
- 額外70%區間校準：固定現行參數，驗證與測試都只用相同另外3折參考（與上述80%參考實驗分開）。每scope驗證折非一致分數 max(0,ln(lo/y),ln(y/hi)) 的ceil((n+1)*.7)順位δ，測試區間lo×exp(-δ)、hi×exp(δ)，P50不變。15組因子1.00651–1.07647，驗證樣本51–70/組。全部929有預測，混凝土涵蓋207→225/319、鋼筋175→197/274、價格215→238/336；合計597→660/929。相對寬度混凝土37.64→43.41%、鋼筋40.67→50.66%、價格43.02→47.59%；MAPE15.23/17.25/17.01%維持不變。共同基準（原區間內597組）1194個±50%情境，低590→589、高530→508，合計1120→1097；取捨為涵蓋提升但大偏離檢出下降。不是工程正常真值、也不是保證外部70%涵蓋；分折與校準仍受合成生成器/共享資料限制。
- 決策：先保留正式參數，區間校準為優先候選，實際C#隔離回歸、凍結獨立45住宅+27廠房留出檔及工程核定資料未取得/未測。不把後驗外折最佳配置當部署設定。下一批為字典安全候選＋區間校準/估算正式整合與獨立驗收；不把合成歷史標籤自動灌入正式字典。未修改應用、正式字典、參數、Supabase資料、Linux、9974；此提交僅實驗紀錄。

## 2026-11-30 — 字典安全別名五折改善實驗（全量合成歷史，唯讀）

- 依使用者要求持續改善，固定4798eda程式規則，Supabase SELECT CTE而非新增表/別名。336 Approved案、117952非忽略列，六用途結構分層，按 md5('2a-alias-20261130:'||project_id)排序輪流分5折；每列只在所屬整案測試折計一次，其餘四折學習。使用既有 material_id 作合成來源代理標籤，不視為企業人工核定真值。既有67舊關鍵字僅作衝突否決。
- SQL重現NFKC/大寫/空白規整、名稱及規格資訊、排除編號/供料施工/非材料、唯一材料ID、啟用主檔、正量及可換算單位；供料施工的否定例外未放行（更保守），Unicode分類/捨入等未逐列與C#核對。學習組須全體標籤一致、單位有效，測試預測不讀測試標籤直到比較。非真實Excel匯入或全量C#執行，非獨立外部/時間盲測。住宅101166列有41373原始名稱規格組合，廠房16786列有878組合；皆有規格、正量及啟用主檔。
- 門檻1/3/5/10個不同訓練建案：全量可對應97482/51351/27937/16668（分母117952）；住宅80696/34565/11295/617（101166）；廠房16786/16786/16642/16051（16786）；核心鋼筋混凝土2768/1943/1275/906（3087）。各門檻所有對應與既存代理標籤相符，0已觀測不一致；不稱真實100%精確率，未核定真值，五折及門檻屬探索性比較。門檻1分層住宅RC31246/39453、SC19395/24209、SRC30055/37504，廠房三組各100%。剩20470全住宅。再測以名稱+單位一致且至少3個訓練案作人工候選、保留舊字典否決，對門檻1剩餘列新增0，故不放寬正式Auto。
- 決策：優先以核定完整別名補足，不移除規格/單位/歧義守門；門檻3可作較保守的待核候選，門檻1只顯示潛力，不自動核定既有合成歷史標籤或批次寫入正式字典。真實標單新別名需工程核定，獨立留出、完整C#與人工真值仍待取得。沒有修改應用程式、字典、歷史資料、Migration、Linux、9974；只提交交接紀錄。下一優先估算住宅SC價格/區間校準的隔離參數對照。

## 2026-11-30 — 實驗B：336案現行參數全量留一回溯與受控倍率壓力（SQL重現）

- 固定程式參考4798edaee2d23fd977d0f37df83f2127022d9146，讀取 ProjectSimilarityService、DetectionCategoryRangeService、MajorCategoryPriceRangeService、UnitConversionService、EstimationSettingsService、TwoAQuantityAnalysisService。Supabase SELECT核實settings_id1：TopK8、最低5、P15/50/85、六權重25/30/10/15/10/10（結構/樓地板/基地/樓層/年/城市）、面積cutoff皆1、樓層罰率0.1/0.15、年份cutoff20、半衰期3、指數1、最低相似度0。兩細項各唯一啟用主檔1混凝土m3、2鋼筋kg，原/目標單位相同係數1。
- 單一SELECT CTE全量留一：336非刪除Approved有效metadata案，排除目標自身、同用途、SRC嚴格同結構；依六因子分數四捨五入2位、分數及時間權重排序Top8，權重累積分位數；數量聚合非刪除非outlier的正總量；價格按正式大項首個有效分類/override與正amount或qty*price聚合；按樓地板面積推估總量價。SQL以元/m²等價替代元/坪，數值捨入/相同權重tie及DB實際服務未逐案比對；是現行規則重現，不是929次C# HTTP呼叫。回溯可引用較晚日期案，非時間前推或獨立盲測。未取得原始獨立45住宅+27廠房test檔與manifest，未執行。未修改DB或服務。
- 結果（scope n / MAPE% / MAE / P15–P85涵蓋筆數）：混凝土319/13.97/408.31m3/205；鋼筋274/16.66/70235.70kg/167；價格336/16.25/9857193.51元/213；929個建案×項目皆有至少5參考，非929獨立建案。無歷史正觀測的量項不計MAPE，不宣稱所有新標單100%可估。各scope住宅/廠房MAPE：混凝土15.43/11.72；鋼筋17.27/15.95；價格19.85/10.24。跨結構參考存在混凝土14、鋼筋7、價格14個測試組合，SRC無跨結構。
- 分層（混凝土/鋼筋/價格 n:MAPE%:covered）：住宅RC 67:14.70:42/76:18.72:44/78:19.08:51；住宅SC 53:17.81:32/無正觀測/55:26.33:32；住宅SRC 73:14.38:44/72:15.73:44/77:16.01:46；廠房RC 42:11.43:28/42:15.09:26/42:7.26:27；廠房SC 42:12.61:29/42:15.83:26/42:14.02:29；廠房SRC 42:11.11:30/42:16.93:27/42:9.45:28。
- 受控壓力：僅選原始觀測已落入預測區間的585個組合，固定同一區間，觀測量價×0.5及×1.5各585次；混凝土低205/205高192/205、鋼筋低167/167高150/167、價格低209/213高191/213；合計低581/585高533/585。這是有條件的倍率方向檢出，基準依模型選取、非工程正常真值，不能算真實Precision/Recall/F1或誤報率；無獨立樣本及LOO共享參考池，未將一般獨立樣本CI當泛化區間。
- 兩次大樣本基線稽核完成（A 117952列新版Auto必要條件上界0%；B本次SQL重現），正式C#隔離批次API對照、獨立留出集及人工核定真值仍未完成。未修改任何模型、字典、Linux、Supabase資料、9974。下一優先補齊安全別名並獨立盲測、住宅SC價格和區間校準，先隔離比較，不直接部署調參。此提交僅為實驗交接紀錄。

## 2026-11-30 — 最終效能實驗 A：全量字典必要條件稽核

- 使用者要求整併兩個完整實驗、大樣本、不反覆停在中間；A 字典對應、B 估算與異常偵測。固定候選程式 4798edaee2d23fd977d0f37df83f2127022d9146；實際 Linux working directory 尚無終端證據。
- Supabase SELECT-only 全量盤點非刪除 Approved：336案117952筆非忽略列；住宅RC78案39453列、SC55案24209列、SRC77案37504列，廠房RC42案5614列、SC42案5467列、SRC42案5705列。歷史儲存狀態住宅101166 Manual、廠房16786 Auto、Pending 0；合成種子/匯入標記非新版本實測或人工真值。
- 直接核對固定程式 SafeMaterialDictionary.QualifiedKeyword/Decide 及 FinalBidImportService：Auto 必須具有 Normalize(name) + ' | ' + Normalize(spec) 精確字典項，另有衝突、啟用、數量及單位門檻。實際字典67筆、NFKC 正規化後含 | 的筆數0；全117952列 SQL 精確別名匹配上界0，六分組均0。因此在此字典快照下，固定版正常新決標匯入的 Auto 理論上界為0%，無論其餘條件；非真實C#批次匯入、非人工核定正確率、非盲測。未執行寫入、不改字典、歷史或9974。候選覆蓋99.53%不等於正式Auto；Auto正確率分母0不可計算。
- 下一步另設隔離字典學習與未見標單驗證，不能用合成種子或同一建案重播自稱泛化。實驗B應固定參考快照與候選版本，優先完整住宅/廠房獨立留出集（現有設計45住宅test+27廠房test，原始檔與雜湊尚待確認），或以336案排除自身的回溯基準並標明非外部盲測；分層 n、MAPE/MAE、涵蓋、棄答與CI，異常需另行受控明確真值，不污染正式庫。尚未執行B。

## 2026-11-30 — 公開網站待偵錯案件瀏覽驗收 PASS

- 使用者回報沒有錯誤，截圖確認 http://140.125.111.220:9973/analysis-cases 可免登入顯示待偵錯案件及實際資料。外部 SPA 與案件讀取通過。修正版4798eda CI 已通過，但本次未提供 Linux RELEASE_COMMIT/status 或 /api/one-d/status 終端輸出，故不獨立宣稱修正版已切換或總覽403已直接驗證。
- 下一步確認系統總覽數值、實際部署版本及受控合成案件寫入驗收；主機重開機尚未實測。公開HTTP無TLS、匿名永久寫入及濫用風險仍在，未獨立核對所有公開資料資格。未操作9974或修改Supabase資料。保留既有224fdd1及6ef195e回滾。

## 2026-11-30 — 公開總覽修正 CI 通過（使用者截圖）

- Commit `4798edaee2d23fd977d0f37df83f2127022d9146`：Research candidate contract #10 成功（39秒，contract及release-build皆成功）；standalone-release.yml 成功（51秒），產出一個6.32 MB artifact。Node.js 20 deprecation 為警告，非失敗。證據為使用者截圖；完整 digest、run ID及逐項日誌未取得。
- 下一步傳輸套件、驗證內部 SHA256 及 RELEASE_COMMIT，沿用224fdd1 service.env，備份 unit 後切換；驗證本機及公開 status、projects 和瀏覽器總覽。尚未部署修正版或完成真實寫入驗收。未修改 Supabase 或9974。

## 2026-11-29 — 公開總覽403修正已提交

- 外部瀏覽器可載入 SPA，ss 確認0.0.0.0:9973；但 /api/one-d/status 403，Dashboard Promise.all 因一支非必要請求失敗而全數未賦值，畫面0不代表資料遺失。本機 API 已確認336。
- 修正提交 `4798edaee2d23fd977d0f37df83f2127022d9146`：Program.cs 只放行 GET 精確 /api/one-d/status（控制器僅讀取本機設定，不發出外部請求），其他1D路徑仍擋；DashboardView.vue 增加非必要狀態 fallback；smoke 驗證200/configured false、外部結果與POST阻擋。CI、部署與瀏覽器重驗待完成。未操作9974、Supabase、Linux設定或外部1D。現行224fdd1仍公開運作；匿名寫入與HTTP風險不變。

## 2026-11-29 — 公開互動新版 Linux 部署及本機資料讀取 PASS

- 使用者終端證據：224fdd16c7fb4fd381a63d97100c4dc325d4274d 套件內部 tar SHA256 OK、RELEASE_COMMIT 一致；沿用 Supabase service.env（600），新增 PublicInteractive=true、AcceptAnonymousWrites=true、PublicHost=140.125.111.220。備份6ef195e unit後切換新版，22:34:04 CST systemd active/running、enabled，PID2328239，啟動日誌0.0.0.0:9973；本機 /api/projects 回傳336。
- ss 指令末尾誤多3，待重新確認；外部正式 HTTP、完整寫入、重開機仍未驗收。HTTP 無 TLS，匿名永久寫入風險為使用者確認接受；未獨立查核所有資料公開資格或 ZIP 外部 digest。未操作9974或修改資料庫。回滾使用 ~/.config/systemd/user/2a-standalone.service.6ef195e.bak 及舊版 env，daemon-reload/restart。

## 2026-11-29 — 公開互動候選 CI 成功（使用者截圖）

- Commit `224fdd16c7fb4fd381a63d97100c4dc325d4274d`，使用者 GitHub Actions 截圖顯示 Isolated candidate API #8 成功（62秒）、Standalone release smoke #10 成功（43秒）。尚未取得 run ID、個別測試日誌與 artifact 雜湊，不宣稱實際 Supabase 寫入或公網驗收。
- 下一步取得 #10 artifact、驗證雜湊及固定 commit、部署並保留6ef195e回滾。未變更 Linux、Supabase 或9974。

## 2026-11-29 — 公開互動候選已提交

- 使用者確認現有 Supabase 資料可公開，接受匿名新增／修改／刪除永久保存。功能提交 `224fdd16c7fb4fd381a63d97100c4dc325d4274d`，research/bid-identity-quantity-20261128。修改 Program.cs、scripts/smoke-standalone.sh、分支交接。新增 PublicInteractive、AcceptAnonymousWrites、PublicHost 明確啟用設定，保留 loopback 及唯讀模式；公開模式拒絕外部1D整合、異常 Host/Origin，請求標記不代表認證。HTTP 無 TLS、匿名寫入與資源濫用風險仍存在。
- CI 尚未取得結果，未部署、未修改 Supabase、Linux 或9974。下一步確認 smoke 與 artifact，再固定 SHA 部署、驗證外部 HTTP 及受控操作；回滾至6ef195e及原 unit/env。公開資料資格為使用者確認，非獨立逐筆查核。

## 2026-11-29 — 9973 外部 TCP 轉發測試 PASS

- 使用者終端證據：2A 仍監聽 loopback:9973；以空暫存目錄、120秒 timeout 的 Python HTTP 測試服務綁定實體介面 192.168.0.121:9973，Windows 對外部 140.125.111.220:9973 的 Test-NetConnection 回傳 True。證明此次來源的 TCP 路徑可達，並非正式 2A HTTP 或寫入驗收。
- 未修改程式、2A systemd、Supabase、路由器或防火牆；依使用者要求不操作圖面比對9974（含後續探測）。下一步須確認授權來源範圍及公開資料資格，才能選擇受控免登入對外模式。現行 SSH forwarding 維持可用。

## 2026-11-29 — 背景服務及 SSH 瀏覽器讀取 PASS

- user systemd 背景服務 `/api/projects` 實測 336；Windows SSH local forwarding 9973 成功，使用者截圖確認免網站登入總覽顯示 16 待偵錯、336 已定案及數量歷史、結構體價格336、鋼筋274、混凝土319、正式偵錯2/2。
- 以上為讀取及總覽驗收；完整操作、寫入、直接外部存取及重開機實測仍待驗證。現有模式僅 loopback，未開放匿名公網寫入，未修改 Supabase 資料及9974。

## 2026-11-29 — Linux user systemd 背景部署成功

- 使用者終端證據：`6ef195e` 前景服務正常停止，使用 Supabase 連線設定建立權限600之 service.env，備份舊 user unit，更新 `2a-standalone.service` 指向新版 app，daemon-reload、enable --now 成功。2026-11-29 21:18:55 CST 顯示 active (running)、enabled、localhost:9973、PID 2296635；Linger=yes。設定 Restart=on-failure、RestartSec=5。
- 前景服務曾實際查詢 Supabase 336 建案成功；背景服務尚須重新 curl 驗證 DB 讀取及 restart，未實測主機重開機。尚未完成 SSH tunnel 瀏覽器操作、直接外部 9973 存取、完整寫入驗收及公開資料安全確認。未修改 Supabase 或 9974，未提交憑證。舊 unit 已備份，保留原 release 與本機 PostgreSQL。

## 2026-11-29 — Linux 新版實際連接 Supabase PASS

- 使用者終端證據：release `6ef195e6ef7df5ca6c5eb27ea81302e22dc3fa4c` 已解壓與 SHA 驗證，使用 Session Pooler 5432、Npgsql 連線格式，InteractiveDemo=true、PublicDemo=false，Kestrel localhost:9973 啟動成功。
- 第二 SSH 視窗實測 `/health/live` 回傳 live，`/api/projects` items.Count=336，與先前 Supabase SELECT 的住宅210、廠房126一致。後端讀取 PASS；不是完整瀏覽器／寫入驗收。
- 尚待 user systemd 持久化與重啟驗證、SSH tunnel 瀏覽器操作、直接外部9973可達性及匿名寫入資料安全確認。未修改 Supabase、9974、schema 或演算法；本機 PostgreSQL 保留。連線憑證不得提交 GitHub。

## 2026-11-29 — 完整操作展示候選 CI 通過

- 功能提交 `6ef195e6ef7df5ca6c5eb27ea81302e22dc3fa4c`：Standalone release smoke [46263666761](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46263666761) completed/success，前後端 publish、三模式路由 smoke、封裝與 artifact upload 成功；Existing mapping review integration [46263666707](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/46263666707) completed/success，隔離合成 DB 的既有 mapping API 查詢成功。
- 此次 CI 並非 Supabase 完整寫入測試或瀏覽器驗收。Linux 尚未部署新套件，9973 直接外部存取尚未確認；先用 loopback + SSH forwarding。沒有變更資料庫、Linux、9974 或模型。下一步下載固定 SHA 的 artifact、驗證雜湊、保留舊版、設定後端 Supabase 連線、執行受控 smoke。

## 2026-11-29 — 完整操作展示候選已提交

- 功能提交 [6ef195e6](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/6ef195e6ef7df5ca6c5eb27ea81302e22dc3fa4c)，research/bid-identity-quantity-20261128。新增 Standalone:InteractiveDemo，與 PublicDemo 互斥；免網站登入、允許正常 API 寫入、可使用 Supabase；維持 loopback + SSH forwarding，防跨來源與既有 X-2A-Request 檢查。修改 Program.cs、scripts/smoke-standalone.sh 及分支交接，保留舊安全／唯讀模式。
- Supabase 唯讀盤點：住宅210、廠房126，皆 Approved；決標117952、工作案件16、稽核142；工作案件15有合成/測試名稱標記，1無。名稱標記不是內容安全驗證。未修改資料、schema、模型或伺服器。
- 新增 HTTP 路由 smoke 測試，尚未取得 CI 結果；實際 Supabase 寫入、瀏覽器、9973 對外路徑尚未測試。不得宣稱已部署。下一步核對 CI、以 SSH 通道驗證完整操作，再確認可公開資料及受控網路範圍。回滾使用 908f243 原設定。

## 2026-11-29 — 部署方向調整：Supabase 與免登入需求

- 使用者決定部署資料庫改回 Supabase，並要求不新增網站登入及角色權限控制。此為需求決策，尚未修改或部署應用程式。保留已還原的本機 PostgreSQL 18 作隔離測試／備份候選，不刪除容器與資料卷。
- 固定 release `908f2434d28dad0d566e0d26ae336795ea0d7167` 的 `Standalone:PublicDemo` 強制本機 `2a_demo`／`2a_demo_reader` 且拒絕非 GET/HEAD；不能僅更換連線字串達成新需求。需另行確認部署模式、完整操作需求、資料來源及網路暴露範圍。
- 安全界線建議：免登入不等於資料庫免憑證。後端保存專用 DB 連線憑證；若需匿名寫入，應限經確認可公開之隔離合成資料及受控展示環境，不直接開放含正式／敏感資料的共用庫。尚未確認現有 Supabase 資料全數可公開、對外網路範圍、資料庫角色或匿名寫入風險是否可接受。
- 本輪只更新需求交接；無程式、Schema、Supabase、Linux 服務或 9974 變更，未執行新 API 測試。下一步：確認使用既有或獨立 Supabase 展示庫、部署範圍，再實作與驗證。

## 2026-11-29 — Linux 獨立展示部署：備份還原驗證

- 部署程式固定 `908f2434d28dad0d566e0d26ae336795ea0d7167`；使用者終端回報 release SHA256 驗證通過，.NET 10.0.9 已安裝。原 user systemd `2a-standalone.service` 已停止，9973 已釋放；未變更圖面比對 9974。
- 展示資料庫使用獨立本機 Docker PostgreSQL；16 無法讀取 archive 1.16，查明來源／pg_dump 為 17.12，改用 18 新容器及新 volume，保留已停止的 16 容器與原 volume。資料庫僅綁 loopback。
- 原畢專備份 `bidding2a_graduation_src_20261122_014010.dump`（SHA256 `8c30a97a66b067191a5aad17b7c34774c2601a33f75ab3423471aec4e8816f2f`）傳輸後雜湊一致；使用者實際 `pg_restore --no-owner --no-privileges --single-transaction --exit-on-error` 回報 RESTORE SUCCESS。SELECT 計數 `project_master=210`、`final_bid_item=101166`、`historical_transaction=101166`，與來源既有紀錄一致。不是新版 API 或瀏覽器驗收。
- 尚待：確認所有對外可讀資料均為可公開合成／去識別資料（含工作案件、來源檔名與 audit），建立並實測唯讀帳號、檢查新版 schema/API 相容性、更新 user systemd、驗證 9973 對外轉發及啟動持久性。匿名模式封鎖非 GET/HEAD，不可宣稱支援完整寫入與上傳。未取得 sudo，不修改主機防火牆；未修改 Supabase 或應用程式原始碼。本節僅記錄使用者提供之終端證據，非助手直接操作伺服器。

## 2026-11-25 — 合成資料口徑與第二文獻初步交叉核對

延續前節，唯讀 SQL 實測，未修改原資料、A0、任何程式或報告；本節提交為本次稽核紀錄。
- 78 件 RC 合成住宅中，已對應、不忽略、正量、結構體工程且原單位一致的決標列，逐案合計再除樓地板面積：鋼筋 78 案平均 44.2459 kg/m²（14.4154–62.7571），混凝土 78 案平均 0.2671 m³/m²（0.0981–0.6219）。對應列共鋼筋521、混凝土509，具有效歷史連結列513、431。先前有效歷史均值45.0259、0.2631；平均差距不支持單靠取消歷史篩選解決，但未對應工項與全原始BOQ尚未核定。
- 2025《土木水利》52(2) p.43〈營造廠在統包建築工程估價中的角色與挑戰〉表2（https://www.ciche.org.tw/wordpress/wp-content/uploads/2025/05/全本-土木水利-第52卷第2期-電子書.pdf），轉引楊秉蒼：住宅/公寓三列鋼筋59/42/49 kg/m²、混凝土0.66/0.54/0.56 m³/m²；倉庫57/0.64、冷凍庫77/0.79。模擬鋼筋均值落在住宅/公寓參考值範圍，混凝土偏低。原始年代、構造、工料範圍不明，僅探索性量級對照。前節51案論文表2.5文字重新核對相符；兩份PDF screenshot均因cache miss未取得。
- 2024開工的已對應RC住宅正價明細依spec是否明示「含材料工資」分組：鋼筋明示工料9列/5案，33.84–133.53、均值82.41元/kg；其他範圍不明50列/8案，31.18–129.17、均值82.54。混凝土明示工料8列/6案，1665.54–4489.34、均值2634.36元/m³；其他49列/8案，613.72–5027.38、均值2727.97。均為列等權非案件等權。日期為開工代理，規格與工料待核。外部可用政府訪價入口 https://data.gov.tw/dataset/6820 與 https://data.gov.tw/dataset/6819；尚無同年同地同規格且同工料範圍的逐列配對，不能宣稱價格驗證通過。
- 下一步：先固定材料範圍、擷取近年同口徑真實案例與官方同期價格；現有合成資料僅支持受控可行性，若需校準另建版本並用獨立資料驗證。勿以新來源挑選有利數字或直接覆寫凍結資料。

## 2026-11-25 — RC 住宅合成資料外部量級初步診斷

本輪為報告可信度補強；僅唯讀查詢與文獻比對，未更動 A0、資料生成器、凍結樣本、系統或資料庫。此節提交即為本次稽核紀錄。

- 外部比較：國立交通大學《鋼筋混凝土構造樓層單價預測與結構體工期》表2.5（https://ir.lib.nycu.edu.tw/bitstream/11536/47296/1/654001.pdf）轉引民國81–87年51個RC工程案例，鋼筋131.8 kg/m²、混凝土0.6714 m³/m²；已讀取索引文字，PDF截圖未能取得，仍需原文圖表與範圍核對。
- Supabase 本次 SELECT：來源 SYNTHETIC_V2_PROJECTS.csv、住宅、RC、Approved、未刪除，共78案。歷史交易排除已刪除、離群及非正量，面積須正值，材料主檔精確名稱鋼筋(kg)/混凝土(m3)。按案彙總 actual_quantity 除以總樓地板面積，再跨案等權統計，不將缺項當零。944筆有效來源列均連結 final_bid_item，category1 為結構體工程。
- 鋼筋76案：平均45.0259、樣本SD8.8706、中位44.4310、P25 37.6225、P75 50.6030、最小27.8360、最大62.7571 kg/m²；相對文獻統計值低約65.84%。
- 混凝土67案：平均0.2631、樣本SD0.0463、中位0.2552、P25 0.2337、P75 0.2891、最小0.1826、最大0.4033 m³/m²；相對文獻統計值低約60.81%。
- 結論：這是現行資料庫有效歷史交易的描述統計，不是全部300件原始住宅或480件凍結資料的驗證，也不是完整結構合約用量。外部文獻年代、工程範圍、彙整方法可能不同。不得聲稱資料已通過真實工程代表性驗證，亦不得直接以倍數調高係數。下一步須查原始BOQ與有效材料排除差異，找近年同口徑獨立工程資料，若重校準應建立新資料版本及新獨立測試集，保留原凍結證據。
- 驗證狀態：唯讀統計查詢成功；工程口徑一致性、外部獨立盲測與價格可信度尚未驗證。沒有重新執行估算測試或修改正式書面報告。

## 廠房跨裝置測試接續

案件 #256、固定測試版本、雙終端啟動指令及現有 404 證據，見 [跨裝置測試手冊](FACTORY_CROSS_DEVICE_TEST.md)。

## 2026-11-22 廠房合成訓練資料已匯入 Supabase 草稿

批次 `FACTORY_20261122_V1_TRAIN` 已匯入。來源固定為前次交付資料包的 train 子集。RC、SC、SRC 各 42 案，合計 126 案。新增 16,786 筆決標明細，全部為 Auto 且有材料 ID。比對名稱、單位和分類後沿用 63 種材料，建立四個新標準工項（金屬鋼板屋面、金屬外牆板、工業捲門、耐磨地坪）及 67 個帶「－廠房作業區」的合成標單專用字典詞。數量、單價與金額來自 CSV，明細項次使用建案合成 ID 加匯入列序。

以單一資料庫交易新增，存在同批或同前綴時拒絕重複匯入。匯後 SQL 查核各結構草稿數、已對應列、材料數、字典數與單位一致性。住宅仍 210 案。新批皆為 Draft，新增歷史交易 0，待依流程審核後才可發布作合成估算參考。驗證與測試集未匯入。GitHub 本次僅同步交接，無程式碼或 Migration 變更。

## 2026-11-22 廠房資料包已完成並交付（雲端尚未匯入）

使用者同意補獨立廠房資料後，已完成離線生成、檢核與資料包交付。**這不等於 Supabase 已有廠房或新服務／瀏覽器已驗收。** 最新工具／測試提交 [d7f7eb3e](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/d7f7eb3e868e9422dc852623789243e91ac63fdf)，`feature/1d-api-integration`；main 本次僅同步交接。

- 廠房180案：RC／SC／SRC各60；每結構42 train／9 validation／9 test，共126／27／27。獨立FAC前綴ID，原住宅300案與原Holdout未動；住宅來源三CSV SHA均與原manifest相符。
- 最終23,980筆正量正價基準明細，歷史CSV一對一；每案39–59種工項。型錄104種、基準實際67種。4個新增廠房素材模板為金屬鋼板屋面、金屬外牆板、工業捲門、耐磨地坪，尚未建立雲端主檔。
- 情境區分單層／倉儲附辦公／多層生產／地下室／耐磨地坪／裝卸場，含有無辦公區、不同屋面及地下條件。適用性sidecar區分ApplicablePresent、NotApplicableAssumed、OutOfScope，缺項不補0；6個test配對漏項／明確零量變體與基準及歷史隔離，不算6個獨立案。
- 交付 `factory-synthetic-v1-20261122.zip`（2,110,357 bytes；SHA256 `b6d4d69188d7713ab8d86624e3f4eaa015ec4d1b51910ddf558d4ba7f53f4e4e`），內含來源、假設、真值、6份完整Excel、雜湊，以及**僅126 train／16,786列**的匯入候選。已實際保存並在對話交付；Git保留可重現程式、報告及雜湊，不塞大型CSV。
- 新 `generate_factory_dataset.py`、`factory_material_catalog.json`、`prepare_factory_delivery.py`、10項廠房測試；Excel exporter新增 `--complete` 保留所有數量／單位／價格，舊預設缺欄測試保留。生成與封裝拒覆寫，沒有資料庫寫入路徑。
- 已通過：Python21/21、API／Parser專案Release0 warnings/errors、原78回歸及6份train/test Excel逐列數量／單價／金額／工程分類核對、ZIP CRC與全部封裝SHA、住宅SHA；交接審查16檔1筆通過。GitHub CI [44984804587](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/44984804587) 三項 completed/success。
- **本輪雲端只SELECT，最後實查仍住宅210、廠房0；沒有匯入、建立主檔、自動Approved、Schema/Migration或模型權重變更。** 用量、價格與適用性都是明示的未校準假設；是所選工種示例，非完整結構合約、真實工程標準或企業準確率。
- 初版辦公區套用過廣及型錄／實際材料數混淆已在發布前修正，最終是23,980列及39–59種，不使用中間輸出的25,690列／47–59種。以最終ZIP及報告雜湊為準。
- 下一步確認隔離合成測試目標、4個新模板的名稱／單位／範圍，準備只新增train的匯入／回滾；不能把validation/test/配對變體發布成歷史或覆寫住宅。接著新服務DB及完整UI、集中回歸整合，最後準確度。既有5184→5264→Supabase讀取成功紀錄仍保留，但不代表已載入本批。
- [完整生成與實測報告](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/blob/d7f7eb3e868e9422dc852623789243e91ac63fdf/docs/FACTORY_DATASET_2026-11-22.md)及同名JSON；識別 `factory-dataset-v1-20261122`。

## 2026-11-22 資料範圍確認：目前全住宅，廠房仍是缺口

使用者指出廠房缺資料，並確認工項不必每個建案都有。本輪 Supabase 純 SELECT 與既有 CSV 已核對；**沒有修改程式或雲端資料，也尚未生成／匯入廠房**。

- 雲端 210 個 Approved 合成案全為住宅：RC 78、SC 55、SRC 77；廠房 0。既有 CSV 300 案也全住宅（210 train／45 validation／45 test）。SC 是結構類型，不代表廠房用途；不能宣稱廠房歷史／估算已驗收。
- 鋼骨、模板、土方原住宅資料已存在，新增估算不必重建、覆寫或重新回寫住宅。非忽略決標工項存在案數：結構鋼骨132、模板ID8為127／ID52為132、土方ID5為130／ID49為179；這是存在數，非完整篩選後有效樣本，不可直接相加。
- 養護劑／脫模劑／脫膜劑材料主檔匹配0，目前只是指定產品規格試算，沒有歷史模型資料。未來若需歷史基準，另補適用案例、施工面積、產品與工法。
- 共100種標準材料，每案實際63–92種，並非每案全有。**不適用／確定未施作、未知漏列、明確數量0應區分**；不得強塞工項、把缺項補0或因未出現就判偏低。現有資料沒有完整逐案逐工項適用性真值，缺項也不能自動認定合理不適用。
- 後續廠房應獨立用途條件、工項適用情境、ID／批次及 train-validation-test，保留既有住宅／Holdout；不僅改住宅案名或用途欄。先處理資料適用範圍，再完成 UI／回歸整合，最後準確度比較。
- 盤點及交接提交 [5e01a374](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/5e01a37463d3b27c70edc1879d6134e9e11eb7cb)，`feature/1d-api-integration`；程式功能仍為前次 `19a4c508`。main 本次僅同步索引與審查，保留後續雲端搬遷及 5184→5264→Supabase 讀取成功的既有紀錄。
- [完整實查與資料存在數](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/blob/5e01a37463d3b27c70edc1879d6134e9e11eb7cb/docs/DATASET_APPLICABILITY_AUDIT_2026-11-22.md)；交接審查7檔1筆通過，無需重跑無關功能測試。識別 `dataset-applicability-audit-20261122`。

## 2026-11-22 最新：鋼骨、模板、土方已接入歷史估算

本節優先於下方第一批候選狀態。最新程式：[19a4c508](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/19a4c5086958d0f9aae0890a6d0bcb1aa6bc1c4c)，`feature/1d-api-integration`；**main 這次只更新交接索引及審查，不合併功能程式，也不代表原本執行中的 UI 已更新。**

- 鋼骨限 SC／SRC 且分開比較；模板同用途／同結構／同標準材料；土方另限相同且大於零的地下層數。鋼骨／模板按樓地板面積歷史比例、土方按基地面積比例概算，仍須人工核對設計與工法。
- 新 `GET /api/bulk-material-estimates/options`、`POST /api/bulk-material-estimates/range` 及工程估算／案件明細 UI。可選材料、Top K、待比總量、自身歷史建案排除 ID；回傳來源、分位區間、ESS 及排除原因。
- 原正常回寫只允許鋼筋／混凝土；新大宗唯讀估算直接使用 Approved 已對應決標列，已有歷史交易則交叉核對。明確排除／刪除／離群、重複來源與不完整範圍不會因回退而重新納入。使用 RepeatableRead；無 DB schema／seed／資料寫入、既有 Run 或參數變更。
- 超出區間只提示人工複核，資料不足不給界限；尚未啟用新正式紅燈。價格未有一致的純材料／加工安裝標記，故不混算大宗單價。
- **已通過**：API／測試專案 Release 0 warnings / 0 errors；Parser 78 個檢核（新增 36）；前端 vue-tsc/Vite 72 modules；4 種 Npgsql SQL 轉譯；6 個無效 HTTP 請求 400；5 組合成決標來源功能重播（SRC/SC 鋼骨、RC/SRC 模板、SRC 土方，各 8 案）。重播非新服務 DB 整合、非準確度，未重跑獨立 Holdout 或調參。
- GitHub CI [44933218707](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/44933218707)：completed / success，backend-build、frontend-build、synthetic-fixture-contracts 三項通過。交接審查 23 檔、1 筆新紀錄通過。
- **尚未測**：新服務實際 DB 整合與 options（此工作程序缺隔離 DB 連線環境）；真正瀏覽器操作（目前無控制工具）。原 Desktop 工作樹、:5263／:5174 未部署本批。前端編譯／來源快照／SQL 轉譯不能當作 UI 全流程驗收。
- 下一步：先啟動新服務驗 DB 與 UI；維持 **工項擴充 → 真正瀏覽器 UI 驗收 → 集中修正回歸整合 → 最後獨立 Holdout 準確度／演算法比較**。不要重匯合成資料或重跑已完成 SRC smoke／敏感度。
- [詳細檔案、API、來源、實測與回滾](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/blob/19a4c5086958d0f9aae0890a6d0bcb1aa6bc1c4c/docs/BULK_MATERIAL_ESTIMATION_2026-11-22.md)；同名 JSON 保留實測摘要。識別 `bulk-material-range-20261122`。

## 2026-11-22 最新：改採四階段收尾，工項擴充第一批已提交

**本節覆蓋下方歷史段落的工作順序。** 使用者最新順序為 **①擴充估算與異常偵錯工項 → ②真正瀏覽器完整 UI 驗收 → ③集中修正／回歸／分支整合 → ④最後獨立 Holdout 準確度與演算法比較**。既有回測只保留為歷史基線，本輪未重跑準確度。

- 最新程式提交：[db40e874](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/commit/db40e874e3267faa62557a28d528522a186a1f2d)，分支 `feature/1d-api-integration`。**本次 main 僅更新交接索引與審查紀錄，功能程式尚未合併至 main。** 請讀 feature 實際程式及下列報告，不能以 main 舊程式判定本批功能已部署。
- 新增 8 類工項能力矩陣：鋼筋、混凝土、養護劑、脫模劑、鋼骨、模板、土方開挖、防水材料；名稱命中僅是候選，檢查正式材料對應、相容單位、Approved 獨立建案及缺少工程條件。新候選不因合成樣本多而直接開啟正式紅燈。
- 新增養護劑／脫模劑的 3 組指定產品規格試算，使用實際施工面積；材料總量仍受設計及工程條件影響，未宣稱完全不受設計影響。廠商理論用量不是 P15/P85，超出只提示人工確認；既有統計模型白名單未擴張。
- UI 位於工程估算與案件明細；新增 `GET /api/material-capabilities`、`GET /api/material-capabilities/specifications`、`POST /api/material-capabilities/specification-estimate`。無 DB schema／Migration／seed／回寫或既有模型參數改動。
- 實際通過：Release build 0 warnings / 0 errors；Parser 全部（含 11 新檢核）；前端 vue-tsc + Vite（初次 option 標籤錯誤已修復）；Python 11/11；臨時獨立服務純計算 HTTP 契約 7/7；交接審查 16 檔、1 筆新紀錄。另修正 feature CURRENT_HANDOFF 的權重誤植，實際參數一直是 `25/30/10/15/10/10`。
- GitHub CI [44930323986](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/44930323986)：completed / success；backend-build、frontend-build、synthetic-fixture-contracts 三項成功。
- **未測且不得宣稱完成**：DB 能力矩陣 GET（隔離 DB 環境變數密碼未提供至工作程序）、真正瀏覽器全流程（本工作階段無瀏覽器控制工具）。前端編譯與 API 契約不能替代 UI 驗收。
- 原 `Desktop/BiddingSystem-2A-integration` 對此工作程序仍唯讀；程式在可寫副本實作並已提交 GitHub。原 :5263／:5174 未重啟或部署此批；不再要求使用者重加資料夾，也未猜 DB 密碼或連正式 DB。
- **下一個驗證點**：用可取得隔離 DB 環境的開發程序啟動本批前後端，核對能力矩陣實際資料及不足原因；再以真正瀏覽器走上傳、解析、人工確認、估算、異常偵錯、決標回寫、歷史資料與操作紀錄。第一階段尚未全部驗收，不跳過第二階段宣稱結案。
- [完整變更／產品來源／驗證／回滾報告](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/blob/db40e874e3267faa62557a28d528522a186a1f2d/docs/MATERIAL_CAPABILITY_PHASE1_2026-11-22.md)；交接識別 `material-capability-phase1-20261122`。

# BiddingSystem-2A — AI 開發交接（動態更新）

> **單一事實來源**：以本儲存庫 `main` 的實際程式碼、配置及驗證結果為準。本文件是開發交接索引，不保證未讀取 GitHub 的 ChatGPT 對話自動同步。本文件建立日期：2026-11-15。

## 0. 新對話先讀這裡
1. 確認最新 `main` commit SHA 與日期。
2. 讀本檔、根目錄 `README.md`、相關原始程式碼與測試。
3. 依當前任務查閱前端 `frontend/` 與後端 `崴正/` 的實作。
4. 如文字紀錄與程式碼衝突，標註差異，先以程式碼與實測為準。
5. 修改完成後，與程式碼同次提交更新本文件的「變更紀錄」。

## 1. 已確認專案架構
以下依 2026-11-15 讀取的根目錄 README：
- 儲存庫：`YI-CHENLIN1204/BiddingSystem-2A`，預設分支 `main`，Private。
- 前端：`frontend/`，Vue 3 + TypeScript + Vite，獨立 SPA。
- 後端：`崴正/`，ASP.NET Core Web API、EF Core、PostgreSQL。
- 前端只以 HTTP API 呼叫後端；後端不負責 Razor Views 或 SPA 靜態檔案。
- README 本機預設：前端 `http://127.0.0.1:5174`，後端 `http://127.0.0.1:5261`；Vite 代理 `/api`。
- 資料庫連線由 `ConnectionStrings__DefaultConnection` 環境變數注入。
- 舊 Razor UI 已移除，不可用舊課程版、舊簡報覆蓋新架構。

## 2. 尚待程式碼逐項查證的功能
以下僅為交接時應查核的業務範疇，**不代表已實作或已驗收**：
- 標單匯入、工項字典對應／未對應清單
- 量價異常偵測、人工覆核／推翻判定
- 最終決標匯入與歷史成交回寫
- 系統參數、單位主檔與換算控制
- 操作紀錄、權限與部署配置

## 3. 重要禁則
- 不要預設目前使用 Z-score、LSTM、時間加權或任何舊演算法；須查最新 Service/計算路徑。
- 不要根據 2026-11-15 以前簡報推定最新功能，尤其已淘汰的技術。
- 不提交密碼、API key、連線憑證、真實標單或敏感合作資料。
- 未驗證不得寫「已完成」、「已上線」或「PASS」。

## 4. 驗證基線
根目錄 README 提供以下建置指令，但建立本交接檔時**未執行建置／E2E 測試**：

```powershell
dotnet publish .\崴正\崴正.csproj -c Release
cd .\frontend
npm ci
npm run build
```

正式環境需按實際設定驗證 CORS、API base URL 和部署埠號，不得照抄開發埠號。

## 5. 目前待辦
- [ ] 讀最新核心偵測 Service，明確記錄真正運算方法、參數及資料不足時的退避路徑。
- [ ] 查證單位管理、工項字典、歷史回寫、稽核與權限的現行實作和測試。
- [ ] 建立可重複執行的驗證清單／測試結果，並連結對應 commit。
- [ ] 重要功能變更後，更新本文件與 README（若架構／指令有變）。

## 6. 變更紀錄

### 2026-11-15 — 建立 AI 交接基線
- 新增 `docs/AI_HANDOFF.md` 和 `skills/bidding-system-2a/SKILL.md`，提供跨對話啟動與交接更新規則。
- 來源：當日 GitHub `main` 的 README 與儲存庫檔案清單。
- 驗證：完成儲存庫與 README 讀取；未執行程式編譯、部署、資料庫查核或功能測試。
- 後續：在下一次開發時先以現行程式碼補齊「目前實作」及確切測試結果。

### 後續更新格式（每次變更新增一節）
```markdown
### YYYY-MM-DD — 變更摘要
- Commit／Branch：
- 需求或問題：
- 修改檔案與行為：
- DB／API／權限影響：
- 驗證指令與結果（PASS／FAIL／未執行）：
- 已知問題與風險：
- 下一步：
- 已淘汰方案或決策修正：
```


### 2026-11-17 — 企業資料覆蓋率唯讀診斷
- Commit／Branch：`b0ff9589dc7003a87f9977fc6fa7dc1f5561d8e7`（資料診斷文件），`main`；本節更新另以後續 commit 記錄。
- 需求或問題：評估可信度前，先量測建案、材料實際樣本與現行 TopK 的資料限制。
- 修改檔案：新增 `docs/DATA_COVERAGE_BASELINE_2026-11-17.md`；本節更新 `docs/AI_HANDOFF.md`。**沒有修改演算法、API、Migration 或 DB 資料**。
- 實測（唯讀 SELECT）：總建案 10、有效建案特徵 10、具初步有效交易建案 8；23 筆歷史交易中 21 筆初步有效；2 種材料各涉及 8 個建案。
- 實際設定：TopK 8、MinimumSampleCount 5、MinimumSimilarityScore 0、P15/P50/P85、時間半衰期 3 年。
- 驗證：Supabase 唯讀資料庫查詢 **PASS**；編譯、E2E、估算逐案回測 **未執行**；不能據此宣稱演算法準確或企業正式驗收通過。
- 已知問題：材料種類僅 2；最終估算參考數、權重有效樣本數及區間涵蓋率仍未知；現行 TopK=8 限制最大參考數。
- 下一步：建立逐案留一回測與相似度過濾漏斗，評估是否調整 TopK 與分層估算；再設計公開資料與模擬資料隔離。
- 已淘汰方案：舊版 Z-score 不可用於描述現行方法；目前是相似建案、時間權重及加權分位數。


### 2026-11-17 — 資料來源歸屬更正（使用者確認）
- Commit／Branch：本節更新於 `main`（請以 Git 歷史中的本次文件提交為準）。
- 最新業務資訊：企業為新公司，已提供目前能提供的全部歷史建案；不得把「向企業再索取更多既有建案」列為既定解法。
- **重要更正**：此前 `docs/DATA_COVERAGE_BASELINE_2026-11-17.md` 中的 10 建案、23 歷史交易（21 初步有效）、2 材料、TopK=8，是**目前資料庫現況**，不是經核驗之企業真實資料基線。使用者指出 DB 中很可能主要是先前生成的測試資料；目前尚無資料來源欄位與逐筆驗證證據，不得據此宣稱實際企業樣本數、企業估算精度或可用於真實回測。
- 已在個人已提供之產學合作檔案庫發現多份 `最終標單` Excel 及明確標示為合成測試的 Excel；來源／版本／是否具完整價格／是否正式決標，須逐檔確認，不能僅依檔名判定。
- 原始企業工程標單限制：僅作內部分析及欄位、材料、單位、數量／價格級距參考；不得將公司、建案、供應商識別資訊複製進公開或模擬資料集。尚無正式對外發布授權。
- 分類策略：原始企業資料、外部公開資料、生成資料需紀錄來源並隔離；正式企業準確度測試只使用可確認來源與定義的企業樣本。未確認來源前禁止用 DB 10 案跑真實精度宣稱。
- 本次驗證：僅重新查找使用者先前提供的檔案清單與閱讀既有交接；**未執行新建案回測、未修改演算法或資料庫**。
- 下一步：建立檔案 manifest（檔案 hash、版次、來源證據、建案對應、數量／單價完整度、標單狀態），去重並識別最終決標紀錄；對企業有限真實資料改採工程知識／外部來源輔助及小樣本評估。


### 2026-11-19 — 畢業專題優先與 1A 資料來源邊界
- Commit／Branch：本次僅更新文件，`main`；具體 commit 以 Git 歷史為準。
- 決策：期限將近，優先完成畢業專題可展示、可驗證的版本；產學合作非必要整合工作延後。
- **畢專版沒有 1A 匯入的資料來源，也不得將 1A 當成啟動或運作前提。** 由 2A 使用者自行提供建案條件及上傳 Excel；歷史參考庫使用隔離的模擬資料／合法公開資料，不能混入企業真實資料。
- 既有程式路徑核對：`frontend/src/views/FinalBidView.vue` 可直接呼叫 `/Estimation/upload-final-bid`；`崴正/Controllers/EstimationController.cs` 具有相應 POST，交由 `FinalBidImportService`；畢專版可沿用此入口，不需 1A。這是程式碼存在性查核，尚非功能驗收。
- 產學版仍可按整合需求另行規劃 1A／其他組資料來源，但不能因此讓畢專版依賴跨組流程。
- 環境與資料安全：原始企業資料、學校合成資料分庫；任何模式旗標須經後端實作與測試，不可只因配置文字就視為隔離完成。
- 驗證：GitHub main 的路由、Controller 讀取 **PASS**；本次未執行建置、E2E、資料庫變更、Migration。
- 下一步：畢專模擬資料生成與獨立 DB → 手動標單匯入驗證 → 相似度／P15-P85 估算回測 → 異常與覆核驗證 → 系統分析報告同步更新。


### 2026-11-19 — 畢專離線模擬資料生成器 v0.1
- Branch：`main`；檔案提交：`3cbb109b`（生成器）、`4f2448f`（測試）、`488fbd59`（README）；本節另行提交。
- 需求：畢專優先，不依賴 1A、不讀企業原始資料，不對尚未隔離的 Supabase 正式資料庫匯入合成資料。
- 新增 `tools/graduation-synthetic/generate.py`、`test_generate.py`、`README.md`。
- 產物：離線 `projects.csv`、`historical_transactions.csv`、`manifest.json`；僅合成住宅、RC/SC 和示意材料，依建案切分 train/validation/test，seed 固定且輸出 SHA-256，具受控異常標籤。
- 實測：本機 Python 兩項 unittest **PASS**（同種子重現、檔案 hash/關聯、拒絕覆寫）；`--count 300 --seed 20261119` 實際產出 300 建案、600 材料交易。未執行正式 DB 寫入。
- 注意：材料用量係數／價格是**示範假設**，未由工程專家認證，不能宣稱真實工程可信度。合成資料格式為中介 CSV，尚未作為資料庫 seed 亦未連動 API/Excel 上傳。
- 風險與下一步：建立畢專專用隔離 DB 與主檔映射；完成安全匯入 dry-run、回滾、Excel 上傳與服務 E2E；學校時程優先，不擴大 1A 整合。
- 淘汰：舊 Z-score 不作為目前核心模型；畢專示範資料與產學企業資料嚴格分離。


### 2026-11-19 — 畢專 v0.2：離線標單 XLSX 輸出與 CI 驗證入口
- Branch／檔案 commit：`9ae6c5b3` `tools/graduation-synthetic/export_demo_excel.py`；`061d1113` `test_export_demo_excel.py`；`470d499a` README；`da77d89c` `.github/workflows/graduation-synthetic.yml`；本節另行提交。
- 功能：從 v0.1 生成的 `projects.csv`、`historical_transactions.csv`、`manifest.json` 校驗來源與 SHA-256，依指定建案或預設 test 建案輸出「材料明細」單張 XLSX；表頭匹配最新 `TenderExcelParser` 辨識的項次／項目名稱／規格／單位／數量／單價／金額。含拒絕覆寫、孤兒交易及跨 split 防護。
- 安全與相容性：純 Python 標準庫離線 OOXML 輸出，不呼叫 1A、API 或資料庫；不新增 Migration，也不變更原有服務、資料主檔或正式庫。可從 CLI 回傳建案屬性供手動測試。
- 驗證：GitHub 檔案建立成功；已配置 GitHub Actions Python 3.12 unittest + 300 案 smoke test，**CI 執行結果尚未確認**；未進行本輪獨立 ASP.NET API／前端 Excel 上傳 E2E，不能聲稱已完成系統整合。
- 已知限制：模擬用量與單價不是工程標準；材料 code `SYN-*` 尚需畢專 DB 專用主檔對應；生成資料含已標記異常，作為歷史基準或回測時須正確隔離，不能將異常混入正常參考。
- 下一步：先建立與企業正式資料庫物理隔離的畢專 DB 並確認資料表版本，再新增可回滾主檔映射／匯入流程，完整測試 Excel→匯入→工項對應→估算→異常判定；僅在隔離環境執行 DB 寫入。


### 2026-11-19 — 畢專不規則標單模擬器 v0.3.1 與人工教學
- Branch：`main`。主要 commits：`776860d8` 生成器、`7670ed3e` 自動測試、`ca4a9250` CI、`2043997c` README；本交接更新以目前 GitHub 歷史為準。
- 新增／修改 `tools/graduation-synthetic/generate_irregular_excel.py`、`test_irregular.py`、`README.md` 與 `.github/workflows/graduation-synthetic.yml`。
- 用 v0.1 產生的 CSV/manifest 做輸入，輸出 4 工作表（工程總表與三張明細）、不同表頭排列與偏移、同材料分拆跨表、非規則長名稱／規格、42 筆完整／未對應／缺數量／缺單價／缺單位測例，外加 JSON 逐列答案與 SHA-256。36 筆額外工程工項僅作標單測試，**不**混入歷史成交資料。
- 來源限制：先前個人檔案庫的企業 Excel 有檔案索引，但嘗試讀取原始位元組及 materialize 均無授權可用路徑；故生成格式為**以解析器程式行為推導的測試樣式**，不是逐份企業標單統計，不可宣稱與真實檔案完全一致。資料不得代表工程用量標準或真實單價。
- 本機測試：`python -m unittest -v test_irregular` 兩項 **PASS**，30 件來源產生 42 測例；OOXML ZIP 完整性 **PASS**，artifact_tool 可成功匯入 4 個工作表。GitHub CI 的實際 workflow 執行狀態尚未查核；ASP.NET `TenderExcelParser`／Vue 與 DB E2E **尚未測試**。
- 重要風險：`TenderExcelParser` 在部分欄位缺漏時可能使用數字位置推斷，需逐列對照 JSON，避免把單價誤判為數量；缺欄位測例不可當作有效歷史成交紀錄。
- DB/API/權限／Migration：此輪無變更，生成器只有離線檔案 I/O；不涉及 1A，不讀寫正式 Supabase。
- 下一步：確定畢專獨立 DB 後，用 `graduation-irregular.xlsx` 做人工上傳與解析回歸，確認缺欄位與未對應清單，必要時修正解析器；待能重新取得企業檔案位元組後再用真實範例校準不規則生成器。


### 2026-11-19 — 修正 Windows CP950 造成的測試 JSON 解碼失敗
- 程式 Commit：`3b20691de26424047510383941df35736e928872`（`main`）；本交接紀錄另行提交。
- 原因：使用者在 Windows Python 3.13、`feature/1d-api-integration` 分支，以 `origin/main` 的生成器檔案執行 8 項 unittest；7 項通過、1 項 ERROR：`test_irregular.py` 使用 `Path.read_text()` 預設 CP950 讀取生成器產出的 UTF-8 JSON，觸發 `UnicodeDecodeError`。
- 修正檔案：`tools/graduation-synthetic/test_irregular.py`，將 3 處 JSON `read_text()` 明確指定 `encoding='utf-8'`，與生成器輸出編碼一致。
- DB／API／Migration／權限影響：無；只修正離線單元測試的讀檔方式，不變動演算法和生成資料。
- 驗證狀態：使用者回報舊版 **7 PASS／1 ERROR**；新版本 GitHub 程式更新 **成功**；Windows 重跑和 CI 結果**尚待確認**，不可宣稱已通過。
- 使用者本機在 `feature/1d-api-integration`，有未提交的前端檔案修改；更新此單檔可用 `git fetch origin main` + `git restore --source=origin/main --worktree -- tools/graduation-synthetic/test_irregular.py`，不切分支、不覆蓋前端修改。
- 下一個驗證點：Windows 重新執行 `python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v`，確認 8 項全通過後再產生合成 CSV／不規則 Excel。


### 2026-11-19 — Windows Python 3.13 不規則標單測試重新驗證
- Branch／Commit：`main`，此更新為交接紀錄提交；前一程式修正 `3b20691de26424047510383941df35736e928872`。
- 使用者在 Windows PowerShell、本機分支 `feature/1d-api-integration`，透過 `git fetch origin main` 和 `git restore --source=origin/main --worktree -- tools/graduation-synthetic/test_irregular.py` 更新單一測試檔。
- 驗證指令：`python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v`。
- **實測結果 PASS：Ran 8 tests in 0.114s，OK。** `test_deterministic_multisheet_and_defect_truth`、`test_no_overwrite_and_tamper` 均通過，原 `cp950` 對 UTF-8 JSON 的 `UnicodeDecodeError` 已不再出現。另 `test_refuse_overwrite` 印出的 argparse error 屬預期拒絕覆寫測試，結果仍為 ok。
- 受影響範圍：本輪僅確認既有 Python 測試；無 DB、Migration、API、產學正式資料修改；尚未確認 300 案實際產出和 ASP.NET 匯入 E2E。
- 下一驗證點：執行 300 案合成資料命令，再執行 `generate_irregular_excel.py --source .\\graduation-data --output .\\graduation-irregular.xlsx --truth .\\graduation-irregular-truth.json`；檢查輸出摘要與 JSON 標準答案，正式 DB 隔離前勿匯入。


### 2026-11-19 — 畢專不規則標單 v0.4：由 42 筆提高為 360 筆
- 來源：使用者檢查實際生成 Excel，指出 42 筆工項明顯不足以代表一般詳細工程標單。
- 程式 Commit：`c69f68fb`（調整預設 360 筆／7 張工作表）、`59c4e3c6`（補齊不同工作表名稱欄位）、`7af33f60`（測試預期修正）、`25fb1d46`（依工程分類分配明細表）；文件 Commit `fe9b3d1c`，本交接另行提交。
- 修改 `tools/graduation-synthetic/generate_irregular_excel.py`、`test_irregular.py`、`README.md`；新命令 `--items 360`，合法範圍 60–2000，預設 360。**300 個歷史建案數與每份 Excel 的工程明細數量是不同維度**。
- 明細工作表由 3 張增至 6 張，另有 1 張摘要；加入多種工程類型、長名稱、樓層、棟別、規格變體；缺漏／未對應情境以小比例植入並在 truth JSON 記錄，支援各 sheet 計數與 SHA-256 校驗。合成標單包含額外工程工項，但仍**不會自動寫入歷史交易 CSV**。
- DB/API/Migration/權限：沒有更動；不依賴 1A，不讀寫 Supabase。
- 驗證：GitHub 程式碼提交完成；更新後的新測試尚**待使用者 Windows 執行驗證**，不能宣稱 v0.4 已通過；v0.3.1 的 8/8 PASS 不可直接套用到本次修改。應在既有 `feature/1d-api-integration` 分支以 `git fetch origin main`、`git restore --source=origin/main --worktree -- tools/graduation-synthetic` 取得測試器，不影響前端未提交修改。
- 未完成：真實企業標單內容目前無法重讀，比對比例與場景真實性尚未校準；ASP.NET 解析器 E2E 和畢專 DB 隔離未執行。若大規模測試觸發 parser 錯誤，應依 truth JSON 修正解析器，而非默默排除有缺漏的工項。
- 下一驗證點：重跑 Python 全部單元測試並產生 `graduation-irregular-v04.xlsx`；檢查回傳 `test_cases=360`、7 張工作表及對照 JSON；之後才進行隔離環境的 API 驗證。


### 2026-11-19 — 使用者 Windows v0.4 大型標單實測 PASS
- Commit／Branch：`main`，本節為驗證交接提交；v0.4 程式碼維持原版本未再修改。
- 本機背景：使用者仍在 `feature/1d-api-integration`，採 `git fetch origin main` 加 `git restore --source=origin/main --worktree -- tools/graduation-synthetic` 同步工具，避免合併 main 或覆寫未提交前端工作。
- 實測指令：`python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v`；**8/8 PASS**，`Ran 8 tests in 0.150s; OK`。防覆寫測試中印出的 `error: output directory must be empty` 是預期負面案例，該測試回傳 ok。
- 實際生成：`python tools/graduation-synthetic/generate_irregular_excel.py --source .\\graduation-data --output .\\graduation-irregular-v04.xlsx --truth .\\graduation-irregular-v04-truth.json --items 360`；成功產出 `SYN-00002` 的 7 工作表、360 測例。明細分布：結構體 15、基礎／地下 73、樓層 15、防水門窗外裝 97、機電消防弱電 93、室內裝修雜項 67（合計 360）；Excel SHA-256 `aff3245ce9ad7637bbc08dc23de9250d5ef57d19f53a68d239dd835a32cfd447`。使用者已呼叫 `Invoke-Item`，但沒有另附 Excel 人工檢視結果。
- 驗證界線：**PASS 僅涵蓋 Python 生成器單元測試與離線檔案產出**，不代表最新 ASP.NET 解析器上傳／工項對應／量價估算的整合或實務準確度通過。沒有使用 1A，也沒有資料庫寫入或 Migration。
- 已知差距：`generate.py` 歷史交易每案仍僅 2 種示意材料；v0.4 每案雖有 360 筆工程工項，多數工項來自共用模板，尚未依不同建案的結構、面積、樓層與工程範疇調整工作表分布。這是下一個改善點，不得稱為具真實工料表統計分布。
- 下一驗證點：建立可量化的跨建案多樣性測試，確認不同建案不只是參數／名稱改變；在隔離畢專 DB 完成前繼續禁止正式庫匯入。


### 2026-11-19 — 工作表 0 筆不可選取：修正於使用者開發分支
- 需求：使用者反映上傳真實或不規則 Excel 時「所有工作表都不能勾選」，阻擋畢專流程。
- 程式修正：**`feature/1d-api-integration` 分支** commit `7e272718c2da4de75a52757687df7851b13ba4ad`，修改 `frontend/src/components/WorkbookSheetPicker.vue`；**尚未合併 main**，不要在 main 找此檔案（main 目前沒有相同工作表選擇元件）。
- 根因（程式查證）：該分支在 preview API 的 `itemCount=0` 時前端設 `:disabled="sheet.itemCount === 0"`；但後端 `崴正/Controllers/TenderImportController.cs` 的 itemCount 來自 `TenderExcelParser.Parse`，僅代表解析器成功擷取的筆數，**不能證明整張表沒有明細**。
- 變更：移除 0 筆工作表的強制 disabled，提供「勾選已辨識明細」快捷鍵與 0 筆警示；允許使用者手動選取未辨識工作表進行唯讀 inspect。保留多表明確選擇原則，不自動把未辨識內容當正式成交資料；`FinalBidImportService` 仍拒絕 0 筆匯入。
- 驗證：已在 GitHub 該 feature 分支重新讀取元件原始碼，確認 disabled 移除與警示新增 **PASS（靜態查核）**；前端 `npm run build`、實際預覽／檢查／回寫 E2E **尚未測試**；也尚未證明原始 Excel 的 0 筆解析原因。
- 影響：前端 UI；**不改 DB、Migration、API 或 1A**；正式交易安全限制維持。
- 下一驗證點：在本機 `feature/1d-api-integration` 取回單檔、執行 `npm run build`，再上傳 `graduation-irregular-v04.xlsx`；若顯示 0 筆仍須檢查 `TenderExcelParser` 表頭辨識與工作表資料，而不能直接當成有效匯入。
- 已淘汰判定：「解析 0 筆 = 工作表不可選」已取消；改由人工選取＋唯讀診斷＋匯入階段嚴格確認。


### 2026-11-21 — 11/25 畢專交付加速：資料真實性、可讀性、合成回測
- 緊急期限：使用者需於 **2026-11-25** 前提供測試標單與精準度；不再將非必要產學整合列為目前優先。
- 已查詢官方公開來源：工程會工程價格資料庫規則、水利署電子標單格式規定、雲林縣學校預算資料審查規定；可供建立資料來源與工項分類規範，但**尚未確認取得、清洗或核驗足以支撐真實估算精準度的多案原始 Excel**。工程預算與決標／結算資料不可混為一談。
- 修改 `tools/graduation-synthetic/generate_irregular_excel.py`：Commits `94604c35`（欄寬／列高）、`df499758`（儲存格換行樣式）、`43cb867d`（依地下室與樓層限制部分工項）；`test_irregular.py` commits `d536fa4a`（OOXML 欄寬與換行驗證）、`0ce7666e`（有無地下室驗證）。
- 新增 `tools/graduation-synthetic/evaluate_synthetic_holdout.py` Commit `2266671f`，修正不同單位量測不得混算 `da0a8e84`；新增 `test_evaluate_synthetic_holdout.py` Commit `7a26a007`。輸出 `SYNTHETIC`、`OFFLINE_PROXY_NOT_API`，按建案 train/test，排除植入異常，輸出加權分位數對加權常態模型的數量區間回測；**代理相似度不等同正式 C#，不得稱為真實工程精度**。
- 使用者前端功能分支 `feature/1d-api-integration`：`frontend/src/components/WorkbookSheetPicker.vue` commit `c09fea4b`，長工作表名稱、工項／規格、警示文字換行與橫向捲動；**尚未合併 main**。既有本機前端 package 修改不得覆寫。
- 新增 11/25 交付規範文件 `docs/GRADUATION_DELIVERY_2026-11-25.md` Commit `a339656e`；更新工具 README Commit `8f2c6e39`。
- 驗證：GitHub 相關檔案已成功提交；**本次 v0.5 變更的 Python unittest、Excel 實開、前端 npm build、後端解析器 E2E、資料庫隔離及真實材料精度皆尚待實測**。不得以先前 v0.4 的 8/8 PASS 代替此次驗證。沒有 DB、Migration、正式資料修改。
- 不足與風險：只有來源標記 `SYNTHETIC` 的 300 建案／600 筆材料交易，每案兩種核心材料；360 筆標單工項多數仍是額外虛構測試明細，未與相同案的真實歷史價量對齊，不能用它當企業精度真值；缺真實匿名標單與建案屬性時，11/25 只能交付合成資料回測和資料可用性限制。
- 下一驗證點：在本機同步 `tools/graduation-synthetic`；重跑全部 Python 測試；輸出全新 `graduation-irregular-v05.xlsx` 和 `graduation-synthetic-holdout-v01.json`，檢查生成量與模型指標。取得具有合法用途的真實建案資料後，另外進行獨立真實資料保留樣本回測。
- 淘汰／未採用：目前正式用量估算仍為相似建案加權分位數；**未將常態分布正式替換進 C# 估算 API**；只有離線合成比較基準，不得宣稱正式系統已改採常態分布或其效能較佳。


### 2026-11-21 — 11/25 衝刺補充：全面長欄位與公開範本
- `feature/1d-api-integration` branch commit `1a34875c`：修改 `frontend/src/views/AnalysisCaseDetailView.vue` 的工項和分析結果表格，設定水平捲動、長欄位折行、項目名稱最小寬度與數字不折行；先前同分支 `c09fea4b` 已修正 `WorkbookSheetPicker.vue`。**兩檔均未合併 main**，前端建置／實際畫面驗證仍未完成。
- `main` commit `294a532d`：`docs/GRADUATION_DELIVERY_2026-11-25.md` 新增國立中興大學總務處官方 Excel/ODS 工程預算書下載頁、臺中市住宅發展工程處總標單範本。這些是**格式參考資料**，不是已取得的實際工程決標數量資料。
- 尚未解決：缺實際可核對來源和建案特徵的多案價格／用量資料，不能回報真正的企業精準度；最新 v0.5 Python 測試及實際編譯結果仍尚未取得。
- 下一步：以 Windows 執行新的 unittest、v0.5 XLSX、離線 holdout 指標，再收集可授權使用且已去識別化的真實詳細標單做外部驗證。


### 2026-11-21 — Windows v0.5 測試 10/12，修正兩個生成器回歸
- 用戶端：Windows `C:\\Users\\User\\Desktop\\BiddingSystem-2A`，執行 `python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v`；結果 **Ran 12 tests in 0.526s; FAILED (failures=2)**。其中 `test_refuse_overwrite` 顯示的 argparse error 為預期測試且回傳 ok。
- 失敗 1：`test_deterministic_multisheet_and_defect_truth` 斷言任一工作表欄寬 >=28；`工程總表` 沒有明細表表頭，預設寬度均 17。修正為摘要表預設欄寬 38，正式明細表仍按工項名稱、規格、備註及價量欄設定寬度。
- 失敗 2：`test_no_basement_project_does_not_invent_underground_items`；無地下室時僅過濾「地下室、連續壁、擋土、基坑」，卻漏掉「地下停車場標線及標誌」等名稱。統一將「地下」納入過濾（只在 `basement_floor_count=0` 適用），對有地下室建案保留相關工程。
- 程式 Commit：`2abb1179510ed5d55fe3e904f774746a2fad97e9`（`main`）；修改 `tools/graduation-synthetic/generate_irregular_excel.py`；本交接另行提交。未修改原測試斷言，無 DB、Migration、API 或正式估算演算法變更。
- 目前驗證：**修正前 10 項 PASS／2 項 FAIL**，修正已提交；修正後的 Windows unittest 尚未回報，不可聲稱已修復通過。正式企業資料來源、真實精準度與 ASP.NET 解析器 E2E 仍未驗證。
- 下一步：在 feature 分支安全同步 `git fetch origin main`；`git restore --source=origin/main --worktree -- tools/graduation-synthetic/generate_irregular_excel.py`；重跑 12 個測試，全部 OK 後才產生新 v0.5 Excel 和合成 holdout JSON。


### 2026-11-21 — Windows v0.5 生成器修正後實測 12/12 PASS；資料集目錄缺失
- Commit／Branch：本節為 `main` 交接紀錄；前一修正 `2abb1179510ed5d55fe3e904f774746a2fad97e9`。
- 使用者於 `C:\\Users\\User\\Desktop\\BiddingSystem-2A` 執行 `git fetch origin main`、`git restore --source=origin/main --worktree -- tools/graduation-synthetic/generate_irregular_excel.py` 後重跑全部測試。
- **實測 PASS**：`Ran 12 tests in 0.968s; OK`，含 `test_deterministic_multisheet_and_defect_truth`、`test_no_basement_project_does_not_invent_underground_items` 均為 ok。防覆寫測試顯示 argparse error 是預期被拒案例，該測試仍為 ok。
- 後續 CLI 產生 `graduation-irregular-v05.xlsx` 與 `graduation-synthetic-holdout-v01.json` **均失敗**，原因為 `[Errno 2] No such file or directory: 'graduation-data\\manifest.json'`，即目前工作目錄沒有指定的合成 CSV manifest。此前成功的資料來源工作路徑為另一個 `C:\\Users\\lyich\\OneDrive\\桌面\\BiddingSystem-2A`，不可假定現有檔案已同步或跨電腦存在。
- 指引：先執行 `python tools/graduation-synthetic/generate.py --count 300 --seed 20261119 --output .\\graduation-data`，再重跑 Excel 與 holdout 命令；輸出檔不得覆寫，如目錄已有資料改用新名稱並同步調整 `--source`。
- 目前狀態：Python 單元測試 **PASS 12/12**；v0.5 360 列 XLSX 生成 **未完成（缺來源檔）**；離線合成 holdout 報告 **未完成（缺來源檔）**；ASP.NET API E2E、實際企業資料精準度 **尚未測試**。無 DB／Migration／API 修改。
- 下一步：在目前 Windows 工作目錄先生成 300 建案／600 合成交易與 manifest，再產出 XLSX、JSON 標準答案、離線分位數／常態基準比較結果；記錄真實執行數值供 11/25 報告。


### 2026-11-21 — 畢專合成資料 v2.0：從每案 2 材料改為同源多工項歷史資料（11/25 優先）
- 用戶確認舊 `generate.py` 每案只有 2 筆交易不符合「完整且條件各異的建案」；另使用者本機已成功產生 300 案／600 交易及 360 筆標單，並成功跑出**舊版離線合成**結果：加權分位數代理 MAPE 9.246%、P15-P85 涵蓋率 54.22%；加權常態代理 MAPE 9.133%、涵蓋率 51.81%，有效測試材料案例 83。**僅適用簡化合成資料，不是系統正式精準度／真實工程精準度。**
- 新增 `tools/graduation-synthetic/generate_full_project_dataset.py`（`8fb0354b`、`39f992a0`、`c753570f`）：繼承舊案基本特徵，加入合成立面工法、裝修等級、基地條件；擴充不同工程類別模板；RC/SC、地下室與樓層條件控制工項是否出現；示例量價及不同工種施工時間產生，**所有數值仍是 SYNTHETIC，不含企業價格及工程真實係數**。
- 新版資料三表：`projects.csv` 建案特徵、`project_boq_rows.csv` 每案各工項詳細來源、`historical_transactions.csv` 每工項 1:1 對應交易；共用 `synthetic_transaction_id`，不再將獨立造出的 360 測例誤當真實歷史；SHA-256 manifest 確保來源一致，train/validation/test 仍按「建案」切分。
- 新增 `tools/graduation-synthetic/export_full_project_excel.py`（`9dfc4c91`）：從**相同建案同一批來源工項**匯出多工作表 Excel + truth JSON；少量缺單價／數量／單位僅在 Excel 展示，來源歷史交易保留完整值。預設選 test 案，可指定 --project-id；不寫 DB。
- 新增 `tools/graduation-synthetic/evaluate_full_project_holdout.py`（`0a105cc2`）：用 train 案推估 test 案的相同材料代碼，**先彙總同建案同材料所有樓層工項**成一個獨立樣本，避免資料洩漏與虛增樣本；比較離線加權分位數代理、加權常態代理的每工項 MAPE、涵蓋率、區間評分，**不等於正式 C# 模型 E2E**。
- 新增 `tools/graduation-synthetic/test_full_project_dataset.py` commit `378aaefd`；更新 `.github/workflows/graduation-synthetic.yml` commit `a9d20367`（CI 也測完整資料集、Excel、回測）；更新 `tools/graduation-synthetic/README.md` commit `eac426e7`。
- 變更界線：舊版 2 材料生成器未刪除，以免破壞舊測試；v2 需輸出**新資料夾** `graduation-data-v2`，舊 `graduation-data` 不覆寫也不直接兼容。未修改 PostgreSQL、Migration、現有 ASP.NET API 或正式估算邏輯。
- 驗證狀態：上述新增程式及測試已提交 GitHub **但尚未在使用者 Windows 執行新版測試，CI 也未核實結果**；不能以舊版 12/12 PASS 取代新測試。公開資料之工程細目類別/價格規範已查考工程會與水利署，但 **v2 模板與數值目前並非真實標單抽取或經工程師校準**。
- 下一驗證點：使用者在 feature 分支安全取回工具目錄，跑全套 unittest，生成 300 案 v2；輸出與對應歷史一致的 Excel／JSON 和新 holdout；確認 `boq_line_count=transaction_count`、歷史材料碼種類 >2、各建案明細數與範圍差異。取得可合法使用的住宅工程詳細標單後，另做真實資料驗證；**未來如需進 DB，先定獨立畢專 DB、主檔映射、Migration、回滾方案**。
- 已淘汰：舊 300 案／600 交易不再作為「廣泛工程標單數量精度」主要展示資料；常態分布仍只在離線對照模型，沒有替換正式估算 API。


### 2026-11-21 — 目標重定義：完整測試環境（歷史 DB、未見過的待估標單、正式估算與視覺化）
- 使用者明確表示：生成模擬資料的目標是讓 2A **實際跑起來且驗證演算法可行性**，不是為了得到一個好看的「精準度」數字；歷史建案與目標標單要完整、條件多樣，11/25 報告應能以圖表證明而非只列數值。
- 現有 v2 多工種完整資料生成、歷史/明細 1:1 對應與 test-only Excel 匯出仍是正確方向；但 **CSV 生成 ≠ 資料已進 ASP.NET 的 PostgreSQL**。不可宣稱應用 E2E 已完成。
- 新增 `tools/graduation-synthetic/build_evidence_report.py` Commit `32a3932d`，用具來源驗證的 v2 `projects.csv`、`project_boq_rows.csv`、`historical_transactions.csv` 和 `evaluate_full_project_holdout.py` 結果，輸出離線 HTML 圖表：P50 MAPE、P15-P85 涵蓋率、工項工程類別筆數、RC/SC 建案數與資料量，含醒目 `SYNTHETIC / OFFLINE_FULL_BOQ_PROXY_NOT_CSHARP_API` 標記，禁止冒稱真實精度。
- 新增 `tools/graduation-synthetic/test_build_evidence_report.py` Commit `c913acdd`：檢驗圖表包含必要資訊、來源和跨檔案筆數一致，偽造 `REAL` 標記會被拒絕。
- 新增 `docs/GRADUATION_E2E_ACCEPTANCE_2026-11-25.md` Commit `a492e59a`：明確分隔 train 歷史基準、validation 模型選型與 test 目標標單，列出與 ASP.NET 實際 DB 主檔、歷史審核流程、`AnalysisCaseController` 上傳接口、`DetectionCategoryRangeService` 可估算細項政策的差異及驗收證據。
- DB 現況（以 feature 分支程式碼查證）：`ApplicationDbContext` 需要 `project_master`、`material_master`、`unit_master`、`historical_transaction`、`detection_category` 等表；`FinalBidImportService` 的新標單先是 Draft，不直接發佈歷史資料，並須完成各材料碼的 `MaterialId` / `UnitId` 映射。尚無獨立畢專 PostgreSQL 的連線／Migration 驗證，**本輪不碰產學正式 DB**。
- 目前狀態：v2 新版程式碼、離線 HTML 圖表、測試與交付規範 **均已提交**；新腳本 Windows、GitHub CI、C# E2E 與資料庫匯入 **尚未實測**；不能以先前 12/12 PASS 當新版本驗收，不能將舊 9.246% MAPE 當完整模型的精度。
- 下一步優先：Windows 執行全套工具測試 → v2 多類別 300 案資料 → 確認 test-only Excel → v2 holdout JSON → HTML 圖表；下一組將對**隔離畢專 PostgreSQL**做唯讀 schema preflight、設計可回滾種子匯入、依正式 AnalysisCase 進行真實端到端估算。


### 2026-11-21 — 本機隔離畢專 PostgreSQL 與完整 train-only 種子程式
- 核對 feature 分支 `崴正/Data/ApplicationDbContext.cs`、`FinalBidService.cs`、`FinalBidImportService.cs`、`UnitConversionService.cs`、`TwoAScopePolicy.cs`：正式模型需 project/material/unit/detection category mapping；新決標匯入先 Draft 不直接寫歷史；`TwoAScopePolicy` 目前只開放結構體工程「鋼筋」「混凝土」正式數量異常模型；`SiteArea` 已列入相似度，v2 生成器先前缺 `site_area`，已補上。
- 程式新增：`tools/graduation-synthetic/prepare_training_seed.py` commits `955def44`、`704ca0f8`：驗證 v2 manifest 及 3 份 CSV、BOQ/交易 1:1 關係，僅產 train 專用建案＋材料＋完整標單＋交易 JSON，禁止混入 validation/test。
- 新增 `tools/graduation-synthetic/compose.graduation-db.yaml` commit `90ecb853`：本機專用 PostgreSQL 17，監聽 `127.0.0.1:55432`、DB `bidding2a_graduation`，獨立 Docker Volume，密碼由 `GRADUATION_DB_PASSWORD` 注入，不共用產學 DB。
- 新增 `tools/graduation-synthetic/GraduationSeed/GraduationSeed.csproj` / `Program.cs` commits `06708f8f`、`dd24588f`、`80f5ebf0`、`b13cc451`；嚴格拒絕非本機 host、不同 DB 名/port/帳號；以 EF `EnsureCreated` 建立一次性隔離資料表，拒絕非空 DB，單一 transaction 寫入 train-only 建案、單位/材料主檔、鋼筋／混凝土偵錯細項、測試估算設定、完整 `FinalBidItem` 與其歷史交易（含 FK）、並保留異常標記。隔離合成環境的 `Approved` 不代表真實企業歷史核准，也不能取代正式 Migration。
- 增加 `tools/graduation-synthetic/test_prepare_training_seed.py` commit `d09feec2`，驗證 holdout 隔離、價量與來源一致；CI workflow commits `6c1f7080`、`ae08b5f6` 加入 seed 驗證與 .NET 10 build 工作；正式 CI 執行結果尚未核實。
- 修正 `generate_full_project_dataset.py` 加入 `site_area` commit `a089a9ea`、校正核心鋼筋項目名稱為可辨識材料而非工資加工項 `9e37de68`；`test_full_project_dataset.py`、`test_build_evidence_report.py` 配套 site area commits `14c8e758`、`b99c24cc`。
- 修改 `generate_irregular_excel.py` / `export_full_project_excel.py` commits `7ad6608f`、`36efea58`，不再為不同建案硬加無資料的空白工程明細分頁；仍保留多格式表頭與 truth JSON。
- 新增 `docs/GRADUATION_E2E_ACCEPTANCE_2026-11-25.md` commit `a492e59a`，後續更新 `c13efdc3`；更新 `tools/graduation-synthetic/README.md` commit `c02c9a96`，列出分階段執行及 DB 不得污染產學資料庫的安全檢查。
- **實測狀態**：使用者舊版 v0.5 Python unittest 12/12 PASS、舊 300 案／600 交易成功、舊 360 行 Excel 已生成、舊代理回測 83 項結果已取得；**v2 新功能 Python unittest、PostgreSQL Docker 啟動、`GraduationSeed` C# 編譯與執行、正式 ASP.NET AnalysisCase API、HTML 圖表均尚未實測**。不可混淆。
- 下一個驗證點：使用者同步 `tools/graduation-synthetic`、完整 Python unittest、生成 v2 300 建案及 train-only seed，先確認樣本多樣性與來源，再於**全新本機隔離 DB**執行 dotnet build + 匯入，最後 test-only Excel 上傳正式 AnalysisCase API 和視覺化。


### 2026-11-21 — 11/25 畢專範圍收斂：數量估算與價格異常偵錯，並修正 v2 測試型別
- 使用者明確要求**停止擴張功能**；本次畢專只驗證 (1) 相似建案工程數量合理範圍／數量異常、(2) 價格異常偵錯。非結構工項依舊保留在真實感標單和歷史資料中作為解析／建案組成／未來擴充依據，**不等於全部工項都已提供正式估算與偵錯**。
- 核對 `feature/1d-api-integration`：`崴正/Services/TwoAScopePolicy.cs` 目前將正式數量偵錯限制在「結構體工程／鋼筋與混凝土」；`PriceEstimationMajorCategories` 也只包含「結構體工程」。需要優先實測現有 `DetectionCategoryRangeService`、`TwoAQuantityAnalysisService` 及 `MajorCategoryPriceRangeService`，不要自行宣稱其它工程項目已在正式範圍。
- 使用者 Windows 實測 `python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v`：**Ran 17 tests in 5.379s; FAILED (failures=1)**，其他 16 項 PASS。
- 失敗根因：`tools/graduation-synthetic/test_full_project_dataset.py` 在直接取得 `generate_full()` 的 in-memory 建案時，以字串 `"0"` 比對 `basement_floor_count`；但 `generate.py` 中該欄原型別是 `int`，故 `0 == "0"` 永遠為 false，並非測試已證實生成器完全沒有無地下室建案。該測試其餘欄位是 CSV 讀回時可能成字串，混用型別造成誤判。
- 修正 commit `f33cf801158d6e738123d1a7ee831f6029a99c3c`（`main`）：只改 `test_full_project_dataset.py` 斷言為 `int(p["basement_floor_count"]) == 0`，不更動合成數量、工程條件、估算算法及 DB。未刪除斷言，不放寬「必須有無地下室案例」要求。
- **修正後 17 項測試仍待 Windows 重跑**；不能宣稱已全數 PASS。v2 大型資料生成、實際隔離 PostgreSQL 匯入、正式 API 數量估算／價格異常端到端和圖表仍未取得本機實證。
- 下一驗證點：使用者維持 `feature/1d-api-integration`，先 `git fetch origin main` 和 `git restore --source=origin/main --worktree -- tools/graduation-synthetic/test_full_project_dataset.py`，重跑全部 Python unittest。通過後只先生成 v2 歷史資料與 test-only Excel，確認兩種偵錯的資料庫可用性；不得連線產學正式 Supabase。
- 11/25 報告核心圖形：數量預測 P15/P50/P85 與真值、P50 誤差與區間涵蓋率；價格異常的歷史大項單位面積金額分布與待估值位置及判定；所有數據註明是合成模擬或已驗證真實來源，不將離線代理精度稱為正式 C# 系統精度。


### 2026-11-21 — Windows v2 全套 Python 測試 17/17 PASS
- 用戶於 `C:\\Users\\User\\Desktop\\BiddingSystem-2A` 執行 `git fetch origin main`，Git 顯示 `origin/main` 由 `8f32767` 更新至 `d64d528`，但亦顯示 `fetching ref refs/remotes/origin/main failed: incorrect old value provided`，屬遠端追蹤參照更新衝突；不可單憑 fetch 文字認定本機 ref 一定完整更新，且不建議清理／重設使用者尚未提交工作樹。
- 用戶後續執行 `git restore --source=origin/main --worktree -- tools/graduation-synthetic/test_full_project_dataset.py` 無錯誤；`python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v` 顯示 **Ran 17 tests in 5.346s; OK（17/17 PASS）**，含 `test_variety_history_alignment_and_scope`、`test_export_same_history_and_holdout`、`test_seed_contains_training_data_only_and_exact_lineage`、`test_verified_report_contains_comparison_and_category_figures`。
- 防覆寫 `test_refuse_overwrite` 列印的 argparse error 為刻意觸發的正常拒絕流程，結果為 `ok`。
- 版本與驗證界線：這證明 Python 單元測試通過，但**尚未證明 300 案 v2 資料實際在用戶工作目錄產生、資料已匯入隔離 PostgreSQL、C# 種子程式已建置、正式 API 數量／價格偵錯 E2E 通過，或真實工程精度已驗證**。
- 畢專目標已收斂：只驗證數量估算與價格異常偵錯，完整多工種資料仍用來驗證標單多樣性及歷史參考，不擴充其它估算模型。
- 下一驗證點：在目前工作目錄生成 `graduation-data-v2`；由來源資料產出 `graduation-v2-train-seed.json`，另以 test 建案產生 `graduation-v2-project.xlsx`、`graduation-v2-project-truth.json`，確認來源、筆數與 train/test 隔離；再做隔離 DB 的 .NET 建置／匯入，最後通過正式服務 API。
- 此段僅紀錄測試結果與下一步，**無新程式碼、DB 或 Migration 修改**。


### 2026-11-21 — v2 test-only Excel 首次實際輸出成功
- 使用者已執行 `python tools/graduation-synthetic/export_full_project_excel.py --source .\\graduation-data-v2 --output .\\graduation-v2-project.xlsx --truth .\\graduation-v2-project-truth.json`，CLI 正常完成、無錯誤。
- 實測輸出：`project_id=SYN-00002`、`detail_rows=574`、`worksheets=7`。詳細列數：結構體明細 12、基礎及地下工程 68、樓層材料明細 43、防水門窗及外裝 138、機電消防及弱電 194、室內裝修與雜項 119；加總 574。輸出 Excel SHA-256 `0b240db9282116318e5913b44a7d770faa3090c43ec1864688711e6f48bbc14c`。
- 使用者先前一條 `prepare_training_seed.py` 輸出僅貼最後的 `disclaimer=Disposable localhost graduation database ONLY...`，尚未貼出其 train 筆數，故不能宣稱資料庫成功匯入。
- 本次僅新增驗證交接紀錄；生成器及 C# 程式未修改。舊 17/17 PASS 仍成立於使用者先前版本；本次是獨立 Excel 匯出成功，尚無正式解析器 API E2E。
- 下一驗證點：用戶 Windows 先執行 `dotnet build tools/graduation-synthetic/GraduationSeed/GraduationSeed.csproj`，確認 C# 編譯；確認 Docker 環境後才建立獨立 localhost Postgres `127.0.0.1:55432`，限制只匯入 train-only，禁止連正式 Supabase。待估算標單 `SYN-00002` 應保持 test-only，絕不可先寫入歷史基準。
- 畢專主要範圍：結構體工程鋼筋／混凝土的數量估算，以及結構體工程大項的價格異常偵錯；不擴大其他工項模型。報告仍需實際 API 結果與標準答案比較。


### 2026-11-21 — Windows Docker /.NET CLI 編譯通過，修正 EF Relational 版本衝突
- 使用者執行 `docker version`：Docker Desktop 4.91.0、Client 29.8.0 / Server Engine 29.8.0，Context desktop-linux，**Docker Engine 運作正常**；尚未啟動本專用畢專 PostgreSQL 容器。
- 使用者執行 `dotnet build .\\tools\\graduation-synthetic\\GraduationSeed\\GraduationSeed.csproj -c Release`：ASP.NET `崴正 net10.0` 與 `GraduationSeed net10.0` 均成功，**0 errors / 1 warning (MSB3277)**；相依 `Microsoft.EntityFrameworkCore.Relational` 10.0.4.0 與 10.0.5.0 衝突，解析至 10.0.4.0。使用者執行 `Test-Path .\\graduation-v2-train-seed.json` 回傳 `True`。
- 程式修正：`main` commit `c2a5f55bee16836675a8add2dd372cbe79a0bbe2`，`tools/graduation-synthetic/GraduationSeed/GraduationSeed.csproj` 增加直接套件 `Microsoft.EntityFrameworkCore.Relational` 10.0.5，對齊 `崴正/崴正.csproj` 的 EF Core 10.0.5；沒有升級其它套件、沒有 DB schema 改動。
- **修正後建置結果尚待用戶重跑**，不可宣稱 warning 已經排除；若仍有衝突需要先檢查 `dotnet list ... package --include-transitive` 再處理，避免不必要地修改主程式套件。
- 下一驗證點：`git fetch origin main` + 在 feature 分支只 restore `tools/graduation-synthetic/GraduationSeed/GraduationSeed.csproj` + `dotnet build ... -c Release`，確認警告消失；然後設置本機畢專資料庫密碼，透過 `compose.graduation-db.yaml` 啟動 **127.0.0.1:55432/bidding2a_graduation**，以 Docker health status 驗證。**尚未有匯入成功的證據，不可碰正式 Supabase**。
- 11/25 目標僅數量估算／價格異常偵錯；現有 Python 17/17 PASS 及 Excel 574 行輸出已完成，C# 實際 DB 匯入、API 數量/價格 E2E 尚未測試。


### 2026-11-21 — 本機隔離 PostgreSQL 容器實際啟動、Seed 專案無警告建置成功
- 用戶在 Windows `C:\\Users\\User\\Desktop\\BiddingSystem-2A` 執行 `dotnet build .\\tools\\graduation-synthetic\\GraduationSeed\\GraduationSeed.csproj -c Release`，輸出 `崴正 net10.0 成功`、`GraduationSeed net10.0 成功`、3.3 秒內 `建置 成功`；本次沒有出現之前的 EF Core Relational MSB3277 警告。此為編譯成功，不代表 DB 寫入已成功。
- `Test-Path .\\graduation-v2-train-seed.json` 回傳 True（本輪先前已確認）。用戶執行 `docker version` 顯示 Client/Server 29.8.0，Docker Engine 運作正常。
- 用戶 `docker compose -f tools/graduation-synthetic/compose.graduation-db.yaml up -d` 成功下載 postgres:17-alpine，創建 `graduation-synthetic_graduation_pgdata`、`graduation-synthetic_default`，啟動 `graduation-synthetic-graduation-postgres-1`。隨後 `docker compose ... ps` 顯示 `Up (healthy)` 且只映射 `127.0.0.1:55432->5432/tcp`。
- **安全事項**：用戶將此本機測試庫初始密碼直接輸入並貼於對話內容；交接文件**不記錄密碼明文**。下一步先使用容器內 `psql` 的 `\\password graduation` 交互命令輪替，避免明文出現在指令歷史。更新本機 `GRADUATION_DB_PASSWORD` 與 `GRADUATION_DB_CONNECTION`，**只改 PowerShell 環境變數不會更新已初始化的 Postgres 角色密碼**。
- 現況：ASP.NET 與 GraduationSeed 編譯通過、Docker local Postgres **healthy**；`train` 歷史 JSON **尚未匯入**，`AnalysisCase` 的數量估算和價格異常偵錯 API **尚未端到端驗證**，不得標示為完成。
- 下一驗證點：先輪替本機測試庫密碼；以 `GRADUATION_DB_CONNECTION` 本機限定連線執行 `dotnet run --no-build -c Release --project tools/graduation-synthetic/GraduationSeed/GraduationSeed.csproj -- --seed-json .\\graduation-v2-train-seed.json`；紀錄真實建案數、材料數、歷史交易與決標明細筆數及錯誤，之後再啟動 ASP.NET 使用相同隔離連線進行數量估算/價格異常 E2E。不得指向 Supabase。
- 本段是執行結果與安全交接紀錄，沒有資料庫 Migration/正式程式碼改動。


### 2026-11-21 — 畢專 train-only DB 匯入成功 210 案／99,959 筆；待估標單分類相容性修正
- 使用者在已啟動的 **localhost:55432 / bidding2a_graduation** 隔離 PostgreSQL 執行 `dotnet run --no-build -c Release --project .\\tools\\graduation-synthetic\\GraduationSeed\\GraduationSeed.csproj -- --seed-json .\\graduation-v2-train-seed.json`，CLI **成功退出**並輸出 `{"Database":"bidding2a_graduation","DataOrigin":"SYNTHETIC","TrainingProjects":210,"MaterialMasters":100,"HistoricalTransactions":99959,"FinalBidRows":99959,"ExcludedHoldoutProjects":90,"TrainingOnly":true}`。這是 C# 實際 DB 寫入階段的首次通過；尚未由 SQL 二次核對筆數，亦未呼叫正式估算 API。
- 用戶最新 .NET 10 Release build 成功且未顯示 MSB3277 版本警告；Docker PostgreSQL healthy。**不可再次執行 DB seed**，設計上拒絕重複匯入，亦不可先將 test 案 SYN-00002 寫進 train DB。
- 查證正式 feature 分支 `AnalysisCaseController.cs` 的路由是 `api/analysis-cases`（複數），`POST api/analysis-cases/from-upload`；數量端點 `POST api/analysis-cases/{id}/versions/{versionId}/quantity-analysis`；價格端點 `POST api/analysis-cases/{id}/versions/{versionId}/major-price-analysis`；價格 readiness `GET api/major-category-price/readiness`；數量設定 `GET api/detection-category/readiness`。
- 查證 `AnalysisCaseService.ValidateUploadStructure` 要求每一詳細列都能由 `Category1/2/3` 辨識工程大項，`TenderExcelParser` 接受標頭為 `工程大項` 的逐列分類；原 v2 Excel 沒有明確分類欄，很可能導致整張待偵錯標單被拒絕。
- 修正 `tools/graduation-synthetic/export_full_project_excel.py` commit `16ac12d0`：新輸出的每一工程列增加 `工程大項` 欄，將合成較細工程分類映射到 `TwoAScopePolicy` 可接受的大項名稱；原始 `major_category` 仍留在 CSV / truth，新增 `analysis_major_category`。**不擴充正式估算政策**，仍僅數量鋼筋/混凝土與價格結構體工程。
- 修改 `tools/graduation-synthetic/test_full_project_dataset.py` commit `760267ca`：測試 truth 中每筆輸出列的有效工程大項。原已生成的 `graduation-v2-project.xlsx` 不受 Github 修改影響，需要**另以新檔名重新生成**待估標單（如 `graduation-v2-project-ready.xlsx`）；不可覆寫既有證據。
- 驗證界線：輸出修正已提交 GitHub **但未取得用戶 Windows 回測或 ASP.NET API 上傳結果**；不得宣稱正式數量/價格偵錯已可成功執行。完整 train DB 已匯入；圖表與獨立 test 案尚需 API E2E。
- 下一步：同步新版 exporter/test，重跑 Python unittest → 新檔名輸出有 `工程大項` 的 test-only Excel → 以 `ConnectionStrings__DefaultConnection=$env:GRADUATION_DB_CONNECTION` 啟動**本機獨立 DB**的 ASP.NET → read-only `GET /api/analysis-cases/policy`、`/api/detection-category/readiness`、`/api/major-category-price/readiness` → 正式 POST 上傳 / quantity-analysis / major-price-analysis；最後比對真值與圖表。沒有 DB Migration，原產學資料庫未動。


### 2026-11-21 — 正式 ASP.NET 已從獨立畢專資料庫讀取數量與價格偵錯準備狀態
- 使用者在 `C:\\Users\\User\\Desktop\\BiddingSystem-2A`，後端 `http://127.0.0.1:5261` 連接已種入 210 案的本機畢專庫，`Invoke-RestMethod http://127.0.0.1:5261/api/analysis-cases/policy` 成功回覆 `provisional=True`、`targetSources={Upload,OneD}`、`selfUpload.mode=StructuredOnly`、數量偵錯限結構體工程鋼筋／混凝土及價格大項限結構體工程。
- `GET /api/detection-category/readiness` 回覆 `categoryCount=2`、`minimumSampleCount=5`、`readyCount=2`；列表 PowerShell 截斷，但依政策與前次 Seed mapping 為鋼筋、混凝土。此為 readiness，而非實際預測已完成。
- `GET /api/major-category-price/readiness` 回覆 `majorCategory=結構體工程`、`eligibleMetadataProjectCount=210`、`availableProjectCount=210`、`minimumSampleCount=5`、`missingProjectCount=0`、`status=ReadyForEstimation`。確認價格估算的正式查詢路徑已可取得全部 210 案合成歷史價格；不代表判定精準度已被驗證。
- 本輪無 DB 內容變更、Migration 或正式估算演算法更動。待驗證：使用新版包含逐筆 `工程大項` 欄的 `graduation-v2-project-ready.xlsx` 作為 test-only；以 `POST /api/analysis-cases/from-upload` 建立案件，取得 `analysisCaseId` / `analysisBidVersionId`；然後分別呼叫 `POST /api/analysis-cases/{caseId}/versions/{versionId}/quantity-analysis` 和 `major-price-analysis`（request majorCategory=結構體工程），核對回傳與 truth。沒有實際 API 成功輸出前不得聲稱偵錯已通過。
- 注意：此前初版 `graduation-v2-project.xlsx` 尚未包含 `工程大項`，不應拿它當正式 API 驗證。PowerShell 只印回傳中的非敏感欄位，不提供任何 DB 密碼或連線字串。


### 2026-11-21 — SYN-00002 574-row structured workbook upload HTTP 400, diagnosed missing sheet selection
- 使用者確定 `graduation-v2-project-ready.xlsx` 與 `graduation-v2-project-ready-truth.json` 存在，從 truth 讀出 `SYN-00002` 且 `split=test` 的建案參數，使用 Windows PowerShell `curl.exe -sS --fail-with-body -X POST http://127.0.0.1:5261/api/analysis-cases/from-upload` 傳 Excel 和全部建案參數，收到 **HTTP 400**。API 錯誤內容在 PowerShell 被錯誤解碼為亂碼，`ConvertFrom-Json` 隨之失敗；`$upload` 不存在。
- 依 `feature/1d-api-integration` 的 `崴正/Services/TenderExcelParser.cs` 查證：`includedSheetNames == null && worksheetNames.Count > 1` 時**明確丟出 InvalidDataException**「此檔案包含多個工作表，請先預覽並明確選擇要匯入的工作表。」本次上傳恰好沒有傳 `includedSheetNames`，而待估 Excel 有 7 張工作表。這是高度確定且可由程式直接推導的 400 主因；因實際訊息亂碼，目前尚未驗證伺服器是否同時存在其它拒絕原因。
- 下一步**不修改 DB、不重跑 seed、不修改估算算法**。只重新上傳同一 test-only 標單，在 multipart form 加入依 `truth.detail_rows_per_sheet` 選出的 6 張詳細表 `includedSheetNames` JSON 陣列（不含「工程總表」），使用 PowerShell `System.Net.Http.HttpClient` 的 UTF-8 解碼讀出伺服器回應及具體錯誤。上傳成功才取得 `analysisCaseId`、`analysisBidVersionId`，再執行數量與價格 API；若仍是 400 先觀察原始 UTF-8 message，不可猜測其它修正。
- 驗證狀態：正式 ASP.NET 兩個 readiness 先前 PASS，SYN-00002 **上傳 FAIL (400)**，Quantity 和 MajorPrice 分析 **NOT RUN**；沒有程式碼 / DB / Migration 變更。


### 2026-11-21 — SYN-00002 正式 2A 待估標單上傳首次全數成功（HTTP 200、574/574）
- 使用者改以 UTF-8 `System.Net.Http.HttpClient` multipart 上傳 `graduation-v2-project-ready.xlsx`，並從 `graduation-v2-project-ready-truth.json` 的 `detail_rows_per_sheet` 傳入 6 張明細工作表 `includedSheetNames`，不含工程總表。
- `POST http://127.0.0.1:5261/api/analysis-cases/from-upload` **實測 HTTP 200**，回應 `analysisCaseId=1`、`analysisBidVersionId=1`、`versionNo=1`、`sourceType=Upload`、`sourceFileName=graduation-v2-project-ready.xlsx`、`itemCount=574`，原始訊息「已建立 2A 待偵錯案件，上傳標單只儲存於 Target Pipeline，不會寫入歷史資料。」確認 574 列已由正式 parser 接受並存放 target pipeline。
- 驗證狀態：train-only 210 歷史案／99,959 筆資料庫寫入成功，數量偵錯 readiness 2/2、價格估算 readiness 210/210，**SYN-00002 574/574 上傳及解析 PASS**；正式 C# `quantity-analysis` 與 `major-price-analysis` **尚未執行，不能把上傳成功視為估算成功**。價格／數量演算法沒有修改。
- 下一實際驗證點：不再重複上傳；用現有 caseId=1、versionId=1 分別呼叫 `POST /api/analysis-cases/1/versions/1/quantity-analysis` body `{}`，與 `POST /api/analysis-cases/1/versions/1/major-price-analysis` body `{"majorCategory":"結構體工程","topCount":8}`，保存原始 JSON（注意 PowerShell UTF-8），記錄 HTTP Status、run IDs、正式 P15/P50/P85 判定、有效樣本數、無法判定原因，再與 test-only truth 比對。若任一步失敗應停止，檢查該 API 錯誤，不可重新 seed。DB 尚未再次用 SQL 獨立核對資料筆數。
- 本次更新僅交接文件，沒有新的程式碼/資料庫/Migration 修改。隱私：正式連線字串及密碼不可貼到 GitHub／對話。


### 2026-11-21 — 正式 API 數量及價格分析首次成功：SYN-00002，結果有紅燈、需辨識結構限制
- 使用者在已建立的 `analysisCaseId=1`、`analysisBidVersionId=1` 後執行正式 API，提交 `$quantity.result` 文字檔和 `$price.result` JSON 文字。數量回傳 `analysisCaseId=1`、`totalGroupCount=1`、`analyzedGroupCount=1`、`insufficientDataCount=0`、`skippedGroupCount=0`：僅「結構體工程／混凝土」 m³，觀測 2,575.546，usage/m²=0.091296，P15/P50/P85 數量為 4,330.57／5,312.71／6,097.52 m³，analysisStatus=Low、trafficLight=Red、8 參考案、effectiveSampleSize=6.46、可用參考案 178。來源詳見使用者附檔，不含個資。
- 價格 API `analysisRunId=2`，結構體工程 `candidateProjectCount=210`、`availableProjectCount=210`、`referenceProjectCount=8`、`effectiveSampleSize=6.49`、`hasEnoughSamples=true`；合理每坪價格 P15/P50/P85：8,814.29／10,615.02／13,718.69 元，觀測 14,466.24 元／坪；合理總金額 P15/P50/P85：75,219,159.31／90,586,148.64／117,072,210.25，觀測 123,451,604.71；analysisStatus=High、trafficLight=Red。量與價均是真正正式 ASP.NET API（不是 Python 離線代理）合成資料上的演算法執行成功；**不代表真實工程準確度或判定正確**。
- 關鍵資料問題待確認：數量分析只產生混凝土一組，沒有鋼筋。查證 `generate_full_project_dataset.py` 的 RC CORE 含鋼筋+混凝土、SC CORE 是鋼骨+混凝土；正式 `TwoAPreprocessService` 鋼筋/混凝土才允許判定，鋼骨不在 2A 現有數量估算範圍。應先讀本機 `graduation-v2-project-ready-truth.json` 的 `project.structure_type` 與該案 `SYN-REBAR/SYN-STEEL/SYN-CONCRETE` 筆數，確認 SC 案只出現混凝土是否**符合設計**，不可先認定為鋼筋漏辨識 bug；如 SC，補一個未參與訓練的 RC 測試案，驗證鋼筋與混凝土兩類。不可擴增鋼骨判定規則或修改正式模型政策。
- 來源限制：歷史及待估都是 SYNTHETIC，項目量價係數並非實際建築工程校準；本次紅燈只是演算法在合成情境下成功分類，**未完成真值標記下的異常檢出準確性／FP/FN 比較**。價格來源權重含 timeWeight（依實際 API 回傳），不得說目前完全沒有時間權重。待做分案型、數量及價格圖表，先確認模型涵蓋案例。
- 下一驗證點：在本機唯讀查看 `$truth.project.structure_type` 與 truth 材料碼分布；保存已得的數量/價格 API JSON，確認訊息與異常狀態，再選 test split 的 RC 案產生新版標單（新檔名，不覆寫）、上傳另建案件並跑相同 API；後續產生真實 API 對照圖表。原始 train PostgreSQL 210 案／99,959 筆不必重新匯入。
- 交接為本輪實測紀錄，無程式碼/資料庫/Migration 更新。


### 2026-11-21 — 查證 SYN-00002 標單材料組成為 SC 核心：鋼骨與混凝土各 6 筆
- 使用者於 `graduation-v2-project-ready-truth.json` 執行 `$truth.cases | Group-Object material_code | Sort-Object Name | Select-Object Name,Count`，核心結果 `SYN-CONCRETE=6`、`SYN-STEEL=6`，`SYN-REBAR=0`；其他多種 `SYN-WORK-xxx` 工項。
- 依本 repo `generate_full_project_dataset.py` CORE 的結構條件，`SYN-STEEL + SYN-CONCRETE` 而無 `SYN-REBAR` 符合 SC 建案的材料配置；現有 `TwoAPreprocessService` 與 `TwoAScopePolicy` 限制正式數量偵錯只涵蓋結構體鋼筋與混凝土、不包含鋼骨，因此先前 quantity API 僅返回混凝土 1 組為**符合預期的結果**，不應誤報鋼筋辨識 bug。建案 structure_type 欄位的實際 PowerShell 輸出尚未單獨貼出，該結構判讀來自已知生成器與材料組合。
- 下一驗證點：從 v2 `projects.csv` test split 選取 `structure_type=RC` 且 `project_boq_rows.csv` 同時具 `SYN-REBAR` 與 `SYN-CONCRETE` 的未訓練案，指定 `--project-id` 輸出獨立 workbook + truth（不同檔名），正式 `POST /api/analysis-cases/from-upload` 明確帶入 includedSheetNames，隨後 quantity+major-price 分析。上傳成功件數與兩種 category 結果都要實際核實；不修改 seed / 產學 DB。
- 測試結果區分：SC quantity+price API **執行 PASS**，但數量只涵蓋混凝土；**RC 雙材料案例尚未測試**。合成價格紅燈與混凝土用量紅燈不代表真實工程異常判定準確率。


### 2026-11-21 — RC test-only SYN-00029 409-row workbook generated; live API runs pending
- 使用者以 `graduation-data-v2/projects.csv` 的 `split=test`、`structure_type=RC` 條件，且實際 `project_boq_rows.csv` 同時具 `SYN-REBAR` 和 `SYN-CONCRETE` 的材料碼，挑出 `SYN-00029`。測試案總樓地板面積 17,262.89 m²、地上 14 層、地下 0 層。
- Windows 實測 `python tools/graduation-synthetic/export_full_project_excel.py --source .\\graduation-data-v2 --project-id SYN-00029 --output .\\graduation-v2-rc-ready.xlsx --truth .\\graduation-v2-rc-ready-truth.json`：**成功**，明細 `409`、工作表 `7`（實際 6 張明細+1 總表），明細分布結構體 12、基礎及地下 36、樓層材料 38、防水門窗及外裝 95、機電消防及弱電 136、室內裝修與雜項 92，SHA256 `376b320c03aec3d9cfd7cd44c90d43c470677127cbaca838d1aec2521238d464`。
- 這只是新 RC test-only workbook 實際生成，**尚未經 AnalysisCase/from-upload 正式上傳、尚未執行 RC quantity/price API**；不能聲稱鋼筋/混凝土雙材料已正式分析。
- 下一驗證點：重用 `127.0.0.1:5261` 同一隔離資料庫、以 UTF-8 HttpClient multipart 明確選取 `truth.detail_rows_per_sheet` 的六張明細表傳 `includedSheetNames`，建立新的 RC target analysis case；保存真實 case/version ID，才依序呼叫 quantity-analysis、major-price-analysis 並保存各 result JSON；檢查是否真的產生鋼筋與混凝土兩組，否則追查 `TwoAPreprocessService` 的工項分類，不改模型範圍。
- 不重跑 seed，不刪除舊 SC 案件，不連正式 Supabase；本次僅交接文件更新，沒有程式碼及 Migration 修改。


### 2026-11-21 — RC SYN-00029 正式 2A 量價雙路徑端到端實測 PASS
- 使用者使用本機隔離 PostgreSQL 的 ASP.NET API：`POST /api/analysis-cases/from-upload` **HTTP 200**，`analysisCaseId=3`、`analysisBidVersionId=3`、`versionNo=1`、`sourceType=Upload`、`itemCount=409`，代表新生成的 RC 未訓練測試標單 `graduation-v2-rc-ready.xlsx` 409 列全數解析成功並儲存於 Target Pipeline。
- 正式 `POST /api/analysis-cases/3/versions/3/quantity-analysis` 成功，`analysisRunId=5`、`totalGroupCount=2`、`analyzedGroupCount=2`、`insufficientDataCount=0`，混凝土觀測 3885.108 m3、判定 `Low/Red`；鋼筋觀測 496658.648 kg、判定 `Low/Red`。兩個正式偵錯細項都已實際出現，前次 SC 案只有混凝土的結果不表示鋼筋偵錯失效。
- 正式 `POST /api/analysis-cases/3/versions/3/major-price-analysis` 成功，`analysisRunId=6`，結構體工程觀測金額 91,153,245.71、P15/P50/P85 金額 69,512,978.87／120,860,965.10／146,643,899.77，`analysisStatus=Normal`、`trafficLight=Green`。計算：觀測金額處於預測上下限內，但低於中位數。
- 用戶在本機已保存 `graduation-v2-rc-quantity-result.json` 與 `graduation-v2-rc-price-result.json`；文件中記錄的是用戶貼出的摘要，**RC 數量預測上下界與有效樣本數等細節未貼出，尚不可寫入未驗證數字**。
- 與 SC SYN-00002 對照：SC 標單 574/574 PASS，混凝土量 Low/Red，結構體價格 High/Red（price runId=2）；RC 標單 409/409 PASS，鋼筋+混凝土量均 Low/Red，結構體價格 Normal/Green。此為**兩個獨立 held-out 建案上的正式 API 功能實證**，非模型可靠度或真實工程準確性統計。
- 下一實驗目標只聚焦數量估算與價格異常偵錯：讀取本機保存的四份真實 API 結果，對照兩份 truth JSON，繪製觀測值與正式 P15/P50/P85（含材質單位和建案）比較圖；擴充多個 held-out 案才可計算 MAPE、涵蓋率、異常檢出率及混淆矩陣；明確標示 SYNTHETIC，不能把兩案 Red/Green 算成正確率。不要額外擴充工種模型或重跑歷史資料 seed。
- 以上是 2026-11-21 使用者實測結果補登；未修改 C# 估算邏輯、DB Migration 或產學正式資料庫。


### 2026-11-21 — RC SYN-00029 quantity API P15/P50/P85 complete
- 使用者已讀取本機正式 C# `graduation-v2-rc-quantity-result.json`，按 `result.items` 輸出完整區間。
- `SYN-00029` 結構體混凝土 m3：observed=3885.108，P15=4635.50、P50=5127.43、P85=5696.79，參考建案數=8，analysisStatus=Low（觀測低於 P15 約16.19%，低於 P50 約24.23%）。
- 結構體鋼筋 kg：observed=496658.648，P15=567635.47、P50=830851.50、P85=953640.20，參考建案數=8，analysisStatus=Low（觀測低於 P15 約12.50%，低於 P50 約40.22%）。
- 與前一輪價格 API 合併：同一 RC 案結構體價格 observedAmount=91153245.71，P15/P50/P85=69512978.87/120860965.10/146643899.77，Normal/Green。SC SYN-00002 混凝土 Low/Red、結構體價格 High/Red。
- 測試狀態：兩個案例的正式 Quantity/MajorPrice API **執行 PASS**，但量價判定是否與合成異常標準答案相符、回測誤差及涵蓋率等 **尚未驗證**。兩個數量觀測值均低於下限，需要評估生成器規則與服務彙整/分類/相似建案參考差異，**不能先推定一定是算法錯誤或真實工程量偏低**。
- 下一驗證點：以唯讀腳本比對 target `truth.cases` 中鋼筋/混凝土 `expected_quantity` 總量與正式 API 的 observedQuantity，並比對參考歷史 train-only 用量；接續多個 test holdout 才能計算可解釋的回測指標，製作 SYNTHETIC 註記的報告。不要重 seed、不擴充模型、不修改正式 DB 或 migration。
- 本次只更新交接文件，無程式碼變更。


### 2026-11-21 — RC SYN-00029 truth 對正式 API 觀測數量完全一致
- 使用者由 `graduation-v2-rc-ready-truth.json` 的 `cases` 篩選材料碼 `SYN-REBAR`、`SYN-CONCRETE`，按材料彙整 `expected_quantity`：鋼筋 **4/4 有效列、合計 496658.648 kg**；混凝土 **8/8 有效列、合計 3885.108 m3**。
- 這與先前正式 API `analysisCaseId=3`、`quantity-analysis` `analysisRunId=5` 的 `observedQuantity` **逐項完全相符，數量差異都是 0**。本次已排除這兩類材料在標單匯入、分類或數量加總時發生總量遺漏的疑慮。此驗證不代表其他材料行或其它案完全無誤。
- RC 結果仍為混凝土 P15/P50/P85=4635.50/5127.43/5696.79 m3，實際 3885.108 Low/Red；鋼筋 P15/P50/P85=567635.47/830851.50/953640.20 kg，實際 496658.648 Low/Red。由於 target 觀測數量正確，後續優先比對類別 mapping 的歷史建案 `ActualQuantity` 彙總、建案面積歸一化、Top8 相似案件權重、生成器的組數與量係數／注入異常，避免僅為降低紅燈而修改模型。
- 下一驗證點：使用既有 `graduation-v2-rc-quantity-result.json` 查看鋼筋與混凝土各 Top8 `references` 的 `usagePerArea`、`actualQuantity`、`floorArea`、`similarityScore`、`finalWeight`，和待估案的 `observedUsagePerArea` 比對。用相同 SYNTHETIC 測試集多案回測才能談 coverage/FP/FN/MAE，兩例不足以支持準確率結論。
- 本次僅文件更新；沒有更動 DB、Migration、估算演算法、訓練資料與檔案解析。


### 2026-11-21 — RC SYN-00029 Top8 歷史參考樣本核查完成；本階段功能驗收收尾
- 使用者以正式 API 保存的 `graduation-v2-rc-quantity-result.json` 唯讀顯示 `references`，核對兩類材料待估案單位面積用量與 Top8 歷史建案的用量範圍。
- 混凝土：待估 `observedUsagePerArea=0.225055 m3/m2`、`effectiveSampleSize=6.65`；Top8 參考建案的 `usagePerArea` 依各列為 0.252721、0.301232、0.269415、0.268524、0.272406、0.297020、0.334799、0.330002，範圍 **0.252721～0.334799 m3/m2**。待估值低於全部八個參考案，與此前 P15=4635.50 m3、Low/Red 的方向一致。
- 鋼筋：待估 `observedUsagePerArea=28.770307 kg/m2`、`effectiveSampleSize=6.99`；Top8 `usagePerArea` 依各列為 44.377275、30.088898、32.881833、48.129340、55.242210、39.231814、51.806698、56.700138，範圍 **30.088898～56.700138 kg/m2**。待估值亦低於全部八個參考案，與此前 P15=567635.47 kg、Low/Red 的方向一致。
- **本階段已完成的功能驗證**：210 train-only 歷史建案、99959 筆歷史交易和標單入隔離 PostgreSQL；Docker/.NET 建置；readiness Quantity 2/2 和 Price 210/210；SC SYN-00002 574/574 解析，Quantity 混凝土 Low/Red、MajorPrice High/Red；RC SYN-00029 409/409 解析，Quantity 鋼筋與混凝土 2/2 有結果且 Low/Red、MajorPrice Normal/Green；RC truth 數量逐項與 API observedQuantity 完全吻合；參考樣本數值與異常方向一致。
- **尚未完成、非本階段阻擋事項**：需以更多 test-only 建案進行正式 API 批次回測，才有條件計算 P15/P85 區間涵蓋率、準確度、假陽性/假陰性、分類別誤差；合成歷史非真實工程校準，不得以此聲稱真實營造工程準確度。價格異常的正確性亦需有獨立正常/異常真值標籤才能判斷。不要將「API 執行 PASS」寫成「模型準確率 PASS」。
- 重要決策：使用者希望在已完成此輪獨立資料庫／上傳／RC+SC 數量與價格 E2E 的功能驗收後轉入下一項工作；本輪功能驗收可收尾，不繼續要求零碎逐案檢查。下階段由使用者新任務決定；若轉成模型品質/報告工作，需先規劃 batch holdout 回測與實測 API 證據圖表。
- 已淘汰方案：不採用已移除的 Z-score、LSTM 或 Razor 來敘述目前方法。現行 API 參考樣本具有 similarityWeight/timeWeight，依實際程式和回傳描述。無新資料庫 schema / Migration / C# 演算法改動，本次僅驗證紀錄。


### 2026-11-21 — 新階段需求盤點：SRC、低設計依賴工項、城市因素查證（提案尚未實作）
- 用戶指出結構不應只有 RC/SC，尚有 **SRC**；希望研究其他有可辨識單位用量 pattern 的工項/建材，但排除高度受建築師/設計師設計影響者；詢問城市是否已納入估算。此為新一輪需求/技術範圍評估，**尚未授權或完成實際擴模實作**。
- 依 `崴正/Services/ProjectSimilarityService.cs` 現行 `main`：`ValidateTarget` 明確接受 RC、SC、SRC；`ScoreCandidates` 包含 `CalculateCityScore`，只有候選城市與目標完全相同才獲 `settings.CityWeight`，不同城市得 0，未實作距離或跨縣市市場區域相似度。City 是相似建案加分，**不是直接乘到工程量**。價格及數量的相似度參考都使用此服務。候選 `ProjectType` 必須相同。
- 本機合成 DB seed `tools/graduation-synthetic/GraduationSeed/Program.cs` 的權重：Structure=25, Area=30, Floor=15, Year=10, City=10, **SiteArea=10**；但現行 `ScoreCandidates` 分子/分母並未納入 SiteAreaWeight、也未呼叫基地面積比較（當前五權重和=90）。此為現況缺口，需獨立規格/測試後再修正，不能說基地面積已發揮加權作用。
- `tools/graduation-synthetic/generate_full_project_dataset.py` `CORE` 只定義 RC (SYN-REBAR+SYN-CONCRETE) 與 SC (SYN-STEEL+SYN-CONCRETE)；`choose_templates` 使用 `CORE[structure]`，**SRC 無對應模板、無法保證合成 SRC 資料可產生**，即使 API 已允許 SRC。因此先前兩案 RC/SC E2E PASS 不等於 SRC 已驗證。後續應在不破壞既有合成資料/isolated DB 的新版本中研究 SRC 獨立模板與 heldout 案；不得在未確認前重建現有訓練 DB。
- 工項候選技術建議（尚未核准為正式 Scope）：優先研究 **結構鋼骨** (SC/SRC 以 kg/m2 檢視，須控制跨度/載重等)、**模板** (RC/SRC，須分工法且有適用面積)、**土方開挖** (基地/地下室/開挖深度/地質條件)，保留現有鋼筋與混凝土。以上仍受結構或工法影響，應先做條件化 P15/P50/P85 回測、資料涵蓋和異常標籤評估，不能直接變成正式紅綠燈。門窗、玻璃、立面、磁磚、天花板、裝修、機電設備等高度設計依賴者先排除。
- 城市對價格比對可能很重要，但建議避免把城市的價格差異當作工程數量差異；需要實測相同條件跨縣市敏感度以及地區樣本數不足時的退路。合成資料生成器的 region_factor 僅模擬單價變化，不是真實地區價格指數。
- 新階段下一步：定義 SRC 的核心材料/結構參考樣本隔離策略；列出可計量的工項候選與必要 metadata，先於獨立測試資料研究；設計城市加分/城市優先篩樣與 SITE area 分母不一致的測試；**待用戶確認擴模範圍後才對正式 `TwoAScopePolicy` / 種子 / DB 做相關修改**。原 RC/SC 正式 API 成功紀錄保留。
- 本次僅更新需求與查證交接，無程式碼、Migration 或測試新結果。


### 2026-11-21 — 嚴格模式第一批實作：SRC opt-in、SRC 同結構參考隔離、城市/基地面積 C# contract
- 使用者明確同意 **嚴格模式**：候選工項要經回測驗證才可取得正式紅綠燈；SRC、城市、基地面積相似度須有可核對的測試。此批集中修改沒有觸碰正式 Supabase、隔離畢專既有 210 案 DB、Migration 或既有 RC/SC 測試結果。
- 查證版本差異：`main` 的 `ProjectSimilarityService.cs`／DTO 是較舊架構，**實際操作 `feature/1d-api-integration` 已有完整 `SiteArea` 欄位、`CalculateSiteAreaScore` 及 `SiteAreaWeight` 分子分母**，且已接受 SRC、城市 exact match 加分。前一輪僅看 main 後認定基地面積缺失，不能套用到 feature；此次沒有重寫既有加權演算法。
- `main` commit `1f31a964` 更新 `tools/graduation-synthetic/generate_full_project_dataset.py`：增加 `--include-src`（預設 OFF），以固定 seed 對第三分之一建案賦予 SRC 結構、三材料 `SYN-STEEL/SYN-REBAR/SYN-CONCRETE`，僅產生研究合成資料，新增 manifest structure counts 和 experimental_src_enabled；既有不帶旗標的 RC/SC 資料生成保持原邏輯及不覆寫輸出。
- `main` commit `bf029d16` 修改 `tools/graduation-synthetic/test_full_project_dataset.py`：增加 opt-in SRC 三核心材料、RC/SC 原始 fixture 不變與固定 seed 重現性測試。
- `feature/1d-api-integration` commit `86c068b4` 只改 `崴正/Services/ProjectSimilarityService.cs` 的兩條歷史候選查詢：若目標 `StructureType=SRC`，**僅允許 SRC 歷史建案**，不再借 RC/SC 歷史案例生成 SRC 的正式樣本；RC/SC 選樣規則保持不變。現有隔離 DB 無 SRC 時應顯示不足／無樣本，不能假裝驗證過 SRC 準確度。
- `feature/1d-api-integration` commits `b355b28b`、`8263675b` 新增 `tools/graduation-synthetic/SimilarityContract/SimilarityContract.csproj` 與 `Program.cs`：透過 reflection 真正呼叫 C# `CalculateStructureScore`（SRC 對 RC/SC 不加分）、`CalculateCityScore`（同城 10、異城 0）、`CalculateSiteAreaScore`（同面積 10、差 50% 得 5、差 100% 或缺值 0），完全離線不接 DB。
- `main` commit `8938ae95` 新增 `docs/SRC_STRICT_SCOPE_AND_SIMILARITY_VALIDATION_2026-11-21.md`：驗收門檻、城市及基地面積敏感度、SRC 參考群隔離、候選項目（鋼骨／模板／土方）研究且無量價紅綠燈的規定，並列出 Windows 重跑指令。
- **已提交 GitHub；但尚未由用戶 Windows 執行最新 Python unittest、SRC research dataset CLI、C# SimilarityContract build/run、正式 SRC 無參考樣本 API，全部列為 NOT RUN**。只有先前 RC/SC live E2E PASS 仍成立，不能把新 SRC 宣稱為正式經過數量/價格估算驗收。
- 後續：使用者 feature 工作樹不可全量 reset/merge；僅同步所需 main 腳本/測試及 feature C# 服務與 SimilarityContract 目錄，先做 Python unittest 和 .NET contract。若 PASS，再在**新**`graduation-src-research-v1` 產生 60 案 SRC 合成研究資料，查看 manifest，接著獨立 API 和隔離 DB 無樣本安全性回歸，不改現有庫。RC/SC 正式 API 舊證據應保留。
- 本批沒有新增任何 `TwoAScopePolicy` 正式候選類別，沒有 C# schema/Migration。修改錯誤可透過以上 commit 還原程式碼，資料庫無回滾需求。


### 2026-11-21 — 嚴格模式 SRC+極端條件新隔離研究套件已提交（尚待 Windows 實測）
- 用戶已明確批准嚴格模式：除現有鋼筋/混凝土以外的候選工項必須經分層留出案例回測及工程適用性審查，**不得因資料中出現或 proxy 回測數字好看就自動啟用紅綠燈**。要求加入 SRC 歷史建案、SRC 待估標單，以及各種極端條件建案；同時測試城市與基地面積相似度。
- 查證 `main` `generate_full_project_dataset.py` 已有 opt-in `--include-src` 和實驗用三材料 SRC CORE；不可重複宣稱 SRC 從零新增。本輪基於現行代碼增加 opt-in `--include-extremes`，且需同時 `--include-src`，每個 train/validation/test split 依序配置 6 個有標籤極端案例：`tiny_lowrise`、`large_highrise`、`deep_basement`、`constrained_site`、`wide_lowrise`、`older_remote_city`，含 RC/SC/SRC，修改建案結構、總樓地板面積、基地面積、地上地下樓層、縣市及/或日期；保留原始不加旗標時之產出行為。實驗 SRC CORE 材料生成率在 `include_src` 時設為 100%，避免缺鋼筋、鋼骨或混凝土使測試無法覆蓋。**這些極端設定刻意不代表合理營造量。**
- 本輪已提交到 `main` 的新增/修改程式及路徑：
  - `tools/graduation-synthetic/generate_full_project_dataset.py` commit `707d9504`：明確 train/validation/test 情境、manifest 計數與 `extreme_scenario` 欄。
  - `tools/graduation-synthetic/test_full_project_dataset.py` commit `0e3cd82c`：涵蓋 6 種情境各 split、RC/SC/SRC 材料及 deterministic/guard checks。
  - `tools/graduation-synthetic/prepare_training_seed.py` commit `d0dca773`：`--target-database bidding2a_graduation_src` 僅支援兩個本機白名單 DB 名，保留舊預設。
  - `tools/graduation-synthetic/GraduationSeed/Program.cs` commit `eaf85ef6`：白名單只接受本機 55432/legacy 庫或 55433/SRC 新庫，檢查種子宣稱 DB 與連線相符，維持不可對非空 DB 重匯／禁止 Supabase。
  - `tools/graduation-synthetic/compose.graduation-src-db.yaml` commits `95c87f1b`,`d3d91cda`：獨立 project `graduation-src-synthetic`，獨立 volume、Postgres17、只綁 127.0.0.1:55433。
  - `tools/graduation-synthetic/export_src_holdout_suite.py` commit `dafd1acf`：輸出一個未訓練普通 SRC 和六個 test split 極端案件的 7 份 Excel/真值，不進 train。
  - `tools/graduation-synthetic/verify_similarity_sensitivity.py` commit `259ee10d`：對實際 ASP.NET `POST /api/major-category-price/range` 同條件切換城市、基地面積，唯讀比對 Top8 參考分數與排序，未有敏感差異時標示 INVESTIGATE，**不是模型準確度測試**。
  - `tools/graduation-synthetic/audit_candidate_scope.py` commit `52537246`：鋼骨、模板、土方等候選生成研究資料與 preliminary gate，全部 `formal_red_green=false`，不得自動修改 Scope。
  - `tools/graduation-synthetic/test_src_extended.py` commit `010ca64f`：SRC 新 DB seed split 防洩漏、候選遮罩、7 個 holdout 輸出規格回歸測試。
  - `tools/graduation-synthetic/README.md` commit `bb318dfb`：從 Python 測試到新版獨立 DB/seed/標單與敏感度驗證流程。
- **版本風險**：GitHub `main` 的 `ProjectSimilarityService` 與 Model 尚未具備 `SiteAreaWeight` 計算；正在開發的 `feature/1d-api-integration` 中 `ProjectSimilarityService.cs`、`EstimationSetting.cs`、`ProjectSimilarityTargetDto.cs` 具有 `SiteArea` 實作。上列唯讀測試**必須對實際啟動且含該功能的後端執行**。沒有將 feature 整支複製到 main，以免影響主系統 Migration / API 相容性；目前仍有分支整合待辦。城市 `CityWeight` 在兩分支均已存在，完全相同城市加權，其餘城市得 0，不會自動調價。
- **測試狀態**：已完成 GitHub 實際提交，尚未在使用者 Windows 執行新 Python unit tests、建置修改後 Seed、創建新 SRC DB、匯入新 SRC 訓練案、上傳 SRC/極端標單或跑正式 API；以上皆標記 **NOT RUN**，不得宣稱 PASS。舊 RC/SC 17 tests、210 案 DB 及兩案 E2E 成功仍是之前版本的事實。
- **資料庫與回滾**：本輪沒有任何 DB/Migration 變更或現場資料寫入；新 DB 先用獨立 Docker project/volume 進行，有問題可停止新 SRC 服務而不影響舊 55432 資料；禁止未經同意刪除任何 volume。所有 credentials 僅置使用者環境變數且不可回貼到對話。
- 下一驗證點：使用者本機 scoped restore 最新 `tools/graduation-synthetic`、執行 unittest → `--include-src --include-extremes` 在新 `graduation-src-extreme-v3` 輸出 300 案 → 檢查 manifest `structure_type_counts` 與各 split extremes → 匯出新 SRC train-only JSON 及 7 份 test-only Excel → 新 55433 DB 建置/匯入 → 用 feature ASP.NET 服務驗證城市/基地敏感度與 SRC 正式數量/價格 API → 批次留出測試、決定各候選工項是否應繼續研究。先一組集中完成測試，避免小碎步重複 push。


### 2026-11-21 — SRC/extreme 套件納入 CI 驗證路徑
- 新增 `.github/workflows/graduation-synthetic.yml` commit `ae8e085a` 的 SRC/extreme 離線驗證步驟：產生獨立 120 案含 SRC/極端 train/validation/test 資料 → 產生 SRC-only DB 指向的 train seed JSON → 輸出 SRC+極端七份 test-only 標單與真值 → 產生候選工項 STRICT research audit → 以 `test -s` 檢查關鍵輸出非空。原有 .NET build 與 Python unittest 步驟仍保留。
- 因目前尚未從 GitHub Actions 取得該 commit 對應的 run/step 結果，也未取得使用者 Windows 回測，**CI 工作定義已提交但此輪是否執行 PASS 尚未驗證**；請以下輪實際測試結果為準。此工作流程不會啟動 Docker、不會修改任何 DB，也不會把候選工項正式啟用。


### 2026-11-21 — SRC 大量訓練種子 CLI 輸出限縮
- `tools/graduation-synthetic/prepare_training_seed.py` commit `b3eefde1`：因原本 CLI stdout 會額外印出全部 `boq_rows`（300 案可達 10 萬行），現只輸出摘要 metadata/數量，不把完整資料列灌入終端；JSON 原始 seed 檔仍保存全部 train-only project、BOQ、transaction，內容與 DB 契約未刪減。Windows 尚未實際重跑此變更。
- 整組 SRC/extreme 最新交接 commit 以前後續 `main` 最新為準；任何實測 FAIL 需更新此文件，修正後才執行新 DB 種子匯入。仍禁更動原本 55432 正式 RC/SC 畢專資料。


### 2026-11-21 — 用戶追加「設計造成材料量過高/低、價格過貴/便宜」受控異常案例（已提交，尚待本機/CI測試）
- 用戶要求在已有 RC/SC/SRC 及極端基地、樓層、城市條件之外，**加入可能由不同設計造成的混凝土等材料用量暴增或暴減、價格過高或過低**。確認這是「標單量價異常情境」，不是把所有差異直接當成真實設計缺陷。為避免異常污染歷史正常參考，實作**只對 test split 的 Excel 輸出複本注入倍率**，原 train、validation、history CSV、DB seed 完全不變。
- `tools/graduation-synthetic/export_full_project_excel.py` commits `d16e167a`,`f652aa8a`：新增可選 `anomaly_scenario` / CLI `--anomaly-scenario`，原預設不變。支援 10 個標籤：
  1. `design_concrete_high/low` 混凝土用量 ×2.50/×0.35；
  2. `design_rebar_high/low` 鋼筋用量 ×2.40/×0.40；
  3. `design_steel_high/low` 鋼骨用量 ×2.50/×0.35，仍然非核准 2A quantity 類別；
  4. `structural_price_high/low` 結構體工程全體工項單價 ×3.00/×0.20，數量不變；
  5. `combined_concrete_high_price_high/low_price_low` 混凝土數量 ×2.50/×0.35 且整體結構體單價 ×3.00/×0.20。
- 此 exporter 不改原歷史資料；每筆 truth JSON 保留 `baseline_quantity`、`baseline_unit_price`、`baseline_amount`、`expected_quantity`、`expected_unit_price`、`expected_amount` 與 `injection_label`；同時 `injection.changed_lines` 紀錄各筆原始與注入後值、量價倍率。對注入的行禁止附加與本目的衝突的隨機缺價／缺量測例，所有金額一致化 `amount=quantity*unit_price`。輸出拒絕覆寫，只允許 test split，不含異常方案時仍維持舊行為。
- `tools/graduation-synthetic/export_anomaly_holdout_suite.py` commits `7910e63b`,`37e9c6f7`：從新版 SRC/extreme v3 test-only 建案匯出 **10 個異常變體 XLSX + truth**，也匯出每個實際來源建案的**未注入 baseline XLSX + truth**，寫入 `anomaly_suite_manifest.json`，記載 source project id、結構與相關性。多種變體可來自同一來源建案，**不可充當獨立建案計算統計**。
- `tools/graduation-synthetic/test_src_extended.py` commits `bdc413ac`,`89fc685e`：新增 10 種情境的 XLSX 真實產出、原始 CSV SHA 未變、train split 注入被拒、來源與 target 量價對照、期望金額算式與輸出不覆寫測試。
- `.github/workflows/graduation-synthetic.yml` commit `7aba70d0`：擴充既有 CI 離線套件，產生異常 suite 並檢查 manifest 非空。
- `tools/graduation-synthetic/README.md` commits `56099f4a`,`9558a1ab`：新增 `python tools/graduation-synthetic/export_anomaly_holdout_suite.py --source .\\graduation-src-extreme-v3 --output-dir .\\graduation-anomaly-holdouts`，說明 10 個量價異常類型與成對基準、標籤不等於模型判定，以及真值和正式紅綠燈分離。
- **驗證狀態**：上述檔案已透過 GitHub 工具提交及重新讀取程式（程式碼審核/路徑已確認），但**尚未取得新版 Python unittest、GitHub Actions 及 ASP.NET 端到端的實際 PASS**；目前標記 NOT RUN。須先跑 `python -m unittest discover ...`，再生成 SRC v3 / anomaly holdouts，核對 truth、SC/RC/SRC API quantity/major price 異常與預期方向。不可單憑已知注入倍率宣稱偵測成功。
- 資料版本相容：舊 `graduation-data-v2`、`55432/bidding2a_graduation` 一律保留；新 SRC 專用 `55433/bidding2a_graduation_src` 不需因本輪增補異常 workbook 重跑 seed，只要使用者尚未匯入時沿用最新版產生的原 train-only seed 即可。無 Migration/正式 Supabase/production 調整。後續新工項仍採 **嚴格模式：正式 C# API 留出回測及設計適用性核准後方可開放紅綠燈**。
- **下一驗證點**：先新/舊 Python regression，進入 SRC 合成 300 案 + 七件基本/極端測試標單 + 10 個量價異常變體與 paired baseline，確認 `injection.changed_lines`、原 CSV digest 和 workbook 金額；再到新隔離 DB 執行正式 API，將數量異常（尤其混凝土用量變多）與單價異常拆開評估，並產生 per-source-project 的 paired delta report（不重複計算獨立樣本）。


### 2026-11-21 — 量價異常註記補正：合理設計變動不得自動視為違失
- `tools/graduation-synthetic/export_full_project_excel.py` commit `41c98701`：test-only 注入真值中的 `injection.cause_kind` 明確分為 `DESIGN_VARIATION_POSSIBLY_JUSTIFIED`、`UNIT_PRICE_STRESS_NOT_PROOF_OF_OVERPRICING`、`MIXED_DESIGN_AND_PRICE_STRESS`，並設定 `manual_review_required=true`。建築師或結構設計造成高低材料用量可為合理設計，價高/低也不必然代表不當；正式 2A 紅燈僅供稽核/人工審核，不能將標籤直接視為違規或系統判定應當通過的真值。
- 狀態：已提交程式碼，單元測試、CI 與正式 API 仍待實際驗證；資料庫未更動。


### 2026-11-21 — Windows 21/21 Python 回歸測試 PASS；匯出尚缺來源資料集
- 使用者在 `C:\Users\User\Desktop\BiddingSystem-2A` 完成 `git restore --source=FETCH_HEAD --worktree -- tools/graduation-synthetic`，執行 `python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v`：**Ran 21 tests in 19.480s，OK（21/21 PASS）**。包括 SRC/extreme 分割檢查、10 個標單量價異常注入、來源不覆寫與 test-only 安全守門。輸出中 `test_refuse_overwrite` 的 argparse error 為測試刻意驗證覆寫拒絕，整個 suite 仍 OK，不是程序失敗。
- 隨後執行 `python tools/graduation-synthetic/export_anomaly_holdout_suite.py --source .\\graduation-src-extreme-v3 --output-dir .\\graduation-anomaly-holdouts` **FAIL（輸入前置條件未成立）**：`[Errno 2] No such file or directory: graduation-src-extreme-v3\\manifest.json`。表示此新來源目錄尚未產生（或不在當前路徑），**不是量價注入邏輯的單元測試失敗**。
- 下一可執行步驟：`python tools/graduation-synthetic/generate_full_project_dataset.py --count 300 --seed 20261119 --include-src --include-extremes --output .\\graduation-src-extreme-v3`；檢查 manifest `project_count=300`、結構分布與 `extreme_cases_per_split` 各6，然後重跑 `export_anomaly_holdout_suite.py` 與 `anomaly_suite_manifest.json`。所有輸出拒絕覆寫，已存在時先查而不是刪。
- 仍未執行新 55433 SRC DB 匯入與正式 ASP.NET quantity/price API E2E，不能宣稱新異常案例有檢出準確性。舊 55432 RC/SC 資料保持不動。本輪無新程式碼修改，僅實際測試結果交接。


### 2026-11-21 — SRC/extreme 300 案與 10 種量價異常標單本機產物確認
- 使用者於本機執行 `generate_full_project_dataset.py --count 300 --seed 20261119 --include-src --include-extremes --output .\\graduation-src-extreme-v3` 顯示 `output directory must be empty (refusing overwrite)`；隨後成功**讀取現有** `graduation-src-extreme-v3/manifest.json`，實際 `project_count=300`、`transaction_count=143700`、`boq_line_count=143700`，結構分布 SRC=102、RC=110、SC=88，極端條件 train/test/validation 各6。這表示來源資料集已存在，拒覆寫為安全守門，**本輪不是重新產生**。
- 使用者執行 `export_anomaly_holdout_suite.py` 也收到 `refusing to overwrite output directory`，接著成功**讀取現有** `graduation-anomaly-holdouts/anomaly_suite_manifest.json`：`scenario_count=10`、`baseline_count=3`、`test_only=True`。情境與注入列數：`design_concrete_high` RC 8，`design_concrete_low` SRC 6，`design_rebar_high` RC 4，`design_rebar_low` SRC 9，`design_steel_high` SC 4，`design_steel_low` SRC 7，`structural_price_high` SRC 46，`structural_price_low` RC 30，`combined_concrete_high_price_high` SRC 46，`combined_concrete_low_price_low` RC 30。這是**manifest 已產生且能讀取**的確認，尚未在本輪逐檔 hash/實際 Excel 驗證，亦不是正式 API 偵測 PASS。
- 此次回報沒有新的 Python unittest 失敗。前輪 Windows Python 21/21 PASS 保留，但尚未完成新 SRC 55433 DB train-only seed、匯入、API E2E。已給使用者安全的唯讀路徑檢查與 train-only seed JSON 指令，僅當檔案不存在才產生。舊資料庫與既有資料夾皆不刪除、不重 seed、不連正式 Supabase。
- **下一驗證點**：確認所有 10 個異常 + 3 個基準標單的 xlsx/truth 存在，再確認 `graduation-src-train-seed.json` 只含 train、`target_database=bidding2a_graduation_src`、排除 holdout 數 90；接著新隔離 55433 PostgreSQL 匯入與正式 SRC/量價 API 成對比對。未確認的實測一律標記 NOT RUN。


### 2026-11-21 — 新 SRC train-only Seed 生成及異常 workbook 存在性確認 PASS
- 使用者 Windows PowerShell 在 `C:\Users\User\Desktop\BiddingSystem-2A` 驗證 `graduation-anomaly-holdouts/anomaly_suite_manifest.json` 中 10 個 `scenarios` 與 3 個 `baseline_workbooks` 的全部 Excel／truth 路徑皆可 `Test-Path` 找到，輸出「異常測試與基準檔案完整」。**此為存在性驗證，尚未逐 XLSX 解析或 hash 驗證**。
- 使用者首次成功執行 `python tools/graduation-synthetic/prepare_training_seed.py --source .\\graduation-src-extreme-v3 --target-database bidding2a_graduation_src --output .\\graduation-src-train-seed.json`，工具實際輸出 `data_origin=SYNTHETIC`、`dataset_version=2.0.0`、`split=train`、`target_database=bidding2a_graduation_src`、`source_manifest_sha256=aca3e4274589ad66a7011a9f1163e4fb9ccc9c5d6715a88c4194f179a5e7c3b8`、`train_project_count=210`、`train_transaction_count=101166`、`excluded_holdout_projects=90`。第二次 PowerShell 讀取 JSON 摘要數字一致。
- 本輪 **SRC 新庫尚未啟動、尚未匯入 Seed、尚未進行正式 C# API 估算**。下一檢查點依序 `dotnet build tools/graduation-synthetic/GraduationSeed`、啟動獨立 `127.0.0.1:55433 / bidding2a_graduation_src` PostgreSQL、確認健康且非既有資料，再執行受本機 DB/port/name 白名單保護的 Seed CLI。不可重跑 55432 舊庫，不可使用 `down -v`。
- 新的嚴格模式候選鋼骨／模板／土方仍 **非正式紅綠燈**；數量/價格情境判斷需未修改 baseline 對比與獨立 API 結果，不可把手動注入的倍率當成模型命中率。沒有改動程式碼或 DB schema，本次僅測試交接。


### 2026-11-21 — SRC 新獨立 PostgreSQL Seed 已在 Windows 真正完成 PASS
- 使用者執行 `docker compose -f tools/graduation-synthetic/compose.graduation-src-db.yaml up -d`，回傳獨立 `graduation-src-synthetic` Docker volume/network 建立，`graduation-src-synthetic-graduation-src-postgres-1` 啟動；`docker compose ... ps` 顯示 `127.0.0.1:55433->5432/tcp`、Postgres17 Alpine、`health: starting`（**健康狀態尚未重新確認**）。
- 使用者以環境變數 `GRADUATION_DB_CONNECTION` 指向 `Host=127.0.0.1;Port=55433;Database=bidding2a_graduation_src;Username=graduation` 並執行 `dotnet run --no-build -c Release --project .\\tools\\graduation-synthetic\\GraduationSeed\\GraduationSeed.csproj -- --seed-json .\\graduation-src-train-seed.json`。實際成功回傳：`{"Database":"bidding2a_graduation_src","DataOrigin":"SYNTHETIC","TrainingProjects":210,"MaterialMasters":100,"HistoricalTransactions":101166,"FinalBidRows":101166,"ExcludedHoldoutProjects":90,"TrainingOnly":true}`。
- **本階段資料庫匯入 PASS**，且明確 90 validation/test 專案未植入訓練歷史；新庫已非空，**禁止重跑 seed**、重建或刪除 volume。原 55432 `bidding2a_graduation` 完整保留，沒有任何正式 Supabase 操作。用戶未貼 `dotnet build` 的文字輸出，僅 `dotnet run --no-build` 的可執行結果可證實 Seed 執行成功。
- 下一驗證點：`docker compose ... ps` 重新確認健康、在獨立命令視窗將 `ConnectionStrings__DefaultConnection` 設為新的 SRC DB、確認當前 C# Git 分支確實含 `AnalysisCaseController` 及基地面積相似度，不可直接在未確認 branch 的情況覆蓋主系統。使用獨立 HTTP Port（例如5262）啟動 ASP.NET API → GET readiness → 唯讀城市/基地敏感度 → 完整 SRC baseline + quantity/major price 雙路徑 → 10 組注入標單 pairwise API 測試（互相關聯的衍生案不得充當獨立建案計數）；記錄正式結果而非注入的真值倍率。
- 模型嚴格模式維持鋼筋/混凝土範圍，鋼骨、模板、土方僅研究；正式量價異常是否符合注入預期、模型品質仍 NOT RUN。無本次新程式碼變更、Migration 或工程資料外洩。


### 2026-11-21 — 使用者指出多資料庫造成跨裝置遷移負擔；調整長期架構決策
- 使用者詢問為何 RC/SC 之前的 `55432/bidding2a_graduation` 與新增 SRC `55433/bidding2a_graduation_src` 分開，擔心換裝置麻煩。明確釐清：此分庫**僅為暫時隔離舊有 RC/SC E2E 成果，避免新版種子毀損既有資料**；並非每種結構應使用不同 PostgreSQL 的長期架構。
- **長期方向**：RC、SC、SRC 及歷史標單應在同一套 PostgreSQL 中按 `ProjectMaster.StructureType`、個案/版本/資料表分辨，避免新增結構就增加資料庫。現行新版 `55433` 已含三種結構的 210 train 建案和 101166 交易，可視作目前**整合測試的目標庫**，但尚未完成正式 SRC API E2E，也不代表正式 production 資料庫。原 `55432` 只保留歷史比較/回退，在新版正式驗證及備份策略完成之前不可刪除。
- **不能直接 append 合併新舊 Seed**：舊/新兩套合成資料共用 `SYN-xxxxx` ID，而新生成器變更材料量、結構類型及極端情境，盲目合併會造成跨建案關聯或基準污染。使用者尚未批准實際資料搬遷/刪除；本次不修改任何 DB。
- **換裝置策略**：程式與腳本/Compose 在 GitHub；合成測試資料靠固定 seed+manifest 重建；需要保存分析案件、真實資料或既存 DB 時，必須有加密/限制存取的 `pg_dump`、`pg_restore` 與版本相容的 EF Core Migration/建庫程序。**Git clone 不會攜帶 Docker Volume 或 DB 真實資料**。未來要建立單一權威測試庫的重建指南、完整可攜備份與還原演練，才可標記跨裝置流程 PASS。
- 本次為重要技術決策與架構釐清，僅同步更新交接；並未完成 DB 合併、搬遷、Migration 或跨裝置測試。


### 2026-11-21 — SRC 整合庫 API Readiness 與城市/基地敏感度 Windows 實測 PASS
- 使用者目前 C# Git branch `feature/1d-api-integration`。新 PowerShell 視窗呼叫 `docker compose -f tools/graduation-synthetic/compose.graduation-src-db.yaml ps` 顯示 `GRADUATION_SRC_DB_PASSWORD` 環境變數缺值而 Compose 插值失敗；**不是 PostgreSQL 啟動或 API 失敗證據**（環境變數只存在先前 PowerShell 工作階段，已匯入且 API 可用）；不要重新執行 seed、刪資料庫或重建容器。
- 使用者在 `http://127.0.0.1:5262` 成功讀取 `GET /api/analysis-cases/policy`、`GET /api/detection-category/readiness`、`GET /api/major-category-price/readiness`：數量偵錯 `categoryCount=2`,`readyCount=2`, 鋼筋 `historicalProjectCount=148`/`historicalTransactionCount=958`、混凝土 `historicalProjectCount=193`/`historicalTransactionCount=1215`，均為 `ReadyForEstimation`、最低樣本數 5。價格估算 `eligibleMetadataProjectCount=210`,`availableProjectCount=210`,`missingProjectCount=0`,`ReadyForEstimation`。
- 使用者實際執行 `verify_similarity_sensitivity.py --source .\\graduation-src-extreme-v3 --api http://127.0.0.1:5262 --output .\\graduation-src-city-site-audit.json`，回傳 `{"project_id":"SYN-00002","city_scores_changed":true,"site_area_scores_changed":true,"status":"PASS"}`。**僅證明相同 SRC 測試案改變城市/基地面積會使 API 參考案分數/排名不同**；尚未證明估算數量/價格的誤差、召回率或紅綠燈性能。
- 下一階段先取得一個 test-only SRC baseline 的真實 `POST /api/analysis-cases/from-upload`（multipart，帶全部工項表+建案 metadata）結果，再依 `analysisCaseId`、`analysisBidVersionId` 走 `quantity-analysis` 與 `major-price-analysis`，核對 1) 成功解析且不寫歷史 2) 鋼筋混凝土數量與 truth 3) 價格含單價 4) 有正常參考區間。基準案 PASS 之後才批次跑 10 個相互關聯的異常標單與 paired delta 回測。
- 本次為真實 Windows API 執行成果及環境變數辨析，沒有程式碼或 DB Migration 修改；正式 SRC 上傳/量價偵測仍 NOT RUN。


### 2026-11-21 — SRC baseline E2E Windows PowerShell HttpClient 缺程序集導致未上傳（失敗已定位）
- 使用者以 `feature/1d-api-integration` 在 `http://127.0.0.1:5262` 嘗試上傳 `SYN-00030` SRC 基準標單，truth 預期 `446` 筆。PowerShell 在 `[System.Net.Http.HttpClient]::new()`、`MultipartFormDataContent`、`StringContent`、`ByteArrayContent` 回報 `TypeNotFound`，致使 `$client`/`$form` 均為 null、multipart **根本未送出**；後續 `analysisCaseId`/`analysisBidVersionId` 空白，`quantity-analysis` 和 `major-price-analysis` 均回 404。此為客戶端前置問題，不代表 SRC parse 或模型演算法 FAIL；`ExpectedItems=446` 僅為 truth 預期值，不是 API 已解析數量。
- 修復驗證方式：Windows PowerShell 先明確執行 `Add-Type -AssemblyName System.Net.Http`，重新在同一視窗建立新的 HttpClient/multipart（不要沿用 null 變數），逐步檢查 HTTP 成功、JSON 有正整數 ID、`itemCount` 與 truth 比對，只有上傳成功才執行兩種分析；以 try/finally 釋放連線與 form，避免把空白 ID 誤判為可用。
- 無正式 DB/history seed 修改、Migration 或刪除；僅記錄使用者實測失敗與下一個正確檢查點。SRC baseline E2E 仍 NOT RUN（請待成功上傳後更新實際結果）。


### 2026-11-21 — SRC 第一份正式 baseline Excel 446/446 通過；基準已有鋼筋及價格紅燈；新增 13 件成對 API 批次工具
- 使用者上傳本機完整 PowerShell 回報（`貼上的文字 (1)(4).txt`），`feature/1d-api-integration` 上 `http://127.0.0.1:5262`，先以 `Add-Type -AssemblyName System.Net.Http` 修正 Windows PowerShell 5.1 缺少 HTTP 型別後，`SYN-00030` **SRC 未注入基準標單**成功 `POST /api/analysis-cases/from-upload`：`analysisCaseId=1`, `analysisBidVersionId=1`, `itemCount=446`，與 truth 446 完全一致（解析筆數 PASS）。`quantity-analysis` 成功建立 `analysisRunId=1`；`major-price-analysis` 成功建立 `analysisRunId=2`（API 完整流程 PASS）。
- 數量結果：totalGroupCount=2、analyzedGroupCount=2、insufficientDataCount=0、skippedGroupCount=0；**混凝土** observed=4237.490 m³，區間 3738.14～4938.99，Green/Normal，參考8案、有效樣本數7.11；**鋼筋** observed=448230.732 kg，區間500496.85～596353.22，Red/Low，參考8案、有效樣本數6.94。這個 **Red 出現在未經注入的 baseline**，不得當成特意注入異常的命中。
- 價格結果：結構體 observedAmount=98,123,625.84，區間104,691,527.43～150,234,001.55，observedPricePerPing=20,630.34，區間22,011.23～31,586.47，Red/Low，參考8案、有效樣本數7.37。**未注入基準本身即價格紅燈**，可能來自合成生成器自然差異/原有5.5% group_anomaly、歷史同結構相似性/樣本分布/估算方法等；不能在未核算來源前斷定「錯誤」或「造假」，也不能用新注入紅燈數字直接稱精準度 PASS。
- GitHub `main` 的 `tools/graduation-synthetic/generate_full_project_dataset.py` 每一群工項 `group_anomaly = project_rng.random() < .055`，遇到時會以 `.45` 或 `1.8` 乘量，證明合成基準「未額外注入」**不等於無任何變異/刻意異常**；三個來源基準不能作為模型誤報率的無污染獨立真值。必須進一步整理層級標籤、用更多正常 holdout 做正式回測。
- 新增 `tools/graduation-synthetic/audit_paired_anomaly_api.py` commit `2ace863c`：先以 test-only + XLSX SHA 驗證13件 (3 base + 10 variants)，預設 dry-run 無 HTTP/DB 寫入，僅 `--execute` 對 local 5262 逐件呼叫上傳、數量分析、價格分析；readiness 檢查、非本機地址拒絕、回傳 IDs+解析筆數守門、失敗保留 partial；輸出 JSON `results` 及同來源案 `paired_deltas`，不動歷史交易/Scope/DB Schema。此批次執行**會建立 AnalysisCase/AnalysisRun**（target pipeline），不是純唯讀。
- 新增 `tools/graduation-synthetic/test_paired_anomaly_api.py` commit `a9a68d01`：純離線測試基準已 Red 仍可正確計算注入前後 delta、只摘要核准類別、不誤納鋼骨為正式 category。 `tools/graduation-synthetic/README.md` commit `1975db2d`：記錄 Windows dry-run/execute/成對報告查看方式。
- **新增腳本/tests 尚未執行 Windows unittest 或正式 13 件 API 批次，NOT RUN**。不修改後端/前端/DB/Migration，不重跑 train seed，不清除 volume。下一驗證點：檢查 git scoped 檔案無本機未提交更動 → 更新工具腳本 → unittest → dry-run13件 SHA / test-only → execute API → 比對實際觀測值變化、燈號變化、原始基準已紅的混淆情形，決定是否要重修合成資料的 clean-baseline 定義。正式鋼骨/模板/土方候選仍禁止直接紅綠燈。


### 2026-11-21 — 新成對 API 測試工具在 Windows 未取得：Git fetch origin/main ref 競態；21 舊測試 PASS
- 使用者在 `feature/1d-api-integration` 執行 `git fetch origin main`，遠端物件下載完成但最後出現 `error: fetching ref refs/remotes/origin/main failed: incorrect old value provided`。此為遠端追蹤 ref 更新衝突（可能同時有另一 Git 程序更新；原因尚未證實），**不能假設 FETCH_HEAD 指向最新 commit**。
- 其後 `git restore --source=FETCH_HEAD --worktree -- tools/graduation-synthetic/audit_paired_anomaly_api.py tools/graduation-synthetic/test_paired_anomaly_api.py` 均回 `pathspec ... did not match any file(s) known to git`；本機未取得新檔。此次 `python -m unittest ...` 仍是 **21 tests OK**，為舊測試，**沒有**跑到新 `test_paired_anomaly_api.py`。執行新的 dry-run、`--execute` 都回 `No such file or directory`，故尚未建立 13 筆新分析案件；報告 JSON 不存在屬連帶結果。
- 重新以 GitHub connector 驗證遠端 `main` 確實含 `audit_paired_anomaly_api.py`、`test_paired_anomaly_api.py`。下一修復採 **`git fetch --no-tags --refmap= origin main`**（空 refmap 避免依 config 同步更新衝突的 `origin/main`，只取得 FETCH_HEAD），然後明確檢查 `git cat-file -e "FETCH_HEAD:tools/..."`（兩檔都存在）才 `git restore --source=FETCH_HEAD --worktree -- <兩個檔案>`。不要使用 `reset --hard`、`clean -fd`、強制更新 `origin/main`、刪資料庫或重 seed。
- 下一驗證點：兩個腳本在 Windows `Test-Path` 成功 → unittest 預期新增 2 測試（共 23）→ dry-run 13 SHA/test-only 驗證 → 用既有 localhost:5262 + 55433 API 進行成對分析。若仍報 fetch ref 競態，先輸出 `git remote -v`、`git rev-parse FETCH_HEAD`、`git status -sb` 查核再採更精確修復，不覆蓋 feature 工作樹。
- 此輪僅因真實使用者回報修訂交接；未修改應用程式、資料庫或 Migration。


### 2026-11-21 — Git refmap 修復後，成對 API 稽核腳本 23/23 單元測試與 13/13 dry-run PASS
- 使用者於 Windows `feature/1d-api-integration` 執行 `git fetch --no-tags --refmap= origin main`，成功只下載 FETCH_HEAD，避免先前 `origin/main` 遠端追蹤參照競態。由 FETCH_HEAD 執行 `git cat-file -e` 與 `git restore --source=FETCH_HEAD --worktree -- tools/graduation-synthetic/audit_paired_anomaly_api.py tools/graduation-synthetic/test_paired_anomaly_api.py`，`Test-Path` 兩檔均 `True`。使用者回報 status scoped 沒有既有未提交修改。
- `python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v` **Ran 23 tests in 19.459s，OK，23/23 PASS**；新增 `test_paired_delta_keeps_same_project_and_existing_baseline_red` 和 `test_summary_tracks_only_approved_quantity_categories` 均 OK。其間 `test_refuse_overwrite` 觸發 `argparse ... output directory must be empty` 是刻意的安全測試，整體 OK。
- `python tools/graduation-synthetic/audit_paired_anomaly_api.py --suite .\\graduation-anomaly-holdouts --api http://127.0.0.1:5262 --output .\\graduation-src-paired-api-report.json` 未加 `--execute` 回傳 `{"status":"DRY_RUN","verifiedXlsxAndTruth":13,"api":"http://127.0.0.1:5262","next":"run again with --execute to create 13 analysis cases"}`。**13份標單/test-only真值/XLSX SHA 存在及一致性檢查 PASS**，此階段沒有 HTTP 上傳/DB 寫入。注意 DRY_RUN 也沒有驗證 HTTP API 實際仍連接指定 55433 DB。
- 下一階段在明確確認 `5262` 連接本機新 `55433/bidding2a_graduation_src` 後，執行相同腳本加 `--execute`；此步將建 13 個 AnalysisCase 與最多 26 個 AnalysisRun（target pipeline），不能重跑或在正式庫執行。完成後從 `graduation-src-paired-api-report.json` 讀 paired_deltas，區分 baseline 原有 Red、注入後 status 變化，避免錯算為獨立樣本或準確率；中途錯誤保留 `.partial.json` 做復原。嚴格模式鋼骨仍不納入正式紅綠燈。
- 無程式碼 / Migration / DB schema 更動；本次僅更新實際測試結果交接。


### 2026-11-21 — 13/13 heldout workbook 實際 ASP.NET API 批次 E2E 完成，26/26 分析成功；尚非準確率 PASS
- 使用者在 Windows `feature/1d-api-integration` 呼叫 `audit_paired_anomaly_api.py --output .\\graduation-src-paired-api-report.json --execute`，API 為預設 `http://127.0.0.1:5262`（指向之前已驗證的整合測試資料庫）。真正回傳 `{"status":"API_COMPLETED_NOT_ACCURACY_PASS","baselines":3,"variants":10,"report":"graduation-src-paired-api-report.json"}`。13件依序通過 `SYN-00029` RC baseline 409、`SYN-00030` SRC baseline 446、`SYN-00026` SC baseline 368，及 10個不同量價變體；每案都產生有 ID 的 Quantity/Price AnalysisRun（共26次，run IDs 3～28），上傳明細數均與對應基準一致。這是**實際 API 完整流程 PASS**，不是量價模型準確率 PASS。另先前 SRC `SYN-00030` 已獨立上傳過 case1、run1/2，勿把衍生案視為獨立觀測或無條件重跑匯入腳本。
- 使用者從 `paired_deltas` 摘要貼出10案的 `priceObservedDelta` 與價格燈號：`design_concrete_high` RC +19,936,369.06 Green→Green；`design_concrete_low` SRC -6,451,452.19 Red→Red；`design_rebar_high` RC +64,169,368.15 Green→Red；`design_rebar_low` SRC -24,119,919.24 Red→Red；`design_steel_high` SC +14,394,046.96 Red→Green；`design_steel_low` SRC -10,915,153.98 Red→Red；`structural_price_high` SRC +197,265,261.17 Red→Red；`structural_price_low` RC -72,923,249.10 Green→Red；`combined_concrete_high_price_high` SRC +241,929,179.40 Red→Red；`combined_concrete_low_price_low` RC -74,651,069.54 Green→Red。
- **解讀限制**：上述是結構體**總價**燈號，不是量異常燈號；數量修改必然影響金額，但不能據此判定是單價異常。原始 SRC baseline 的鋼筋數量/結構總價 Red 已在上一輪確認；基準本身可能有自然/注入前生成器變異。Red→Red 情境無法單從 TrafficLight 判斷是否由 Low 跨越到 High；Red→Green 也可能是原本偏低的金額進入區間。不能將上述數列算為召回率、誤報率或準確度，不得使鋼骨正式 quantity red/green 解禁。
- 下個驗證點：**不再重跑 `--execute`**，利用現有 `graduation-src-paired-api-report.json` 比對每案同來源 baseline 與 variant 的**鋼筋/混凝土 observedQuantity、lower/upperQuantity、analysisStatus、trafficLight**及價格 **observedAmount、lower/upperAmount、analysisStatus**，確認 high/low 方向與經驗合理性，列出既有 baseline Red 與真正跨燈情況；若要正式評估誤報/漏報率，另需更大且獨立、確定正常的 holdout 標單及設計/單位標籤檢查。
- 本次沒有修改應用/資料庫 schema 或 migration，僅記錄 E2E 真實結果；最終資料庫維持單一 RC/SC/SRC 方案，原 55432 比對用 DB 仍不得刪除。


### 2026-11-21 — 13 案量價成對回測完成狀態方向診斷（真實 Windows API）
- 使用者從 `graduation-src-paired-api-report.json` 完整提供 13 案**正式數量**與**結構體總價**的 `observed/lower/upper/analysisStatus/trafficLight`，此輪比上輪僅燈號摘要多了 Low/Normal/High 方向。三來源 baseline：RC `SYN-00029` 混凝土 3885.108（3463.0～6146.12）Normal/Green；鋼筋496658.648（567635.47～1055828.46）Low/Red；結構總價91153245.71（69512978.87～148060696.08）Normal/Green。SRC `SYN-00030` 混凝土4237.49（3738.14～4938.99）Normal/Green；鋼筋448230.732（500496.85～596353.22）Low/Red；總價98123625.84（104691527.43～150234001.55）Low/Red。SC `SYN-00026` 混凝土1382.831（1183.63～1628.52）Normal/Green；總價14892313.82（27552456.71～39099327.08）Low/Red；SC 無正式鋼筋量項、鋼骨未核准數量紅綠燈。
- 數量變化與合理區間：RC `design_concrete_high` 混凝土3885.108→9712.773，Normal→High；SRC `design_concrete_low`4237.49→1483.122，Normal→Low；RC `design_rebar_high`496658.648→1191980.756，Low→High；SRC `design_rebar_low`448230.732→179292.293，Low→Low（原本已低，不能當新跨燈命中）；SRC `combined_concrete_high_price_high` 混凝土4237.49→10593.727，Normal→High；RC `combined_concrete_low_price_low`3885.108→1359.788，Normal→Low。僅改單價時，鋼筋/混凝土數量與燈號維持一致；鋼骨 high/low 未產生正式鋼骨數量偵測類別（依嚴格模式）。
- 結構總價方向：`design_concrete_high` RC 91,153,245.71→111,089,614.77 Normal→Normal；`design_concrete_low` SRC 98,123,625.84→91,672,173.65 Low→Low；`design_rebar_high` RC 91,153,245.71→155,322,613.86 Normal→High；`design_rebar_low` SRC 98,123,625.84→74,003,706.60 Low→Low；`design_steel_high` SC 14,892,313.82→29,286,360.78 Low→Normal；`design_steel_low` SRC 98,123,625.84→87,208,471.86 Low→Low；`structural_price_high` SRC 98,123,625.84→295,388,887.01 Low→High；`structural_price_low` RC 91,153,245.71→18,229,996.61 Normal→Low；`combined_concrete_high_price_high` SRC 98,123,625.84→340,052,805.24 Low→High；`combined_concrete_low_price_low` RC 91,153,245.71→16,502,176.17 Normal→Low。所有同來源案對應上下界不變，觀察到的方向符合注入倍率。**不能把用量增加造成總金額升高說成單價過高**，也不能將 Low→Low 或原本 Red→Green 誤報成異常新增命中。
- 判讀：正式 API 流程與注入變化方向驗證 PASS；沒有統計上足夠的獨立基準正常樣本，RC/SRC 的鋼筋與 SRC/SC 的總價 baseline 已紅，不足以報告 precision/recall/false-positive rate 或實際工程性能。生成器已知有 `group_anomaly` 5.5% 情境及其他變異，未修改的 baseline ≠ 嚴格正常標籤。下一研究工作應先建立清潔/明確標記的獨立 holdout，按結構型別分層、分別分析量與價格及工程設計影響，不要現在就提高門檻或擴大鋼骨紅綠燈。
- 沒有程式碼、DB Schema、Migration 或 Seed 更動；此為使用者 Windows 實測的分析交接。


### 2026-11-21 — 2A 正式轉入專案收斂/驗收階段（scope freeze）
- 使用者明確決定「慢慢收斂專案」，不再優先增加任意新功能或新資料庫。已在 `main` 新增 `docs/PROJECT_CLOSURE_PLAN.md`，commit `3e46177c579e75f9a7d5d4e5cf553adea0a88793`；內容固定核心範圍（RC/SC/SRC 單庫、鋼筋/混凝土數量、結構體大項價格、標單上傳/分析紀錄）、現有 Windows 測試證據、P0 模型有效性/feature-main 整合門檻、P1 備份還原/部署交接，以及風險和禁止重跑/刪除事項。
- 目前已驗證：Windows Python unittest 23/23；城市/基地面積相似度敏感度；獨立 SRC DB train-only 210 案/101166交易；13份 API Excel/26分析成功；受控量價高低方向大體符合注入邏輯。但 3 baseline 中鋼筋或大項價格原已 Red，故正常誤報率、實際準確性、外部有效性**尚無足夠證據**。不拿 10 個衍生情境當 10 個獨立建案。基準乾淨與可追溯標籤是下一個最先處理的證據缺口。
- `main` / `feature/1d-api-integration` 差異尚未整合，Vue UI 全流程、build/CI、跨裝置 DB 恢復等仍需驗證。保留既有 `55432` 和 `55433`；不重 seed、不 `down -v`、不修改正式 Supabase。嚴格模式下未核准鋼骨/模板/土方仍不上線。
- 此次僅新增驗收/收斂文件與同步交接；**未修改應用/資料庫/模型，未執行新的 Python/.NET/E2E 測試**。下一執行點：先建可靠正常 holdout 標籤及明確異常真值，再依現有不變報告檢驗誤報/漏報；不要再重做已 PASS 的 13 案 API 批次。


### 2026-11-21 — 收斂 P0：已實作不破壞既有資料的 test holdout 來源倍率稽核（待 Windows 驗證）
- 使用者要求直接繼續專案收斂。檢視 `main` `generate_full_project_dataset.py` 發現**已有逐交易 synthetic_label**：生成器對每個工項群組以約5.5%機率將數量乘 0.45 或 1.8，同群組產生的歷史交易列註記 `injected_anomaly`，其餘為 `baseline`；`project_boq_rows.csv` 可以由 `synthetic_transaction_id` 與歷史列連接。這提供可追溯的「有無生成器刻意倍率」證據，不必重建 300 筆建案或重 seed；**但它不是獨立工程設計合理性真值**。
- 新增 `tools/graduation-synthetic/audit_holdout_provenance.py` commit `62a7415d`：read-only SHA256、筆數、交易/BOQ 映射與 split 驗證；按 RC/SC/SRC 及 concrete/rebar/structural_price 彙整 test-only 來源筆數、群組倍率列數、各來源建案可用 scope；可選同時讀取現有 `graduation-src-paired-api-report.json` 的 3 基準 status，映射其群組倍率證據。不適用類別（如 SC rebar）不硬算；`engineeringNormalCertified=false`、`readyForFalsePositiveRate=false`，不能把沒有 group shock 當正常樣本或把未注入基準 Red 當正式 false positive。
- 新增 `tools/graduation-synthetic/test_holdout_provenance.py` commit `f67a4548`：離線 mock CSV 測試 scope/shock/non-normal 声明、hash 篡改拒絕、baseline Red 不推導誤報，預期單元測試從 23 增加至 26。新增 README 使用方法 commit `7d03bb3c`，更新 `docs/PROJECT_CLOSURE_PLAN.md` commit `689ffbe1`。
- **未執行**使用者 Windows `python -m unittest`（26預期）、未讀取當地來源產生 provenance report、未新增 API/DB/Migration/模型參數或更動歷史資料。下一驗證點：`git fetch --no-tags --refmap= origin main` + 只還原新增兩工具（先確認未提交同名檔案） → unittest 26/26 → 只讀 `audit_holdout_provenance.py --source .\\graduation-src-extreme-v3 --paired-report .\\graduation-src-paired-api-report.json --output .\\graduation-src-holdout-provenance.json`；以實際輸出確認 contamination 分布，再規劃合成乾淨驗證集或業界工程設計標籤。
- 收斂期間不再重做 13 件 `--execute` 或清空 `55433/55432`，亦不擴大鋼骨正式紅綠燈。舊 `main`/feature API 差異待 P0 下一項整合。


### 2026-11-21 — P0 正式 Windows Holdout Provenance 稽核結果：26/26 PASS、45 Test、3 Baseline
- 使用者在 `feature/1d-api-integration` 成功自 GitHub `main` 取得 `audit_holdout_provenance.py`、`test_holdout_provenance.py`。在 Windows `python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v`：**Ran 26 tests in 19.041s, OK**，包含 3 個新增正常標籤/篡改保護測試全部 PASS。刻意的 `test_refuse_overwrite` 測試列印錯誤訊息但 unittest 狀態仍 OK。
- 實際執行 `audit_holdout_provenance.py --source .\\graduation-src-extreme-v3 --paired-report .\\graduation-src-paired-api-report.json --output .\\graduation-src-holdout-provenance.json` 回傳 `{"status":"PROVENANCE_AUDITED_NOT_ACCURACY","testProjectCount":45,"pairedBaselines":3,"readyForFalsePositiveRate":false}`。只讀 CSV SHA 與 label，不寫 DB、不呼叫正式 API。
- Test RC18（非 extreme16）：混凝土 18 無 shock／0有、鋼筋 17／1、結構大項15／3。SC17（非 extreme15）：混凝土15／2、鋼筋不適用、結構大項11／6。SRC10（非 extreme8）：混凝土10／0、鋼筋10／0、結構大項7／3。這些是**生成器記錄倍率變化篩檢**，不是正常值保證，也不是模型準確率。
- 3 Baseline 交叉：RC `SYN-00029` 混凝土 Normal/0、鋼筋 Low/0、結構總價 Normal/0；SRC `SYN-00030` 混凝土 Normal/0、鋼筋 Low/0、結構總價 Low/0；SC `SYN-00026` 混凝土 Normal/0、結構總價 Low/**4 筆原始生成器 shock**。因此 RC/SRC 的基準紅燈不是已記錄的 group shock 直接引起；SC shock 可能與總價有關但未驗證因果。均 `engineeringNormalCertified=false`，不可用來宣稱誤報率。
- 已更新 `docs/PROJECT_CLOSURE_PLAN.md` commit `de881d5d3e4c9b5e33d073886f69ea24fb8de8c0`。下一點：對 3 baseline Low 根據正式 API 的對照組成與相似建案資訊做只讀離線分析，確認是否為合成結構分布/材料 scope/區間邊界之問題，再決定如何建立經審定正常測試真值。不要重跑13次 `--execute` 或重 seed、改模型門檻；沒有程式碼/資料庫/Migration 變更。


### 2026-11-21 — P0 第二階段：3 baseline 已保存 AnalysisRun 的唯讀參考組診斷工具（待 Windows 驗證）
- 使用者表示「可以繼續」，在原 26/26 Python 單元測試、45 test provenance 已 PASS 的基礎上，開始對三個 baseline 原有 Low 做診斷，不重跑已完成的13案、26次分析。
- 已從 GitHub `main` 和 `feature/1d-api-integration` 查核最新交接/README、`AnalysisCaseController.cs`、`AnalysisCaseService.cs`、`ProjectSimilarityService.cs`；feature 路由確實存在 `GET /api/analysis-cases/{analysisCaseId}/runs/{analysisRunId}`，回傳已保存的 `AnalysisRun.ResultJson`。本次只讀此路由，禁止 POST 和改資料庫。
- 已在 `main` 新增 `tools/graduation-synthetic/diagnose_baseline_low.py` commit `c5d572f1`，查 `graduation-src-paired-api-report.json` 的 3 個 baseline run IDs，與 `graduation-src-holdout-provenance.json` 交叉驗證，按 concrete/rebar/structural_price 計算 observed 對上下界偏離比例、參考建案數/結構/分數/年距/權重及來源群組 shock。從 `graduation-src-extreme-v3/projects.csv` 的 SHA 驗證來源專案結構。任何跨結構參考僅標記為待查，不直接宣稱 bug；任何「無 shock」不算工程正常真值或可計誤報率。
- 新增 `tools/graduation-synthetic/test_diagnose_baseline_low.py` commit `459a70d7`，4 個純離線測試涵蓋下界/上界距離、跨結構參考標記及非法範圍拒絕；README 新段落 commit `a6a00b3a`、`docs/PROJECT_CLOSURE_PLAN.md` commit `38b3078c`。
- **未執行**使用者 Windows 新 unittest（預期 30 項）、GET 保存分析紀錄或輸出 JSON；未修改 ASP.NET/Vue/DB/EF Migration/生成器或估算參數。下一驗證點：安全 fetch 新兩工具到當前 feature 分支 → Windows `python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v` 30/30 → 執行 `diagnose_baseline_low.py --api http://127.0.0.1:5262 --source .\\graduation-src-extreme-v3 --paired-report .\\graduation-src-paired-api-report.json --provenance .\\graduation-src-holdout-provenance.json --output .\\graduation-src-baseline-diagnosis.json` → 使用實際數據決定是否需要模型/相似度修正。不要重 seed、不要刪 55432/55433、不要再跑13件 --execute。


### 2026-11-21 — 基準 Low 唯讀診斷 30/30 PASS；開始 main/feature 分支整合風險稽核
- 使用者 Windows `git fetch --no-tags --refmap= origin main` 成功，`git restore` 取得 `diagnose_baseline_low.py` 與對應 test；`python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v` **Ran 30 tests in 19.065s, OK**（含最新4項 PASS）。
- `python tools/graduation-synthetic/diagnose_baseline_low.py --api http://127.0.0.1:5262 --source .\\graduation-src-extreme-v3 --paired-report .\\graduation-src-paired-api-report.json --provenance .\\graduation-src-holdout-provenance.json --output .\\graduation-src-baseline-diagnosis.json` 回傳 `READ_ONLY_DIAGNOSTIC_NOT_ACCURACY`、`baselines=3`、`createdRuns=0`，代表讀取既有 GET 成功而無新分析紀錄。
- 診斷結果：RC SYN-00029 鋼筋 Low 距下限 12.504%、generatorShockedLines=0；SRC SYN-00030 鋼筋 Low 10.443%/0，結構體總價 Low 6.274%/0；SC SYN-00026 結構體總價 Low 45.949%/4。其餘混凝土均 Normal。輸出 CrossStructureReferences 空白，不代表已驗證所有參考案 lineage（需查 unresolvedReferenceIds）。沒有無異常工程真值，不能直接算誤報率或為消紅燈調模型。
- GitHub 正式比較 `main...feature/1d-api-integration`：`status=diverged`、feature ahead=619/behind=167、171 file diff；反方向 main ahead=167/behind=619、41 file diff。共同 merge base `b18e99dacb44476a60dd13101695e643c52ecc38`。Feature 有目前運行且經 E2E 的 ASP.NET API/Vue 案件 UI/DB SQL；main 有最新 synthetic 工具與 `docs/AI_HANDOFF.md`、收斂計畫；兩側 README 均不同。不能直接大合併或覆蓋已驗證 feature 工作樹。
- 已新增 `docs/BRANCH_INTEGRATION_AUDIT_2026-11-21.md` commit `52ddbc3c`，逐群組記錄差異/整合風險/阻擋條件/驗證計畫。**這次沒有真的合併、沒有 PR、沒有修改 ASP.NET/Vue 或 DB/EF Migration，沒有執行 build/部署**；下一個驗證點是在本機現用 feature branch 取得 `git status -sb`、`git rev-parse HEAD`、兩側 head，於獨立整合分支逐步解衝突，先跑 dotnet/npm/Python，保留 55432/55433 現有資料與已通過報告。


### 2026-11-21 — 本機 feature HEAD/未提交工作檢查，遠端 13 commits 差異已由 GitHub 驗證（尚未合併）
- 使用者 Windows `git status -sb`：本機分支 `feature/1d-api-integration`，`HEAD=97f7cfdcd04cd6d3b2eb489bf3512ed24323535f`，落後 `origin/feature/1d-api-integration` 13 commits，且 tracked 檔案 `compose.fault-test.yaml`、`frontend/src/components/WorkbookSheetPicker.vue` 有未提交修改；未追蹤包括 `compose.fault-test.local-backup.yaml`、`tools/`、`tests/fault-fixture/`、多個 `graduation-*` CSV/Excel/報告、`schema-review.sql`。不得隨意 pull、clean、hard reset、stash -u 或 checkout 覆蓋。
- GitHub connector 對 `97f7cfd...feature/1d-api-integration` 比較**確定遠端較本機多 13 commits，0 behind，共 12 個差異檔案**：`frontend/src/components/WorkbookSheetPicker.vue`（與本機未提交變更直接重疊，最高風險）、`frontend/src/views/AnalysisCaseDetailView.vue`、`崴正/Services/ProjectSimilarityService.cs`、`tools/graduation-synthetic/SimilarityContract/Program.cs`、`.../SimilarityContract.csproj` 及 7 個 docs/交接資料。沒有發現遠端 13 commits 更動 `compose.fault-test.yaml`，但本機修改來源仍待確認。
- `tools/` 整個目錄未追蹤可能含重要 README/tests/scripts，後續與遠端同路徑工具衝突風險不能忽視；測試產物不得直接 git add、push 或公開。下一步只讀 `git diff -- compose.fault-test.yaml frontend/src/components/WorkbookSheetPicker.vue` 與 `git ls-files --others --exclude-standard tools/`，再 `git fetch --no-tags --refmap= origin feature/1d-api-integration` + `git log --oneline HEAD..FETCH_HEAD` + `git diff --name-status HEAD..FETCH_HEAD`，確認本機與遠端同名程式衝突；先備份兩個 tracked 變更與未追蹤測試資料、獨立 integration worktree 才能安全整合。此次**未合併、未修改/刪除本機資料、未執行 build**。


### 2026-11-21 — 收斂版本整合：本機 WorkbookSheetPicker 修改疑似不完整；SRC DB/新參考組政策列為 P0
- 使用者提供完整 Windows 本機 diff/log：`compose.fault-test.yaml` 本地改動加入 `tests/fault-fixture/bidding2a-fault-schema.sql` 的唯讀 initdb mount、api_access bridge network；應先保留和獨立驗證隔離安全性，不能覆蓋。 `frontend/src/components/WorkbookSheetPicker.vue` 有新增未辨識工作表選取功能，但 diff 同時插入未完成的 `<button type="button"...>` 與 `<span...`，疑似模板語法缺陷；**沒有跑 npm build，不能當成語法確定 FAIL**。遠端 feature 已有 `7e27271` 相關完整修正，不應直接 pull 覆蓋本機。
- `git ls-files --others --exclude-standard tools/` 共有 30 餘個不追蹤 synthetic tool scripts、GraduateSeed、測試等；大量 `graduation-*` 檔、`tests/fault-fixture/` 與 `schema-review.sql` 均在本機未追蹤；禁止 `git clean -fd`、`git reset --hard`、`git add .`、無選擇性 stash -u 或原地強制更新。
- `git fetch --no-tags --refmap= origin feature/1d-api-integration` 成功；`git log HEAD..FETCH_HEAD` 驗證 13 commits，遠端頭 `86c068b`；最後 `86c068b fix(2a): prevent SRC similarity from using RC/SC historical cohorts`，以及 `8263675` 相似度 C# 測試、`b355b28` SimilarityContract 測試工具、`7e27271` 手動選取0筆工作表與其他UI/文件修正。遠端差異共12個檔案；與本機唯一直接 tracked overlap 是 `WorkbookSheetPicker.vue`。
- **SRC 問題必須區分**：(A) 55433 `bidding2a_graduation_src` 已有整合 test train-only 210 案/101166歷史交易且SRC E2E 已通過，但這是**合成測試資料庫，不等於正式 Supabase 已有 SRC approved 歷史資料**；(B) 本機老 `97f7cfd` 尚無最新 `86c068b` 僅 SRC cohort 相似度修正，因此先前13件 API E2E 的結果**不能當作新 SRC 嚴格參考選取政策已通過**。若正式 DB SRC 歷史不足，須顯示不足而非借RC/SC給紅燈。
- 新增 `tools/graduation-synthetic/check_src_db_readonly.sql` commit `bd077327`，只查隔離 55433 project_master 各結構/核准/有效面積、historical_transaction 各結構建案/交易列數/未連標單列、SRC approved count，`BEGIN TRANSACTION READ ONLY`；未執行 Windows SQL。新增 `docs/SRC_DB_AND_BRANCH_INTEGRATION_2026-11-21.md` commit `70624dd2`，提供 safe worktree 與 read-only SQL 路徑；無 model/EF/DB 變更。
- 下一驗證點：確保新 `../BiddingSystem-2A-integration` 路徑及 `integration/src-closure` branch 未存在，重新 fetch 遠端 feature → `git worktree add -b integration/src-closure ../BiddingSystem-2A-integration FETCH_HEAD`，在新 worktree 先建置 `dotnet build`、`npm ci && npm run build`、SimilarityContract；在原 worktree 使用 fetch main 的唯讀 SQL 對 55433 採樣。**新工作樹/DB 均尚未動工**，待使用者實際 Windows 日誌；保留55432/55433 volumes、所有報告，不重 seed、不再用 --execute 重跑13案。不能直接合併 main 或宣稱已修完 SRC DB。


### 2026-11-21 — 新 worktree 最新 feature 建置及 SRC SQL 指令阻礙實測
- 使用者已在本機成功建立獨立 worktree `C:\\Users\\User\\Desktop\\BiddingSystem-2A-integration`，分支 `integration/src-closure` HEAD=`86c068b`。再次 `git worktree add -b integration/src-closure` 因分支已存在而拒絕，**非失敗的初始化**，不要重做/刪目錄。
- `dotnet build .\\崴正\\崴正.csproj -c Release` **PASS**（6.7s），1 個 `TenderImportInspectionService.cs:135 CS8604` 的可能 null Unit 警告，待下一組小範圍修復。
- `dotnet run -c Release --project .\\tools\\graduation-synthetic\\SimilarityContract\\SimilarityContract.csproj` **PASS**（9 項 SRC/RC/SC 結構、城市、基地面積 C# contract checks）；有 `Microsoft.EntityFrameworkCore.Relational` 10.0.4 vs 10.0.5 `MSB3277` 版本衝突警告。屬需要整理 NuGet 引用一致性的警告，不可稱已解決；此合約離線執行不等於新 SRC 嚴格 DB/API E2E。
- 使用者在 `...\\BiddingSystem-2A-integration\\frontend` 執行 `npm ci` 和 `npm run build`，被未簽署的 `npm.ps1` PowerShell policy 阻擋，**未真正開始 Vue 安裝/編譯**，應在同資料夾用 `npm.cmd ci`、`npm.cmd run build`，不需修改全域 execution policy。
- 在 `...\\integration\\frontend` 執行 `docker compose -f tools/graduation-synthetic/compose.graduation-src-db.yaml ...` 因**相對路徑被解讀到 frontend/tools**，回找不到檔案；**未接觸 DB，更未執行 SQL**。正確做法先 `Set-Location 'C:\\Users\\User\\Desktop\\BiddingSystem-2A'` 回到原工作樹（其中 `tools/graduation-synthetic/compose.graduation-src-db.yaml` 存在），確認 `docker compose ... ps` 指向 `graduation-src-postgres` 和 55433；再於原工作樹 `git fetch --no-tags --refmap= origin main` 取得 SQL 並 `git show FETCH_HEAD:tools/graduation-synthetic/check_src_db_readonly.sql | docker compose -f tools/graduation-synthetic/compose.graduation-src-db.yaml exec -T graduation-src-postgres psql -v ON_ERROR_STOP=1 -U graduation -d bidding2a_graduation_src`。若 compose 需要 `GRADUATION_SRC_DB_PASSWORD`，只在本機設已知測試環境密碼，絕不貼出。
- 新結果與狀態：worktree/latest-feature .NET build PASS with warning、C# offline contract PASS with warning；Vue **NOT RUN**、SRC DB read-only cohort query **NOT RUN**；未動 DB/migration/seed，原本 55432/55433 保留。等使用者實際回傳 Vue build 和 DB counts 後才判斷 SRC DB 問題，不直接宣稱正式 Supabase 已有 SRC。


### 2026-11-21 — 最新 feature Vue 建置 PASS，SRC Compose 因缺測試環境變數尚未查 DB
- 使用者在獨立 `BiddingSystem-2A-integration/frontend` 以 `npm.cmd ci` 成功安裝 49 個套件（audit 50 套件），輸出 **3 high severity vulnerabilities**；尚未蒐集 `npm audit` 逐項資訊，不能盲目 `npm audit fix --force`（可能跨主版破壞穩定性）。
- `npm.cmd run build` 真正執行 `vue-tsc --noEmit && vite build`，Vite 7.3.6，**66 modules transformed、built in 1.73s、PASS**，包含 `WorkbookSheetPicker.vue` 的遠端完整版本。這不代表 UI 實際操作 E2E 已驗收。
- 從新 worktree frontend 跳回舊 `C:\\Users\\User\\Desktop\\BiddingSystem-2A` 後，`docker compose -f .\\tools\\graduation-synthetic\\compose.graduation-src-db.yaml ps` 因新 PowerShell 無 `GRADUATION_SRC_DB_PASSWORD` 環境變數而在 YAML interpolation 階段拒絕；**沒有觸及 DB、不代表資料庫未啟動或損壞**。下一步可使用 Docker 既有 compose labels 找出 `graduation-src-synthetic` / `graduation-src-postgres` 容器，核對 port 55433/5432 後，`git show FETCH_HEAD:tools/graduation-synthetic/check_src_db_readonly.sql | docker exec -i <verified-container-id> psql -v ON_ERROR_STOP=1 -U graduation -d bidding2a_graduation_src`（從容器本地 socket 執行只讀 SELECT），不依賴 compose 變數、不詢問/記錄 DB 密碼。不符合 label/port 條件應停下核實，禁止盲目猜容器。
- 目前 `dotnet build` PASS（CS8604 1 warning）、`SimilarityContract` PASS（MSB3277 EF Relational 10.0.4/10.0.5 conflict warning）、`npm ci` PASS with 3 high advisories、`vue-tsc && vite build` PASS、SRC DB 資料查核 **NOT RUN**；禁止 `down -v`、重 seed、改既有 55433/55432。待結果後再做新版嚴格 SRC API/DB E2E，不得以舊 run 宣稱新 cohort PASS。


### 2026-11-21 — 55433 SRC 歷史資料唯讀 SQL PASS、npm 依賴安全性 3 high 待修復
- 使用者在舊工作樹透過 `docker ps` 以 compose project/service label 唯一辨識現有容器 `bfee2f6e84bc`，並確認 `docker port <id> 5432/tcp` 為 `127.0.0.1:55433`。從 GitHub main 的 `tools/graduation-synthetic/check_src_db_readonly.sql` 管線至 `docker exec -i <container> psql -v ON_ERROR_STOP=1 -U graduation -d bidding2a_graduation_src` 真正成功執行，SQL `BEGIN TRANSACTION READ ONLY` 至 `COMMIT` 正常結束。
- `project_master` 未刪除/Approved：RC78、SC55、SRC77，全部有正總樓地板及基地面積，共210。 `historical_transaction` 非刪除：RC 39,453（78個有交易建案）、SC 24,209（55案）、SRC 37,504（77案），合計101,166筆，`final_bid_item_id IS NULL` 在上述各結構都是0。**SRC 77核准案及37,504交易存在、連接完整；不是 SRC 歷史零筆**。但這是`55433` synthetic isolated DB，**不能推出正式 Supabase 有 SRC 來源、已通過外部工程真值或最新版 `86c068b` SRC-only policy E2E**。
- 使用者獨立整合工作樹 `integration/src-closure`（feature HEAD `86c068b`）已 `npm.cmd ci` 成功（49 packages, audit 50），`vue-tsc --noEmit && vite build` PASS（Vite 7.3.6，66 modules，1.73s）；`npm.cmd audit --omit=dev` 與 `npm.cmd audit` 均報 **3 high**（Vue 3.5.22 / @vue/server-renderer <=3.5.41 XSS、Vite 7.3.6 多則 dev-server advisory），建議以 `npm.cmd install --save-exact vue@3.5.46 vite@7.3.8` 在**獨立工作樹**產生一致的 `package.json` + `package-lock.json` 後再 `npm.cmd ci`、`npm.cmd audit`、`npm.cmd run build`，只在實際驗證 PASS 後再單獨 commit；**未執行安裝/更新，不能宣稱弱點已修復**。絕不 `npm audit fix --force`，不任意移除依賴。
- 其他已知：最新版後端 `dotnet build` PASS（CS8604 nullable warning），SimilarityContract 9項 PASS（MSB3277 EF relational 10.0.4/10.0.5 warning）；真實 DB 用新版 feature 的 SRC-only query/API E2E **尚未執行**。下一收斂驗證點：完成 Vue dependency patch/build；再使用對 55433 的既有安全測試連線，在**隔離環境**檢查新版 `86c068b` SRC-only references 只回 SRC、樣本不足不借 RC/SC（不能拿 `97f7cfd` 舊分析報告直接證明）。
- 無程式碼/Schema/Migration/Seed 修改、未新增分析 case 或啟動新的服務，只有文件交接。


### 2026-11-21 — integration/src-closure 前端安全性修補本機驗證 PASS（尚未提交套件修補）
- 使用者在獨立 worktree `C:\\Users\\User\\Desktop\\BiddingSystem-2A-integration` / `integration/src-closure`（最初基於遠端 feature `86c068b`）執行 `npm.cmd install --save-exact vue@3.5.46 vite@7.3.8`：changed 19 packages，`found 0 vulnerabilities`。隨後 `npm.cmd ci`：added 49、audit 50、0 vulnerabilities；`npm.cmd audit`：**found 0 vulnerabilities**；`npm.cmd run build`：`vue-tsc --noEmit && vite build` **PASS**，Vite 7.3.8 / 66 modules / 1.76s。這證明該本機 lockfile 的 npm audit 與建置成功，不代表實際瀏覽器操作或其他安全邊界已完整通過。
- `git status --short` 明確只有 `M frontend/package-lock.json`、`M frontend/package.json`。diff 顯示 `vue 3.5.22→3.5.46`、`vite 7.3.6→7.3.8` 與相依編譯/工具鏈套件 lock 版本同步更新；沒有修改其他程式碼、資料庫或 Migration。**兩檔尚為使用者本機未提交修改**，不能宣稱已提交或發布到遠端 feature / main。
- 下一安全步驟：在**integration/src-closure** worktree 執行 `git add -- frontend/package.json frontend/package-lock.json` 然後 `git commit -m "fix(frontend): patch Vue and Vite advisories"`，不要 `git add .`；再 `git status -sb`、`git log -1 --oneline` 驗證。視整合計畫先保留本地分支，**不要直接推送到 main**。若仍在 `git diff` pager 顯示 `(END)`，先輸入 `q` 退出。
- 目前 SRC 測試 DB `55433/bidding2a_graduation_src` 的唯讀稽核已有 77 SRC Approved、37,504 SRC 歷史交易、0缺失 final_bid_item 關聯（另 RC78/39,453，SC55/24,209），但使用新版 feature `86c068b` 的 SRC-only reference API/DB E2E **尚未驗證**；不能把舊 `97f7cfd` 13件分析測試當新版 SRC 嚴格分群 PASS。後續再做**不污染歷史的獨立驗證**，禁止重 seed、`down -v`、重跑原13件 `--execute`。


### 2026-11-21 — Vue/Vite 套件修補已在使用者本機 integration branch 獨立 Commit
- 使用者 Windows `BiddingSystem-2A-integration`（`integration/src-closure`）先 `git add -- frontend/package.json frontend/package-lock.json`、`git diff --cached --check` 無錯，再 `git commit -m "fix(frontend): patch Vue and Vite advisories"` 成功：**local commit `d725379`**，2 files changed, 97 insertions(+), 99 deletions(-)。符合前次 `npm.cmd audit=0`、`npm.cmd run build`（Vue 3.5.46/Vite 7.3.8）PASS 的修補範圍。**尚未 Push** remote branch/main，不能稱已上線。
- Commit 後 `git status -sb` 顯示 `## integration/src-closure`，但有兩個新未追蹤且名稱異常的項目：`"ersUserDesktopBiddingSystem-2A-integration\\357\\200\\242"` 和 `"ories\\357\\200\\242"`（Git quote-path escape 顯示，實際檔案名/內容/來源未明）。暫時不清理也不納入 Git；先用 `git -c core.quotePath=false status --short`、`Get-ChildItem -Force -Name` 和個別 metadata 檢查，再判斷是否可移除。禁止 `git clean -fd` 清空其他未追蹤資料。
- 查 GitHub 最新 feature 的 `崴正/Services/ProjectSimilarityService.cs` 確認 `GetScoredCandidateProjectsAsync(ProjectSimilarityTargetDto)` 已有 `p.HistoryStatus=="Approved"`、`p.ProjectType==target.ProjectType` 及 `(target.StructureType!="SRC" || p.StructureType=="SRC")`；以 projectId 查相似度的另一 overload 同樣有 SRC 結構過濾，但不自動要求 Approved。要做可靠 API/DB E2E，必須以**新版 `86c068b` + 本機 `d725379` 的後端**連 55433，不能把舊 `97f7cfd` 的已存 Run 誤當新版政策 PASS；現階段無新的新版 API 實測結果。
- 下一點：檢查兩個未知未追蹤檔的名稱/大小；保留 local `d725379`；以不產生新分析案的方式先檢查現存 DB cohort 和服務端嚴格過濾路徑；如需全 API E2E，應在隔離庫受控新建分析案並明確記錄新 Run，避免污染舊 13 件報告。未改 DB schema/migration/seed。


### 2026-11-21 — 本機 integration branch 兩個異常未追蹤檔與 C# 語句誤貼 PowerShell
- 使用者 `git -c core.quotePath=false status --short` 列出兩個未追蹤一般檔案 `ersUserDesktopBiddingSystem-2A-integration` (18,217 bytes，20:40:00) 及 `ories` (16,653 bytes，20:40:01)。檔名尾端為特殊字元，不確定是意外重導向還是另有內容；目前未讀取內容，**不得直接刪除或納入 Git**。下一步僅查看檔案第一行與 metadata，若疑似敏感內容不得貼在聊天。
- 使用者將先前回答中標示的 `target.StructureType != "SRC" || p.StructureType == "SRC"` C# 過濾條件當成 PowerShell 命令執行，出現 `'||' 非有效陳述式分隔符` 和 `target.StructureType 無法辨識`，**純屬命令語言不相容，不是程式建置/執行錯誤**。後續所有使用者執行命令應標明 Powershell，且不要把示意 C# 片段當作操作步驟。
- 本機 `integration/src-closure` local `d725379` 已成功提交修補 Vue 3.5.46/Vite 7.3.8，`npm audit 0`、`vue-tsc && vite build` PASS，仍未 Push。SRC 55433 已核驗 77 個 Approved、37,504 筆交易/0缺失標單鏈結；嚴格 SRC API/DB E2E **尚未執行**。本次未執行本機命令、無 API/DB/Seed/程式碼變更。


### 2026-11-21 — 非預期未追蹤檔案已查第一行；SRC 嚴格查詢雙入口實碼確認
- 使用者在 `integration/src-closure` 查：`ersUserDesktopBiddingSystem-2A-integration` 是 18,217 bytes 的普通檔，第一行 `diff --git a/frontend/package-lock.json b/frontend/package-lock.json`，高度疑似 git diff/終端輸出意外保存；`ories` 16,653 bytes，第一行空白，**尚不能確定其內容與來源**，不刪除/不 commit，後續檢查數行及敏感內容，再決定是否移至安全備份。兩者不屬 frontend fix commit `d725379`。
- 使用者 `Select-String -Path '.\\崴正\\Services\\ProjectSimilarityService.cs' -Pattern 'Strict SRC cohort' -Context 0,5` 真正確認本機 feature 程式第 341-344 行及 373-376 行均有 `target.StructureType != "SRC" || p.StructureType == "SRC"`，SRC 限制在兩個查詢 overload 中都存在。此為程式碼存在性驗證，不是實際 API/資料庫結果驗證。
- 已查 feature API：`POST /api/detection-category/{id}/range` 呼叫 `DetectionCategoryRangeService.EstimateAsync`，`POST /api/major-category-price/range` 呼叫 `MajorCategoryPriceRangeService.EstimateAsync`；兩者透過 `ProjectSimilarityService.GetScoredCandidateProjectsAsync(target)` 取候選，沒有在已見方法中看到建立 AnalysisCase/Run；但要對 55433 執行新版 E2E 仍需**明確隔離後端執行個體與測試連線**，不能向舊 5262 API 誤送測試就當成新版 `86c068b`。不確定部署密碼/環境時不要擅自啟動正式連線。
- 已知 55433 SRC Approved77、37,504交易、final_bid_item_id 欄位皆有值；`d725379` 前端 patch 已在本機 integration/src-closure commit、npm audit 0/建置 PASS，尚未推 GitHub。SRC 新版 API/DB E2E **待執行**，沒有 DB schema/migration/seed 變更。


### 2026-11-21 — 意外檔案內容確認／新版 SRC API 安全啟動資訊
- 使用者在 `BiddingSystem-2A-integration` 對兩個奇怪的 untracked 普通檔案唯讀前5行：`ersUserDesktopBiddingSystem-2A-integration` 是 `git diff --git a/frontend/package-lock.json ...` 輸出；`ories` 是 `SUMMARY OF LESS COMMANDS` 幫助頁。兩者顯然是誤存的終端文字輸出，不屬正式專案源碼或原始測試資料；可以依確切檔名/前幾行條件精準移除，禁止 `git clean -fd`。
- 本機 `ConnectionStrings__DefaultConnection` **False/未設定**，5262 `Port5262Listening=True`，5263 `Port5263Available=True`。禁止使用 5262 舊服務當新版 `86c068b` 測試；應在 integration worktree 用 5263 顯式指定 `127.0.0.1:55433` `bidding2a_graduation_src` 的隔離連線，連線秘密僅在本機透過 existing Docker SRC container env 取得、不得顯示/寫入檔案，並驗證 hostname/port/database 三項正確。
- 查 GitHub feature `崴正/Program.cs`：僅從 `ConnectionStrings__DefaultConnection` 取 DB 並用 Npgsql，沒有 runtime 硬編 Supabase；`POST /api/major-category-price/range` 和 `POST /api/detection-category/{id}/range` 兩個 RangeService 檢查未見 SaveChanges/寫入方法，為適合的**唯讀計算型 POST**。兩個 DTO 的 `references[].projectId` 可以與 55433 `project_master.project_id / structure_type` 比對。來源 CSV 可用舊工作樹 `graduation-src-extreme-v3/projects.csv` 的 SRC test split `SYN-00030` metadata 作請求 target，不建立新 AnalysisCase/Run。
- 目前尚無新 5263 API 啟動/HTTP 實測，SRC 真正 API references 只取 SRC **NOT RUN**；待使用者執行並回報。前端 local patch `d725379` PASS/尚未 Push，合成 DB SRC77/37504交易 0無標單關聯。此次僅記錄判讀/測試方式，無改模型/DB/schema/seed。


### 2026-11-21 — 最新 5263 後端已連到 SRC 隔離 DB，readiness 實測 PASS；待 SRC-only references 比對
- 使用者在 `BiddingSystem-2A-integration` 使用 Docker compose label 唯一識別的 SRC 測試 Postgres 容器、驗證 port `127.0.0.1:55433`，從容器 `POSTGRES_PASSWORD` 注入**目前 PowerShell process 環境變數**建構 `Host=127.0.0.1;Port=55433;Database=bidding2a_graduation_src;Username=graduation;SSL Mode=Disable;Pooling=false`，於本機整合 worktree 用已編譯 Release DLL 啟動 `http://127.0.0.1:5263` 的新版後端，紀錄 Process ID `47040`。完成後從目前 shell `Remove-Item Env:ConnectionStrings__DefaultConnection` 並移除密碼本地變數。**本次沒有重 Seed 或 DB Migration，5262 舊服務未中斷**；要注意 5263 子程序仍在執行並持有啟動時得到的 DB connection string，結束驗證後需停止指定 PID，不能宣稱完全清除所有 process 環境。
- `Invoke-RestMethod http://127.0.0.1:5263/api/system/health` 回 `status=ok`，PASS；`Invoke-RestMethod http://127.0.0.1:5263/api/major-category-price/readiness` 回 `majorCategory=結構體工程, eligibleMetadataProjectCount=210, availableProjectCount=210, minimumSampleCount=5, missingProjectCount=0, status=ReadyForEstimation`，PASS。與 55433 DB 核准 RC78/SC55/SRC77 共 210 一致，是**強連線佐證**，但 readines 為全結構聚合，並非對 SRC-only 參考分群的 E2E 證明；下一步使用唯讀 SQL 從 SRC Approved 取一個適合 target 的已知合成案 metadata，對新版 5263 `POST /api/major-category-price/range`（程式邏輯只讀），將 `references[].projectId` 與 55433 `project_master.structure_type` 比對，要求無 RC/SC。
- 使用者在整合工作樹對兩個意外產生的文字檔執行名稱篩選 `Remove-Item`；終端沒報錯，但尚未再次 `git status -sb`，不能宣稱已清乾淨。原檔分別為 git diff dump 與 less help，不是專案測試資料；確定清理結果再記錄。
- 前端 local patch `d725379` (Vue3.5.46/Vite7.3.8 npm audit 0、Vue build PASS) 尚未 Push；.NET Release build PASS（CS8604 warning）；offline C# SimilarityContract PASS（MSB3277 EF Relational version warning）。SRC-only API/DB 實際 reference source **尚待結果**；沒有新程式碼變更。


### 2026-11-21 — SRC-only 真實 API 參考案稽核首次操作「未完成／假 PASS」，不可算成功
- 使用者在 `BiddingSystem-2A-integration` 操作前次提供的 55433 SRC target SQL，但貼上的 SQL / CLI 命令片段部分缺失、PostgreSQL JSON 中文在 Windows Native CLI encoding 下變成亂碼（`projectType`、`city`）→ `ConvertFrom-Json` **FAIL**。後續 `POST http://127.0.0.1:5263/api/major-category-price/range` 得 **HTTP 400**，沒有有效 `$result`；其後 `$checked` 無有效比對列，卻因空 `$invalid.Count == 0` 而錯誤印出 `PASS：API 所有參考建案均為 SRC`。**該 PASS 為測試腳本假陽性；SRC-only API/DB E2E 尚未通過，也不能判為演算法 FAIL**。
- 需採取 fail-closed 測試：全部步驟使用 `$ErrorActionPreference='Stop'`、送 POST 前 `$target` 必須完整且 `structureType='SRC'`、`$result` 必須真實 HTTP 成功，`$result.references` 至少1筆、`$ids.Count>0`、DB 回查 project_id 完整等量且每一列 `structure_type='SRC'`；所有失敗立即 throw，絕不能空集合視作 PASS。
- 解決 Powershell/psql encoding：SQL `encode(convert_to(json_build_object(...)::text,'UTF8'),'hex')` 只讓 Native CLI 傳 ASCII 十六進位，PowerShell 以 `[Text.Encoding]::UTF8.GetString([byte[]]...)` 還原成 JSON；回查 ID/structureType 只用 ASCII 欄位，避免 codepage 破損。**修正後腳本尚未實際由使用者執行**。保持 5263 新版 API 與 55433 isolated SRC DB，僅做 read-only request；不得重 seed、清除 55433 volume，不能沿用舊 `$result/$checked` 成功訊號。


### 2026-11-21 — 新版 SRC-only 結構體價格 API / 55433 資料庫實測 PASS
- 使用者在 `BiddingSystem-2A-integration` 啟用新版 `5263` API（初始 feature `86c068b`；local dependency-only commit `d725379`）與既有隔離 55433 synthetic DB，依修正版 UTF8/hex 步驟成功取得 SRC target：`PASS: SRC 目標資料與 UTF-8 解碼成功`。之前第一輪 HTTP400/空集合假 PASS **已由此次有效實測取代**；應保留歷史失敗原因而非抹除。
- `POST http://127.0.0.1:5263/api/major-category-price/range` 真正返回 8 個參考 ID；使用者直接在同一 `bidding2a_graduation_src` 庫以 `project_master.project_id` 回查全部 8 筆：`1, 11, 86, 90, 99, 130, 159, 209`，其 `structure_type` **全部 SRC**，沒有 RC/SC。 `candidateProjectCount=77`、`availableProjectCount=77`、`referenceProjectCount=8`、`hasEnoughSamples=True`、`statusMessage=工程大項每坪單價合理區間估算完成`、`analysisStatus=RangeOnly`、`trafficLight=Gray`。**這次是新版 API + 真實 isolated DB 的 SRC-only 結構體價格參考來源 E2E PASS**，且沒傳 observed amount，因此 RangeOnly/Gray 是預期行為，不代表已驗證異常紅燈精度。
- 須嚴格限定結論：本測試只驗證 **SRC 結構體價格 1 個正常可用樣本群組、8 筆 references 的結構純度**；未檢查所有候選 lineage、SRC 鋼筋/混凝土數量 API、SRC 样本不足路徑、真實 Supabase SRC approved 資料真偽/涵蓋；不得聲稱全部 SRC 業務規則或模型精度已通過。既有 55433 全庫 RC78/SC55/SRC77 已核准合成 train-only，101,166 歷史交易。
- 下一驗證：在同一 5263、同一 SRC target 下 `GET /api/detection-category` 找有效鋼筋/混凝土類別 ID，`POST /api/detection-category/{id}/range` 取得 references[].projectId，對 55433 `project_master` 回查結構（嚴格拒絕無參考/漏查/非 SRC 的假 PASS）。避免建立新 AnalysisCase/Run、重跑原 13 案、重 Seed 或觸碰 55432/正式 Supabase。
- GitHub handoff doc 真實更新，此記錄未更動 ASP.NET/Vue/EF Migration，使用者本機 frontend 修補 `d725379` 尚未 Push。既有 .NET CS8604 與 MSB3277 警告仍待後續修正，`5263` 測試子程序仍應在完成測試後停止（之前 PID 47040，須再核對目前 PID）。


### 2026-11-21 — SRC 鋼筋/混凝土數量查核因 PSReadLine 介面崩潰而未完成
- 使用者在 integration worktree 的 Windows PowerShell 貼入較長 `foreach ($category in $selected) { ... }`，PSReadLine 在多行編輯時拋 `System.ArgumentOutOfRangeException`（`System.Console.SetCursorPosition(... top=-7)`、`PSConsoleReadLine.ReallyRender`）；堆疊屬**主控台輸入渲染問題，不是 ASP.NET API/EF/PostgreSQL 執行錯誤**。再次貼上缺失 `$response = Invoke-RestMethod` 賦值的部分程式碼，雖返回 PowerShell 提示符，但無鋼筋/混凝土 HTTP 結果或 DB reference 比對輸出；不得宣稱數量 SRC-only PASS/FAIL。
- 保留已驗證的新版價格 API SRC-only PASS（5263 API 候選77、實際參考8、DB8/8 SRC）、55433 synthetic DB RC78/SC55/SRC77。下一步採**短命令、分階段**操作，先核對 `$target`、`$cid`、`GET /api/detection-category` 的實際 categories/IDs；再分別對鋼筋/混凝土發送 `POST /api/detection-category/{id}/range` 並用 read-only SQL 驗證完整 ID 與 SRC-only。避免再貼超長 `foreach` 或誤用舊 `$response`，任何空 references/未比對都不宣告 PASS。
- 不需重建 DB、不需 seed/上傳原有 13 案、不得觸碰 5262 舊 API 或正式 Supabase。PSReadLine 的意外錯誤不應誤寫為 2A 功能測試失敗。


### 2026-11-21 — SRC 鋼筋數量 API 404／假 PASS，類別清單取得需先修正 PowerShell 陣列枚舉
- 使用者在 5263 依前次指令操作 `$cats=@(Invoke-RestMethod .../api/detection-category)` 再以 `Select-Object detectionCategoryId,detectionCategoryName,isActive,materialCount` 顯示**一行空白**。執行 `$name="鋼筋"`、`$matches=@($cats | Where-Object...)` 未取得有效偵錯類別 ID，隨後請求 `POST /api/detection-category/$($matches[0].detectionCategoryId)/range` HTTP **404**；`$response` 無有效結果，`$ids`、`$checked` 檢查均 **FAIL**，最後卻又獨立執行 `Write-Host "PASS: 鋼筋 的 1 個參考建案全部為 SRC"`。這個 PASS 與實際 failed checks 矛盾，**無效**；1 筆看似參考案不能引用為驗證證據。
- 已重新讀取 GitHub feature `崴正/Controllers/DetectionCategoryController.cs`，確認 `GET /api/detection-category` 為 `ToActionResult(ServiceResult.Ok(data))`，成功時回 `Ok(result.Data)`；`崴正/Services/DetectionCategoryService.cs` 確認 data 是 `DetectionCategories.Select({detectionCategoryId,detectionCategoryName,isActive,materialCount,...}).ToList()`。因此 Controller **不是 result/data envelope**；這次更可能是 Windows PowerShell 對頂層 JSON array 的 Invoke-RestMethod / `@(...)` 包裝形成巢狀 array。尚未實際確認 `$cats` 內容，不能斷言根因。
- 下一驗證點只做小段唯讀 `$cats=Invoke-RestMethod ...; $cats=@($cats | ForEach-Object { $_ }); $cats | Select-Object ... | Format-Table`；仍空則用 `$cats | ConvertTo-Json -Depth 4` 觀察實際形狀，得到真實 ID 後再發數量 range POST，必須 fail-closed 驗證 refs 至少1筆、DB 覆蓋與 all SRC 才可 PASS。禁止執行舊殘留的 `$response/$ids` 或無條件 `Write-Host PASS`。
- 55433 SRC synthetic cohort 存在、價格 API 8/8 SRC 既有 PASS 不受影響。鋼筋/混凝土量 API **NOT VERIFIED**；本輪未改程式碼/DB/schema/migration，不重 Seed、不碰正式環境。


### 2026-11-21 — 5263 偵錯類別清單 PowerShell 陣列枚舉問題解決，SRC 數量驗證待結果
- 使用者使用 `$cats=Invoke-RestMethod "http://127.0.0.1:5263/api/detection-category"; $cats=@($cats | ForEach-Object { $_ })` 成功列出兩筆真實有效項目：`detectionCategoryId=1, detectionCategoryName=鋼筋, unitName=kg, isActive=true, materialCount=1`；`detectionCategoryId=2, detectionCategoryName=混凝土, unitName=m3, isActive=true, materialCount=1`，皆屬 `結構體工程`；`ConvertTo-Json -Depth 4` 確認同一清單與欄位。先前 @() 包裹回應後空白的問題已排除，當時的 404/假 PASS 不是實際數量結果。
- 接續驗證只以確認過的 ID 對新版 5263 `POST /api/detection-category/1/range` 和 `/2/range` 送入已有 SRC target，必須 HTTP 成功、references 不空，`referenceProjectCount` 與唯一 ID 數相同，然後在 Docker SRC 55433 測試庫唯讀查 `project_master`，核對所有回傳 ID 皆存在且結構為 SRC。短流程且拒絕假陽性；鋼筋/混凝土實際 POST 與 DB 比對 **尚未執行、不得標記 PASS**。
- 已確認的 SRC 結構體價格 POST/DB reference 8/8 SRC PASS、55433 SRC Approved 77、37,504 交易不變。本次僅確認分類清單，沒有修改程式碼、資料庫、schema、migration；本機 Vue/Vite 修補 `d725379` 尚未 Push。


### 2026-11-21 — SRC-only 結構體價格、鋼筋及混凝土數量三項 API/DB 參考來源實測 PASS
- 使用者在本機 `C:\\Users\\User\\Desktop\\BiddingSystem-2A-integration`，持續使用新版後端 `http://127.0.0.1:5263` 與 55433 `bidding2a_graduation_src` 已建立的 synthetic historical DB，沿用已驗證 `structureType=SRC` target，直接對 `POST /api/detection-category/1/range`（鋼筋，kg）及 `POST /api/detection-category/2/range`（混凝土，m3）實際呼叫，**兩個 HTTP 呼叫均成功**，未新增 AnalysisCase/Run。
- 鋼筋 API：`candidateProjectCount=77`、`availableProjectCount=72`、`referenceProjectCount=8`、`hasEnoughSamples=True`、`statusMessage=偵錯細項合理用量區間估算完成`；混凝土 API：`candidateProjectCount=77`、`availableProjectCount=73`、`referenceProjectCount=8`、`hasEnoughSamples=True`、同樣為合理用量區間估算完成。
- 使用者實際將兩個 API 的 `references[].projectId` 各自取 distinct，驗證非空且與 `referenceProjectCount` 相同，對**同一 55433** DB 的 `project_master` 以只讀 PostgreSQL SQL 查 `COUNT(*)` 與 `COUNT(*) FILTER (WHERE structure_type='SRC')`，兩項均為全數 SRC：終端明確回傳 `PASS: 鋼筋 8/8 筆全部為 SRC` 與 `PASS: 混凝土 8/8 筆全部為 SRC`；這次之前的 404/虛假 PASS 已排除。
- 同一新版 feature 的結構體價格此前已 `candidateProjectCount=77`, `availableProjectCount=77`, `referenceProjectCount=8`，DB 回查實際 8/8 為 SRC。因此**SRC 三條主要參考來源路徑：結構體價格、鋼筋量、混凝土量，API + 55433 SQL cohort identity smoke 3/3 PASS**。這只驗證特定合成 SRC 目標、topCount=8 的參考建案結構純度及取樣可用性；**沒有驗證精度、紅黃燈正確性、零/不足 SRC 樣本時不借 RC/SC、正式 Supabase 的 SRC 歷史資料品質**，不得擴大結論。
- 本階段無 DB migration、reseed、history write、程式碼變更，保留 55432/55433 與舊 5262。接下來驗證不足樣本的 fail-closed 行為（宜採只讀或受控隔離測試，不刪現有 77 SRC 歷史）、處理後端 CS8604 nullability 與 EF relational MSB3277 NuGet 版衝警告、再核對工作樹／準備合併。前端 patch local commit `d725379` 尚未 Push，5263 測試 process 完工後應查 PID 再停止。


### 2026-11-21 — 下一輪改批次驗證，先完成演算法比較前的基礎資料留存
- 使用者明確希望**加快開發與驗證**，後續還要做準確度測試、相似度/估算演算法比較，停止每輪只跑一小段 PowerShell 再回報的流程。最新 SRC 三條主要 API 已用實際 55433 DB 各驗證 8/8 refs SRC Approved，毋須重複單點手動測試。
- 已檢視最新版 feature `崴正/Services/ProjectSimilarityService.cs`：相似度包含結構、總樓地板面積、基地面積、樓層、年份、城市多項分數；量價 Range 接著選樣並結合相似度與時間權重。**沒有使用舊 Z-score/LSTM/Razor**；應以這套當作比較的現行 baseline，不可擅自把研究提案當成已部署模型。
- 提供使用者單檔 `src_batch_audit.py`（對話附件，由使用者本機下載運行，尚未存進 GitHub repo），在已啟動的 5263 + 55433 上用 Docker CLI 只讀取 SRC Approved metadata，向三個現有 API 發出 baseline／只變城市／基地面積×1.5 的 **9 次只讀範圍運算**，每次核對 references 非空、ID 不重複、count 對得上、歷史建案確實屬 SRC Approved，輸出本機 `src-batch-api-audit.json` 作後續差異比較。腳本尚未在使用者 Windows 環境執行；**不表示9/9已 PASS、不表示模型準確率或紅黃燈品質**。檔案不是專案原有測試工具；不得宣稱已推 GitHub。
- 之後優先以既有 holdout 90 案與 13 份成對 baseline/anomaly XLSX 的 synthetic truth（保留 train/holdout 隔離）作正式批次回測，彙整 P15/P85 coverage、價格/量誤差、模型權重/TopK 敏感度與真值已明確的混淆矩陣；不能將純合成 truth 或零注入基準的紅燈直接宣稱為企業真實假陽性率。**不要再建/覆蓋 55433、重新 seed、重傳原 13 件或把 holdout 放入 Approved**。
- `CS8604` null 單位警告與 EF Core 版本衝突另併成一組低風險修復，不阻塞唯讀計算實驗；完整程式修改經本機建置+測試後再提交並更新交接。


### 2026-11-21 — 新版 SRC 三情境 × 三估算範圍 9/9 API/DB 批次 PASS，待敏感度數值比較
- 使用者在本機 `BiddingSystem-2A-integration` 執行 `python .\\src_batch_audit.py` 實測成功，回報 9/9 PASS：`baseline`、`city_changed`、`site_area_x1_5` 三情境各自的 `price`／`rebar`／`concrete` 8 筆 references **均在 55433 DB 回查確認為 SRC Approved**，共 9 個 POST/SQL 驗證案例，報告落在本機 `src-batch-api-audit.json`；本回合未收到該報告內容，**不得猜測相似度分數、參考排序或 P15/P50/P85 實際增減**。
- 已檢查使用者先前取得的 `src_batch_audit.py`：檢查資料庫 compose labels、55433、5263 API health，從 SRC Approved DB 隨機固定 project_id 最小者（固定 ORDER BY）讀取 target，變更城市或基地面積×1.5，逐一比對 top8 實際 project IDs 全部 SRC Approved。這是**參考 cohort 的敏感度煙霧測試，不是預測準確率、也不是 holdout**；目前 9/9 PASS 只代表 HTTP+歷史來源純度，尚未檢查分數或區間是否對城市／基地面積有適當反應。
- 為加速比較，已建立對話可下載的 `compare_src_sensitivity.py`（目前只在對話的 /mnt/data，**尚未提交 GitHub**），此程式**離線唯讀** `src-batch-api-audit.json`、拒絕不足9情境/不滿8來源，對 baseline 比較 city_changed、site_area_x1_5 各 scope 的 top8 ID 重疊、排序、相似分數向量改變與 P15/P50/P85 變化，輸出 `src-sensitivity-comparison.json`；已通過 Python 語法及自造 6 comparison + fail-closed missing case 小型測試，**尚未使用本機真實 JSON 驗證或得出數值結果**。
- 下一重點：請使用者在同一 integration 目錄執行 `python .\\compare_src_sensitivity.py` 並提供 6 行比較摘要與 JSON；隨即轉向原有 90 holdout + 13 pairing synthetic truth 正確的資料隔離驗證、P15/P85 coverage/MAE/MAPE、標籤完整條件下 precision/recall/FPR，並比較現行 weights/TopK/time weight 的可靠性；不能把未測的 accuracy 指標標記 PASS。不要重新 seed 55433、不要將 holdout 插入 Approved、不要 rerun 原 13 份 target uploads。


### 2026-11-21 — SRC 敏感度六組數值比較完成，進入精度與算法選擇收尾
- 使用者在本機整合 worktree 執行 `python .\\compare_src_sensitivity.py`，成功輸出 `src-sensitivity-comparison.json` 與六行實際摘要。相對原 baseline：價格 city_changed top8 overlap=4/8、order_changed=True、scores_changed=True，P15/P50/P85 (+0.00%,-23.19%,-8.57%)；價格 site_area_x1_5 overlap=8/8、order/scores 改變，(+0.00%,+0.00%,+6.85%)。鋼筋 city_changed overlap=4/8、order/scores 改變，(-10.46%,+0.00%,-11.50%)；鋼筋 site_area_x1_5 overlap=8/8、order/scores 改變，(+0.00%,+0.00%,+19.20%)。混凝土 city_changed overlap=4/8、order/scores 改變，(+0.00%,-19.80%,-10.53%)；混凝土 site_area_x1_5 overlap=8/8、order/scores 改變，(+0.00%,+0.00%,+2.21%)。這六個比較均有真實輸出、共9 API calls的 SRC Approved provenance PASS；**這是 sensitivity 並非準確率，不能把百分比變化視為改善幅度**。
- 使用者希望了解剩餘工作量並加速，應停止重複已通過的 reference smoke tests。**剩三個必要交付工作包**：(1) 90 held-out 合成案例（若適用的 train/holdout scope 與真值已核對）進行不回寫歷史的 P15/P85 涵蓋率、MAE/MAPE、按 RC/SC/SRC、價格/鋼筋/混凝土分層；配對合成異常標單僅於真值可稽核時測 precision/recall/FPR；(2) 現行權重/時間衰減/TopK 對照組在同一 holdout 上比較，根據指標取捨參數，不擅自部署研究算法；(3) SRC 低樣本不跨結構回退、CS8604/MSB3277警告與整合安全門檻集中收尾，跑完整回歸及交接/版本 commit。另企業真實資料驗證為上線/對外精度宣稱的必要前提，合成測試不能取代。
- 比較工具目前只是本機腳本與 JSON，未見原始 JSON 上傳，所以只記錄使用者實際 console 六行數值，不主張已查 JSON 欄位細節。需盡可能整批完成，不再分散多次手動貼大段 PowerShell。不重 Seed、不污染 55433 approved history，不得重傳既有 13 標單、不要把 holdout 寫進 train。


### 2026-11-21 — 使用者修正 2A 收尾優先序：先完整 UI 與擴充可用工項，**最後**做準確度
- 使用者明確要求：本專案是完整系統，不是單一演算法。驗收優先順序修正為 **(1) 確定要新增哪些具有足夠資料與安全依據的估算/異常偵錯工項、落實後端/DB/前端 UI 全鏈路；(2) 使用真實 UI 操作，上傳標單 → 解析工作表/欄位 → 材料/單位對應與人工確認 → 估算/異常偵錯 → 結果與參考來源 → 決標回寫/審核/發布 → 歷史資料/稽核/重新整理持久化；(3) 完整回歸並修編譯警告/整合分支；(4) **最後**做獨立 holdout 準確度與演算法對照**。禁止再把 9/9 API SRC smoke 當成系統交付完成。
- 本次已讀最新 feature 前端 `frontend/src/router/index.ts`：`/analysis-cases`、`/analysis-cases/:id`、`/estimation`、`/final-bid`、`/projects`、`/settings`、`/audit-logs` 路由存在；`frontend/src/views/AnalysisCasesView.vue`、`AnalysisCaseDetailView.vue`、`EstimationView.vue`、`FinalBidView.vue` 亦存在，頁面程式分別可見 upload/detection、range、publish 回寫等程式片段，但尚未完成透過 UI 的 E2E 驗證；不得宣稱可用。
- 後端 `崴正/Services/TwoAScopePolicy.cs` 正式 scope：結構體工程大項價格，鋼筋與混凝土數量兩個細項；`崴正/Services/DetectionCategoryService.cs` 的 mapping, readiness 等已存在；`崴正/Services/FinalBidImportService.cs` 支援 .xlsx/.xls/.xlsm/.xlsb/.csv 上傳，檢驗建案 metadata；`崴正/Services/AnalysisCaseService.cs` 包含分析流程；`崴正/Services/FinalBidService.cs` 有 transaction 路徑。這些為**程式碼存在性查證**，不是已測 UI 的成功證據。
- 候選新增工項排序：**鋼骨（SC/SRC 研究）、模板（分工法與單位）、土方（開挖深度/地下層/地質等條件）**；實際升格為正式估算/偵錯前需確認資料庫是否有對應歷史、字典/材料主檔/單位換算/分母、工法可比性、至少足夠獨立歷史案件、UI 能顯示不可估原因；不要直接把候選名稱加入 `TwoAScopePolicy` 或前端下拉就稱為已可正式判異常，避免錯誤紅綠燈和汙染歷史。需先建立**動態能力/證據清單（Enabled/Insufficient/ResearchOnly）**，再批次實作可通過門檻者。
- 完整 UI 驗收需透過前端 5174 明確 proxy 到**新** backend 5263（勿誤接 5262）、驗證 55433 isolated synthetic DB，採**新合成 UI 測試案 / 獨立隔離 DB 或 transaction rollback**；不得覆寫既有 210 approved/13 案/分析跑次，不得直接改正式 Supabase。已確認的 SRC API 3/3、9/9、敏感度6/6 PASS 仍有效，但 UI upload/final-bid/writeback/新增正式工項/accuracy 均未實測。
- 本次只完成來源與路徑盤點、收尾決策更新，**未完成候選新工項的模型/DB/前端修改，也沒有 UI E2E 實測**；下個可驗收交付點應是完整 UI 套件與用例、自動化端到端測試，不再零碎只測單支 API。修改後必須建置、E2E、回歸並同步提交本 handoff。


### 2026-11-21 — 畢專 UI 獨立上傳防阻斷修復（feature 分支）
- Branch: `feature/1d-api-integration`；程式 commits `347ef4962c780a06ec5dc3e9a781f82f86a0333b`、`b5edaff49194a226808ac4723937fdddf4c4d202`；本節記於 `main`，程式**尚未合併 main**。
- 修改 `frontend/src/views/AnalysisCasesView.vue`：建立案件預設「自行上傳」；`/one-d/status` 失敗退回 configured=false，不阻斷案件清單與自行上傳；可選 readiness 失敗回 null，不阻斷核心頁面。
- 修改 `frontend/src/views/AnalysisCaseDetailView.vue`：隔離可選 `/one-d/status` 失敗，核心案件／版本／分析 Run API 仍保持正常錯誤處理。
- DB/API/Migration/演算法：無修改，沒有碰測試 DB 或 Supabase；1D 正常可用時仍可選擇。
- 驗證：GitHub 兩檔程式提交 **成功**；前端編譯、瀏覽器 UI、Excel 解析、決標回寫／資料持久化／稽核 E2E **未執行**，不能標記 PASS。
- 下一步：整合分支的編譯與 UI 功能測試；確定新 5263 backend + 55433 隔離 DB；用新合成案件完成上傳→工作表→分析→決標草稿→人工審核→正式發布→重整持久化；候選工項先評估證據門檻，最後才做 holdout 準確度。禁止重 seed／覆寫原 13 案。


### 2026-11-21 — 決標審核 UI 可從既有建案重新進入（feature 分支）
- Branch: `feature/1d-api-integration`；程式 commits `96a894daff90c73f4d2ffc3669375fe75752e0b8`, `82285b83dc6a2872cb0f6be5d45b48583f1842ca`, `f3d1439824302139a7395c8ef5391349d8bdbbc6`；程式仍未合併 main。
- 修改 `frontend/src/views/FinalBidView.vue`：新決標草稿上傳成功後，URL 保留 `?projectId=<id>`；重新進入時驗證正整數且 JavaScript safe integer，依既有 API 重新讀取材料主檔、映射摘要、2A 審核狀態及分頁工項。這是從 DB 重新查詢，並非持續保存前端記憶體狀態。
- 修改 `frontend/src/views/ProjectDetailView.vue`：對有最終標單的建案顯示「開啟決標工項審核」連結，導回指定建案的決標審核 UI。既有工項資料修改／核准規則不變。
- DB/API/權限/Migration：無變更。歷史發布仍經既有 `/projects/{projectId}/publish-history` 路徑和後端審核；沒有替使用者自動發布或修改正式歷史庫。
- 驗證：GitHub 檔案提交與後續來源查核成功；**仍未完成前端編譯、實際 UI 跳轉、API E2E、決標持久化／刷新、權限與稽核測試**，絕不可記為已通過。
- 下一個必要驗證：在使用者 integration worktree 安全取回上述改動，對實際 5174→5263→55433 執行新合成案例瀏覽器流程；檢查刷新後同一 projectId 的 Mapping Summary、2A Summary、Items 與發布狀態確實一致，再做畢專估算／異常及最後準確度比對。


### 2026-11-21 — 五個 UI 修正已 cherry-pick 到整合工作樹，Vue 建置實測 PASS
- 使用者本機 `C:\\Users\\User\\Desktop\\BiddingSystem-2A-integration`，分支 `integration/src-closure`，依序 cherry-pick `347ef496` → `b8af4e3`、`b5edaff4` → `0b2aab9`、`96a894da` → `e19114b`、`82285b83` → `2917596`、`f3d14398` → `9caa06c`，**五筆全部成功、沒有 merge conflict**。
- 修正後前端實測 `npm.cmd run build`：`vue-tsc --noEmit && vite build`，Vite v7.3.8，66 modules transformed，`built in 1.64s`，**PASS**。此前 `npm.cmd ci` 安裝 49 packages、稽核 50 packages、`found 0 vulnerabilities`，**PASS**。PowerShell 的 `npm.ps1` 執行限制以 `npm.cmd` 排除，並非程式碼問題。
- `git status -sb` 執行時有四個未追蹤檔：`compare_src_sensitivity.py`、`src-batch-api-audit.json`、`src-sensitivity-comparison.json`、`src_batch_audit.py`；不得清除或覆蓋。其後未再次執行 status。
- 驗證界線：**只驗證整合分支的前端建置與成功 cherry-pick**；瀏覽器 UI/5174 proxy 5263/55433、Excel 上傳、分析保存、決標發布與重新整理持久化、權限及稽核 E2E **尚未執行**；不能以此記為系統交付 PASS。
- 下一驗證：先在同一 PowerShell 明確設定 `VITE_API_PROXY_TARGET=http://127.0.0.1:5263`，避免 Vite 預設 5261；確認實際 5263 API 與隔離 55433 DB 正常，再啟動 `npm.cmd run dev`，使用**新建、獨立且標示 SYNTHETIC 的測試案件**進行 UI 上傳、數量／價格分析與草稿回寫／覆核／發布；不要重跑原 13 案或重新 seed。


### 2026-11-21 — 2A UI 一次性收尾套件：案件導覽、決標發布冪等、唯讀驗證腳本與 CI
- 程式分支：\`feature/1d-api-integration\`（尚未 cherry-pick 到使用者 \`integration/src-closure\`、未合併 \`main\`）；程式 commits：\`95ca789a03badd806d641b609f53b1ab143c0bbb\`（案件建立後開啟明細）、\`51431d38814dee61815cd8e884ed04011bf4af5c\`（唯讀自動檢查）、\`b3528fd99775895c2a3a11657388c23c16449c0e\`（決標發布冪等）、\`b6bc1eb1448f6259f8bd59b6743cd3bc4a13caa2\`（草稿成功與後續載入失敗分流）、\`b6b3e282b72777e944cbc8b204077b86fab70d10\`（前端 CI）；本節另由 \`main\` 文件 commit 保存。
- \`frontend/src/views/AnalysisCasesView.vue\`：CreateFromUpload 與 CreateFromOneD 讀回 API 的真實 \`analysisCaseId\`，建檔成功後直接導至指定分析案件；導頁失敗不把已成功的後端建檔誤標示為失敗，以免使用者重複匯入。
- \`frontend/src/views/FinalBidView.vue\`：決標發布採 \`Idempotency-Key\` + \`/projects/{id}/history-operation/{operationId}\` 收據核對，網路失敗未證實提交時保留同一 operation ID；既有 \`ProjectDetailView.vue\` 已使用的後端機制不變。透過 URL \`projectId\` 切換建案時會重新載入，而不是沿用舊審核畫面；成功匯入決標草稿後把導頁／資料重新讀取失敗和「草稿匯入失敗」明確區分，避免重複上傳。正式發布仍需 UI 人工確認。
- \`scripts/verify-ui-preflight.mjs\`：只對本機 \`127.0.0.1:5263\` 與 \`127.0.0.1:5174\` 進行 health、policy、案件清單、價格/鋼筋/混凝土 readiness、Vite proxy 與 Vue route 檢查；可用 \`--excel\` 呼叫已查證不寫 DB 的 \`/api/tender-import/preview\` 和 \`inspect\`。非空／數量不足時 fail closed；不傳正式建案、不發布歷史。腳本特別註明無法由 HTTP readiness 單獨證實 DB 確實是 55433。
- \`.github/workflows/graduation-ui-build.yml\`：feature/main 的前端變更觸發 Node22 \`node --check\`、\`npm ci\`、\`npm run build\`。首次 GitHub Actions run \`44912749097\` 建立時為 in_progress，結果須重新查核才可標示 PASS。
- 安全與資料庫：**無 DB schema、EF Migration、估算演算法或正式 scope 變更**；未動 55432/55433 volume、既有 13 案、Supabase。對鋼骨／模板／土方仍為研究候選，待證據後啟用，不能宣稱已新增正式異常偵測。
- 驗證：程式檔與 workflow GitHub 提交成功；使用者先前的 5 個 cherry-pick + Vue build PASS 僅適用上一批 \`9caa06c\`，**不等於本批 commit 經 Windows 編譯或 UI E2E 通過**。新一批本機 Vue build、實際 5174→5263→55433 DB、Excel preview、Upload→Quantity/Price Runs→刷新、FinalBid 審核發布及稽核仍 **待執行**。
- 下一步最短驗證：安全 fetch + cherry-pick 新 5 個 feature commits 至 \`integration/src-closure\`（保留未追蹤比較工具／JSON），\`cd frontend; npm.cmd run build\`，按實際設定啟動 Vite 5174→5263；\`node scripts/verify-ui-preflight.mjs --excel <全新合成標單路徑>\` 先確認唯讀檢查。其後以新合成 UI 測試案執行 UI 寫入，必要時先 DB 備份及核對 55433 身分；不可把 holdout 當 Approved train。最後才做 accuracy。


### 2026-11-21 — UI 收尾批次 GitHub Actions 實際 PASS
- GitHub Actions \`Graduation UI build and preflight syntax\` run ID \`44912749097\`，來源 feature commit \`b6b3e282b72777e944cbc8b204077b86fab70d10\`；GitHub API 回 \`status=completed\`, \`conclusion=success\`。
- Job \`frontend-build\` 完成：\`node --check scripts/verify-ui-preflight.mjs\` **PASS**；Node22 \`npm ci\` **PASS**；\`vue-tsc --noEmit && vite build\`（\`npm run build\`）**PASS**。本次驗證涵蓋本輪新增 Vue UI 及其腳本語法。
- 仍**未執行** 5174/5263 真正 HTTP preflight（GitHub runner 無使用者本機服務與 55433 DB）、瀏覽器 Excel 上傳與 Run 持久化、FinalBid 真正發布／資料庫稽核；CI PASS 不能擴大成系統 E2E 完成。
- 目前應由使用者 integration worktree cherry-pick 五個新 commit，執行本機唯讀 preflight，再使用新合成案件於 UI 驗證真實寫入路徑。


### 2026-11-21 — 使用者 5174/5263 HTTP 唯讀預檢 7/7 PASS；下一階段驗證既存 Run 和準備全新 UI 測試標單
- 使用者在 `C:\Users\User\Desktop\BiddingSystem-2A-integration` 執行 `node .\scripts\verify-ui-preflight.mjs`，終端實際回報 **7/7 read-only checks PASS**：5263 health、2A standalone upload policy 與量偵錯 scope、現有 14 個案件清單、結構大項價格 readiness 210 可用建案、鋼筋及混凝土 readiness 兩類、5174→5263 API proxy、Vue /analysis-cases HTML。
- 本次 `--excel` **未提供**，因此 Excel preview/inspect **NOT RUN**；真正瀏覽器上傳、建立案件／Run、決標草稿／正式核准、稽核和 accuracy **尚未驗證**。7/7 PASS 不能當整套系統 E2E PASS，當時 5263 的 DB 身分也未經獨立核對。
- 新增 `scripts/verify-ui-state.mjs` commit `01258924e95a0003aba2ee9b0bf46091e48414ec`：僅操作 Docker inspect / psql SELECT、GET API；確認 Docker compose label、127.0.0.1:55433、DB 帳號／DB 名稱，逐筆核對 55433 `analysis_case` ID+名稱 MD5 與 5263 API 的所有案件，再核對 Approved 歷史建案數及既存版本／Run 讀回。此為強來源對照，**不是正式連線字串證明**；零 DB 寫入、零 run 重算、零 publish，若任一步空值或不符則 FAIL。
- 新增 `tools/graduation-synthetic/prepare_ui_case.py` commits `8370dab895b2f5f759d00cfff41d88a1f0c88da3`, `37bed2b1d749d2ad6541a17a4bfe38d92aca1175`：檢查原本 v2 synthetic 來源 manifest 和 SHA，透過 5263 現有案件清單排除已見案例名稱及先前 3 個已測基準 SYN-00026/29/30，優先選尚未使用的 test split SRC/RC 案；從同源資料產 Excel + JSON truth，列出完整 UI 建案欄位；拒絕覆寫，僅供待偵錯 Target Pipeline，不得當最終決標並發布歷史庫。
- 修改 `.github/workflows/graduation-ui-build.yml` commits `4f16e3738d4dabaea57dcb94263668cabb09ee3d`、`5e69dda39ea79f205c4ac0697cd98f8b9ca54cbe`：Node22 `node --check` 兩個 script、Python `py_compile` fixture generator、Vue `npm ci && npm run build`；GitHub run 44913149083 已 `completed/success`（檢查 Node state script 和 Vue build），較新 run 44913252777 提交當時 `in_progress`，需後續查證。
- 實測界線：新增 DB identity/readback 工具與 fixture script **已提交 GitHub、尚未在使用者 Windows 執行**，不能宣稱 DB 4/4 PASS 或 UI 業務流程通過。沒有更改 DB／Migration／估算算法／歷史資料；目前仍僅正式支援鋼筋／混凝土量和結構體大項價格，鋼骨／模板／土方未開正式異常燈。
- 下一驗收：在既有 `integration/src-closure` 保留 untracked JSON 與 Python 腳本；先 cherry-pick 上述5個 commits，執行 `node scripts/verify-ui-state.mjs`，只有 DB 強對照成功後再生成新 Excel；`node scripts/verify-ui-preflight.mjs --excel <新檔>` 先跑 preview/inspect，最後用瀏覽器 UI 自行上傳並產生 Run、刷新再查證；決標發布僅在另外備份且可回滾的隔離測試資料庫執行，禁止將 test holdout 寫入 Approved 歷史。


### 2026-11-21 — 新版 DB 身分比對／UI 測試資料準備器之 GitHub CI PASS
- GitHub Actions `Graduation UI build and preflight syntax` run `44913252777`，head `5e69dda39ea79f205c4ac0697cd98f8b9ca54cbe`；實際 API 確認 `status=completed`，`conclusion=success`。
- Job `frontend-build`：兩個 Node 檢查腳本 `node --check`、`prepare_ui_case.py` Python `py_compile`、Node22 `npm ci`、Vue `npm run build` **全數 PASS**。
- 此 CI 不具備使用者本機 Docker 55433／API 5263，僅屬靜態語法和前端建置驗證。兩支新工具的實際 DB 比對、合成 Excel 產出及透過 UI 操作仍 **NOT RUN**。


### 2026-11-21 — 修正本機 UI 驗收 Excel 產生器缺檔，永久 CI 收斂

- 使用者 2026-11-21 本機 `integration/src-closure` 原始實測：`verify-ui-preflight.mjs` **7/7 PASS**；`verify-ui-state.mjs` **4/4 PASS**（Docker compose SRC 資料庫 55433、5263 API 14 件 AnalysisCase ID/名稱摘要一致、210 Approved train 一致、14 versions/28 runs 中14份保存結果可讀回）。以上是唯讀驗證，**不是 UI 新上傳或準確度測試**。
- 真實失敗：`prepare_ui_case.py` 因 `ModuleNotFoundError: No module named 'export_full_project_excel'` 終止；後續 `verify-ui-preflight.mjs --excel` 的 `ENOENT` 為 XLSX 沒產生的連帶失敗。兩個錯誤已獨立記錄，不能假稱 API/Excel parser 故障，也不可當成功。
- 原因及修復：feature 分支原本僅有 `tools/graduation-synthetic/prepare_ui_case.py`，沒有它引用的 main 既有 `export_full_project_excel.py`，而 exporter 也需要 `generate_irregular_excel.py`。已從 `main` 完整加入兩檔至 `feature/1d-api-integration`，commits `97558ce`、`3235696`。新增永久的 `test_prepare_ui_case.py` commit `0aca507`，以最小離線合成資料驗證 SHA 檢查、test-only 欄位、XLSX zip、JSON truth、拒絕覆寫及不選 train，防止再次發生「語法通過、執行時缺模組」。
- 使用者明確要求**不要臨時 CI/CD**。已更新長期 `.github/workflows/2a-build.yml`（commit `9f68b3a`）：保留後端 .NET 10 build + WorkbookParser Tests、前端 Vue TypeScript/Vite build，加上兩支長期唯讀檢查工具 node --check 和 Python 合成 Excel 產出回歸；刪除功能重複的 `.github/workflows/graduation-ui-build.yml`（commit `71738d9`），保留既有 `2a-handoff-review.yml`，不清除使用者未追蹤 Python/JSON、測試 Excel、Docker volume 或 PostgreSQL。
- feature 同步文件 `README.md`、`docs/CURRENT_HANDOFF_2026-11-11.md`、`docs/RESEARCH_TRACEABILITY_2026-11-11.md`、`docs/WORKLOG.md`、`docs/HANDOFF_CHANGE_REVIEWS.jsonl` 均已提交；Guardian review commit `a5d749c3df9b293f5ba17211515057d55e5434c1`，本批 10 檔 compare 已核對。
- GitHub Actions run `44914054847` （head `71738d9`）已 completed/success；更近一次 head `a5d749c` 的 run `44914199526` 已由 GitHub API 最終核實 `completed/success`，frontend-build、synthetic-fixture-contracts、backend-build **三個 Job 全部 PASS**，包括實際產生 XLSX 的永久 Python 回歸測試；此 CI 不等於已在 Windows 跑 UI/DB E2E。
- **仍未完成**：使用者 Windows 復跑匯出器、實際 Excel preview/inspect、UI 從上傳→量價分析→跨頁刷新 Run、決標回寫人工審核／發布、權限及稽核 E2E；最後才是獨立 holdout accuracy。沒有資料庫 Migration、演算法與正式工項增加，test holdout 不得發布成 Approved history。
- 下一步最短路徑：`git fetch origin feature/1d-api-integration`；在 `integration/src-closure` 依序 cherry-pick `97558ce 3235696 0aca507 9f68b3a 71738d9 cfcce98 76b845f 3644d48 923b7d2 a5d749c`（若有本機變更或衝突立即停）；不重新 seed／不刪已存在的工作檔。之後 `python tools/graduation-synthetic/prepare_ui_case.py --source graduation-src-extreme-v3 --output graduation-ui-1121-01.xlsx --truth graduation-ui-1121-01-truth.json`、`node scripts/verify-ui-preflight.mjs --excel graduation-ui-1121-01.xlsx`；再進瀏覽器跑真正 UI 寫入。


### 2026-11-21 — 修正 Windows 合成 UI 來源路徑缺失，正式改為無資料夾即可匯出

- 使用者已成功 cherry-pick 上輪永久 CI 批次，Python `python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v` **2/2 PASS**；但其 Windows 工作目錄沒有 `graduation-src-extreme-v3/manifest.json`，以先前指定 `--source .\graduation-src-extreme-v3` 的命令執行時真實 **FAIL**（`[Errno 2] No such file or directory`），後續 `verify-ui-preflight --excel` 的 `ENOENT` 是 XLSX 未產生之連帶結果。原有 API 7/7、DB 4/4 唯讀 PASS 不受此錯誤影響。
- GitHub `feature/1d-api-integration` 修正 `tools/graduation-synthetic/prepare_ui_case.py` commit `de6a4f52fd3510164021216082bff0f21e729042`：`--source` 現在是可選；**省略** `--source` 時直接使用既有 `generate_irregular_excel.make_xlsx` 產生可上傳的 SRC/RC 多工作表示例 Excel、逐列 quantity/price/amount、SHA256、建案資料 JSON，完全不讀取任何外部 CSV、DB 或 API；如顯式指定不存在的來源則回報正確缺失，不默默轉用其他資料。
- 新離線 fixture 是 `SYNTHETIC_UI_ONLY_NOT_HOLDOUT_OR_HISTORY`；`eligible_for_training_history=false`、`is_accuracy_ground_truth=false`，含鋼筋、混凝土、模板、鋼骨和基礎示意數字；只能走 `/analysis-cases` 自行上傳功能，不得走正式決標回寫並批准歷史。**不代表真實工程參考值或任何模型準確度。**
- `test_prepare_ui_case.py` commit `29b2a1d092dd951b097b9dca40a1626f2d9084f6` 加入真正 subprocess 呼叫 Python CLI 的測試：無來源夾離線產 Excel/JSON、ZIP integrity、數量與金額、RC/SRC、no-overwrite／安全 metadata。執行於既有永久 `2a-build.yml`，沒有再建立 Workflow。CI run `44914577394` 在此提交上 `completed/success`；CI 測試成功仍**不能**等同 Windows 本機的 Excel 預覽、瀏覽器上傳、Run 計算或審核發布成功。
- 已同步 feature 分支 `README.md`、`docs/CURRENT_HANDOFF_2026-11-11.md`、`docs/RESEARCH_TRACEABILITY_2026-11-11.md`、`docs/WORKLOG.md` 以及 `docs/HANDOFF_CHANGE_REVIEWS.jsonl`，此輪 review commit `4602a38976a75e6f0d1e9d5724f65b9e3cc3c669`。
- **下一輪 Windows 命令**：先 cherry-pick `de6a4f52 29b2a1d0 a0c11e7 9e621c8 985602a 76fbed9 4602a389`；`python -m unittest discover -s tools/graduation-synthetic -p "test_*.py" -v`；`python .\tools\graduation-synthetic\prepare_ui_case.py --output .\graduation-ui-1121-01.xlsx --truth .\graduation-ui-1121-01-truth.json`（刻意**不帶 --source**）；`node .\scripts\verify-ui-preflight.mjs --excel .\graduation-ui-1121-01.xlsx`。若 XLSX 或 truth 已存在，必須使用新的輸出檔名；不可刪除舊成果。預期之前的 7/7 加上 Excel preview/inspect 2 PASS，但以使用者實際終端為準。
- 仍待本機真實 UI 流程：從 5174 建立此新 synthetic AnalysisCase→V1→執行數量和結構體大項價格→28+ 新 Run 跨刷新驗證；決標審核／發布須與 heldout 分離的可回滾測試環境；最後才做模型成效比較。無 DB schema/Migration/產學正式資料或演算法變更。


### 2026-11-21 — 本機 Excel 9/9 PASS；Windows 測試輸出 CP950/UTF-8 修正，UI Run 保存核對

- 使用者本機 `integration/src-closure` 成功 cherry-pick 前一組 `de6a4f52`～`4602a389` 7 commits（本機 `e6af81a`），實際生成 `graduation-ui-smoke-1121-02.xlsx` 及 truth JSON：SYNTHETIC_UI_ONLY_NOT_HOLDOUT_OR_HISTORY、住宅 SRC／臺中市、12,000 m²、基地 950 m²、12F/B2、2025-01，3 worksheets、15 detail rows。**這份 fixture 是純 UI smoke，不是 holdout 標準答案或可上傳 Approved History 的決標資料**。
- 使用者執行 `node scripts/verify-ui-preflight.mjs --excel graduation-ui-smoke-1121-02.xlsx`：5263 health、standalone policy、14 cases、210 參考案、鋼筋/混凝土 readiness、5174 proxy、Vue route、Excel preview 3 sheets/2 detail、Excel inspect 15 candidates/4 warning rows，實際 **9/9 read-only checks PASS**。4 warnings 需核對內容，不能標示資料無缺點。API/DB 身分 4/4 PASS 是之前使用者獨立執行的結果。
- 同輪 `python -m unittest discover -s tools/graduation-synthetic -p test_*.py -v`：**3 項中 2 PASS / 1 ERROR**。Windows 3.12 child process stdout 使用本地 CP950，test parent 設 `encoding=utf-8` 解碼，導致 background reader `UnicodeDecodeError: invalid continuation byte` 和 `completed.stdout=None` 後續 `json.loads(None)` TypeError。**不是 XLSX 產生或 API 解析錯**，因使用者單獨直接產生 Excel 和 API preview/inspect 均成功。
- 在 GitHub `feature/1d-api-integration` 修正 `tools/graduation-synthetic/test_prepare_ui_case.py` commit `79af4b822b523d8843d353f5b6fcd5144381f473`：只對該測試子程序 `env=os.environ.copy(); env["PYTHONIOENCODING"]="utf-8"`，與 parent `encoding="utf-8"` 對齊，不修改使用者 Windows 全機環境、正式程式碼或 DB。
- 為接續完整 UI 驗收，不建立臨時腳本，改擴充原本永久 `scripts/verify-ui-state.mjs` commit `d6b3fb1463111e7c502d31f4657c47455e8d8d5a`：新 `--case-id <ID>` 會在 55433 Docker/DB/API 四項唯讀核對後，額外要求 `SYNTHETIC-UI-驗收-` 開頭、目前版本同時具備 Completed Quantity 及 MajorPrice:結構體工程 Runs，並逐筆用 GET 讀回結果；成功為 5/5。零 POST、零 DB 寫入、不能取代人類瀏覽器操作或模型準確度驗證。
- feature 分支已同步 `README.md`、`docs/CURRENT_HANDOFF_2026-11-11.md`、`docs/RESEARCH_TRACEABILITY_2026-11-11.md`、`docs/WORKLOG.md`、`docs/HANDOFF_CHANGE_REVIEWS.jsonl`；最新審查 commit `0316939010def4b71a870e2a347ad3e1f8df4b9c`。沒有新 CI/CD Workflow；仍沿用 `.github/workflows/2a-build.yml`，新測試修正與 state script 的 CI runs `44914884628`、`44914939982` 在該各自 head **completed/success**，最後的文件 head `031693901` run `44915011422` **已最終 completed/success**；永久 `2A Build Validation` 前端／後端／Python synthetic fixture contracts 均通過。GitHub CI 通過不等於 Windows 本地 Python 修正已實測或 UI 操作通過。
- 下一步：使用者安全 fetch/cherry-pick 最新 7 commits `79af4b82 d6b3fb14 3097c017 64814953 4129942d 4ef8edcf 03169390`；只需重跑 Windows Python unittest，**不用重建 Excel、也不必重跑 9/9**。直接進 5174 `/analysis-cases`，點「新增待偵錯案件 → 自行上傳」，填上述原 fixture metadata，明確只勾 `結構體明細` 與 `基礎及地下工程`，先人工檢查4條警告，再「建立案件與 V1」。成功後執行「數量偵錯」及大項「結構體工程 → 價格異常」，刷新並檢視歷史 Run，再以 `node scripts/verify-ui-state.mjs --case-id <新案件ID>` 驗證**同一 DB 持久化**。這個 write E2E 還未執行；決標草稿／發布與 Audit 仍未驗收，準確度最後進行。不得將 pure UI smoke workbook 發布成歷史。


### 2026-11-21 — Case #15 真正 UI 上傳和量價分析畫面已驗證；四筆材料相關排除需人工釐清
- 使用者提供 `http://127.0.0.1:5174/analysis-cases/15` 實際瀏覽器截圖，明確證實建立 `SYNTHETIC-UI-驗收-graduation-ui-smoke-1121-02`、自行上傳 V1、**15 筆工項**，數量偵錯（鋼筋/混凝土）結果顯示、結構體工程價格分析結果顯示並提示已保存 `Run #31`。SRC、住宅、臺中市、12,000m² 樓地板、950m² 基地、12F/B2 與輸入 fixture 一致。**已完成 UI 畫面層實際操作**，但尚未由獨立 5/5 API+DB 唯讀腳本驗證這兩筆 Run 的刷新持久化。
- UI 價格結果：結構體工程 29,268,000 元、每坪 8,062.81，對應合成歷史 P15/P50/P85 每坪 28,591.65／28,718.02／39,487.84，8 參考案、ESS 6.25、Low。結構體測試標單 10 行逐列 quantity×unitPrice 加總正好 29,268,000，靜態對照**大項價格金額一致**；Low 不是舞弊或真實公司估算精度證據。
- UI 數量結果：鋼筋 38,000kg、混凝土 3,650m³，兩類各 8 參考案。原 `prepare_ui_case.py` 示意明細鋼筋總計 130,000kg、混凝土 5,450m³。根據目前實際 `TenderImportInspectionService.ClassifyQuantityCandidate`、`TwoAPreprocessService.BuildItem`、`TwoAQuantityAnalysisService`，**三筆含「加工／組立／綁紮／工資」的鋼筋行（42,000+32,000+18,000kg）及一筆「預拌混凝土澆置」（1,800m³）被排除**。故納入量=38,000kg/3,650m³，正好對應之前 Excel inspect 的 4 warning rows。這是保守名稱分類，不是加總算術錯誤；但複合工項未證實一定只有勞務，且部分「鋼筋施工」「泵送與搗實」目前仍被納入，**需要材料／服務語義確認及 UI 清楚呈現排除理由**，避免錯把納入量當整案總材料量。不擅自為消掉 Low 調模型或放寬關鍵字。
- 此輪程式碼與 DB **未修改**；已實際提交 feature `docs/CURRENT_HANDOFF_2026-11-11.md`、`docs/RESEARCH_TRACEABILITY_2026-11-11.md`、`docs/WORKLOG.md` 與 `docs/HANDOFF_CHANGE_REVIEWS.jsonl`，審查 commit `9952a38d8aa766aa98037d3248448270b14db27c`。
- **下個唯一必要驗證點**：使用者從專案根目錄，在現有 5263→隔離 55433 DB 活躍的情況執行 `node .\scripts\verify-ui-state.mjs --case-id 15`；只讀、預期若確有已儲存之 Quantity+MajorPrice:結構體工程 同版本 Run 則回報 5/5。若失敗保留原始 Run 與錯誤；不得重傳已建立的 V1 或重 seed。再從頁面「歷次偵錯」重開結果／刷新確認。決標及正式來源認證、真實精度另驗。


### 2026-11-21 — 使用者 Case #15 隔離資料庫實測 5/5 PASS；增加唯讀工項排除原因介面
- **使用者 Windows 真實結果**：`node scripts/verify-ui-state.mjs --case-id 15` 全部 **5/5 isolated read-only checks PASS**：唯一 Docker SRC isolated database (127.0.0.1:55433)、5263 API 對應 55433 全部 **15 案** ID／名稱指紋一致、Approved 合成歷史參考群 **210 案**不變、DB **15 版本／32 Runs** 可查、抽讀 **15** 份 Run payload；指定 synthetic UI #15 同版本 Quantity 與 MajorPrice:結構體工程 Run 皆能實際 GET 讀回。加上使用者提供的 UI V1 自行上傳、15筆工項、數量／價格結果畫面，**本輪 UI 上傳與分析保存的 E2E 已有實證**。但此 5/5 結果不是瀏覽器刷新點擊自動化、決標正式發布、權限或模型真實工程準確度。
- **已確認的解釋性風險**：case #15 15筆示意標單，原鋼筋名義 130,000kg、混凝土 5,450m³，但系統的 `TenderImportInspectionService.ClassifyQuantityCandidate` 與 `TwoAPreprocessService.Build` 依複合工項字樣排除3筆鋼筋(92,000kg)+1筆混凝土(1,800m³)；正式量分析僅納入 **38,000kg／3,650m³**；大項價格仍計入全部結構體工項，總價 **29,268,000元**。這是分類策略而非加總漏算，**並不代表被排除工項一定沒有材料**。資料源是人工合成 smoke，不是 holdout 或真實工程異常證據。
- **新相關修改，均在 GitHub `feature/1d-api-integration`，尚未 cherry-pick 本機整合分支／未 merge main**：
  - `崴正/Services/AnalysisCaseService.cs` commits `eae57e4d31cae064f1b352b94471b7602b9ce007`、`2bfb31664328c80d987ce32d47dd5758b6af736a`：只讀 `GetVersionQuantityScopeAsync`，從版本保存工項依與正式 `RunQuantityAnalysisAsync` 完全共用的 `ToPreprocessSourceItems` → `TwoAPreprocessService.Build`，以既有工項 ID、Excel sheet/row、quantity/unit、Included／Excluded／Pending、reason/normalized unit 回覆。畫面使用**現行規則重算**而非改寫已保存 Run 的快照，絕不當作舊 Run 的完整歷史判定依據。
  - `崴正/Controllers/AnalysisCaseController.cs` commit `3819ad1028129a04442c4933b241646fae17bca7`：唯讀 GET `/api/analysis-cases/{id}/versions/{versionId}/quantity-scope`，不 SaveChanges、不建新 Run、不觸碰 Approved history。
  - `frontend/src/views/AnalysisCaseDetailView.vue` commit `4f6ccc025c50fea4559cfff4465eff1583c5b172`：新增工項納入範圍摘要及可展開的排除／待確認清單、原 Excel sheet/row、數量/單位、排除理由；顯示材料相關名稱被排除筆數與人工審核提醒。API 無法連線時呈非致命警告，不影響載入既有 V1、已保存分析。
  - `tests/WorkbookParserTests/Program.cs` commit `3be3a5bb96840cc1214904b8c2a70fa44b07b640`：永久測試同源15列、4條 Excluded 候選、38,000kg／3,650m³、結構體價格 29,268,000元及排除理由。`scripts/verify-ui-state.mjs` commit `9c7ed7c85ecc0acf85001450047c0fa613c3057e`：既有 `--case-id` 再驗新 GET 的逐項合約與 #15 精確量，**新版後端才可取得預期 6/6**；單純執行不帶 ID 仍為4/4。無新暫時 CI/CD。
- **GitHub CI 實際驗證**：永久 `2A Build Validation` run `44918762420`（head `9c7ed7c85e`），`completed/success`；backend Release build + WorkbookParserTests、frontend vue-tsc + Vite、Node read-only scripts check、Python synthetic fixture contracts 三個 Job **PASS**。**未在使用者 Windows 重啟新 C# 後端，也未執行新 `quantity-scope` URL 或 6/6 本機驗證**，不得將 CI 通過冒充新 UI 已實測。
- **最新 CI 再核實**：正式 feature 最後交接審查 head `a27f850d356aa46b0f201dc2e672af3341e9014c` 的永久 `2A Build Validation` run `44918895956` 已 `completed/success`；無新臨時 Workflow。此結果仍不代表本機已重新啟動 5263 或已實際取得 6/6。
- **交接**：feature 已同步 `README.md`、`docs/CURRENT_HANDOFF_2026-11-11.md`、`docs/HANDOFF_CHANGE_REVIEWS.jsonl`（最新交接審查 commit `a27f850d356aa46b0f201dc2e672af3341e9014c`）；main 本檔為實際提交的跨分支交接索引。
- **下個驗證**：在使用者本機 `integration/src-closure` 安全 fetch + cherry-pick `eae57e4d 3819ad10 2bfb3166 4f6ccc02 3be3a5bb 9c7ed7c8 c155baad 9c94381a a27f850d`（若衝突停，保留 untracked 和 existing DB）。切勿直接 `git pull` 重置本機；因修改 C# **必須停止舊的 5263 進程、重新啟動相同 55433 isolated DB 的新版後端**，保持 5174 Vite proxy 5263；刷新原 `/analysis-cases/15` 並查看新卡片與四筆候選排除，執行 `node scripts/verify-ui-state.mjs --case-id 15` 期待 **6/6**，以前 5/5 不代替此新版檢查。不可重跑既有 32 Runs、重新上傳 V1、重 Seed、碰正式 DB；決標審核／稽核、真實模型準確度仍是未完成事項。


### 2026-11-21 — Windows 新版 quantity-scope 整合遇到 Git 文件衝突及後端 exe 鎖定
- 使用者交付本機完整 PowerShell 終端紀錄：在 `integration/src-closure` 依序 cherry-pick 新功能批次，**程式碼及測試檔前 7 筆成功**：`6f0d9ea`(AnalysisCaseService)、`9772d0f`(Controller)、`bb061d2`(說明修正)、`01688a3`(Vue UI)、另有 WorkbookParserTests 的測試 commit、`0e96db2`(永久 state checker)、`0b1119a`(README)。**第 8 筆 `9c94381`** 在 `docs/CURRENT_HANDOFF_2026-11-11.md` 遇到文字內容合併衝突；Git 停留在 cherry-pick，最後第 9 筆 `a27f850d` 未確認完成。不可直接再次執行同批 cherry-pick、`git reset --hard`、`--abort` 或無條件採用 --ours/--theirs（可能遺失交接）。
- 使用者在 cherry-pick 未完成時執行 `dotnet build 崴正/崴正.csproj -c Release`，真正 **FAIL** 主因：本機舊後端進程 **崴正.exe PID 53748** 持續占用 `崴正/bin/Release/net10.0/崴正.exe`，`MSB3026` 持續重試，最後 `MSB3027`、`MSB3021`，不是 C# compilation errors；另可見 `TenderImportInspectionService.cs:135 CS8604` nullable warning，未改、不視為本次致命問題。
- 同輪 `cd frontend; npm.cmd run build` 真實 **PASS**：Vue `vue-tsc --noEmit && vite build`，Vite 7.3.8，66 modules，1.65s；這驗證已 cherry-pick 的新版 UI build，**不能推論新 backend 已在 Windows 建置成功**。
- 已有 Case #15 上一輪 `verify-ui-state.mjs --case-id 15` 真實 **5/5 PASS**、15 cases、15 versions、32 Runs、210 歷史合成 approved；新版 `quantity-scope` API 的 Windows `6/6` **尚未執行**，不得誤報已驗收。
- **修復策略**：只解 `docs/CURRENT_HANDOFF_2026-11-11.md` 的 append-only 衝突、保留 ours 與 incoming Section 28，`git add` + `git cherry-pick --continue`，確認 sequencer 清空；以使用者已開啟之舊後端視窗 Ctrl+C 停止 PID 53748，或驗證 exe 路徑後精準停止該進程，再重新 `dotnet build -c Release`；在原已驗證的 55433 隔離 DB 連線環境重啟 5263，`node scripts/verify-ui-state.mjs --case-id 15` 目標 **6/6**，刷新 5174 查看新排除清單。不要重建、重 Seed 或上傳 synthetic V1。無需新增臨時 CI/CD。


### 2026-11-21 — 公開 Repository 前的 GitHub 分支盤點與 POC PR 清理
- 2026-11-21 由連接 GitHub 實際讀取 repository metadata：`YI-CHENLIN1204/BiddingSystem-2A` **當時 visibility=public**，default branch=`main`；僅有遠端三分支：`main`、`feature/1d-api-integration`、`feature/1d-detection-integration`。**公開狀態已存在，並非本次工具設定。**
- PR #1 `POC: visualize project-wide 1D to 2A data flow`（`feature/1d-detection-integration` → `main`）屬 2026-10-06 展示用的**非正式**隱藏 POC／不寫資料庫，改動只有 `frontend/src/router/index.ts`、`frontend/src/views/OneDIntegrationView.vue`；本次已**實際將 PR #1 關閉**（closed、unmerged），保留 GitHub PR 歷史以利追查。**遠端 POC 分支尚未刪除**；可透過 GitHub Branches UI 或由使用者執行 `git push origin --delete feature/1d-detection-integration`，不可將關閉 PR 說成刪分支。
- PR #2 `feature/1d-api-integration` → `main` 仍 **open、unmerged**，而且 `main` vs feature 有大量分岔（查詢時 feature ahead 671 commits、behind 208 commits、177 檔差異）。這個 feature 保存主要 Vue/ASP.NET 2A 系統開發，**絕不可把它當無用舊分支刪除或未經測試直接強制覆蓋 main**。本機 `integration/src-closure` 曾有交接文件 cherry-pick 衝突，最新是否已解決需先在使用者本機 `git status` 查實。下一階段將穩定整合功能到 main、跑永久 CI 及隔離 DB E2E，再刪 feature。
- 公開安全檢查進度：在 `main` 和 feature Git tree 中均存在 `course-version.zip` 舊版程式封存檔（約 1.9MB），**目前無法證明封存檔內沒有敏感資料**；另外存在開發設定、`.env.example`、容器測試配置、歷史 handoff/研究紀錄。只是初步路徑／部分現行文字檔掃描，**不是完整原始碼、壓縮包與全 Git 歷史的密碼／合作資料掃描**。刪 branch 或刪檔不會自動清除所有 Git 歷史和既有 public exposure；公開前需取得合作資料授權、檢查全歷史／ZIP、必要時撤回公開並旋轉已暴露之憑證。給組員看程式碼可改用 private repo 邀請 Collaborators；若需公開作品集，以去識別、單一乾淨提交的新展示 Repo 比原始產學 Private 開發歷史安全。
- 已完成：唯讀盤點與關閉舊 POC PR #1。未完成：遠端 branch deletion（目前 GitHub 連接工具不具該操作）、主功能 PR #2 merge、已公開歷史安全查核、任何 visibility 變更。本次**沒有**刪除遠端分支、覆寫 main 或修改資料庫與正式系統。


### 2026-11-21 — 工作區實際修復及 Windows 驗證；現有 5263 新端點仍 404
- GitHub 開發交接提交：`92eedf7ef19396b7d79eccb8e79adef01af4b8bf`，審查紀錄 LF 格式保全提交 `97e582cb971cb60f71ae1ca7b9b44556df426dd7`，分支 `feature/1d-api-integration`。更新主交接、研究回溯、新對話入口、WORKLOG 與 JSONL 審查；未合併開發程式到 main。
- **分清三種狀態**：桌面原 `integration/src-closure` HEAD `dadc7aa`，仍在最後 `a27f850d` 的 JSONL 衝突。另於可寫工作區 clone 重現並完成修復，recovery branch 本機 commit `ab32e344ef76f67e8c0134f0592ba5b74f136a1f`，完整保留 19 筆有效、無重複紀錄；此修復 commit 尚未發布 GitHub，也不代表桌面原工作樹已完成。
- Windows .NET SDK 10.0.301：API Release build **PASS，0 errors**；WorkbookParserTests **全部 PASS**（含 case15 工項/排除量/價格契約）；Python 3.12 合成 UI 回歸 **3/3 PASS**；兩個永久 Node 工具 syntax check **PASS**。核心來源與 a27f850d 相同；前端沿用整合副本已安裝 node_modules，未執行 npm ci。
- 前端標準 build 的 vue-tsc 通過，但預設 Vite config loader 因工作區上層目錄權限失敗；改 `npm.cmd run build --prefix frontend -- --configLoader native` 後 **PASS**（Vite 7.3.8，66 modules）。沒有修改正式設定/套件/CI。保留既有 CS8604 與 Parser build 的 EFCore.Relational MSB3277 警告，尚未修正。
- 本輪直接 GET：`/api/analysis-cases/15` **200**，currentVersionId=15；`/api/analysis-cases/15/versions/15/quantity-scope` **404**。永久 checker 因 Docker named-pipe 及 config 權限失敗，**新版 6/6 未完成**。不能把副本 build PASS 或前輪 5/5 套用到目前服務。
- 交接 gate `python scripts/check_handoff_review.py --base a27f850d356aa46b0f201dc2e672af3341e9014c` 在本機文件提交 **PASS（4 files/1 review）**；遠端舊 19 筆審查紀錄逐筆比對完整保留。
- 下個驗證：以使用者權限完成桌面最後提交、同一已核實 55433 隔離連線重啟新版 5263；確認新 GET 200 後跑永久 checker 6/6。DB、Migration、既存 Run、Approved history、演算法皆未改動。決標/稽核/實際模型準確度仍未完成。

- **本輪 CI 最終核實**：永久 `2A Build Validation` run `44921528280`（head `97e582cb971cb60f71ae1ca7b9b44556df426dd7`）已 `completed/success`。`backend-build`、`frontend-build`、`synthetic-fixture-contracts` 三個 Jobs 全數通過，含 Linux 乾淨 `npm ci` + 標準 `npm run build`；沒有新增 Workflow。此 CI 不改變桌面原工作樹衝突、5263 新端點 404 或本輪 Docker 權限阻塞，6/6 仍未完成。


### 2026-11-21 — 組員報告版本分支指定及雙 README 公告
- 根據 GitHub 現況：Repository 已 Public，default `main`，但 PR #2 `feature/1d-api-integration → main` 仍 Open／未合併；先前比較顯示兩者明顯分岔（feature 比 main ahead 673 / behind 210 commits）。組員要根據目前 2A 程式碼撰寫專題報告，**指定共享的 `feature/1d-api-integration` 分支**，不是現階段尚未整合最新功能的預設 main。此為「報告閱讀／開發分支」而非已釋出的 production release；正式報告應記錄固定 Commit SHA。
- 已**實際修改並提交** `main/README.md`（commit `c159f85669d4e98504764312a3fbcb5219e5b9a8`）、`feature/1d-api-integration/README.md`（commit `42eac3eeeb668f6c5c531167e6a2955025fc982d`）的最上方醒目提醒與分支超連結。 `main` 原 README 中「此專案維持 Private」與 GitHub 現況衝突，已改為公開風險注意事項。feature `docs/CURRENT_HANDOFF_2026-11-11.md` 另行同步記錄。
- 本輪是分支導覽／文件決策，**沒有**合併主程式碼、動過資料庫或新增 CI；未做新的 Windows/E2E 驗證。 `course-version.zip` 和完整歷史對外公開安全性仍未核准，須與合作方確認授權；GitHub Public 狀態非本輪修改。


### 2026-11-22 — 桌面最後 cherry-pick 已完成；目前對話尚未載入新增資料夾權限
- 使用者已將桌面 integration 及主 repo 加入專案資料夾。本輪直接讀取原 `C:\Users\User\Desktop\BiddingSystem-2A-integration`：分支 `integration/src-closure`、HEAD `5c0ae5c`（最後審查紀錄提交）、`git status --short` 只剩原有 6 個 untracked 測試／比較檔，沒有 UU；`CHERRY_PICK_HEAD` 不存在。**前述「原桌面仍在最後衝突」已過時，不得再重新 cherry-pick 或修同一衝突。**
- 目前工作階段 cwd 仍是原本的 Codex 暫存工作區。對原桌面 `docs/HANDOFF_CHANGE_REVIEWS.jsonl` 與主 repo `.git/worktrees/BiddingSystem-2A-integration/index` 嘗試只開 ReadWrite handle（未寫入任何位元組），兩者均 Access denied。新增資料夾尚未在本段對話提供可用寫權；不能宣稱可直接改原檔。
- HTTP 實測：5263 case15 GET=200；同版本15 quantity-scope GET=404。新版 API 重啟、Docker/DB 6/6 仍未完成；沒有啟動／停止原程序或修改 DB。
- 下一步：從已附加兩資料夾的本機專案建立新 Local／This computer 對話，integration 設為主要目錄；先核對實際寫權、Git HEAD/status 和 DB 身分，再停止舊 5263 並以原 55433 隔離連線重啟新版後端。保留既有 V1/Run/資料庫與未追蹤測試檔，不重 seed、不重算、不發布 smoke。


### 2026-11-22 — 合成準確度回測與144組對照實際完成；保留正式參數，兩項編譯警告已修
- 使用者本輪重新指定三個必要收尾工作包，**本次優先實作數值回測及對照**，不再受舊「accuracy永遠最後」段落限制。不重跑已完成的3條SRC來源API、9組source smoke或6組城市/基地敏感度，不重seed、不重傳既有13標單、不發布holdout。
- GitHub開發提交：`ab565eaaca905eb75f2bf2bdbdd764574ad2b61c`，`feature/1d-api-integration`；本輪12檔（11個受審查變更＋JSONL），2筆新審查紀錄且遠端原紀錄無刪除。**未merge main、未套回桌面或重啟原5263。**
- 已提交可讀報告 `docs/HOLDOUT_EVALUATION_2026-11-22.md` 與機讀摘要同名JSON；新增永久 `tools/graduation-synthetic/evaluate_live_holdout.py`、測試。來源既有SYNTHETIC v2／300建案／143700對齊明細，SHA與lineage核對；實際210train/45validation/45test，不是90個獨立test。正式5263 range API完成237個project/scope之Top8/完整池配對（474次只讀range POST），均通過reference ID／source train／SRC-only／數值/日期/面積及區間重現檢查。沒有建立cases/runs/history或修改settings，API case/settings前後快照不變；不是新Docker連線認證。
- **SRC test未注入非極端子集**：鋼筋n8，現行MAPE17.245%、coverage75%；混凝土n8，9.923%/75%；結構體價格n5，14.563%/60%。僅代表合成數值誤差；「未注入」不等工程正常，n小且不是時間順序預測。3個test案曾被舊paired/UI診斷，另提供排除後42案補充結果，不稱全新盲測。
- **參數對照**：六因子3組×TopK5/8/16/32×半衰期1/3/6/無×相似指數0/1/2，共144組；只用validation的相對interval score宏平均選擇，再評test。選出的40/25/10/15/5/5、K32、半衰3、指數1，使SRC鋼筋MAPE降至13.195%、混凝土7.937%，但SRC價格升至24.331%、coverage降至20%。**決策：維持正式25/30/10/15/10/10、K8與既有設定，不部署全域替代組，不依test再挑參數。** 替代組是已對齊API baseline的離線counterfactual，不是將144組寫入settings。
- **Precision/Recall/FPR不可識別**：13個paired XLSX/truth的hash已唯讀通過，只來自3案。全部variant仍manual_review_required，其cause_kind為可能合理的設計變異、非高報價證明的單價壓力或兩者混合；baseline無工程正常認證，不能自動當TN。JSON三指標維持null，這是標籤定義缺口，不能靠多跑API補出。
- **同批警告修復**：`崴正/Services/TenderImportInspectionService.cs` 對InspectionRow Unit null顯式轉空字串，保留分類與缺單位警示（CS8604）；`崴正/崴正.csproj` 顯式Relational10.0.5對齊既有EFCore，避免測試project採到10.0.4（MSB3277）。無Migration/schema/估算算法變更。
- **實測PASS**：Windows API Release **0 warnings/0 errors**；WorkbookParser全通過；Python **11/11**；兩個永久Node syntax PASS。交接gate首跑因Git quotePath將中文路徑轉義而FAIL，已改`scripts/check_handoff_review.py`使用NUL分隔並加入真實temp Git/core.quotePath=true測試；最終本機整批gate `--base 853e98d48c592e68b524c4fb4eee5a36a95e350e` **PASS：11 files/2 reviews**，遠端相對e644edb0的變更與review coverage亦核對一致。
- **永久CI最終PASS**：`2A Build Validation` run `44927779220`，head `ab565eaaca905eb75f2bf2bdbdd764574ad2b61c`，completed/success；backend-build、frontend-build、synthetic-fixture-contracts三Job全部success。不新增臨時workflow。
- **三包剩餘界線**：(1)合成數值回測已交付，分類Precision/Recall/FPR受真值缺口阻塞；(2)對照已交付並作不換正式參數的決策；(3)兩項編譯警告及交接工具問題已修、回歸與CI通過，但原機寫權/Docker、新5263 quantity-scope 6/6、既定完整系統整合/PR#2與最終版本仍未完成。不得寫「企業準確率通過」或「整個系統已結案」。


### 2026-11-22 — Supabase 現況唯讀盤點與跨裝置資料保存
- 使用者已確認目前 Supabase 畫面 `public.project_master` 的建案皆為模擬用途資料，不能以 Supabase UI 「PRODUCTION」標籤認定為崴正真實建案。使用者 Windows 先確認本機 55433 PostgreSQL 持久層為 Docker named volume `graduation-src-synthetic_graduation_src_pgdata`（`/var/lib/postgresql/data`），並使用 `pg_dump -Fc --no-owner --no-acl` 及 `pg_restore --list` 成功，另以 `docker cp` 實際保存備份 `bidding2a_graduation_src_20261122_014156.dump` 到 Windows 專案外 `Desktop/BiddingSystem-2A-backups`，檔案 5,907,064 bytes；尚未執行完整還原演練，SHA256 指令已下但結果未提供。**不可將備份上傳 Public GitHub。**
- 2026-11-22 透過已連接 Supabase 直接執行**純 SELECT 計數**確認現有雲端 Supabase 專案（與本機 55433 分開）：`public.project_master=10`，`public.analysis_case=1`，`public.analysis_run=24`，`public.final_bid_item=634`，`public.historical_transaction=23`。這是雲端即時讀取結果，**不同於**此前使用者本機 55433 read-only 5/5 的 `210 synthetic Approved / 15 analysis cases / 15 versions / 32 runs`。兩者資料並未自動同步。使用者另表示 Supabase 10 個建案皆為模擬資料；是否有來源與權限資訊需獨立審核，不據畫面自行推斷真實工程資格。
- 跨裝置需求：正式授權歷史與合成專題測試必須物理或明確邏輯隔離。**尚未選定、建立、還原或同步任何雲端新資料庫**。建議先備份現有 Supabase、比對雙方 EF/SQL schema 與來源資格，再由使用者授權選擇建立獨立 Supabase 測試 Project 或受控測試環境；本機 55433 `.dump` 應在隔離空環境做還原驗證，不能直接 `pg_restore` 覆寫當前雲端主分支，也不可把合成 Approved 視為實際已鑑真的歷史。多裝置共用應走後端 API + 私密 DB connection，禁止在公開 Vue/GitHub 放資料庫憑證。
- 這一輪沒有修改任何 PostgreSQL/Supabase 資料、Migration 或分析程式；是既有資料位置與備份狀態的唯讀盤點。11/25 交件期限仍需追查實際平台與上傳內容。


### 2026-11-22 — 2A Supabase 全量測試資料搬遷 DRY RUN 停止：實際 Schema 不同
- **E1 使用者 Windows 原始回報**：舊搬遷工具 `01-check-only.cmd` 真實檢查，來源 `bidding2a_graduation_src_20261122_014010.dump` 已通過 SHA256 `8C30A97A66B067191A5AAD17B7C34774C2601A33F75AB3423471AEC4E8816F2F` 與 `pg_restore --list`；雲端舊版 `public` 已成功備份至使用者 Downloads 下 `BiddingSystem-2A-migration-backups/supabase_before_replace_20261122_021719.dump`，備份 SHA256 `999761CC6613C47859DA0D47F290DB3EDF86AC4DFA7FCADD52C84A8A245A3866`。因 Schema mismatch 停止、exit status 1；**未修改雲端任何資料**，絕不可宣稱已完成 Supabase 搬遷。
- 檢查兩者都是 **17 張 2A public 資料表**；直接檢視使用者提供的 PostgreSQL Custom Dump TOC DDL，來源共 **165 個欄位**（許多 `text`、無精度 `numeric`）；經連接 Supabase 純 SELECT 核對現有雲端共 **173 個欄位**，其中8個雲端獨有且 nullable/defaulted：`analysis_bid_item.source_category1/2/3`、`analysis_bid_version.source_1d_project_id`、`final_bid_item.category1/2/3`、`item_dictionary.created_at`。另外雲端 `varchar(n)`、`numeric(p,s)` 對本機 `text`/較寬鬆 `numeric` 存在**真實相容性風險**，不能把第一輪錯誤當純格式假陽性或取消安全檢查。使用者明確同意**替換**現有 Supabase 2A 測試資料，不是合併；不可牽涉 Auth/Storage/其他非2A資料。
- 已在此對話提供新的 **`bidding2a-cloud-migration-compatible.zip`**（僅對話附件，未提交 Public GitHub）包含同一份 SHA256 已確認來源備份、重寫的 `migrate-bidding2a-cloud-schema-compatible.ps1`、`01-check-only.cmd`、`02-APPLY-OVERWRITE.cmd` 及 README。新增 whitelist 僅允許上述8個 nullable 雲端額外欄位；來源 text→雲端 varchar 前逐欄檢查值長度、numeric→限精度前逐欄核對不會改值；額外驗證原始 dump Schema 表/欄及 17 張 TABLE DATA；只有經再次確認、已備份雲端及輸入 `REPLACE-2A` 後才用 public 業務表單一 Transaction 執行 data-only COPY/驗證 count。新 SQL 排除非交易性的 `setval()`，改用 Transaction 內 `ALTER SEQUENCE RESTART`，對 Auth/Storage 不做變更。
- **驗證界線**：已檢查 ZIP 完整性、來源 dump 雜湊、與現有 Supabase schema 的8個欄位來源；**新版腳本尚未在 Windows Docker + Supabase 真實執行，DRY RUN/Apply 均 NOT RUN，並未修改雲端資料**。如新檢查仍 FAIL，繼續 fail-closed，須診斷實際長度／精度／FK/Check，不得直接略過。覆蓋後才重新核對 `project_master` 等全17表筆數、API 讀回，且可回復原雲端備份。
- 連接 Supabase `list_tables` 同時回報全部17張 public 業務表 **RLS disabled**（高風險）；本輪未擅自啟用 RLS，以免破壞現有 API，後續需釐清 Supabase Data API 權限及使用者 AuthN/AuthZ 後再訂政策。不能讓正式敏感資料在未授權狀態存入可供 anon/authenticated 存取的資料表。


### 2026-11-22 — Supabase 搬遷工具第三輪：空表 COPY 被誤判為缺表
- Windows 第三輪一鍵搬遷工具 `bidding2a-ONE-CLICK-existing-supabase.zip` **實際執行失敗**：來源檔 SHA256 `8C30A97A66B067191A5AAD17B7C34774C2601A33F75AB3423471AEC4E8816F2F` 與 `pg_restore --list` 通過；來源備份列數 `project_master=210`、`analysis_case=15`、`analysis_run=34`（這份最新備份的 run 數較前輪驗證 32 高，不能用舊數覆蓋現值）；雲端原資料再次成功備份 `supabase_before_replace_20261122_025648.dump`（SHA256 `EB7E1680E9B4791FA00C8D6C5D8F0CCED5A6C6C40C1BC70BAA732C1FBADC3AC2`）；COPY 欄位對應通過；Python 驗證函式卻回報 `Incomplete COPY data or missing public tables`。未到輸入 `REPLACE-2A` 與 transaction，雲端沒有變更。
- 實際檢查附屬 `validate_2a_copy_values.py` 找到確定程式邏輯錯誤：它只在讀到某表非空資料列時增加 `rows`，最後用 `len(rows)!=17` 判定缺表，導致合法空表即誤報。修正為**每看到合法 COPY header 就初始化 rows[table]=0**，另用 `copy_tables` 集合嚴格檢查 17 張、缺表、重複表，不取消 varchar 長度/numeric 精度檢查。修正程式已通過自造17表含14空表、259非空資料列的測試，也通過刻意缺表拒絕測試；Python 語法檢查、ZIP 完整性及內附原始 dump SHA256 通過。
- 修正包 `bidding2a-ONE-CLICK-FIXED-empty-table.zip` 已在聊天中提供，內含來源 dump + 修正後的 Python 值驗證 + 原 PS 搬遷程式 + CMD。**修正版尚未由使用者在 Windows 執行，因此雲端覆蓋仍是 NOT RUN / 未驗證，不能宣稱雲端現在有210筆。** 目前使用連接 Supabase 唯讀查證仍為10 projects、1 case、24 runs、634 final bid items。
- 本修正只在對話附件，未修改應用程式 GitHub 版控的 API/Vue/Schema 或 Migration；更新本交接是為防止之後重複錯誤／誤以為成功。雲端17張 public 表 RLS 尚未啟用，須後續進行權限風險修正。


### 2026-11-22 — 已驗證 Supabase 合成歷史搬遷成功；回寫字典、單位與連線待驗
- 使用者提供 Supabase Table Editor 截圖看到 210 records（`project_master` SYNTHETIC 案）。本輪**透過已連接 Supabase 即時純 SELECT** 獨立確認：`project_master=210`、其中 `history_status='Approved'=210` 且名稱含 `SYNTHETIC` 或「合成」=210；`final_bid_item=101166`、`material_id IS NOT NULL=101166`、`mapping_status='Manual'=101166`、`historical_transaction=101166` 且涵蓋210建案；`material_master=100`、`item_dictionary=0`、`unit_master=11`、`unit_category=11`、`analysis_case=15`、`analysis_bid_version=15`、`analysis_run=34`、`audit_log=15`。比先前雲端10個案、1個case、24 runs 明顯已替換。**資料已在 Supabase，無需重建或重新回寫這210案；但本輪沒有驗證使用者 Windows 搬遷程序結尾成功碼，也尚未確認 ASP.NET API 已改連線。**
- 所有100種材料已有合成歷史交易，來源決標明細 `mapping_status=Manual` 是既有合成資料標記；因 `item_dictionary=0`，**絕不能解釋為真實已逐筆人工確認或已學會下次自動對應**。程式（feature/1d-api-integration）`崴正/Services/FinalBidImportService.cs` 只靠 `ItemDictionary.Keyword` 在工項名稱／規格 substring 命中並以長字優先，沒有字典時新標單進 `Pending/NO_DICTIONARY_MATCH`；`MaterialMappingService.UpdateMaterialMapping` 人工對應會建立／更新 `item_dictionary` 並記 audit；`StandardMaterialService` 可建立標準材料；`UnitConversionService` 使用資料庫主檔，只允許同單位，或同一 allow_conversion 類別有倍率的換算。
- 唯讀細查現有單位皆為 `SYN-*` 類別、`allow_conversion=false`，11個具名單位分別為 `只、式、座、組、處、樘、點、kg、m、m2、m3`。目前不支援新來源單位 `噸、公斤、㎡、m²、立方公尺` 等自動換算／同義用語（需依單位主檔實際新增及測試，避免改寫現有單位ID/造成101166筆FK影響）。目前 `detection_category=2`、`detection_category_material_map=2`，對應鋼筋／混凝土；`material_master` 已存在「結構鋼骨」但尚未列為正式 detection_category map，因此不表示鋼骨正式估算功能已開啟。
- 以 `lower(btrim(item_name))` 粗規則檢查來源 `final_bid_item`：共41373個不同名稱及41373個(名稱,材料ID)配對，同名多材料衝突0（僅此合成資料內，不保證外部資料無衝突）；不能把41373個包含樓層／設計條件的原工項長名稱全數直接灌字典，會造成高基數過擬合及廣義contains誤判。建議先在隔離測試環境審閱少數穩定關鍵字＋規格＋單位，改善有信心/人工確認工作流，驗證新標單 auto/pending 效果後才導入字典。
- 遠端 `feature/1d-api-integration` `崴正/Program.cs` 使用 `ConnectionStrings__DefaultConnection` 讀取 DB 連線，現階段暫用 `Pooling=false`；`compose.yaml` 透過 `DB_CONNECTION_STRING` 注入。前端 Vue 不應存資料庫密碼，後端 API 才能連 Supabase。**切換 Windows 5263 API 之前**需確認既有啟動程序仍是本機 55433，停止舊程序，從正確工作樹以 session env 注入 Session Pooler 5432 的雲端連線，啟動後用 `GET /api/projects`／個案／估算唯讀驗證。沒有本機 API 重啟證據就不可聲稱已切換。
- 系統設計仍為上傳最終標單→Draft→字典預對應/人工審查、單位及數據品質→PublishHistory Approved→寫入歷史與稽核；已 Approved 不得直接改對應，需 Reopen。**尚未進行實際瀏覽器的決標回寫/UI E2E，也未以雲端後端重跑驗證**。建議回寫 UI 驗收、標準材料/單位資料品質盤點、字典可重用性測試，隔離回歸後再正式提交/新增建案；防止真實資料混入合成 Approved training pool。雲端17張 public 2A表先前 RLS Disabled 的權限問題仍未修，使用者需在對外部署前處理。
- 本輪只做 Supabase `SELECT`、GitHub 源碼與手動交接文件更新；**沒有修改雲端任一筆資料、程式碼或 Migration**，沒有重新 seed 或重傳合成資料。


### 2026-11-22 — Windows 5264 API 實際連上 Supabase 的讀取驗證
- 使用者提供 Windows PowerShell 實測截圖：以 `ConnectionStrings__DefaultConnection` 連線現有 Supabase Session Pooler，`ASPNETCORE_URLS=http://127.0.0.1:5264`，`dotnet run --project .\\崴正\\崴正.csproj --no-launch-profile` 成功啟動，console 顯示 `Now listening on: http://127.0.0.1:5264` 且 EF Core Database Command SELECT project_master/final_bid_item/historical_transaction 成功；另一個 PowerShell 以 `(Invoke-RestMethod "http://127.0.0.1:5264/api/projects").items.Count` 實際收到 **210**。這是**後端讀取驗證 PASS**，與 Supabase 上已透過直接 SELECT 確認210個合成Approved專案相符。
- 前端 Vite 預設 `5174`、`frontend/vite.config.ts` 可用 `VITE_API_PROXY_TARGET=http://127.0.0.1:5264` 開發期代理新API；**尚未實際重啟前端、確認瀏覽器操作、執行正式決標回寫／材料字典／單位 E2E、核對估算結果或跑完6/6 quantity-scope checker**。新5264目前只是暫時工作階段連線，非持久部署；不表示舊5263已關閉或切換。
- 此驗證使用現有 Windows 版本，啟動可能仍顯示 `TenderImportInspectionService.cs` 的 CS8604 警告；此前 GitHub feature 已有警告修正，但不能因為遠端CI通過就宣稱桌面版已同步。
- 本輪僅記錄已驗證事實，無Schema/Migration/資料或API原始碼變更。繼續保留現有 Supabase 資料的合成來源標記、回寫與使用者正式資料隔離、密碼不得進前端與版控，及17張 public 業務表 RLS未啟用的安全待辦。


### 2026-11-22 — 前端 Vite 5184 → 後端 5264 → Supabase 210 筆讀取路徑 PASS
- 使用者在 Windows `C:\\Users\\User` 的 PowerShell 實際執行 `(Invoke-RestMethod "http://127.0.0.1:5184/api/projects").items.Count`，回傳 **210** 且無錯誤。此證據與前一輪 `5264/api/projects=210`、透過 Supabase 直接 SELECT `project_master=210` 互相核對，確定**開發期 Vite 代理讀取路徑** 5184 → 5264 → Supabase PASS；Vite 在 5174 衝突後以 5184 啟動。未修改任何雲端資料或 210 個合成 Approved 專案。
- 驗證界線：這僅證明代理 GET／API 連線；**尚不等於瀏覽器 UI 畫面全部通過，也未測試估算、異常、決標上傳、字典、單位、Draft/Publish/Reopen、稽核權限或完整 E2E**。下步先在 `http://127.0.0.1:5184` 唯讀驗收建案管理、待偵錯案件、估算頁面、決標回寫頁面與操作紀錄；避免在共有的 Supabase 對既有 Approved 合成訓練資料直接做破壞性寫入，寫入 E2E 須建立可回復、明確隔離測試案件並核對前後資料數量。
- 遠端 `feature/1d-api-integration` 的 `frontend/vite.config.ts` 支援 `VITE_API_PROXY_TARGET`，測試時設定為 `http://127.0.0.1:5264`；目前是 Windows 當前終端暫時設定，**並非持久部署或固定前端 API 連線**。不要將含密碼的 DB connection string 寫入前端、公開 GitHub 或示例。
- 本輪僅更新交接文件，沒有程式碼、資料庫、Migration 或回寫模型更動。Supabase 17 張公開 schema 表 RLS disabled 的安全待辦仍未處理。
