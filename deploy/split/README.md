# 2A 前後端獨立部署

Vue 靜態檔由 Nginx 提供，ASP.NET Core 只處理 API。Nginx 將同源的
`/api/...` 送到 API 的 `127.0.0.1:19973`。設定範例先在伺服器的
`127.0.0.1:29973` 試運作，可經 SSH 轉發至工作站同號埠。資料庫連線只由 API 使用。

## 產物

在 Git 工作樹執行下列命令。各自的輸出目錄必須尚未存在。

```bash
bash scripts/publish-split.sh frontend /tmp/2a-web
bash scripts/publish-split.sh api /tmp/2a-api
```

Actions 同樣輸出各自帶有 SHA-256 的壓縮檔。解壓前先執行
`sha256sum -c`，再以產物內的 `RELEASE_COMMIT` 核對版本。前端和 API 可來自不同
提交，更新前須確認相容的 API 契約。

## Linux 安裝與切換

1. API 產物解壓至 `~/2a-split/api/releases/<commit>`。將
   `~/2a-split/api/current` 指到該目錄。用權限 `600` 的
   `~/2a-split/api.env` 設定 `ConnectionStrings__DefaultConnection` 及
   `Standalone__Operator`、`Standalone__PasswordSalt`、`Standalone__PasswordHash`。
   使用新部署的專用驗證資料。單一操作員的 Basic 驗證參數沿用既有格式，hash 為
   PBKDF2-HMAC-SHA256，210,000 次，salt 16 bytes、hash 32 bytes，均以十六進位表示。
   使用現有服務的資料庫設定時，先逐項取用設定，避免把展示模式開關複製到 API。
2. 安裝 `2a-api.service` 至 `~/.config/systemd/user/`，執行
   `systemctl --user daemon-reload` 和 `systemctl --user enable --now 2a-api.service`。
   在主機用 `curl -fsS http://127.0.0.1:19973/health/live` 檢查 API。
3. 前端產物解壓至 `/srv/2a/frontend/releases/<commit>`。將
   `/srv/2a/frontend/current` 指到該目錄，並確認 Nginx 可讀取靜態檔。
   將 `nginx.conf` 安裝為該主機的獨立站台設定，先執行 `nginx -t` 再重新載入 Nginx。
   這一步需要該主機上可管理 Nginx 的帳號。
4. 透過現有 SSH 存取轉發 `29973`，以 `127.0.0.1:29973` 開啟候選網站。
   從同一入口檢查案件頁重新整理、Excel 上傳、量價分析、人工核定、發布及稽核。
   寫入驗收使用專用資料庫。
5. 可對既有 HTTPS 入口切換路由，或由 Nginx 在 `9973` 啟用 TLS。對外 HTTPS
   站台的 API upstream `Host` 使用固定的 `127.0.0.1`。將 API 環境中的
   `Standalone__ProxyOrigin` 設成瀏覽器所見的 HTTPS origin，例如
   `https://2a.example.org:9973`，省略尾端斜線。TLS 憑證、網域、正式資料庫及公司
   登入／角色權限依實際環境驗收。Basic 帳號僅支援單一操作員。

保留前一版的兩個釋出目錄及原本的 Standalone service。要更新或回滾前端時，
以同目錄 rename 原子替換前端的 `current` 符號連結。更新或回滾 API 時，同樣
替換 API 的 `current`，重啟 `2a-api.service` 並確認健康檢查。若首次切換
`9973` 失敗，撤下新站台對該埠的監聽，再啟用原 Standalone service。

## 驗證

`bash scripts/smoke-split.sh /tmp/2a-web /tmp/2a-api` 使用實際 Nginx 和 API 驗證
前端路由、靜態檔、存取控制，以及重啟 API 時前端仍可載入。Actions 另外以隔離
PostgreSQL 與合成 Excel 驗證完整 HTTP 寫入和分析流程。
