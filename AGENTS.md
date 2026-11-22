# AGENTS.md — Hệ thống OJT (Thực tập sinh tốt nghiệp)

## 1. Trạng thái repository (quan trọng)

- Đã có backend P1–P4 (Auth + tài khoản, đợt/tuyển dụng/ứng tuyển, phiên OJT/nhật ký/bài nộp/DN ngoài/hồ sơ SV, rubric & chấm điểm) trong `backend/` (solution `Ojt.sln`, 4 project + test).
- `database/schema.sql` (33 bảng) và `database/seed.sql` (dữ liệu mẫu) đã áp vào PostgreSQL qua Docker.
- Chưa có frontend (chỉ có Test Console `/test` phục vụ kiểm thử API).
- File MDJ duy nhất giữ lại: `Ojt_v4_ERD.mdj` (nguồn xuất CSDL, không xoá).
- Kế hoạch code: `KEHOACH_CODE_OJT.md` (P0–P4 xong).
- Nhánh làm việc: `feature/p4-cham-diem` → merge vào `develop` → `main`.

## 2. Stack kỹ thuật (chốt, không thay đổi)

| Lớp | Công nghệ | Phiên bản |
|-----|-----------|-----------|
| Backend | ASP.NET Core Web API (C#) | .NET 8 LTS |
| ORM | EF Core + Npgsql | 8.x |
| Database | PostgreSQL 15 | Docker `postgres:15-alpine` |
| Auth | JWT + BCrypt (không SSO ở MVP) | — |
| Validation | FluentValidation | 11.x |
| Job nền | Hangfire + Redis | 1.8 / 7 |
| File | MinIO (S3 compatible) | latest |
| Frontend | React 18 + TypeScript + Vite | — |
| UI | Ant Design 5 | — |

**Không dùng:** Next.js, Redux, Prisma, SQL Server, MongoDB.

## 3. Cách chạy hạ tầng (PowerShell)

```powershell
# 1. Khởi động PostgreSQL + pgAdmin (chỉ có 2 service trong compose tại root)
docker compose up -d

# 2. Kiểm tra container
docker compose ps

# 3. Xem database (pgAdmin: http://localhost:5050, admin@ute.udn.vn / admin)
#    PostgreSQL host port: 5433 (container 5432), user: postgres, pass: postgres, db: ojt

# 4. Áp schema (PowerShell KHÔNG hỗ trợ '<' redirect — dùng Get-Content)
Get-Content database\schema.sql | docker exec -i ojt_pg psql -U postgres -d ojt

# 5. Kiểm tra 33 bảng
docker exec -i ojt_pg psql -U postgres -d ojt -c "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='public' AND table_type='BASE TABLE';"
```

**Gotcha:** Không dùng `docker compose down -v` khi đã có dữ liệu demo — sẽ mất volume.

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
- `Ojt.Application`: DTO, validator (FluentValidation), interface (`IAppDbContext`, `ICurrentUser`, `IAuthService`, `IUserService`, `IAuditLogger`, `ILoginAttemptTracker`, `ITokenService`).
- `Ojt.Infrastructure`: `AppDbContext` (map snake_case thủ công), `AuthService`, `UserService`, `JwtTokenService`, `AuditLogger`, `InMemoryLoginAttemptTracker`; P2–P3 services (đợt, tuyển dụng, ứng tuyển, phiên OJT, nhật ký, bài nộp, tờ trình, hồ sơ SV); P4 `Scoring/`: `RubricService`, `DanhGiaThucTapService`, `DanhGiaSanPhamService`, `DiemTongKetService`, `DanhGiaHelper`.
- `Ojt.Api`: chỉ controller + middleware + DI, **không viết LINQ trực tiếp**.
  - `Middleware/ExceptionHandlingMiddleware` → response envelope + map lỗi 401/403/404/409/422/423/500.
  - `Middleware/MustChangePasswordMiddleware` → chặn API khi `phai_doi_mat_khau = true`.
  - `Filters/ValidationFilter` → chạy FluentValidation cho mọi action.
- `tests/Ojt.UnitTests`: xUnit + EF Core InMemory (**138 test** phủ auth/tài khoản, P2–P3, rubric/chấm điểm/xếp loại P4).
- Chạy: `dotnet run --project src\Ojt.Api --urls "http://localhost:5080"`; test: `dotnet test`.

## 6. Quy tắc database (PostgreSQL)

- PK: `CHAR(36)` UUID, tên `ma_` + TênBảng.
- Mọi bảng nghiệp vụ có cột `da_xoa BOOLEAN DEFAULT FALSE` (soft delete, **không xóa cứng**).
- EF global query filter: `HasQueryFilter(e => !e.DaXoa)`.
- Unique index phải là **partial**: `WHERE da_xoa = FALSE`.
- Ngày giờ DB: `timestamptz`; ngày nghiệp vụ: `date`.
- Điểm: `numeric(5,2)`, 0–100. Làm tròn: `Math.Round(x, 2, MidpointRounding.AwayFromZero)`.
- Nếu đổi schema: cập nhật đồng bộ `database/schema.sql` + `KEHOACH_CODE_OJT.md`.
- Bảng `nhan_vien_dn` có thêm cột `ma_nguoi_dung` (FK → `nguoi_dung`, unique partial) để nhân viên DN đăng nhập — đã có trong `schema.sql`.
- Bảng `lan_import` **không** có `ngay_tao`/`ngay_sua` (chỉ `da_xoa` + `ngay_thuc_hien`); entity không kế thừa `BaseEntity`.
- P4: `diem_tong_ket.diem_tong` là cột **GENERATED STORED** (không ghi từ EF); giảng viên ghi đè bằng `diem_tong_dieu_chinh` (NULL = dùng điểm tự động). UNIQUE `(ma_sinh_vien, ma_dot)` và UNIQUE `ma_phien` trên 2 bảng đánh giá là ràng buộc **toàn phần** (không partial) → code dùng `IgnoreQueryFilters()` và phục hồi bản ghi xoá mềm thay vì insert mới.
- Nạp dữ liệu mẫu: `Get-Content database\seed.sql | docker exec -i ojt_pg psql -U postgres -d ojt`.

## 7. Auth & phân quyền

- Đăng nhập: email + mật khẩu (hash BCrypt), JWT access 30' + refresh 7 ngày.
- Lần đầu đăng nhập: `phai_doi_mat_khau = true`, chặn mọi API trừ `/auth/doi-mat-khau` (cho phép thêm `/auth/me`, `/auth/refresh`, `/auth/dang-xuat`).
- **Hạn đổi mật khẩu lần đầu 7 ngày** (`Auth:SoNgayDoiMatKhauLanDau`, cảnh báo sớm 2 ngày — `Auth:SoNgayCanhBaoTruocHan`): quá hạn **chỉ cảnh báo, KHÔNG khoá tài khoản**. Response `login`/`refresh`/`/auth/me` trả `hanDoiMatKhau`, `soNgayConLaiDoiMatKhau` (âm = quá hạn), `quaHanDoiMatKhau`, `sapHetHanDoiMatKhau`, `canhBao`. Ngày hạn tính theo múi giờ Việt Nam từ `ngay_cap_tai_khoan` (thiếu thì lấy `ngay_tao`).
- Mật khẩu ban đầu khi cấp tài khoản mới: **giống nhau cho tất cả mọi người** (`Ojt@2026`, cấu hình `Auth:DefaultPassword`), **không** sinh ngẫu nhiên theo từng email; response trả `matKhauBanDau` đúng 1 lần để giáo vụ gửi cho người dùng.
- Sai ≥5 lần: khóa 15 phút (Redis); ≥10 lần: `trang_thai = TamKhoa`.
- 8 vai trò: `SinhVien`, `GiangVien`, `GiaoVu`, `NhanVienDN`, `Admin`, `LanhDaoKhoa`, `TrungKhoa`, `TrungBoMon`.
- Email đăng nhập: SV `@sv.ute.udn.vn`, GV `@gv.ute.udn.vn`, DN mail cá nhân cũng được (không giới hạn domain).
- DataScope (kiểm tra trong handler, không chỉ controller):
  - `DN` chỉ thấy `ho_so_ung_tuyen` của `ma_doanh_nghiep` của mình.
  - `GVHD` chỉ thấy `phien_ojt` có `ma_giang_vien` của mình.
  - `SV` chỉ thấy dữ liệu của `ma_sinh_vien` của mình.
- Trả **404** thay vì 403 khi truy cập chéo (trừ admin).
- P4: chấm phiếu DN = `NhanVienDN` đúng doanh nghiệp của phiên; chấm phiếu GV = `GiangVien` phụ trách phiên; chốt/ghi đè điểm = GV phụ trách hoặc Admin; xác nhận phiếu, khoá/mở khoá điểm, xuất CSV = GiaoVu/Admin; dashboard = `VaiTro.DuocXemToanBo`; SV chỉ thấy điểm khi `trang_thai_khoa = DaKhoa`.

## 8. Response envelope (mọi API)

```json
{ "success": true, "data": null, "message": null, "errors": null, "traceId": "..." }
```

## 9. Audit log

- Mọi thao tác THEM/SUA/XOA/GHI_DE/MO_HAN/KHOA_DIEM ghi vào `nhat_ky_he_thong` (giá trị cũ/mới JSONB).
- Không audit bảng `nhat_ky_he_thong`, `thong_bao`.
- Không log mật khẩu, token, nội dung file, CCCD đầy đủ (mask `****1234`).

## 10. File upload

- Kiểm tra đuôi (.pdf/.png/.jpg/.jpeg), size ≤ 5MB, magic bytes.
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
2. **Mật khẩu ban đầu**: giống nhau cho mọi tài khoản (`Ojt@2026`), không sinh ngẫu nhiên theo email.
3. Mentor không duyệt nhật ký > 7 ngày → **giảng viên duyệt thay** (`la_duyet_thay`, `ly_do_duyet_thay`).
4. DN ngoài: duyệt tờ trình thì **tự tạo `doanh_nghiep`** từ thông tin tờ trình (bắt buộc MST); chưa tạo tài khoản đăng nhập cho DN ngoài.
5. Rút/ngừng thực tập: **đã có** (P3.1, trạng thái `Rut` + bắt buộc `ly_do_nghi`).
6. Gmail cá nhân: dùng cho vai trò `NhanVienDN` (mentor doanh nghiệp), không giới hạn domain.
7. Hạn đổi mật khẩu lần đầu **7 ngày**: quá hạn **chỉ cảnh báo, không khoá** tài khoản (đã code P1.9).

### Còn treo
- Có cần tạo tài khoản đăng nhập cho doanh nghiệp ngoài sau khi duyệt tờ trình không?
