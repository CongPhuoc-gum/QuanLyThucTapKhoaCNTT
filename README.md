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
| Frontend | React 18 + TypeScript + Vite + Ant Design 5 (chưa làm) |

## Cấu trúc repository

```
.
├── backend/
│   ├── Ojt.sln
│   ├── src/
│   │   ├── Ojt.Domain/          # Entity, hằng số, BaseEntity
│   │   ├── Ojt.Application/     # DTO, interface, validator
│   │   ├── Ojt.Infrastructure/  # EF Core, JWT, BCrypt, audit, user service
│   │   └── Ojt.Api/             # Controller, middleware, Program.cs
│   └── tests/Ojt.UnitTests/     # xUnit
├── database/
│   ├── schema.sql               # DDL 33 bảng PostgreSQL
│   └── seed.sql                 # Dữ liệu mẫu (5 tài khoản, đợt OJT, rubric...)
├── docker-compose.yml           # postgres + pgadmin
└── OJT_v4_ERD.mdj               # Nguồn ERD (StarUML)
```

## Chạy dự án

### 1. Hạ tầng

```powershell
docker compose up -d
docker compose ps
```

PostgreSQL: `localhost:5433`, db `ojt`, user/pass `postgres`/`postgres`
pgAdmin: http://localhost:5050 (`admin@ute.udn.vn` / `admin`)

### 2. Nạp schema + dữ liệu mẫu

```powershell
Get-Content database\schema.sql | docker exec -i ojt_pg psql -U postgres -d ojt
Get-Content database\seed.sql   | docker exec -i ojt_pg psql -U postgres -d ojt
```

Kiểm tra: `SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='public' AND table_type='BASE TABLE';` → **33**

### 3. Backend

```powershell
cd backend
dotnet build
dotnet run --project src\Ojt.Api --urls "http://localhost:5080"
```

- Swagger: http://localhost:5080/swagger
- Health: http://localhost:5080/health
- **Test Console (bấm chuột để test API)**: http://localhost:5080/test

### 4. Test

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

Script tự khởi động API ở cổng 5080, chạy 115 test case (happy path + 401/403/404/409/422/423), dọn dữ liệu test rồi tắt API. Kết quả mong đợi: `115/115 PASS`.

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

Mật khẩu mặc định khi giáo vụ cấp tài khoản mới: `Ojt@2026` (`Auth:DefaultPassword`).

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
- Email: chưa cấu hình SMTP nên dùng `LoggingEmailSender` (chỉ ghi log) → response có `daGuiEmail = false`.

Mọi response theo envelope:

```json
{ "success": true, "data": {}, "message": null, "errors": null, "traceId": "..." }
```

## Nhánh Git

| Nhánh | Mục đích |
|-------|----------|
| `main` | Bản ổn định / demo |
| `develop` | Tích hợp tính năng |
| `feature/*` | Mỗi tính năng một nhánh |

Quy trình: tạo `feature/...` từ `develop` → commit → push → Pull Request → merge vào `develop`.
