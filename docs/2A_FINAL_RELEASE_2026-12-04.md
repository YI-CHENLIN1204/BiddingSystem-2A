# 2A 專題展示正式版本交接 — 2026-12-04

## 版本與範圍

- 正式展示部署固定 `5d7e61ddf642c4f305c2cfd1cc071da5113fc16b`；舊版 a73d6ff 保留回滾。
- Vue 3 / TypeScript / ASP.NET Core / EF Core / PostgreSQL；僅 2A，圖面比對不在本次範圍。
- 正式服務 9973；337 案可讀，336 案為歷史價格可用參考（合成展示資料，不是獨立真實驗證樣本），最低參考數 5。
- 不部署 D161 額外效能修正 ea310f3；不合併研究分支至 main；以固定 SHA 為交付依據。

## 驗收紀錄

| 項目 | 結果 | 證據 |
|---|---|---|
| Docker split smoke | PASS | [47324540705](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/47324540705) |
| 合併料工範圍 | PASS | [47324540735](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/47324540735) |
| 核心人工審核 | PASS | [47324540720](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/47324540720) |
| E04 browser/HTTP | PASS | [47324540662](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/47324540662) |
| 核定及併發 | PASS | [47324540698](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/47324540698) |
| 預覽版面 | PASS | [47324540676](https://github.com/YI-CHENLIN1204/BiddingSystem-2A/actions/runs/47324540676) |
| 主機預演 | PASS | 使用者 D158 終端輸出 |
| 正式切換 | PASS | 使用者 D159 終端輸出，前後 337/336/5/ReadyForEstimation 一致 |
| UI 人工驗收 | PASS | 使用者 D162 截圖及 D163 明確確認全部驗收成功 |

UI 人工驗收包含前次清單；最後兩項依使用者確認，非助手獨立重播。正式環境自動回滾未觸發，不宣稱已實測。上傳 reset 經 Windows 路由介面 MTU 1500→1400 暫時調整後恢復，路徑根因與永久修復未確認。

## 研究結果獨立揭露

D067 受控測試（24 訓練/24 留出）：混凝土量 MAPE 12.07%、鋼筋量 13.21%、指定結構範圍價格 10.26%，三項算術平均 11.85%；不證明優於普通密度中位數。異常 Precision 93.18/92.74/93.14%、Recall 85.42/86.46/84.90%、FPR 50/54.17/50%（依同一範圍順序）；未達 90/90/5 原門檻。D153 兩真實目標對合成歷史的條件式價格 MAPE 51.77%，非正式獨立精度驗收。E02/E03 BLOCKED，#5 OPEN；E01 暫緩。不用部署或 UI PASS 代替研究精度 PASS。

## 收尾決策

使用者要求停止擴張範圍，現有展示版本凍結。沒有新增模型、資料、資料庫遷移或部署。後續僅在具體故障或新授權需求時啟動，研究若要正式驗收須先有獨立真值與可信歷史資格，不以新合成結果冒充真實驗收。舊版部署腳本不適用於再次直接升級；使用 D159 記錄的原 compose 和已保留 images 作回滾基礎。
