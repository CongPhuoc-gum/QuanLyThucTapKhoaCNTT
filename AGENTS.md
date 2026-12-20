# AGENTS.md — Hệ thống OJT (Thực tập sinh tốt nghiệp)

## 1. Trạng thái repository (quan trọng)

- Đã có backend P1–P5 (Auth + tài khoản, đợt/tuyển dụng/ứng tuyển, phiên OJT/nhật ký/bài nộp/DN ngoài/hồ sơ SV, rubric & chấm điểm, thông báo + audit log + Redis + Docker) trong `backend/` (solution `Ojt.sln`, 4 project + test).
- Đã có **frontend** trong `frontend/`: React 18 + TypeScript + Vite 8 + Ant Design 5, React Router, **đủ 8 vai trò**; đóng gói nginx (service `frontend` trong compose).
- `database/schema.sql` (47 bảng — thêm `de_xuat_doanh_nghiep` ở Đợt 1, `dot_thanh_phan_diem` + `bieu_mau` ở Đợt 2A, `yeu_cau_them_slot` + `don_sv` ở Đợt 2B, `diem_thanh_phan` ở Đợt 3A, `hoi_dong`/`hoi_dong_thanh_vien`/`hoi_dong_sinh_vien`/`diem_hoi_dong`/`feedback_dn` ở Đợt 3B, `lich_su_thu_dn` ở chức năng gửi thư DN, `muc_bieu_mau` ở đợt biểu mẫu theo mục), `database/migrations/` và `database/seed.sql` (dữ liệu mẫu) đã áp vào PostgreSQL qua Docker.
- Test Console `/test` 18 mục vẫn giữ để kiểm thử API trực tiếp.
- File MDJ duy nhất giữ lại: `Ojt_v4_ERD.mdj` (nguồn xuất CSDL, không xoá).
- Kế hoạch code: `KEHOACH_CODE_OJT.md` (P0–P5 xong).
- Nhánh làm việc: `feature/frontend` → merge vào `develop` → `main`.
- Đã deploy demo online: **https://ojt-ute.vercel.app** (Vercel static + API container + Neon PostgreSQL); hướng dẫn trong `deploy/README.md`.

## 2. Stack kỹ thuật (chốt, không thay đổi)

| Lớp | Công nghệ | Phiên bản |
|-----|-----------|-----------|
| Backend | ASP.NET Core Web API (C#) | .NET 8 LTS |
| ORM | EF Core + Npgsql | 8.x |
| Database | PostgreSQL 15 | Docker `postgres:15-alpine` |
| Auth | JWT + BCrypt (không SSO ở MVP) | — |
| Validation | FluentValidation | 11.x |
| Job nền | `BackgroundService` nhắc hạn nộp (Hangfire để dành khi mở rộng) | — |
| Cache | Redis (khoá đăng nhập, fallback in-memory) | 7 |
| Email | SMTP (MailHog khi dev / Gmail khi thật) | — |
| Đóng gói | Dockerfile multi-stage + docker-compose | .NET 8 / postgres 15 |
| File | MinIO (S3 compatible) | latest |
| Frontend | React 18 + TypeScript + Vite | — |
| UI | Ant Design 5 | — |

**Không dùng:** Next.js, Redux, Prisma, SQL Server, MongoDB.

## 3. Cách chạy hạ tầng (PowerShell)

```powershell
# 0. Chạy nhanh toàn bộ (tự bật Docker Desktop, build, chờ health, mở web 5081)
.\run.ps1                 # hoặc .\run.ps1 -NoBuild / -Demo / -Status / -Stop / -ResetDb

# 1a. Chạy full stack (PostgreSQL + Redis + MailHog + API + pgAdmin)
docker compose up -d --build

# 1b. Hoặc chỉ hạ tầng để code API ở máy
docker compose up -d postgres redis mailhog

# 2. Kiểm tra container
docker compose ps

# 3. Xem database (pgAdmin: http://localhost:5050, admin@ute.udn.vn / admin)
#    PostgreSQL host port: 5433 (container 5432), user: postgres, pass: postgres, db: ojt
#    Redis 6379 · MailHog SMTP 1025, UI http://localhost:8025 · API compose http://localhost:5080

# 4. Áp schema (dùng docker cp + psql -f để giữ nguyên UTF-8;
#    Get-Content | docker exec sẽ làm hỏng tiếng Việt)
docker cp database\schema.sql ojt_pg:/tmp/schema.sql
docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/schema.sql

# 4b. Nạp dữ liệu mẫu
docker cp database\seed.sql ojt_pg:/tmp/seed.sql
docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/seed.sql

# 5. Kiểm tra 47 bảng
docker exec -i ojt_pg psql -U postgres -d ojt -c "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='public' AND table_type='BASE TABLE';"
```

**Gotcha:**
- Không dùng `docker compose down -v` khi đã có dữ liệu demo — sẽ mất volume.
- Volume mới: PostgreSQL tự nạp `schema.sql` + `seed.sql` qua `/docker-entrypoint-initdb.d`. Volume đã có dữ liệu thì **không nạp lại** (phải chạy tay lệnh 4).
- Chạy API ở máy: copy `src/Ojt.Api/appsettings.Development.sample.json` → `appsettings.Development.json` (file thật bị `.gitignore`). Smoke test tự set biến môi trường SMTP/Redis nên không cần file này.

## 4. Quy ước đặt tên (bắt buộc)

| Đối tượng | Quy ước | Ví dụ |
|-----------|---------|-------|
| Bảng DB | `snake_case` số ít | `nguoi_dung`, `phien_ojt` |
| Cột DB | `snake_case` | `ma_phien`, `ngay_tao`, `da_xoa` |
| Entity C# | `PascalCase` tiếng Việt | `NguoiDung`, `PhienOjt` |
| Property C# | `PascalCase` | `MaNguoiDung`, `HoTen` |
| JSON API | `camelCase` | `maNguoiDung`, `hoTen` |
| Endpoint | `kebab-case`, danh từ số nhiều | `/api/v1/job-postings` |
| Enum C# | `PascalCase`, lưu DB dạng string | `TrangThaiPhien.DangThucTap` |

## 5. Kiến trúc code (Clean Architecture)

```
Ojt.Domain ← Ojt.Application ← Ojt.Infrastructure ← Ojt.Api
```
- `Ojt.Domain`: entity, enum/hằng số (`Constants.cs`), `BaseEntity` (Id, NgayTao, NgaySua, DaXoa). Không reference package ngoài.
- `Ojt.Application`: DTO, validator (FluentValidation), interface (`IAppDbContext`, `ICurrentUser`, `IAuthService`, `IUserService`, `IAuditLogger`, `ILoginAttemptTracker`, `ITokenService`, `IThongBaoService`, `IThongBaoNotifier`, `INhacHanNopService`, `INhatKyHeThongService`).
- `Ojt.Infrastructure`: `AppDbContext` (map snake_case thủ công), `AuthService`, `UserService`, `JwtTokenService`, `AuditLogger`; P2–P3 services (đợt, đăng ký học phần theo đợt, tuyển dụng, ứng tuyển, phiên OJT, nhật ký, bài nộp, tờ trình, hồ sơ SV); P4 `Scoring/`: `RubricService`, `DanhGiaThucTapService`, `DanhGiaSanPhamService`, `DiemTongKetService`, `DanhGiaHelper`; P5 `Notifications/`: `ThongBaoService`, `ThongBaoNotifier`, `SmtpEmailSender`, `NhacHanNopService` + `NhacHanNopHostedService`, `Audit/NhatKyHeThongService`, `Security/RedisLoginAttemptTracker`.
- `Ojt.Api`: chỉ controller + middleware + DI, **không viết LINQ trực tiếp**.
  - `Middleware/ExceptionHandlingMiddleware` → response envelope + map lỗi 401/403/404/409/422/423/500.
  - `Middleware/MustChangePasswordMiddleware` → chặn API khi `phai_doi_mat_khau = true`.
  - `Filters/ValidationFilter` → chạy FluentValidation cho mọi action.
- `tests/Ojt.UnitTests`: xUnit + EF Core InMemory (**380 test** phủ auth/tài khoản, import Excel, P2–P3, đăng ký học phần theo đợt, hồ sơ cá nhân (CV)/chấm điểm bài nộp, rubric/chấm điểm/xếp loại P4, thông báo/audit/nhắc hạn P5 mở rộng (hạn nộp điểm/nhật ký quá hạn/digest), HR/Mentor doanh nghiệp, biểu mẫu file thật + nhân bản theo đợt, import/đồng bộ QLDT, thống kê DN theo đợt, file bài nộp, lưu trữ MinIO (fake storage), mẫu mail nghiệp vụ + token theo dõi mở/click mail).
- Chạy: `dotnet run --project src\Ojt.Api --urls "http://localhost:5080"`; test: `dotnet test`.

### Frontend (`frontend/`)

```
src/
├── App.tsx              # router + lazy() từng trang + RequireRole
├── config.ts            # API_BASE_URL, STORAGE_KEYS, APP_NAME (không hard-code rải rác)
├── types/               # api.ts (envelope, paged), models.ts (response DTO)
├── constants/labels.ts  # nhãn enum tiếng Việt + màu tag
├── lib/                 # storage, http (axios + refresh), format, hooks, apiHelpers, lookups
├── auth/                # AuthContext, RequireAuth / RequireRole
├── components/          # DataTable, StatusTag, PageHeader, ChonHoSoModal (chọn CV khi ứng tuyển)
├── layout/              # navigation.tsx (menu theo roles), AppLayout.tsx
└── pages/               # 1 trang/khu tài nguyên dùng chung cho nhiều vai trò
```

- 1 trang phục vụ nhiều vai trò, hành động hiển thị theo `roles`; guard chặn URL sai quyền → `/403`.
- API qua Vite proxy `/api` (dev) và nginx proxy (compose, web `http://localhost:5081`).
- `npm run dev` (5173) · `npm run build` (tsc -b + vite build) · `npm run lint` (oxlint).
- **Import tài khoản hàng loạt**: `src/lib/excelImport.ts` (26 cột theo vai trò, có thêm cột **Vai trò phụ (kiêm nhiệm)**; sheet `Huong dan`, kiểm tra trùng email/CCCD/mã số trong file; đọc **mọi sheet** có đủ cột Họ tên + Email + Vai trò nên file của Khoa tách sheet SV/GV vẫn dùng được; nhận diện thêm cột `Email Khoa công bố (@ute.udn.vn)` và `Mã số GV/CB (cần bổ sung)`) + modal trong `pages/NguoiDungPage.tsx` (tải file mẫu → xem trước → import → tải kết quả, có tuỳ chọn **bỏ qua tài khoản đã tồn tại**). Backend `POST /api/v1/nguoi-dung/import` nhận tối đa 500 dòng, gộp lô một lần ghi, bỏ qua dòng lỗi và báo theo đúng số dòng Excel; thiếu mã số giảng viên/giáo vụ thì sinh mã tạm từ phần trước `@` của email.
- **Sinh viên**: `pages/bang-tin/BangTinPage.tsx` (bảng tin kiểu news feed, chỉ `SinhVien`), `pages/HoSoCaNhanPage.tsx` (nhiều CV: tải file PDF hoặc xây nội dung trên web, thêm/sửa nhanh kỹ năng/kinh nghiệm/chứng chỉ qua `CvMucModal`; dữ liệu chọn từ `pages/HoSoSinhVienPage.tsx`). Khi ứng tuyển luôn qua `ChonHoSoModal` để chọn 1 CV; DN/GV xem đầy đủ nội dung và tải PDF ở `pages/UngTuyenPage.tsx`.
- **Giảng viên/giáo vụ** thêm sinh viên vào bài tuyển dụng: nút trên `pages/bai-tuyen-dung/BaiTuyenDungPage.tsx` → `ThemSinhVienModal` → `POST /ung-tuyen/them-sinh-vien` (trạng thái `TiepNhan`, bỏ qua hạn nộp/chỉ tiêu).
- **Bài nộp không có bước duyệt**: GV/mentor chấm điểm 0–10 + nhận xét ở `pages/BaiNopPage.tsx` (`PATCH /bai-nop/{id}/cham`); Giáo vụ/Admin chỉ xem.
- **Phiên thực tập**: `pages/PhienOjtPage.tsx` có nút **Import Excel** theo mẫu QĐ HKDN (`components/ImportPhienOjtModal.tsx` + `lib/excelImportPhienOjt.ts`, cột STT/Họ tên/MSSV/Lớp/Đợt/Đơn vị/Địa chỉ/Thời gian/Mentor (tên + email + SĐT)/GVHD); tự tạo tài khoản SV, doanh nghiệp và **hồ sơ mentor chưa có (không cấp mật khẩu đăng nhập)**; tùy chọn **chỉ nhận SV đã đăng ký học phần trong đợt**; dòng lỗi báo riêng.
- **Đăng ký học phần theo đợt**: nút **Đăng ký học phần** trên từng dòng ở `pages/DotOjtPage.tsx` → `components/QuanLyDangKyMonDrawer.tsx` (lọc theo loại học phần/trạng thái/từ khoá, xoá đăng ký sai, **Xuất Excel phân công** điền sẵn thông tin SV + đợt) + `components/ImportDangKyDotModal.tsx` + `lib/excelImportDangKyDot.ts`. Modal **Tạo đợt** có ô tải file Excel đăng ký ngay (chọn học phần + xem trước), lưu đợt xong gọi import và hiện kết quả từng dòng. Giáo vụ import **riêng từng học phần** (Học kỳ doanh nghiệp / Thực tập tốt nghiệp); mỗi SV chỉ 1 học phần/đợt; SV chưa có tài khoản được tạo tự động. Sinh viên xem học phần đã đăng ký tại `/dang-ky-cua-toi` (`pages/DangKyCuaToiPage.tsx`).
- Menu theo vai trò ở `layout/navigation.tsx`: lãnh đạo (3 vai trò) chỉ đọc đợt/bài tuyển dụng/phiên/nhật ký/điểm tổng kết/thống kê **và tờ trình DN ngoài**; không xem phiếu chấm. Tờ trình DN ngoài: Sinh viên tạo, Giáo vụ/Admin duyệt, 3 vai trò lãnh đạo chỉ đọc.

## 6. Quy tắc database (PostgreSQL)

- PK: `CHAR(36)` UUID, tên `ma_` + TênBảng.
- Mọi bảng nghiệp vụ có cột `da_xoa BOOLEAN DEFAULT FALSE` (soft delete, **không xóa cứng**).
- EF global query filter: `HasQueryFilter(e => !e.DaXoa)`.
- Unique index phải là **partial**: `WHERE da_xoa = FALSE` (email, CCCD, mã số SV/GV/cán bộ, MST doanh nghiệp). Volume cũ chạy `database/migrations/20261124_partial_unique_soft_delete.sql`; volume mới dùng `schema.sql` đã sửa.
- Ngày giờ DB: `timestamptz`; ngày nghiệp vụ: `date`.
- Điểm: `numeric(5,2)`, 0–100. Làm tròn: `Math.Round(x, 2, MidpointRounding.AwayFromZero)`.
- Nếu đổi schema: cập nhật đồng bộ `database/schema.sql` + `KEHOACH_CODE_OJT.md`.
- Bảng `nhan_vien_dn` có thêm cột `ma_nguoi_dung` (FK → `nguoi_dung`, unique partial) để nhân viên DN đăng nhập — đã có trong `schema.sql`.
- **HR / Mentor trong doanh nghiệp** (`database/migrations/20261125_hr_mentor.sql`): `nhan_vien_dn.vai_tro_noi_bo` (`HR`/`Mentor`/`CaHai`, mặc định `CaHai`), `bai_tuyen_dung.ma_hr_phu_trach` (FK → `nhan_vien_dn`), `ho_so_ung_tuyen.ma_mentor` (FK → `nhan_vien_dn`) + `ngay_gan_mentor`. Chỉ mở rộng cột/FK, không thêm bảng (vẫn 34 bảng). Mentor tạo tự động từ import phiên có `nguoi_dung.mat_khau_hash = NULL` (không đăng nhập được) và `vai_tro_noi_bo = Mentor`.
- **Kiêm nhiệm lãnh đạo** (`database/migrations/20261125_vai_tro_phu_chuc_vu.sql`): `nguoi_dung.vai_tro_phu` (danh sách cách nhau dấu phẩy; chỉ `LanhDaoKhoa`/`TrungKhoa`/`TrungBoMon`, phải khác vai trò chính và chỉ áp cho Giảng viên/Giáo vụ/Admin) + `giang_vien.chuc_vu` (chức vụ thực tế, vd. Phó Trưởng Bộ môn). JWT phát thêm claim role cho từng vai trò phụ và claim `vaiTroChinh`; `ICurrentUser.CacVaiTro` + `VaiTro.DuocXemToanBo(IEnumerable<string>)` mở quyền đọc, còn quyền ghi vẫn theo vai trò chính.
- **Đăng ký học phần theo đợt** (`database/migrations/20261126_dang_ky_mon_theo_dot.sql`): `hoc_phan` thêm `loai_mon` (`HocKyDoanhNghiep`/`ThucTapTotNghiep`), `hoc_ky`, `nam_hoc`, `so_tin_chi`; `dang_ky_mon` thêm `ma_dot` (FK → `dot_ojt`), `trang_thai` (`DaDangKy`/`DaHuy`), `ngay_tao`/`ngay_sua` (bỏ `ngay_dang_ky`). UNIQUE partial `(ma_sinh_vien, ma_dot) WHERE da_xoa = FALSE` — mỗi SV chỉ 1 học phần/đợt; code phục hồi bản ghi xoá mềm thay vì insert mới. Không thêm bảng (vẫn 34 bảng). Seed sẵn 2 học phần UUID `abababab-…0001` (HKDN) và `…0002` (TTTN) + 1 đăng ký mẫu cho SV seed.
- **Đề xuất doanh nghiệp** (`database/migrations/20261213_de_xuat_doanh_nghiep.sql`, Đợt 1): bảng thứ 35 `de_xuat_doanh_nghiep` + cột `doanh_nghiep.nguon_goc`. GV/Giáo vụ/Admin đề xuất; Trưởng bộ môn/Trưởng khoa/Admin duyệt (gửi mail cảm ơn); Giáo vụ/Admin tạo `doanh_nghiep` (`DangHopTac`, `nguon_goc='DeXuat'`, chống trùng MST đã chuẩn hoá → reused) và cấp tài khoản HR/Mentor từ đề xuất (2 mail riêng; cùng email → 1 tài khoản `CaHai`; mentor thiếu email → hồ sơ `mat_khau_hash=NULL` như import phiên). HR/CaHai tự thêm nhân viên DN mình; ngừng hợp tác bị chặn khi còn phiên `DangThucTap`.
- Seed có **9 tài khoản**, tất cả dùng mật khẩu mặc định `Abc123456@` (admin, giáo vụ, GV, SV, mentor, `hr01@gmail.com` với `vai_tro_noi_bo = HR`, 3 vai trò lãnh đạo chỉ xem).
- Bảng `lan_import` **không** có `ngay_tao`/`ngay_sua` (chỉ `da_xoa` + `ngay_thuc_hien`); entity không kế thừa `BaseEntity`.
- P4: `diem_tong_ket.diem_tong` là cột **GENERATED STORED** (không ghi từ EF); giảng viên ghi đè bằng `diem_tong_dieu_chinh` (NULL = dùng điểm tự động). UNIQUE `(ma_sinh_vien, ma_dot)` và UNIQUE `ma_phien` trên 2 bảng đánh giá là ràng buộc **toàn phần** (không partial) → code dùng `IgnoreQueryFilters()` và phục hồi bản ghi xoá mềm thay vì insert mới.
- File CV PDF lưu trong `ho_so_ca_nhan` (`ten_file_cv`, `loai_file_cv`, `kich_thuoc_file_cv`, `du_lieu_file_cv` kiểu `bytea`; tối đa 4 MB) — migration `database/migrations/20261125_cv_file.sql`; `url_file_cv` chỉ giữ link cũ.
- **Biểu mẫu theo mục** (`muc_bieu_mau` + `bieu_mau.ma_muc/ma_dot/ten_file/content_type/kich_thuoc/du_lieu bytea`; migration `20261218_bieu_mau_file_qltd.sql`): mẫu chuẩn (`ma_dot NULL`, file ≤5MB qua `POST /bieu-mau/{id}/file`) được nhân bản thành bản riêng của đợt khi tạo đợt (chỉ đúng mục theo loại học phần liên kết; endpoint bổ sung `POST /bieu-mau/dot/{maDot}/clone-chuan` idempotent). Danh mục mục seed sẵn HKDN/TTTN/TTCM, Giáo vụ tạo thêm mục mới qua `POST /bieu-mau/muc`.
- `hoc_phan.ngay_hieu_luc` (ngày hiệu lực QLDT của Phòng Đào tạo): import Excel (`POST /hoc-phan/import-qltd`) hoặc đồng bộ trực tiếp có xem trước (`POST /hoc-phan/dong-bo-qltd/xem-truoc` → `ap-dung`); tạo đợt có học phần liên kết bị chặn 422 nếu ngày bắt đầu trước mốc này.
- File bài nộp (`bai_nop.du_lieu bytea/content_type`, migration `20261219_bai_nop_file.sql`): SV tải file qua `POST /bai-nop/{id}/file` sau khi nộp, tải xuống qua `GET /bai-nop/{id}/file` theo DataScope xem bài nộp; `url_file` giữ tương thích đường dẫn ngoài.
- Nạp dữ liệu mẫu: `docker cp database\seed.sql ojt_pg:/tmp/seed.sql` rồi `docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/seed.sql` (không dùng `Get-Content | docker exec` — làm hỏng UTF-8 tiếng Việt).
- Dữ liệu demo cho UI: `powershell -File backend\scripts\demo-seed.ps1` (gọi API thật theo đúng luồng nghiệp vụ, chạy lại an toàn). Seed đặt `phai_doi_mat_khau = FALSE` cho mọi tài khoản nên chạy demo trực tiếp.

## 7. Auth & phân quyền

- Đăng nhập: email + mật khẩu (hash BCrypt), JWT access 30' + refresh 7 ngày.
- Tài khoản mới/import mặc định `phai_doi_mat_khau = false` (đăng nhập ngay bằng mật khẩu mặc định, tự đổi sau). Nếu cờ = true, middleware chặn mọi API trừ `/auth/doi-mat-khau` (cho phép thêm `/auth/me`, `/auth/refresh`, `/auth/dang-xuat`).
- **Hạn đổi mật khẩu lần đầu 7 ngày** (`Auth:SoNgayDoiMatKhauLanDau`, cảnh báo sớm 2 ngày — `Auth:SoNgayCanhBaoTruocHan`): quá hạn **chỉ cảnh báo, KHÔNG khoá tài khoản**. Response `login`/`refresh`/`/auth/me` trả `hanDoiMatKhau`, `soNgayConLaiDoiMatKhau` (âm = quá hạn), `quaHanDoiMatKhau`, `sapHetHanDoiMatKhau`, `canhBao`. Ngày hạn tính theo múi giờ Việt Nam từ `ngay_cap_tai_khoan` (thiếu thì lấy `ngay_tao`).
- Mật khẩu ban đầu khi cấp tài khoản mới: **giống nhau cho tất cả mọi người** (`Abc123456@`, cấu hình `Auth:DefaultPassword`), **không** sinh ngẫu nhiên theo từng email; response trả `matKhauBanDau` đúng 1 lần để giáo vụ gửi cho người dùng. Tài khoản mới **không** bị bắt đổi mật khẩu lần đầu (dùng ngay, tự đổi sau); cơ chế cờ `phai_doi_mat_khau` + hạn 7 ngày vẫn giữ cho trường hợp cờ được bật.
- **Đặt lại mật khẩu**: `POST /api/v1/nguoi-dung/{id}/dat-lai-mat-khau` (Admin/Giáo vụ) trả tài khoản về `Auth:DefaultPassword`, tắt `phai_doi_mat_khau`, ghi audit; nút **Đặt lại mật khẩu** trong màn hình Tài khoản.
- Sai ≥5 lần: khóa 15 phút lưu trong **Redis** (`ojt:dang-nhap-sai:*`, `ojt:dang-nhap-khoa:*`, TTL 900s; Redis tắt → in-memory); ≥10 lần: `trang_thai = TamKhoa`.
- 8 vai trò: `SinhVien`, `GiangVien`, `GiaoVu`, `NhanVienDN`, `Admin`, `LanhDaoKhoa`, `TrungKhoa`, `TrungBoMon`.
- **Vai trò phụ (kiêm nhiệm)**: Giảng viên/Giáo vụ/Admin có thể kiêm `LanhDaoKhoa`/`TrungKhoa`/`TrungBoMon` qua `nguoi_dung.vai_tro_phu`. `login`/`/auth/me` trả `vaiTroPhu`; JWT có nhiều `ClaimTypes.Role` + claim `vaiTroChinh`; `CurrentUser.VaiTro` vẫn là vai trò chính, `CacVaiTro` gồm cả phụ; frontend `hasRole` hợp nhất hai loại. Menu lãnh đạo mở theo vai trò phụ nhưng thao tác ghi vẫn kiểm tra vai trò chính (GV kiêm Phó Trưởng Bộ môn vẫn chỉ chấm/duyệt phiên mình phụ trách).
- Email đăng nhập: SV `@sv.ute.udn.vn`, GV `@gv.ute.udn.vn` **hoặc email gốc `@ute.udn.vn`** (dùng đúng email Khoa công bố khi import), DN mail cá nhân cũng được (không giới hạn domain).
- DataScope (kiểm tra trong handler, không chỉ controller):
  - `DN` chỉ thấy `ho_so_ung_tuyen` của `ma_doanh_nghiep` của mình.
  - **`DN` tách 2 vai trò nội bộ** (`nhan_vien_dn.vai_tro_noi_bo`, phản hồi ở `login`/`/auth/me` qua `maNhanVien` + `vaiTroNoiBo`): **HR** đăng bài, lọc/xét hồ sơ, mời PV, gán mentor; **Mentor** chỉ thấy hồ sơ/phiên được gán, duyệt nhật ký, chấm điểm; **CaHai** làm cả hai (mặc định khi bỏ trống). HR thuần **không** chấm điểm/duyệt nhật ký; Mentor thuần **không** đăng/sửa/đóng bài, không gán mentor, không xét hồ sơ (403).
  - `GVHD` chỉ thấy `phien_ojt` có `ma_giang_vien` của mình.
  - `SV` chỉ thấy dữ liệu của `ma_sinh_vien` của mình.
- Trả **404** thay vì 403 khi truy cập chéo (trừ admin).
- P3: **lãnh đạo không xem bài nộp** (`GET /bai-nop`, `/bai-nop/{id}` → 403); nộp bài không có bước duyệt, GV/mentor chấm điểm 0–10 + nhận xét, Giáo vụ/Admin chỉ xem. **Đóng bài tuyển dụng**: DN chỉ đóng khi `soLuongConLai = 0`; Giáo vụ/Admin đóng được mọi bài đã duyệt (spam/sai nội dung) và hệ thống gửi thông báo cho DN.
- P4: chấm phiếu DN = `NhanVienDN` đúng doanh nghiệp của phiên; chấm phiếu GV = `GiangVien` phụ trách phiên; chốt/ghi đè điểm = GV phụ trách hoặc Admin; xác nhận phiếu, khoá/mở khoá điểm, xuất CSV = GiaoVu/Admin; dashboard = `VaiTro.DuocXemToanBo`; SV chỉ thấy điểm khi `trang_thai_khoa = DaKhoa`.
- P5: mỗi người chỉ xem/đọc/xoá thông báo của mình (chéo → 404); gửi thông báo thủ công + chạy job nhắc hạn = GiaoVu/Admin; tra cứu nhật ký hệ thống = Admin/GiaoVu (SV/GV → 403).
- P2.7: danh sách đăng ký học phần của đợt = Giáo vụ/Admin import/xoá, `VaiTro.DuocXemToanBo` được xem; SV chỉ xem `/dang-ky-mon/cua-toi` (thiếu `maSinhVien` → 403).

## 8. Response envelope (mọi API)

```json
{ "success": true, "data": null, "message": null, "errors": null, "traceId": "..." }
```

## 9. Audit log

- Mọi thao tác THEM/SUA/XOA/GHI_DE/MO_HAN/KHOA_DIEM ghi vào `nhat_ky_he_thong` (giá trị cũ/mới JSONB).
- Tra cứu qua `GET /api/v1/nhat-ky-he-thong` (Admin/GiaoVu), lọc theo bảng, hành động, người dùng, thời gian, từ khoá; chi tiết trả `giaTriCu`/`giaTriMoi` dạng JSON string.
- Không audit bảng `nhat_ky_he_thong`, `thong_bao`.
- Không log mật khẩu, token, nội dung file, CCCD đầy đủ (mask `****1234`).

## 10. File upload

- Kiểm tra đuôi (.pdf/.png/.jpg/.jpeg), size ≤ 5MB, magic bytes.
- **File CV ứng tuyển**: chỉ PDF, **tối đa 4 MB** (Vercel chặn body > 4,5 MB), kiểm tra magic bytes `%PDF-`; lưu `bytea` trong `ho_so_ca_nhan`, tải qua endpoint có xác thực `GET /api/v1/ho-so-ca-nhan/{id}/file-cv`.
- Nếu chưa có MinIO: dùng `LocalFileStorage` (cùng interface `IFileStorage`), không đổi code nghiệp vụ.

## 11. Definition of Done (mọi feature)

- API chạy happy path + ≥3 case lỗi (401/403/409/422).
- Validation ở **backend**, không chỉ frontend.
- Có phân quyền + DataScope.
- Thao tác ghi có audit log (nếu là duyệt/chấm/khóa).
- Có ít nhất 1 unit test cho quy tắc nghiệp vụ chính.
- Swagger mô tả request/response + mã lỗi.
- Không hard-code URL, màu, text nghiệp vụ trong component.

## 12. Quyết định nghiệp vụ đã chốt

1. **Điểm**: doanh nghiệp chấm điểm quá trình (chỉ là **đề xuất**), **giảng viên quyết định** điểm tổng kết. Trọng số 30/70 (DN/GV trong `dot_ojt`) chỉ là giá trị **mặc định**; GV được sửa/ghi đè `diem_tong_ket` và phải ghi lý do.
2. **Mật khẩu ban đầu**: giống nhau cho mọi tài khoản (`Abc123456@`), không sinh ngẫu nhiên theo email; **không bắt đổi lần đầu** (đăng nhập ngay, tự đổi sau), có nút **Đặt lại mật khẩu** về mặc định.
3. Mentor không duyệt nhật ký > 7 ngày → **giảng viên duyệt thay** (`la_duyet_thay`, `ly_do_duyet_thay`).
4. DN ngoài: duyệt tờ trình thì **tự tạo `doanh_nghiep`** từ thông tin tờ trình (bắt buộc MST); chưa tạo tài khoản đăng nhập cho DN ngoài.
5. Rút/ngừng thực tập: **đã có** (P3.1, trạng thái `Rut` + bắt buộc `ly_do_nghi`).
6. Gmail cá nhân: dùng cho vai trò `NhanVienDN` (mentor doanh nghiệp), không giới hạn domain.
7. Hạn đổi mật khẩu lần đầu **7 ngày**: quá hạn **chỉ cảnh báo, không khoá** tài khoản (đã code P1.9).
8. **Thông báo (P5.1)**: tự động cho mọi sự kiện chính (mời/kết quả phỏng vấn, bài tuyển dụng duyệt/trả về, nhật ký duyệt/không duyệt/duyệt thay, nhắc hạn nộp trước 3 ngày, công bố điểm). Sự kiện đã gửi email trực tiếp (mời/kết quả PV) dùng `guiMail: false` để không gửi trùng. Lỗi gửi mail **không** làm hỏng nghiệp vụ.
9. **Email**: dev dùng **MailHog** trong compose; chạy thật chỉ đổi cấu hình `Smtp:*` sang Gmail, không sửa code.
10. **Redis**: khoá đăng nhập lưu Redis, không ghi bộ đếm vào DB; Redis tắt thì fallback in-memory để dev vẫn chạy được.
11. **Đóng bài tuyển dụng**: doanh nghiệp chỉ đóng khi đã tuyển đủ chỉ tiêu (`soLuongConLai = 0`); Giáo vụ/Admin đóng được mọi bài đã duyệt để xử lý bài spam/sai nội dung, có audit + thông báo cho doanh nghiệp. Giáo vụ/Admin vẫn xử lý được hồ sơ ứng tuyển; **lãnh đạo không xem bài nộp/phiếu chấm** (chỉ xem đợt, bài tuyển dụng, phiên, nhật ký, tờ trình, điểm tổng kết, thống kê).
12. **HR / Mentor doanh nghiệp**: giữ nguyên 8 vai trò đăng nhập, tách vai trò nội bộ trong `nhan_vien_dn.vai_tro_noi_bo`. HR đăng bài + lọc/xét hồ sơ + gán mentor; Mentor hướng dẫn, duyệt nhật ký, chấm điểm. Cho phép kiêm nhiệm (`CaHai`). Khi tiếp nhận, **bắt buộc chọn Mentor nếu DN đã có mentor**; DN chưa có mentor thì cho để trống và bổ sung khi tạo phiên. HR `CaHai` tiếp nhận mà không chọn → tự gán chính mình. Mentor chỉ thấy hồ sơ/phiên/bài nộp được gán; mọi HR cùng DN thấy toàn bộ hồ sơ của DN.
13. **Đăng ký học phần theo đợt**: Giáo vụ import **riêng từng học phần** (Học kỳ doanh nghiệp / Thực tập tốt nghiệp) cho từng đợt; mỗi SV chỉ 1 học phần/đợt. Trùng đúng học phần → bỏ qua; đã đăng ký học phần khác → báo lỗi dòng. SV chưa có tài khoản được tạo tự động (`MSSV@sv.ute.udn.vn`, mật khẩu mặc định, `phai_doi_mat_khau = false`). SV xem học phần đã đăng ký ở `/dang-ky-cua-toi`. Đây là bước **trước** khi xếp phiên thực tập. **Tạo đợt kèm danh sách đăng ký**: modal Tạo đợt có ô tải Excel (chọn học phần + xem trước), lưu đợt xong gọi import và hiện kết quả từng dòng. **Xuất Excel phân công**: từ danh sách đăng ký của đợt, xuất file điền sẵn STT/họ tên/MSSV/lớp/email/đợt; SV điền doanh nghiệp/địa chỉ/thời gian/mentor, giáo vụ điền GVHD rồi import phiên (mẫu QĐ HKDN vẫn dùng được). Mentor lưu ở mức tên + email + SĐT; mentor chưa có trong DN được tạo hồ sơ `nhan_vien_dn` + `nguoi_dung` với `mat_khau_hash = NULL` (không đăng nhập được).

## 13. P5 — thông báo, audit log, Redis & Docker

- Loại sự kiện (`LoaiSuKienThongBao`): `MoiPhongVan`, `KetQuaPhongVan`, `BaiTuyenDungDuyet`, `BaiTuyenDungTraVe`, `NhatKyDuyet`, `NhatKyKhongDuyet`, `NhatKyDuyetThay`, `NhacHanNop`, `CongBoDiem`, `HeThong`.
- Gắn nghiệp vụ: `UngTuyenService` (mời/kết quả PV → SV), `BaiTuyenDungService` (duyệt/trả → toàn bộ `nhan_vien_dn` của DN), `NhatKyTuanService` (duyệt/không duyệt/duyệt thay → SV), `DiemTongKetService.KhoaAsync` (công bố điểm → SV).
- `IThongBaoNotifier`: lưu `thong_bao` + gửi mail; người dùng không tồn tại → `null`; tiêu đề cắt 150, nội dung 1.000, URL 255 ký tự. `DaGuiTruocDoAsync` dùng cho chống trùng nhắc hạn theo `(maNguoiDung, loaiSuKien, urlDiDen)`.
- Nhắc hạn nộp: `GioiHanP5.SoNgayNhacHanNop = 7` + sát hạn `SoNgayNhacHanNopGanNhat = 1` (lịch nộp báo cáo cho SV; hạn nộp điểm đợt cho GVHD/mentor); job nền `NhacHanNopHostedService` (cấu hình `Notifications:NhacHanNop` — `InitialDelayMinutes` 30, `IntervalHours` 12) + endpoint thủ công `POST /api/v1/thong-bao/nhac-han-nop`. Cùng job còn: nhắc mentor nhật ký chờ duyệt quá 3 ngày (gộp 1 thông báo/mentor/ngày) và digest “việc cần xử lý hôm nay” cho GVHD/mentor (tối đa 1/người/ngày, chỉ khi còn việc chờ) — chống trùng bằng `DaGuiTruocDoAsync` theo URL theo ngày/mốc nhắc.
- SMTP: `Smtp:Enabled/Host/Port/UseSsl/UserName/Password/FromEmail/FromName`; `Enabled=false` → chỉ log, `daGuiMail=false`.
- Docker: `backend/Dockerfile` multi-stage (SDK build → aspnet runtime, cổng 80); compose service `api` nhận `ConnectionStrings__Default`, `Redis__*`, `Smtp__*` qua biến môi trường; `depends_on` chờ postgres healthy.
- `thong_bao` và `nhat_ky_he_thong` **không có `ngay_sua`** → entity không kế thừa `BaseEntity`; `thong_bao` xoá mềm (`da_xoa`).

### Còn treo
- Có cần tạo tài khoản đăng nhập cho doanh nghiệp ngoài sau khi duyệt tờ trình không?
- SMTP production: đặt `Smtp__*` (hộp thư dùng chung của Khoa) trên Vercel — hiện `Enabled=false` nên mail chỉ ghi log, thông báo in-app vẫn chạy.
- Biểu mẫu mục TTTN/TTCM + mã CTĐT HKDN khóa 2026 + đề cương trọng số chính thức: chờ Khoa cấp.
- ERD `Ojt_v4_ERD.mdj` chưa cập nhật lên 47 bảng (giữ file nguồn, không xoá).
- Lưu file thật (CV/biểu mẫu/bài nộp) hiện `bytea` trong DB — MinIO để dành khi dữ liệu file lớn dần.
