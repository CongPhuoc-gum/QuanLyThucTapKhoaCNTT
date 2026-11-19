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
│   │   ├── Ojt.Infrastructure/  # EF Core, JWT, BCrypt, audit, user + internship service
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

Script tự khởi động API ở cổng 5080, chạy **215 test case** (happy path + 401/403/404/409/422/423, phủ P1 → P3), dọn dữ liệu test rồi tắt API. Kết quả mong đợi: `215/215 PASS`.

Unit test: **92/92 PASS**, build `0 warning / 0 error`.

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

Mật khẩu mặc định khi giáo vụ cấp tài khoản mới: **`Ojt@2026` cho mọi tài khoản** (`Auth:DefaultPassword`, không sinh ngẫu nhiên từng email) — người dùng phải đổi ở lần đăng nhập đầu.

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

### Test Console (UI test bằng chuột)

http://localhost:5080/test — 13 mục, **102 nút**, không cần gõ lệnh:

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

Gợi ý thứ tự test P3: đăng nhập Admin (mục 1) → mục 3 tạo tài khoản SV/GV/DN mới (ghi lại email/mật khẩu) → đổi mật khẩu lần đầu → mục 9 lấy mã hồ sơ + tạo phiên → đăng nhập SV nộp nhật ký (mục 10) và bài (mục 11) → mentor duyệt → GV đánh giá/duyệt bài → mục 12 nộp + duyệt tờ trình → mục 13 hồ sơ SV.

## Nhánh Git

| Nhánh | Mục đích |
|-------|----------|
| `main` | Bản ổn định / demo |
| `develop` | Tích hợp tính năng |
| `feature/*` | Mỗi tính năng một nhánh |

Quy trình: tạo `feature/...` từ `develop` → commit → push → Pull Request → merge vào `develop`.
