## 專案用途

TryDongle 是一個 ASP.NET Core 8 API，透過 HASP dongle 驗證授權狀態。

- `GET /Unlocked`：不受 LicenseGate 保護
- `GET /Locked`：受 LicenseGate 保護，需授權有效
- `POST /Unlocked/relogin`：手動重新登入 dongle session
- Swagger：`http://localhost:12300/swagger/index.html`

## 前置需求

VendorCode及套件由廠商提供，需自行向廠商購買或取得測試金鑰，透過廠商提供的Toolkit設定後，方可進行後續步驟。

## 步驟 1：建立必要檔案

### 1.1 建立 `env/production.env`

在專案根目錄建立 `env/production.env`：

```env
License__Enabled=true
License__VendorCode=<請填入廠商提供的 VendorCode>
```

必要時也可建立 `env/dev.env`，格式相同。

### 1.2 引用廠商提供的套件

此處在專案根目錄建立 `DonglePackage/`，並放入nupkg套件。

完成後執行`dotnet restore`

## 步驟 2：啟動方式（二選一）

### A. Docker Compose

在專案根目錄執行：

```bash
docker compose up -d --build
```

服務預設對外 port：`12300`。

### B. 原始碼直接跑

在專案根目錄執行：

```bash
dotnet run --project TryDongle.API
```

啟動後預設 URL：`http://localhost:12300`。

## 步驟 3：功能驗證（API 測試）

### 3.1 健康檢查與 Swagger

- 開啟 `http://localhost:12300/swagger`
- 或使用：

```bash
curl http://localhost:12300/Unlocked
```

預期回應：

```text
Hello from UnlockedService!
```

### 3.2 測試受保護路徑 `/Locked`

```bash
curl -i http://localhost:12300/Locked
```

- dongle 有插入主機時，預期 `200 OK`，內容：`Hello from LockedService!`
- dongle 未插入主機時，預期 `503 Service Unavailable`，JSON：

```json
{"error":"dongle_unavailable","message":"License dongle is unavailable."}
```

### 3.3 測試重登入

```bash
curl -X POST http://localhost:12300/Unlocked/relogin
```

- 成功：`Re-login successful.`
- 失敗：HTTP 500 + `Re-login failed.`

## 常見問題

### Q1. `dotnet restore` 找不到 `hasp_net_core`

代表你沒有 `DonglePackage/` 內部套件來源，請向廠商索取。

### Q2. 啟動成功但 `/Locked` 一直回 503

請檢查：

- dongle 是否插在主機上
- `License__VendorCode` 是否正確
