# D072 真實資料核定與獨立驗證入場規則（空白規格；不是已核定資料）

## 來源分層
- SYNTHETIC：原住宅210/廠房126，或D062/D071合成場景；只可做受控工作流、算量假設及模型診斷。Approved/is_outlier不代表真實核定。
- REAL_UNVERIFIED：使用者提供原始標單但未核定最終sheet、同案版本、完整範圍或日期；僅可做解析/條件式價格參考。
- REAL_VERIFIED：原始檔及版本可追溯、工程身份及真值有獨立核定、已確認可用日期與範圍。按用途、結構、日期和工程群組拆分後才可判斷估算或異常驗證資格。
- UNKNOWN：來源未能識別；不得作真實訓練或真實測試。

## 私有清冊（每工程/版本一列；禁止把已填原始清冊提交公開repo）
`case_key,group_key,source_kind,private_source_ref,private_sha256,final_sheet,final_version_confirmed,project_type,structure_type,city,total_floor_area_m2,site_area_m2,above_floors,basement_floors,close_date,close_date_evidence,first_available_at,availability_evidence,verified_by,verified_at,scope,split,eligibility,block_reason`

- 日期分開保存：close_date應有結案或等效經核定來源；first_available_at為這份最終資料實際可取得時間。不能用檔案修改時間、開工日、今天或系統匯入/核定日倒填真實結案日。匯入時間僅表示系統中可觀察的時間，不自動證明首次可用。
- 同工程重複標單、不同版本與相似檔案必須歸同group；同工程不可跨訓練、校準、測試。已用於規則/價格校準的群組不可冒充獨立盲測。
- 原始工作表/列、數值選擇及工料口徑需保留，不以項目名稱猜測完整材料數量。未核定的值保持空白/UNKNOWN，不填0。
- 只有合格訓練史且結案、可用日期均嚴格早於評估基準時才進入候選；維持最低5有效參考案，不能把新案本身納入。

## 私有真值表（每工程×範圍一列）
`case_key,group_key,scope,truth_value,truth_unit,truth_source,quantity_scope_confirmed,price_scope_confirmed,truth_verified_by,truth_verified_at,anomaly_label,anomaly_reason,anomaly_label_source,anomaly_verified_by,eligible_estimation,eligible_anomaly,block_reason`

- 混凝土m3、鋼筋kg、指定結構體工程NTD分開核定。純工資不進材料量；可計價的純工資保留工程價。複合工項須有明確用量證據才納入。
- 異常標註必須獨立於模型P15/P85、is_outlier和紅燈，允許NORMAL/ABNORMAL/UNKNOWN；沒有標籤不等於NORMAL。人工注入單獨報告，不當真實異常。
- 固定每scope全部合格分母、棄答、覆蓋、誤差、共同基準、混淆矩陣及不確定性。原門檻不變。樣本不足不結案。
- 規劃下限示例：獨立同分布二項抽樣，若0次誤報，單側95% exact上界=1-0.05^(1/n)，至少59個真正正常獨立樣本才能使上界≤5%；若全部命中，至少29個真異常才使Recall單側95%下界≥90%。這只是完美結果的理論最低數，非新的結案閘門；有誤報/漏報或群組依賴需更多樣本，Precision亦受真實盛行率影響。多工項不能充作獨立工程。

## D072 現況與重播
- 已執行 scripts/research/d072_provenance_readonly.sql 的聚合SELECT；外層唯讀transaction wrapper供psql使用，未在connector執行。
- 既有336案無可核定真實工程；所有明細缺完整sheet/row locator，現有交易FK皆同案。不能由完整FK推論工程可信。
- 26份原始Excel曾於D065私有環境掃描；本輪Library可定位原始ZIP及D065證據ZIP、個別xlsx，但raw materialization被拒，不能重讀原檔或日期。已知10檔有可用價格候選、9保守來源群，不是9個已核定工程，不可當獨立盲測。
- 原始ZIP重新以當前對話附件提供或取得授權可讀路徑後，先做日期/最終sheet候選與群組核對，再用既有tests/E04PrivateReplay在可用.NET10私有環境重播；不傳公開CI。原始檔本輪未取得，日期與真值保持未核定。
