# Hệ thống OJT — Quản lý thực tập tốt nghiệp

Hệ thống quản lý thực tập tốt nghiệp cho Khoa Công nghệ số (UTE).

## Công nghệ

| Lớp | Công nghệ |
|-----|-----------|
| Backend | ASP.NET Core Web API (.NET 8 LTS) — Clean Architecture |
| ORM | EF Core 8 + Npgsql |
| Database | PostgreSQL 15 (Docker) |
| Auth | JWT (access 30' / refresh 7 ngày) + BCrypt |
| Validation | FluentValidation 11 |
| Cache / khoá đăng nhập | Redis 7 (tự fallback in-memory khi Redis tắt) |
| Email | SMTP — MailHog khi dev, Gmail khi chạy thật (cấu hình `Smtp:*`) |
| Job nền | `BackgroundService` nhắc hạn nộp (chu kỳ 12 giờ) |
| Đóng gói | Dockerfile + docker-compose (postgres, redis, mailhog, api, **web**, pgadmin) |
| Frontend | React 18 + TypeScript + Vite + Ant Design 5 (nginx phục vụ bản build) |

## Cấu trúc repository

```
.
├── backend/
│   ├── Ojt.sln
│   ├── Dockerfile               # đóng gói API (.NET 8)
│   ├── src/
│   │   ├── Ojt.Domain/          # Entity, hằng số, BaseEntity
│   │   ├── Ojt.Application/     # DTO, interface, validator
│   │   ├── Ojt.Infrastructure/  # EF Core, JWT, BCrypt, audit, nghiệp vụ P2–P5
│   │   └── Ojt.Api/             # Controller, middleware, Program.cs, Test Console
│   └── tests/Ojt.UnitTests/     # xUnit
├── frontend/
│   ├── Dockerfile               # build Vite → nginx
│   ├── nginx.conf               # SPA fallback + proxy /api → api:8080
│   └── src/                     # React Router + Ant Design (8 vai trò)
├── database/
│   ├── schema.sql               # DDL 33 bảng PostgreSQL
│   ├── seed.sql                 # Dữ liệu mẫu (8 tài khoản, đợt OJT, rubric...)
│   └── migrations/              # Script nâng cấp cho volume đã có dữ liệu
├── docker-compose.yml           # postgres + redis + mailhog + api + web + pgadmin
└── OJT_v4_ERD.mdj               # Nguồn ERD (StarUML)
```

## Chạy dự án

### 1. Hạ tầng

Chạy **toàn bộ stack** bằng Docker (PostgreSQL + Redis + MailHog + API + pgAdmin):

```powershell
docker compose up -d --build
docker compose ps
```

Hoặc chỉ chạy hạ tầng để code API ở máy (khuyên dùng khi dev):

```powershell
docker compose up -d postgres redis mailhog
docker compose ps
```

| Dịch vụ | Địa chỉ | Ghi chú |
|---------|---------|---------|
| PostgreSQL | `localhost:5433` | db `ojt`, user/pass `postgres`/`postgres` |
| Redis | `localhost:6379` | đếm số lần sai mật khẩu, khoá 15 phút |
| MailHog SMTP | `localhost:1025` | API dev nhận mail |
| MailHog UI | http://localhost:8025 | xem thư đã gửi |
| pgAdmin | http://localhost:5050 | `admin@ute.udn.vn` / `admin` |
| API (khi chạy bằng compose) | http://localhost:5080 | Swagger `/swagger`, Test Console `/test` |
| Web (khi chạy bằng compose) | http://localhost:5081 | bản build React phục vụ bằng nginx |

> Lần đầu tạo volume, PostgreSQL tự nạp `database/schema.sql` + `database/seed.sql` (mount vào
> `/docker-entrypoint-initdb.d`). Volume đã có dữ liệu thì **không nạp lại** — muốn nạp lại phải xoá volume
> (mất dữ liệu) hoặc chạy tay lệnh ở mục 2.

### 2. Nạp schema + dữ liệu mẫu
```powershell
# Dùng docker cp + psql -f để giữ nguyên UTF-8 (Get-Content | docker exec sẽ làm hỏng tiếng Việt)
docker cp database\schema.sql ojt_pg:/tmp/schema.sql
docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/schema.sql

docker cp database\seed.sql ojt_pg:/tmp/seed.sql
docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/seed.sql
```

Volume **đã có dữ liệu** (không nạp lại schema) thì chỉ chạy các script nâng cấp trong `database/migrations/` theo thứ tự tên file:

```powershell
docker cp database\migrations\20261124_partial_unique_soft_delete.sql ojt_pg:/tmp/mig.sql
docker exec -i ojt_pg psql -U postgres -d ojt -v ON_ERROR_STOP=1 -f /tmp/mig.sql
```

Kiểm tra: `SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='public' AND table_type='BASE TABLE';` → **33**

### 3. Backend

```powershell
cd backend
dotnet build

# Lần đầu: tạo cấu hình dev (MailHog + Redis) từ file mẫu
Copy-Item src\Ojt.Api\appsettings.Development.sample.json src\Ojt.Api\appsettings.Development.json

dotnet run --project src\Ojt.Api --urls "http://localhost:5080"
```

> `appsettings.Development.json` bị `.gitignore` (tránh lộ secrets); file mẫu dùng MailHog `localhost:1025`
> và Redis `localhost:6379`, không chứa mật khẩu thật. Khi chạy bằng `docker compose` thì cấu hình đã
> truyền qua biến môi trường, không cần file này.

- Swagger: http://localhost:5080/swagger
- Health: http://localhost:5080/health
- **Test Console (bấm chuột để test API)**: http://localhost:5080/test

### 4. Frontend

```powershell
cd frontend
npm install
npm run dev      # http://localhost:5173 — proxy /api sang http://localhost:5080
```

```powershell
npm run build    # tsc -b + vite build → frontend/dist
npm run lint     # oxlint
```

- Router dùng `react-router-dom` + `lazy()` code-split từng trang; Ant Design 5.
- Menu và nút hành động lọc theo vai trò; `RequireAuth` / `RequireRole` chặn URL sai quyền → `/403`.
- Token lưu `localStorage`, axios interceptor tự refresh; 401 hết hạn → tự đăng xuất.
- Chạy bằng Docker: service `frontend` (nginx) → http://localhost:5081, proxy `/api/` sang `api:8080`.

Màn hình theo vai trò:

| Vai trò | Khu chức năng |
|---------|---------------|
| Sinh viên | Tổng quan, bài tuyển dụng + ứng tuyển, phiên thực tập, nhật ký tuần, bài nộp, tờ trình DN ngoài, hồ sơ cá nhân, điểm của tôi, thông báo |
| Nhân viên DN | Tổng quan, bài tuyển dụng (đăng/sửa/đóng), hồ sơ ứng tuyển (mời PV/kết quả), phiên thực tập, duyệt nhật ký, chấm điểm quá trình, rubric |
| Giảng viên | Tổng quan, phiên thực tập, duyệt/đánh giá nhật ký, duyệt bài nộp, rubric, chấm điểm sản phẩm, điểm tổng kết |
| Giáo vụ / Admin | Toàn bộ: đợt OJT, duyệt bài tuyển dụng, phiên, lịch nộp, tờ trình, rubric, xác minh chứng chỉ, điểm tổng kết + dashboard + CSV, tài khoản, nhật ký hệ thống, thông báo |
| Lãnh đạo khoa / Trung khoa / Trung bộ môn | Xem toàn bộ (chỉ đọc): đợt, bài tuyển dụng, phiên, nhật ký, điểm tổng kết, thống kê điểm |

### 5. Test

**Unit test** (không cần Docker, ~5 giây):

```powershell
cd backend
dotnet test
```

**Smoke test API thật** (cần Docker + đã nạp schema.sql và seed.sql):

```powershell
cd F:\DATN
powershell -NoProfile -ExecutionPolicy Bypass -File backend\scripts\smoke-test.ps1
```

Script tự khởi động API ở cổng 5080, chạy **368 test case** (happy path + 401/403/404/409/422/423, phủ P1 → P5), dọn dữ liệu test + khoá Redis rồi tắt API. Kết quả mong đợi: `368/368 PASS`.

Unit test: **170/170 PASS**, build `0 warning / 0 error`.

| Tham số | Ý nghĩa |
|---------|---------|
| `-SkipStartApi` | API đã chạy sẵn ở terminal khác |
| `-SkipCleanup` | Giữ dữ liệu test lại để xem trong pgAdmin |
| `-BaseUrl` | Đổi địa chỉ API (mặc định `http://localhost:5080`) |

## Tài khoản mẫu (seed.sql)

| Email | Mật khẩu | Vai trò | Ghi chú |
|-------|----------|---------|---------|
| `admin@ute.udn.vn` | `Admin@2026` | Admin | Không phải đổi mật khẩu |
| `giaovu01@ute.udn.vn` | `GiaoVu@2026` | GiaoVu | Phải đổi mật khẩu lần đầu |
| `gv001@gv.ute.udn.vn` | `GiangVien@2026` | GiangVien | Phải đổi mật khẩu lần đầu |
| `sv001@sv.ute.udn.vn` | `SinhVien@2026` | SinhVien | Phải đổi mật khẩu lần đầu |
| `mentor01@gmail.com` | `Mentor@2026` | NhanVienDN | Phải đổi mật khẩu lần đầu |
| `lanhdaokhoa@ute.udn.vn` | `Ojt@2026` | LanhDaoKhoa | Chỉ xem toàn bộ, phải đổi mật khẩu lần đầu |
| `trungkhoa@ute.udn.vn` | `Ojt@2026` | TrungKhoa | Chỉ xem toàn bộ, phải đổi mật khẩu lần đầu |
| `trungbomon@ute.udn.vn` | `Ojt@2026` | TrungBoMon | Chỉ xem toàn bộ, phải đổi mật khẩu lần đầu |

Mật khẩu mặc định khi giáo vụ cấp tài khoản mới: **`Ojt@2026` cho mọi tài khoản** (`Auth:DefaultPassword`, không sinh ngẫu nhiên từng email) — người dùng phải đổi ở lần đăng nhập đầu.

### Dữ liệu demo cho giao diện

`seed.sql` chỉ có dữ liệu danh mục (đợt, lịch, rubric, tài khoản). Để có dữ liệu đầy đủ cho mọi màn hình, chạy script gọi API thật theo đúng luồng nghiệp vụ:

```powershell
# 1. Xoá dữ liệu cũ (tuỳ chọn) rồi nạp lại seed
$list = ((docker exec -i ojt_pg psql -U postgres -d ojt -t -A -c "SELECT tablename FROM pg_tables WHERE schemaname='public';") -split "`n" | ForEach-Object { $_.Trim() } | Where-Object { $_ }) -join ', '
"TRUNCATE $list CASCADE;" | docker exec -i ojt_pg psql -U postgres -d ojt
docker cp database\seed.sql ojt_pg:/tmp/seed.sql
docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/seed.sql

# 2. Tắt bắt buộc đổi mật khẩu lần đầu để script đăng nhập được
docker exec -i ojt_pg psql -U postgres -d ojt -c "UPDATE nguoi_dung SET phai_doi_mat_khau = false;"

# 3. Sinh dữ liệu demo (API phải đang chạy ở cổng 5080)
powershell -NoProfile -ExecutionPolicy Bypass -File backend\scripts\demo-seed.ps1
```

Kết quả: 3 bài tuyển dụng (1 đã duyệt, 1 trả về, 1 chờ duyệt), 1 hồ sơ ứng tuyển đã tiếp nhận, 1 phiên OJT, nhật ký tuần, lịch nộp + bài nộp, tờ trình DN ngoài đã duyệt, 2 chứng chỉ, kỹ năng/kinh nghiệm, phiếu chấm DN + GV, điểm tổng kết đã khoá 87.5, thông báo và nhật ký hệ thống. Script chạy lại an toàn (bỏ qua bản ghi đã có).

Muốn khôi phục trạng thái "bắt buộc đổi mật khẩu lần đầu" như seed: `UPDATE nguoi_dung SET phai_doi_mat_khau = TRUE WHERE vai_tro <> 'Admin';`.

## API đã có (P1)

| Method | Endpoint | Quyền |
|--------|----------|-------|
| POST | `/api/v1/auth/login` | Ẩn danh |
| POST | `/api/v1/auth/refresh` | Ẩn danh |
| POST | `/api/v1/auth/doi-mat-khau` | Đã đăng nhập |
| POST | `/api/v1/auth/dang-xuat` | Đã đăng nhập |
| GET | `/api/v1/auth/me` | Đã đăng nhập |
| GET | `/api/v1/nguoi-dung` | Admin, GiaoVu |
| GET | `/api/v1/nguoi-dung/{id}` | Admin, GiaoVu |
| POST | `/api/v1/nguoi-dung` | Admin, GiaoVu |
| PUT | `/api/v1/nguoi-dung/{id}` | Admin, GiaoVu |
| PATCH | `/api/v1/nguoi-dung/{id}/khoa` | Admin, GiaoVu |
| PATCH | `/api/v1/nguoi-dung/{id}/mo-khoa` | Admin, GiaoVu |
| DELETE | `/api/v1/nguoi-dung/{id}` | Admin, GiaoVu |
| POST | `/api/v1/nguoi-dung/import` | Admin, GiaoVu |

Quy tắc nghiệp vụ P1:

- **Bắt buộc đổi mật khẩu lần đầu**: tài khoản mới có `phaiDoiMatKhau = true` → mọi API bị chặn (403) trừ `/auth/doi-mat-khau`, `/auth/me`, `/auth/refresh`, `/auth/dang-xuat`.
- **Hạn đổi mật khẩu lần đầu 7 ngày** (`Auth:SoNgayDoiMatKhauLanDau`, cảnh báo sớm trước 2 ngày — `Auth:SoNgayCanhBaoTruocHan`): tính từ `ngayCapTaiKhoan` (thiếu thì lấy `ngayTao`). Quá hạn **chỉ cảnh báo, không khoá tài khoản**.
- Response `login`, `refresh`, `/auth/me` có thêm: `hanDoiMatKhau` (ngày hạn `yyyy-MM-dd`), `soNgayConLaiDoiMatKhau` (âm = quá hạn), `quaHanDoiMatKhau`, `sapHetHanDoiMatKhau`, `canhBao` (câu nhắc cho người dùng).
- Sai mật khẩu 5 lần → khoá tạm 15 phút (423); 10 lần → tài khoản `TamKhoa`. Mật khẩu cấp mới dùng chung `Ojt@2026`.
- **Import tài khoản từ Excel** (`POST /nguoi-dung/import`): màn hình Tài khoản người dùng có nút *Import từ Excel* → tải file mẫu `.xlsx` (2 sheet: `Tai khoan` + `Huong dan`), điền dữ liệu, tải lên để xem trước ngay trên trình duyệt rồi mới gửi. File tối đa 5MB / 500 dòng; dòng lỗi bị bỏ qua và báo theo đúng số dòng Excel, dòng hợp lệ vẫn được tạo; tải được file kết quả. Kiểm tra trùng email/CCCD/mã số cả trong file lẫn với dữ liệu đã có; tài khoản đã xoá mềm không chiếm khoá (unique partial `WHERE da_xoa = FALSE`).

## API đã có (P2 — đợt, tuyển dụng, ứng tuyển)

| Method | Endpoint | Quyền |
|--------|----------|-------|
| GET | `/api/v1/dot-ojt` | Đã đăng nhập |
| GET | `/api/v1/dot-ojt/{maDot}` | Đã đăng nhập |
| POST | `/api/v1/dot-ojt` | Admin, GiaoVu |
| PUT | `/api/v1/dot-ojt/{maDot}` | Admin, GiaoVu |
| PATCH | `/api/v1/dot-ojt/{maDot}/trang-thai` | Admin, GiaoVu |
| DELETE | `/api/v1/dot-ojt/{maDot}` | Admin, GiaoVu |
| GET | `/api/v1/bai-tuyen-dung` | Đã đăng nhập (DataScope) |
| GET | `/api/v1/bai-tuyen-dung/ky-nang` | Đã đăng nhập |
| GET | `/api/v1/bai-tuyen-dung/{maBai}` | Đã đăng nhập (DataScope) |
| POST | `/api/v1/bai-tuyen-dung` | NhanVienDN |
| PUT | `/api/v1/bai-tuyen-dung/{maBai}` | NhanVienDN |
| PATCH | `/api/v1/bai-tuyen-dung/{maBai}/duyet` | Admin, GiaoVu |
| PATCH | `/api/v1/bai-tuyen-dung/{maBai}/tra-ve` | Admin, GiaoVu |
| PATCH | `/api/v1/bai-tuyen-dung/{maBai}/dong` | NhanVienDN |
| DELETE | `/api/v1/bai-tuyen-dung/{maBai}` | NhanVienDN, Admin, GiaoVu |
| GET | `/api/v1/ung-tuyen` | Đã đăng nhập (DataScope) |
| GET | `/api/v1/ung-tuyen/{maHoSo}` | Đã đăng nhập (DataScope) |
| POST | `/api/v1/ung-tuyen` | SinhVien |
| PATCH | `/api/v1/ung-tuyen/{maHoSo}/moi-phong-van` | NhanVienDN |
| PATCH | `/api/v1/ung-tuyen/{maHoSo}/ket-qua` | NhanVienDN |

Quy tắc nghiệp vụ P2:

- `dot_ojt`: unique `(hoc_ky, nam_hoc)`; trạng thái `ChuanBi → DangDienRa → DaKetThuc → DaKhoa`; tổng trọng số DN + GV phải bằng 100; chỉ xoá được đợt `ChuanBi` chưa có bài tuyển dụng.
- `bai_tuyen_dung`: DN đăng → `ChoDuyet` (SV chưa thấy) → Giáo vụ **duyệt** mới hiện cho SV; có thể **trả về** kèm lý do (DN sửa xong quay lại `ChoDuyet`); bài đã duyệt không xoá được, chỉ **đóng**.
- `ho_so_ung_tuyen`: mỗi SV chỉ 1 hồ sơ / bài (unique `(ma_sinh_vien, ma_bai)`); SV apply nhiều bài khác nhau.
- Phỏng vấn: MVP chỉ hỗ trợ `ONLINE` (`TRUC_TIEP` → 422).
- **Trừ slot**: DN tiếp nhận SV → `so_luong_con_lai - 1` trong transaction có `SELECT … FOR UPDATE`, `phien_ban + 1`; hết slot thì bài tự `DaDong`; hết slot mà vẫn tiếp nhận → 409 và rollback.
- DataScope: SV chỉ thấy hồ sơ của mình, DN chỉ thấy hồ sơ nộp vào bài của mình; truy cập chéo trả **404**.
- Email: cấu hình `Smtp:*`. Khi dev dùng **MailHog** (`localhost:1025`, UI http://localhost:8025); khi chạy thật đổi sang Gmail (`smtp.gmail.com:587`, bật App Password) mà **không cần sửa code**. `Smtp:Enabled = false` thì chỉ ghi log và response trả `daGuiMail = false`.

Mọi response theo envelope:

```json
{ "success": true, "data": {}, "message": null, "errors": null, "traceId": "..." }
```

## API đã có (P3 — phiên OJT, nhật ký, bài nộp, DN ngoài, hồ sơ SV)

| Method | Endpoint | Quyền |
|--------|----------|-------|
| GET | `/api/v1/phien-ojt` | Đã đăng nhập (DataScope) |
| GET | `/api/v1/phien-ojt/{maPhien}` | Đã đăng nhập (DataScope) |
| POST | `/api/v1/phien-ojt` | Admin, GiaoVu |
| PUT | `/api/v1/phien-ojt/{maPhien}` | Admin, GiaoVu |
| PATCH | `/api/v1/phien-ojt/{maPhien}/trang-thai` | Admin, GiaoVu |
| DELETE | `/api/v1/phien-ojt/{maPhien}` | Admin, GiaoVu |
| GET | `/api/v1/nhat-ky-tuan` | Đã đăng nhập (DataScope) |
| GET | `/api/v1/nhat-ky-tuan/{maNhatKy}` | Đã đăng nhập (DataScope) |
| POST | `/api/v1/nhat-ky-tuan` | SinhVien |
| PUT | `/api/v1/nhat-ky-tuan/{maNhatKy}` | SinhVien |
| PATCH | `/api/v1/nhat-ky-tuan/{maNhatKy}/duyet` | NhanVienDN |
| PATCH | `/api/v1/nhat-ky-tuan/{maNhatKy}/danh-gia` | GiangVien |
| PATCH | `/api/v1/nhat-ky-tuan/{maNhatKy}/duyet-thay` | GiangVien |
| DELETE | `/api/v1/nhat-ky-tuan/{maNhatKy}` | SinhVien |
| GET | `/api/v1/lich-bao-cao` | Đã đăng nhập |
| GET | `/api/v1/lich-bao-cao/{maLich}` | Đã đăng nhập |
| POST | `/api/v1/lich-bao-cao` | Admin, GiaoVu |
| PUT | `/api/v1/lich-bao-cao/{maLich}` | Admin, GiaoVu |
| PATCH | `/api/v1/lich-bao-cao/{maLich}/khoa` | Admin, GiaoVu |
| DELETE | `/api/v1/lich-bao-cao/{maLich}` | Admin, GiaoVu |
| GET | `/api/v1/bai-nop` | Đã đăng nhập (DataScope) |
| GET | `/api/v1/bai-nop/{maBaiNop}` | Đã đăng nhập (DataScope) |
| POST | `/api/v1/bai-nop` | SinhVien |
| PATCH | `/api/v1/bai-nop/{maBaiNop}/duyet` | GiangVien |
| DELETE | `/api/v1/bai-nop/{maBaiNop}` | SinhVien |
| GET | `/api/v1/to-trinh-dn-ngoai` | Đã đăng nhập (DataScope) |
| GET | `/api/v1/to-trinh-dn-ngoai/{maToTrinh}` | Đã đăng nhập (DataScope) |
| POST | `/api/v1/to-trinh-dn-ngoai` | SinhVien |
| PATCH | `/api/v1/to-trinh-dn-ngoai/{maToTrinh}/duyet` | Admin, GiaoVu |
| DELETE | `/api/v1/to-trinh-dn-ngoai/{maToTrinh}` | SinhVien |
| GET | `/api/v1/ho-so-sinh-vien/chung-chi` | SinhVien, Admin, GiaoVu |
| POST | `/api/v1/ho-so-sinh-vien/chung-chi` | SinhVien |
| PUT | `/api/v1/ho-so-sinh-vien/chung-chi/{maChungChi}` | SinhVien |
| PATCH | `/api/v1/ho-so-sinh-vien/chung-chi/{maChungChi}/xac-minh` | Admin, GiaoVu |
| DELETE | `/api/v1/ho-so-sinh-vien/chung-chi/{maChungChi}` | SinhVien |
| GET | `/api/v1/ho-so-sinh-vien/ky-nang` | SinhVien, Admin, GiaoVu |
| POST | `/api/v1/ho-so-sinh-vien/ky-nang` | SinhVien |
| PUT | `/api/v1/ho-so-sinh-vien/ky-nang/{maKyNang}` | SinhVien |
| DELETE | `/api/v1/ho-so-sinh-vien/ky-nang/{maKyNang}` | SinhVien |
| GET | `/api/v1/ho-so-sinh-vien/kinh-nghiem` | SinhVien, Admin, GiaoVu |
| POST | `/api/v1/ho-so-sinh-vien/kinh-nghiem` | SinhVien |
| PUT | `/api/v1/ho-so-sinh-vien/kinh-nghiem/{maKinhNghiem}` | SinhVien |
| DELETE | `/api/v1/ho-so-sinh-vien/kinh-nghiem/{maKinhNghiem}` | SinhVien |

Quy tắc nghiệp vụ P3:

- **P3.1 phiên OJT**: `phien_ojt` sinh ra từ hồ sơ ứng tuyển đã được DN tiếp nhận; mỗi SV chỉ 1 phiên / đợt; trạng thái `DangThucTap → DaHoanThanh / Rut` (rút bắt buộc có `lyDoNghi`); phiên đã có nhật ký/bài nộp thì **không xoá được** (409).
- **P3.2 / P3.3 nhật ký tuần**: SV nộp theo tuần 1–20 (ngoài khoảng → 422), mỗi tuần 1 bản (trùng → 409). Mentor duyệt kèm điểm 0–10; GV đánh giá tổng hợp sau khi mentor duyệt. Mentor chưa duyệt quá **7 ngày** thì GV được **duyệt thay** (`laDuyetThay = true` + `lyDoDuyetThay`, điểm ghi vào `DanhGiaGiangVien`); chưa đủ 7 ngày → 409. Nhật ký đã duyệt thì không sửa / xoá.
- **P3.4 lịch nộp**: mỗi đợt 1 lịch / loại (`DeCuong`, `NhatKy`, `BieuMauKy`, `BaoCao`); `hanNop` phải sau `ngayBatDauNop`. **Khoá lịch** (`daKhoa = true`) chuyển bài nộp `Muon` → `Khoa`, chặn nộp tiếp (409), ghi audit `KHOA_DIEM`; mở khoá ghi `MO_HAN`.
- **P3.5 bài nộp**: `trangThaiNop = DungHan` nếu nộp ≤ `hanNop`, ngược lại `Muon`. Mỗi lần nộp tạo **phiên bản mới** (`phienBan = max + 1`, tính cả bản đã xoá mềm); chỉ bản mới nhất là `laPhienBanHienTai`. Xoá bản hiện tại → bản trước được khôi phục. Chỉ nhận `.pdf/.png/.jpg/.jpeg` ≤ 5MB. Bài đã duyệt không xoá được (409).
- **P3.6 doanh nghiệp ngoài**: SV nộp tờ trình (mỗi SV 1 tờ trình / đợt, trừ tờ trình bị từ chối). Giáo vụ duyệt → nếu chưa gắn `maDoanhNghiep` thì hệ thống **tự tạo `doanh_nghiep`** từ thông tin tờ trình (bắt buộc MST); MST đã tồn tại thì gắn vào DN đó; từ chối bắt buộc có `lyDoTuChoi` (thiếu → 422).
- **P3.7 hồ sơ SV**: SV chỉ thao tác trên hồ sơ của mình; Giáo vụ/Admin chỉ **đọc** và **xác minh** chứng chỉ. Chứng chỉ đã xác minh thì không sửa/xoá (409); điểm chứng chỉ `numeric(4,2)` → 100 trả 422, mức độ kỹ năng 0–10 → 11 trả 422. Khai lại kỹ năng đã xoá mềm sẽ **khôi phục** bản ghi cũ thay vì tạo mới.
- DataScope: SV thấy dữ liệu của mình, mentor thấy phiên mình hướng dẫn, GV thấy phiên mình phụ trách, DN thấy dữ liệu của doanh nghiệp mình; truy cập chéo trả **404**. `LanhDaoKhoa/TrungKhoa/TrungBoMon` xem toàn bộ nhưng không ghi.

## API đã có (P4 — rubric & chấm điểm)

| Method | Endpoint | Quyền |
|--------|----------|-------|
| GET | `/api/v1/rubrics` | Đã đăng nhập |
| GET | `/api/v1/rubrics/{maBoRubric}` | Đã đăng nhập |
| POST | `/api/v1/rubrics` | Admin, GiaoVu |
| PUT | `/api/v1/rubrics/{maBoRubric}` | Admin, GiaoVu |
| PATCH | `/api/v1/rubrics/{maBoRubric}/trang-thai` | Admin, GiaoVu |
| DELETE | `/api/v1/rubrics/{maBoRubric}` | Admin, GiaoVu |
| POST | `/api/v1/rubrics/{maBoRubric}/tieu-chi` | Admin, GiaoVu |
| PUT | `/api/v1/rubrics/{maBoRubric}/tieu-chi/{maTieuChi}` | Admin, GiaoVu |
| DELETE | `/api/v1/rubrics/{maBoRubric}/tieu-chi/{maTieuChi}` | Admin, GiaoVu |
| GET | `/api/v1/danh-gia-thuc-tap` | Đã đăng nhập (DataScope) |
| GET | `/api/v1/danh-gia-thuc-tap/{maDanhGia}` | Đã đăng nhập (DataScope) |
| POST | `/api/v1/danh-gia-thuc-tap` | NhanVienDN |
| PUT | `/api/v1/danh-gia-thuc-tap/{maDanhGia}` | NhanVienDN |
| PATCH | `/api/v1/danh-gia-thuc-tap/{maDanhGia}/xac-nhan` | Admin, GiaoVu |
| DELETE | `/api/v1/danh-gia-thuc-tap/{maDanhGia}` | Admin, GiaoVu |
| GET | `/api/v1/danh-gia-san-pham` | Đã đăng nhập (DataScope) |
| GET | `/api/v1/danh-gia-san-pham/{maDanhGia}` | Đã đăng nhập (DataScope) |
| POST | `/api/v1/danh-gia-san-pham` | GiangVien |
| PUT | `/api/v1/danh-gia-san-pham/{maDanhGia}` | GiangVien |
| PATCH | `/api/v1/danh-gia-san-pham/{maDanhGia}/xac-nhan` | Admin, GiaoVu |
| DELETE | `/api/v1/danh-gia-san-pham/{maDanhGia}` | Admin, GiaoVu |
| GET | `/api/v1/diem-tong-ket` | Đã đăng nhập (DataScope) |
| GET | `/api/v1/diem-tong-ket/cua-toi` | SinhVien (chỉ điểm đã khoá) |
| GET | `/api/v1/diem-tong-ket/dashboard` | Admin, GiaoVu, LanhDaoKhoa, TrungKhoa, TrungBoMon |
| GET | `/api/v1/diem-tong-ket/xuat-csv` | Admin, GiaoVu |
| GET | `/api/v1/diem-tong-ket/{maDiem}` | Đã đăng nhập (DataScope) |
| POST | `/api/v1/diem-tong-ket/chot` | GiangVien (phiên mình phụ trách), Admin |
| PATCH | `/api/v1/diem-tong-ket/{maDiem}/dieu-chinh` | GiangVien (phiên mình phụ trách), Admin |
| PATCH | `/api/v1/diem-tong-ket/{maDiem}/khoa` | Admin, GiaoVu |
| PATCH | `/api/v1/diem-tong-ket/{maDiem}/mo-khoa` | Admin, GiaoVu |

Quy tắc nghiệp vụ P4:

- **P4.1 rubric**: mỗi bộ thuộc 1 đợt và 1 loại (`DN` — doanh nghiệp chấm quá trình, `GV` — giảng viên chấm sản phẩm). Tổng trọng số tiêu chí phải đúng **100** (thêm/sửa không được vượt 100 → 422); tên tiêu chí trùng trong cùng bộ → 422. Bộ **đã có phiếu chấm** thì không sửa/xoá cấu trúc (409), chỉ đổi được trạng thái `DangHoatDong` / `NgungHoatDong` (bộ ngưng không chấm được → 409).
- **P4.2 phiếu DN**: mỗi phiên tối đa 1 phiếu, chỉ mentor thuộc đúng doanh nghiệp của phiên được chấm (chéo → 404). Điểm tiêu chí thang **0–10**, phải chấm đủ tất cả tiêu chí; điểm tổng quy đổi **0–100** theo trọng số (`Σ điểm × trọng số / 10`). Phiếu `DaCham` mới sửa/xoá được; Giáo vụ/Admin **xác nhận** (`DaXacNhan`) hoặc bỏ xác nhận.
- **P4.3 phiếu GV**: chỉ giảng viên phụ trách phiên được chấm sản phẩm; cùng quy tắc điểm và xác nhận như phiếu DN.
- **P4.4 điểm tổng kết**: `diem_tong` do PostgreSQL sinh = `diem_thuc_tap × trọng số DN / 100 + diem_san_pham × trọng số GV / 100` (mặc định 30/70, lấy từ `dot_ojt`). Giảng viên **chốt** khi đã có đủ 2 phiếu (thiếu → 409). Mỗi SV 1 bản ghi / đợt.
- **P4.5 ghi đè**: giảng viên được sửa `diem_tong_dieu_chinh` (0–100) và **bắt buộc ghi lý do** (thiếu → 422); bỏ ghi đè quay về điểm tự động. Sau khi khoá không ghi đè được (409).
- **P4.6 công bố**: Giáo vụ/Admin **khoá** điểm (audit `KHOA_DIEM`, khoá lần 2 → 409) và **mở khoá** (audit `MO_HAN`). SV chỉ thấy điểm khi `trang_thai_khoa = DaKhoa` (trước đó `cua-toi` trả 404).
- **P4.7 xếp loại & báo cáo**: A ≥ 85, B ≥ 70, C ≥ 55, D ≥ 40, F < 40; `W` khi phiên rút/ngừng, `I` khi chưa đủ điểm. Dashboard trả tiến độ chốt/khoá, điểm trung bình, tỉ lệ đạt, phân bố xếp loại và thống kê theo doanh nghiệp. CSV xuất **UTF-8 BOM**, có tiêu đề tiếng Việt và tự mở đúng trong Excel.

## API đã có (P5 — thông báo, audit log, bảo mật & Docker)

| Method | Endpoint | Quyền |
|--------|----------|-------|
| GET | `/api/v1/thong-bao` | Đã đăng nhập (chỉ thông báo của mình) |
| GET | `/api/v1/thong-bao/so-chua-doc` | Đã đăng nhập |
| GET | `/api/v1/thong-bao/{maThongBao}` | Chủ thông báo (chéo → 404) |
| PATCH | `/api/v1/thong-bao/{maThongBao}/da-doc` | Chủ thông báo |
| PATCH | `/api/v1/thong-bao/da-doc-tat-ca` | Đã đăng nhập |
| DELETE | `/api/v1/thong-bao/{maThongBao}` | Chủ thông báo (xoá mềm) |
| POST | `/api/v1/thong-bao` | Admin, GiaoVu |
| POST | `/api/v1/thong-bao/nhac-han-nop` | Admin, GiaoVu |
| GET | `/api/v1/nhat-ky-he-thong` | Admin, GiaoVu |
| GET | `/api/v1/nhat-ky-he-thong/{maNhatKy}` | Admin, GiaoVu |

Quy tắc nghiệp vụ P5:

- **P5.1 thông báo**: mọi thao tác nghiệp vụ chính tự phát thông báo trong ứng dụng + email: mời/kết quả phỏng vấn, bài tuyển dụng được duyệt/trả về (→ mentor DN), nhật ký được duyệt / không duyệt / duyệt thay (→ SV), nhắc hạn nộp trước **3 ngày** (`GioiHanP5.SoNgayNhacHanNop`), điểm được công bố khi khoá (→ SV). Gửi thủ công truyền **đúng một** trong `maNguoiDung` hoặc `vaiTro` (cả hai/rỗng → 422). Job nhắc hạn nộp chống gửi trùng theo `(người dùng, loại sự kiện, URL)`; lỗi gửi mail **không** làm hỏng nghiệp vụ (`daGuiMail = false`, thông báo vẫn lưu).
- **P5.2 audit log**: `nhat_ky_he_thong` ghi THEM/SUA/XOA/GHI_DE/MO_HAN/KHOA_DIEM; tra cứu lọc theo `tenBang`, `hanhDong`, `maNguoiDung`, `tuNgay`/`denNgay`, `tuKhoa`. Hành động sai → 422. Không audit chính bảng `nhat_ky_he_thong` và `thong_bao`; không log mật khẩu/token/nội dung file.
- **P5.3 bảo mật**: sai mật khẩu **5 lần → khoá 15 phút** lưu trong **Redis** (`ojt:dang-nhap-sai:*`, `ojt:dang-nhap-khoa:*`, TTL 900s) — không ghi bộ đếm vào DB; Redis tắt thì tự dùng bộ đếm in-memory.
- **P5.4 Docker**: `backend/Dockerfile` (multi-stage, cổng 8080) + `docker-compose.yml` chạy full stack; API đọc cấu hình qua biến môi trường (`ConnectionStrings__Default`, `Redis__*`, `Smtp__*`).

### Test Console (UI test bằng chuột)

http://localhost:5080/test — 18 mục, **163 nút**, không cần gõ lệnh:

| Mục | Nội dung |
|-----|----------|
| 1–2 | Đăng nhập, token, đổi mật khẩu, refresh, đăng xuất, **cảnh báo hạn đổi mật khẩu** |
| 3 | Quản lý tài khoản (tạo GV/SV/DN, sửa, khoá, xoá, import, lấy mã hồ sơ) |
| 4–5 | Case lỗi auth/upload, kiểm tra envelope |
| 6–8 | Đợt OJT, bài tuyển dụng, ứng tuyển & trừ slot |
| 9 | **P3.1 phiên thực tập** — tạo / sửa / chi tiết / đổi trạng thái / rút / xoá |
| 10 | **P3.2–P3.3 nhật ký tuần** — nộp, sửa, mentor duyệt, GV đánh giá, GV duyệt thay |
| 11 | **P3.4–P3.5 lịch & bài nộp** — tạo lịch, khoá/mở khoá, nộp nhiều phiên bản, duyệt, xoá |
| 12 | **P3.6 tờ trình DN ngoài** — nộp, duyệt (tự tạo DN), từ chối |
| 13 | **P3.7 hồ sơ SV** — chứng chỉ (xác minh), kỹ năng, kinh nghiệm |
| 14 | **P4.1 bộ rubric** — tạo/sửa/xoá, thêm/sửa/xoá tiêu chí, bật/ngưng, case lỗi trọng số |
| 15 | **P4.2–P4.3 chấm điểm** — bảng điểm tiêu chí, chấm DN/GV, sửa phiếu, xác nhận, case lỗi |
| 16 | **P4.4–P4.7 điểm tổng kết** — chốt, ghi đè/bỏ ghi đè, khoá/mở khoá, dashboard, xuất CSV, SV xem điểm |
| 17 | **P5.1 thông báo** — danh sách/đếm chưa đọc/chi tiết, đánh dấu đã đọc, gửi thủ công hoặc theo vai trò, job nhắc hạn nộp, xoá, case lỗi 401/403/404/422 |
| 18 | **P5.2 audit log** — tra cứu/lọc theo bảng + hành động + từ khoá, chi tiết giá trị cũ/mới, case lỗi 403/404/422 |

Gợi ý thứ tự test P3: đăng nhập Admin (mục 1) → mục 3 tạo tài khoản SV/GV/DN mới (ghi lại email/mật khẩu) → đổi mật khẩu lần đầu → mục 9 lấy mã hồ sơ + tạo phiên → đăng nhập SV nộp nhật ký (mục 10) và bài (mục 11) → mentor duyệt → GV đánh giá/duyệt bài → mục 12 nộp + duyệt tờ trình → mục 13 hồ sơ SV.

Gợi ý thứ tự test P4: Admin tạo 2 bộ rubric DN/GV ở **mục 14** (chọn loại rồi bấm *Tạo bộ rubric*) → tạo phiên ở **mục 9** → đăng nhập mentor, mục 14 nạp rubric DN rồi **mục 15** bấm *Chấm DN* → đăng nhập GV, nạp rubric GV, *Chấm GV* → **mục 16** *Chốt điểm* (GV) → Admin *Khoá / công bố*, xem *Dashboard*, *Xuất CSV* → đăng nhập SV, *SV xem điểm của tôi*.

Gợi ý thứ tự test P5: đăng nhập Admin → **mục 17** dán mã người dùng (hoặc chọn vai trò) rồi *Gửi thông báo* → mở http://localhost:8025 xem mail → đăng nhập người nhận, *Danh sách thông báo của tôi*, *Đánh dấu đã đọc*, *Xoá* → quay lại Admin, *Chạy job nhắc hạn nộp* (tạo trước 1 lịch nộp còn ≤ 3 ngày ở mục 11) → **mục 18** *Danh sách nhật ký*, lọc theo bảng/hành động, *Chi tiết*. Thử luôn các nút case lỗi 401/403/404/422.

## Nhánh Git

| Nhánh | Mục đích |
|-------|----------|
| `main` | Bản ổn định / demo |
| `develop` | Tích hợp tính năng |
| `feature/*` | Mỗi tính năng một nhánh |

Quy trình: tạo `feature/...` từ `develop` → commit → push → Pull Request → merge vào `develop`.
