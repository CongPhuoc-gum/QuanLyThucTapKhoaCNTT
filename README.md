# Hệ thống OJT — Quản lý thực tập tốt nghiệp

Hệ thống quản lý thực tập tốt nghiệp cho Khoa Công nghệ số (UTE).

## Link demo online

- Web: **https://ojt-ute.vercel.app**
- API: `https://ojt-ute.vercel.app/api/v1`
- Hạ tầng: Vercel (frontend tĩnh + API container) + Neon PostgreSQL.
- Hướng dẫn deploy lại: [`deploy/README.md`](deploy/README.md).
- Đây là môi trường demo; không nhập dữ liệu cá nhân thật.

## Deploy lên Vercel — vì sao push GitHub rồi mà web chưa đổi?

Project Vercel `ojt-ute` hiện deploy **bằng CLI từ máy dev** (`vercel --prod --regions sin1` ở thư mục gốc repo) — các lần lên sóng gần đây đều đi đường này, **không phải** Git push tự động kích hoạt. Vercel chỉ tự deploy khi **cả ba** điều kiện đúng:

1. Project đã nối GitHub repo (Vercel Dashboard → Project `ojt-ute` → Settings → Git → Connected Repository);
2. Push vào đúng **Production Branch** (thường là `main`) — push nhánh `feature/*` chỉ sinh bản Preview, không đổi bản production;
3. Auto Deploy đang bật (mặc định bật khi nối Git lần đầu).

Nếu push `main` mà ~2 phút sau web vẫn cũ: vào Dashboard → **Deployments** xem có deployment mới không (có mà lỗi → mở log xem build fail ở đâu); không có deployment nào → webhook GitHub ↔ Vercel bị đứt: ngắt kết nối rồi nối lại ở Settings → Git. Cách chắc chắn nhất hiện nay: commit + push, rồi ở thư mục gốc chạy `vercel --prod --regions sin1` (CLI deploy chính code trong thư mục hiện tại — nhớ commit trước để bản trên web khớp GitHub). Nếu schema đổi, áp migration lên Neon **trước** khi deploy code (xem `deploy/README.md` mục 5).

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
│   ├── nginx.conf               # SPA fallback + proxy /api → api:80
│   └── src/                     # React Router + Ant Design (8 vai trò)
├── database/
│   ├── schema.sql               # DDL 49 bảng PostgreSQL
│   ├── seed.sql                 # Dữ liệu mẫu (9 tài khoản, đợt OJT, rubric...)
│   └── migrations/              # Script nâng cấp cho volume đã có dữ liệu
├── docker-compose.yml           # postgres + redis + mailhog + api + frontend + pgadmin
├── run.ps1                      # Chạy nhanh full stack bằng Docker
└── OJT_v4_ERD.mdj               # Nguồn ERD (StarUML)
```

## Chạy nhanh (1 lệnh)

Cách nhanh nhất để có bản chạy thật (DB + Redis + MailHog + API + Web):

```powershell
# Mở PowerShell tại thư mục gốc dự án
.\run.ps1

# Nếu Windows chặn script (ExecutionPolicy), dùng:
powershell -NoProfile -ExecutionPolicy Bypass -File .\run.ps1
```

Script tự bật Docker Desktop nếu chưa chạy, build image, chờ API/Web sẵn sàng rồi mở
http://localhost:5081. Các tuỳ chọn:

| Lệnh | Việc làm |
|------|----------|
| `.\run.ps1` | Build + chạy full stack, mở web |
| `.\run.ps1 -NoBuild` | Chạy lại nhanh, không build lại image |
| `.\run.ps1 -Demo` | Chạy full stack + nạp dữ liệu demo qua API thật |
| `.\run.ps1 -Status` | Xem container và địa chỉ truy cập |
| `.\run.ps1 -Stop` | Dừng container (giữ dữ liệu) |
| `.\run.ps1 -ResetDb` | Xoá volume DB rồi nạp lại schema + seed (**mất dữ liệu**) |

Sau khi chạy:

| Dịch vụ | Địa chỉ |
|---------|---------|
| **Web (demo UI)** | http://localhost:5081 |
| API + Swagger + Test Console | http://localhost:5080 · `/swagger` · `/test` |
| MailHog (xem mail) | http://localhost:8025 |
| pgAdmin | http://localhost:5050 (`admin@ute.udn.vn` / `admin`) |

Tài khoản demo nằm ở mục [Tài khoản mẫu](#tài-khoản-mẫu-seedsql) bên dưới.

> Nếu chưa cài Docker Desktop: cài tại https://www.docker.com/products/docker-desktop/ rồi chạy lại script.
> Lần đầu build có thể mất vài phút; các lần sau dùng `-NoBuild` sẽ vào rất nhanh.

## Chạy dự án

### 1. Hạ tầng

Chạy **toàn bộ stack** bằng Docker (PostgreSQL + Redis + MailHog + API + Web + pgAdmin):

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
Get-ChildItem database\migrations\*.sql | Sort-Object Name | ForEach-Object {
    docker cp $_.FullName ojt_pg:/tmp/mig.sql
    docker exec -i ojt_pg psql -U postgres -d ojt -v ON_ERROR_STOP=1 -f /tmp/mig.sql
}
```

Kiểm tra: `SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='public' AND table_type='BASE TABLE';` → **49**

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
- Chạy bằng Docker: service `frontend` (nginx, container `ojt_web`) → http://localhost:5081, proxy `/api/` sang `api:80`.
- Sinh viên có **bảng tin thực tập** riêng `/bang-tin` (news feed) và **nhiều CV** trong `/ho-so-ca-nhan`; khi ứng tuyển bắt buộc chọn 1 CV.

Màn hình theo vai trò:

| Vai trò | Khu chức năng |
|---------|---------------|
| Sinh viên | Tổng quan (**thẻ “Đang thực tập”** hiện doanh nghiệp/vị trí/GVHD), **bảng tin thực tập** (`/bang-tin`), bài tuyển dụng + ứng tuyển (chọn CV), **hồ sơ cá nhân (nhiều CV — PDF, nội dung web hoặc link hồ sơ năng lực số)**, phiên thực tập, nhật ký tuần, bài nộp, tờ trình DN ngoài, **xem phiếu chấm DN/GV của mình khi đã chấm**, điểm của tôi, thông báo |
| Nhân viên DN — **HR** | Tổng quan, bài tuyển dụng (đăng/sửa/đóng), hồ sơ ứng tuyển (lọc, mời PV, kết quả, **gán mentor**), phiên thực tập, thông báo. **Không** duyệt nhật ký / chấm điểm |
| Nhân viên DN — **Mentor** | Tổng quan, hồ sơ & phiên **được gán**, duyệt nhật ký, chấm điểm quá trình, chấm bài nộp, rubric. **Không** đăng/sửa/đóng bài, không gán mentor |
| Nhân viên DN — **Cả hai** | Làm được cả HR và Mentor (kiêm nhiệm) |
| Giảng viên | Tổng quan, phiên thực tập, đánh giá/duyệt thay nhật ký, **chấm điểm bài nộp (0–10)**, rubric, chấm điểm sản phẩm, thành viên **hội đồng chấm mù**, điểm tổng kết, **thêm SV vào bài tuyển dụng** |
| Giáo vụ (đã thu hẹp) | **Gửi thư/thông báo** (trang Gửi mail) + **cấp/đặt lại mật khẩu tài khoản**. Các nghiệp vụ vận hành (đợt, bài, phiên…) chuyển sang Trưởng bộ môn/Admin |
| Admin | Toàn bộ quản trị: đợt OJT, duyệt/đóng bài, gán mentor, phiên, lịch nộp, tờ trình, rubric, hội đồng, xác minh chứng chỉ, điểm tổng kết + dashboard + CSV, tài khoản (**kể cả đổi vai trò chính**), nhật ký hệ thống, thông báo. **Không chấm/duyệt bài nộp** (chỉ xem) |
| Lãnh đạo khoa / Trung khoa / Trung bộ môn | Xem (chỉ đọc): đợt, bài tuyển dụng, phiên, nhật ký, **đề xuất + tờ trình DN ngoài** (Lãnh đạo khoa tạo được đề xuất DN), điểm tổng kết, thống kê điểm. **Không** xem bài nộp / phiếu chấm. Gồm cả tài khoản **Lãnh đạo nhà trường** (`lanhdaonhatruong@ute.udn.vn`, vai trò Lãnh đạo khoa) |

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

Script tự khởi động API ở cổng 5080, chạy **409 test case** (happy path + 401/403/404/409/422/423, phủ P1 → P5 + HR/Mentor), dọn dữ liệu test + khoá Redis rồi tắt API. Kết quả mong đợi: `409/409 PASS`.

Unit test: **396/396 PASS**, build `0 warning / 0 error`.

| Tham số | Ý nghĩa |
|---------|---------|
| `-SkipStartApi` | API đã chạy sẵn ở terminal khác |
| `-SkipCleanup` | Giữ dữ liệu test lại để xem trong pgAdmin |
| `-BaseUrl` | Đổi địa chỉ API (mặc định `http://localhost:5080`) |

## Tài khoản mẫu (seed.sql)

| Email | Mật khẩu | Vai trò | Ghi chú |
|-------|----------|---------|---------|
| `admin@ute.udn.vn` | `Abc123456@` | Admin | Không phải đổi mật khẩu |
| `giaovu01@ute.udn.vn` | `Abc123456@` | GiaoVu | Không phải đổi mật khẩu |
| `gv001@gv.ute.udn.vn` | `Abc123456@` | GiangVien | Không phải đổi mật khẩu |
| `sv001@sv.ute.udn.vn` | `Abc123456@` | SinhVien | Không phải đổi mật khẩu |
| `mentor01@gmail.com` | `Abc123456@` | NhanVienDN — Mentor | Không phải đổi mật khẩu |
| `hr01@gmail.com` | `Abc123456@` | NhanVienDN — HR | Không phải đổi mật khẩu |
| `lanhdaokhoa@ute.udn.vn` | `Abc123456@` | LanhDaoKhoa | Chỉ xem toàn bộ |
| `trungkhoa@ute.udn.vn` | `Abc123456@` | TrungKhoa | Chỉ xem toàn bộ |
| `trungbomon@ute.udn.vn` | `Abc123456@` | TrungBoMon | Chỉ xem toàn bộ |

Mật khẩu mặc định khi giáo vụ cấp tài khoản mới: **`Abc123456@` cho mọi tài khoản** (`Auth:DefaultPassword`, không sinh ngẫu nhiên từng email). Người dùng tự đổi trong mục **Tài khoản của tôi**; quản trị/giáo vụ có nút **Đặt lại mật khẩu** để trả về mặc định.

> Bảng trên áp dụng cho **seed local**. Bản demo online dùng cùng mật khẩu mặc định
> `Abc123456@` cho mọi tài khoản (xem `deploy/README.md`).

> Tài khoản demo online bổ sung: `nthquyen@ute.udn.vn` (Giảng viên kiêm Trưởng bộ môn), `htmle@ute.udn.vn` (**nay là Lãnh đạo khoa chính thức** — chuyển từ vai trò chính Giảng viên ngày 24/12/2026), `lanhdaonhatruong@ute.udn.vn` (Lãnh đạo nhà trường, vai trò Lãnh đạo khoa), SV Phước `22115141122115@sv.ute.udn.vn` — mật khẩu đều `Abc123456@`. Đổi vai trò chính của tài khoản: Admin sửa trong màn Tài khoản (ô Vai trò bật khi Admin đăng nhập; backend chặn Giáo vụ đổi vai trò chính, tự đổi của mình, và chuyển sang SinhVien/NhanVienDN).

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

Kết quả: 3 bài tuyển dụng (1 đã duyệt, 1 trả về, 1 chờ duyệt) do **HR** đăng, 1 hồ sơ ứng tuyển đã tiếp nhận và **gán mentor**, 1 phiên OJT, nhật ký tuần, lịch nộp + bài nộp, tờ trình DN ngoài đã duyệt, 2 chứng chỉ, kỹ năng/kinh nghiệm, phiếu chấm DN + GV, điểm tổng kết đã khoá 87.5, thông báo và nhật ký hệ thống. Script chạy lại an toàn (bỏ qua bản ghi đã có). Có thể chạy gọn bằng `.\run.ps1 -Demo`.

Muốn khôi phục trạng thái "bắt buộc đổi mật khẩu lần đầu" như seed: `UPDATE nguoi_dung SET phai_doi_mat_khau = TRUE WHERE vai_tro <> 'Admin';`.

## Nghiệp vụ bổ sung (góp ý giảng viên 24/12/2026)

- **Ngành của trường**: bảng `nganh` gồm 17 ngành; `sinh_vien.ma_nganh` + `bai_tuyen_dung.ma_nganh` (để trống = tuyển mọi ngành, SV ngành khác ứng tuyển bình thường); lọc/tag ngành ở danh sách bài + bảng tin; SV tự chọn ngành trong Hồ sơ cá nhân (`GET/PUT /ho-so-sinh-vien/thong-tin`).
- **Tạo đợt gắn QLDT**: bắt buộc chọn học phần **đã có mã QLDT** (chỉ học phần đã import/đồng bộ từ QLDT mới tạo đợt được; thiếu/không phải QLDT → 422); ngày bắt đầu đợt không trước ngày hiệu lực QLDT (`hoc_phan.ngay_hieu_luc`); hạn nộp điểm tự tính = **ngày kết thúc + 1 tháng** (cuối ngày giờ VN; ngày kết thúc mặc định = ngày bắt đầu + 5 tháng ⇒ hạn = bắt đầu + 6 tháng). **Không còn thời gian thực tập cấp đợt** — mỗi SV một khoảng riêng nằm ở phiên OJT.
- **Đăng ký môn theo đợt**: import Excel từng học phần (Học kỳ doanh nghiệp / Thực tập tốt nghiệp), mỗi SV 1 học phần/đợt; Trưởng bộ môn/Admin import được ngay trong wizard tạo đợt (tự mở hộp import sau khi tạo xong); SV xem học phần đã đăng ký ở `/dang-ky-cua-toi`.
- **Mẫu chấm điểm (rubric)**: ở bước “Thành phần điểm” khi tạo đợt, **Import mẫu chấm điểm** từ Excel (sheet `TieuChi`: `Loai` DN/GV, `TenBo`, `TenTieuChi`, `MoTa` gắn CLO, `DiemToiDa` — tổng mỗi bộ đúng **10 điểm**, hệ thống quy đổi ×10 ra trọng số %) để tạo bộ rubric cho đợt; DN/GV chấm từng tiêu chí 0–10 ngay trên web thay vì mở Excel. Mẫu từ đề cương chi tiết nằm ở `chamdiem/mau_cham_diem_*.xlsx`. Hội đồng chấm mù 0–10 theo đường riêng (không dùng rubric DN/GV).
- **Hội đồng**: Trưởng bộ môn tạo hàng loạt theo đợt (wizard chia SV đều vòng tròn theo lớp/MSSV; mỗi SV tối đa 1 hội đồng/đợt); GV thành viên nhập điểm mù (chưa đủ thành viên thì không thấy điểm nhau); đủ thành viên → điểm hội đồng = trung bình × 10 vào thành phần điểm.
- **Đơn SV đổi chỗ / làm thêm DN thứ 2**: phải được Trưởng bộ môn/Trưởng khoa/Admin duyệt trước (“giấy xin phép”); duyệt đổi chỗ → phiên cũ chuyển `Rut` (giữ nguyên ngày đã thực tập + lý do), tạo phiên chính mới ở DN đích; DN mới chỉ thấy CV/hồ sơ ứng tuyển, không thấy lịch sử phiên ở DN cũ.
- **CV cách 2 — hồ sơ năng lực số**: ngoài file PDF/nội dung web, SV gắn link `url_ho_so_nang_luc_so` (validate http/https); hiện trên thẻ CV và trong chi tiết hồ sơ ứng tuyển để DN/GV bấm xem.
- **Đề xuất doanh nghiệp**: **không bắt buộc thông tin HR/Mentor** (chỉ cần thông tin doanh nghiệp + liên hệ); cấp tài khoản HR/Mentor chỉ khi đề xuất có email; Lãnh đạo khoa cũng tạo được đề xuất.
- **Doanh nghiệp thật**: 10 DN từ danh sách Khoa cấp (`DSDoanhNghiep_UTE_CNS.xlsx`) đã nạp qua luồng Đề xuất → Duyệt → Tạo DN (chống trùng theo MST chuẩn hoá, trạng thái Đang hợp tác, người đại diện/số lượng max nằm ở ghi chú); dữ liệu mẫu seed (DN Sao Việt + tài khoản `hr01`/`mentor01`) được giữ cho demo. Lưu ý MST của VNNIC trong file gốc bất thường (`02435564944(909`) — cần Khoa xác nhận lại.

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
- Sai mật khẩu 5 lần → khoá tạm 15 phút (423); 10 lần → tài khoản `TamKhoa`. Mật khẩu cấp mới dùng chung `Abc123456@`.
- **Import tài khoản từ Excel** (`POST /nguoi-dung/import`): màn hình Tài khoản người dùng có nút *Import từ Excel* → tải file mẫu `.xlsx` (2 sheet: `Tai khoan` + `Huong dan`), điền dữ liệu, tải lên để xem trước ngay trên trình duyệt rồi mới gửi. File tối đa 5MB / 500 dòng; dòng lỗi bị bỏ qua và báo theo đúng số dòng Excel, dòng hợp lệ vẫn được tạo; tải được file kết quả. Kiểm tra trùng email/CCCD/mã số cả trong file lẫn với dữ liệu đã có; tài khoản đã xoá mềm không chiếm khoá (unique partial `WHERE da_xoa = FALSE`).

## API đã có (P2 — đợt, tuyển dụng, ứng tuyển)

| Method | Endpoint | Quyền |
|--------|----------|-------|
| GET | `/api/v1/dot-ojt` | Đã đăng nhập |
| GET | `/api/v1/dot-ojt/{maDot}` | Đã đăng nhập |
| POST | `/api/v1/dot-ojt` | TrungBoMon, Admin |
| PUT | `/api/v1/dot-ojt/{maDot}` | TrungBoMon, Admin |
| PATCH | `/api/v1/dot-ojt/{maDot}/trang-thai` | TrungBoMon, Admin |
| DELETE | `/api/v1/dot-ojt/{maDot}` | TrungBoMon, Admin |
| GET | `/api/v1/bai-tuyen-dung` | Đã đăng nhập (DataScope) |
| GET | `/api/v1/bai-tuyen-dung/ky-nang` | Đã đăng nhập |
| GET | `/api/v1/bai-tuyen-dung/{maBai}` | Đã đăng nhập (DataScope) |
| POST | `/api/v1/bai-tuyen-dung` | NhanVienDN (HR/CaHai) |
| PUT | `/api/v1/bai-tuyen-dung/{maBai}` | NhanVienDN (HR/CaHai) |
| PATCH | `/api/v1/bai-tuyen-dung/{maBai}/duyet` | TrungBoMon, Admin |
| PATCH | `/api/v1/bai-tuyen-dung/{maBai}/tra-ve` | TrungBoMon, Admin |
| PATCH | `/api/v1/bai-tuyen-dung/{maBai}/dong` | NhanVienDN (HR/CaHai), Admin |
| DELETE | `/api/v1/bai-tuyen-dung/{maBai}` | NhanVienDN (HR/CaHai), Admin |
| GET | `/api/v1/ung-tuyen` | Đã đăng nhập (DataScope) |
| GET | `/api/v1/ung-tuyen/{maHoSo}` | Đã đăng nhập (DataScope) |
| POST | `/api/v1/ung-tuyen` | SinhVien (bắt buộc `maHoSoCaNhan`) |
| POST | `/api/v1/ung-tuyen/them-sinh-vien` | GiangVien, GiaoVu, Admin |
| PATCH | `/api/v1/ung-tuyen/{maHoSo}/moi-phong-van` | NhanVienDN (HR/CaHai) |
| PATCH | `/api/v1/ung-tuyen/{maHoSo}/ket-qua` | NhanVienDN (HR/CaHai) |
| PATCH | `/api/v1/ung-tuyen/{maHoSo}/gan-mentor` | NhanVienDN (HR/CaHai), Admin, GiaoVu |
| GET | `/api/v1/ung-tuyen/mentor` | NhanVienDN, Admin, GiaoVu |

Quy tắc nghiệp vụ P2:

- `dot_ojt`: unique `(hoc_ky, nam_hoc)`; trạng thái `ChuanBi → DangDienRa → DaKetThuc → DaKhoa`; tổng trọng số DN + GV phải bằng 100; chỉ xoá được đợt `ChuanBi` chưa có bài tuyển dụng.
- `bai_tuyen_dung`: **HR** (hoặc `CaHai`) đăng → `ChoDuyet` (SV chưa thấy) → Trưởng bộ môn/Admin **duyệt** mới hiện cho SV; có thể **trả về** kèm lý do (HR sửa xong quay lại `ChoDuyet`); bài lưu `ma_hr_phu_trach`, chọn được **ngành tuyển dụng** (`ma_nganh`, để trống = mọi ngành). Bài đã duyệt không xoá được, chỉ **đóng**: DN chỉ đóng khi `soLuongConLai = 0`; Admin đóng được mọi bài đã duyệt (spam/sai nội dung) + thông báo cho DN + audit.
- `ho_so_ung_tuyen`: mỗi SV chỉ 1 hồ sơ / bài (unique `(ma_sinh_vien, ma_bai)`); khi ứng tuyển **bắt buộc chọn 1 CV** (`maHoSoCaNhan`) thuộc chính SV, thiếu hoặc CV của người khác → 422.
- **HR / Mentor trong DN**: HR lọc – xét – mời PV – nhập kết quả – **gán mentor**; Mentor chỉ thấy hồ sơ/phiên/bài nộp **được gán**. Khi tiếp nhận, nếu DN đã có mentor thì **bắt buộc chọn mentor**; HR `CaHai` không chọn thì tự gán chính mình. Mentor thuần không đăng/sửa/đóng bài, không xét hồ sơ (403).
- **Thêm SV trực tiếp**: Giảng viên/Giáo vụ/Admin thêm SV vào bài đã duyệt (`POST /ung-tuyen/them-sinh-vien`), trạng thái `TiepNhan`, bỏ qua hạn nộp/chỉ tiêu; nếu bài còn slot thì trừ slot, có audit + thông báo.
- Phỏng vấn: MVP chỉ hỗ trợ `ONLINE` (`TRUC_TIEP` → 422).
- **Trừ slot**: DN tiếp nhận SV → `so_luong_con_lai - 1` trong transaction có `SELECT … FOR UPDATE`, `phien_ban + 1`; hết slot thì bài tự `DaDong`; hết slot mà vẫn tiếp nhận → 409 và rollback.
- DataScope: SV chỉ thấy hồ sơ của mình; HR thấy toàn bộ hồ sơ của DN; Mentor chỉ thấy hồ sơ được gán; truy cập chéo trả **404**.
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
| POST | `/api/v1/phien-ojt` | TrungBoMon, Admin |
| PUT | `/api/v1/phien-ojt/{maPhien}` | TrungBoMon, Admin |
| PATCH | `/api/v1/phien-ojt/{maPhien}/trang-thai` | TrungBoMon, Admin |
| DELETE | `/api/v1/phien-ojt/{maPhien}` | TrungBoMon, Admin |
| GET | `/api/v1/nhat-ky-tuan` | Đã đăng nhập (DataScope) |
| GET | `/api/v1/nhat-ky-tuan/{maNhatKy}` | Đã đăng nhập (DataScope) |
| POST | `/api/v1/nhat-ky-tuan` | SinhVien |
| PUT | `/api/v1/nhat-ky-tuan/{maNhatKy}` | SinhVien |
| PATCH | `/api/v1/nhat-ky-tuan/{maNhatKy}/duyet` | NhanVienDN (Mentor/CaHai) |
| PATCH | `/api/v1/nhat-ky-tuan/{maNhatKy}/danh-gia` | GiangVien |
| PATCH | `/api/v1/nhat-ky-tuan/{maNhatKy}/duyet-thay` | GiangVien |
| DELETE | `/api/v1/nhat-ky-tuan/{maNhatKy}` | SinhVien |
| GET | `/api/v1/lich-bao-cao` | Đã đăng nhập |
| GET | `/api/v1/lich-bao-cao/{maLich}` | Đã đăng nhập |
| POST | `/api/v1/lich-bao-cao` | Admin, GiaoVu |
| PUT | `/api/v1/lich-bao-cao/{maLich}` | Admin, GiaoVu |
| PATCH | `/api/v1/lich-bao-cao/{maLich}/khoa` | Admin, GiaoVu |
| DELETE | `/api/v1/lich-bao-cao/{maLich}` | Admin, GiaoVu |
| GET | `/api/v1/bai-nop` | SinhVien, GiangVien, NhanVienDN, GiaoVu, Admin (DataScope; lãnh đạo → 403) |
| GET | `/api/v1/bai-nop/{maBaiNop}` | SinhVien, GiangVien, NhanVienDN, GiaoVu, Admin (DataScope; lãnh đạo → 403) |
| POST | `/api/v1/bai-nop` | SinhVien |
| PATCH | `/api/v1/bai-nop/{maBaiNop}/cham` | GiangVien, NhanVienDN (Mentor) — điểm 0–10 + nhận xét |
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
| GET | `/api/v1/ho-so-ca-nhan` | SinhVien (CV của mình); GiangVien/GiaoVu/Admin (truyền `maSinhVien`) |
| GET | `/api/v1/ho-so-ca-nhan/{maHoSoCaNhan}` | Chủ CV, GiangVien/GiaoVu/Admin được xem |
| POST | `/api/v1/ho-so-ca-nhan` | SinhVien |
| PUT | `/api/v1/ho-so-ca-nhan/{maHoSoCaNhan}` | SinhVien |
| DELETE | `/api/v1/ho-so-ca-nhan/{maHoSoCaNhan}` | SinhVien |
| GET | `/api/v1/ho-so-ca-nhan/sinh-vien` | GiangVien, GiaoVu, Admin |

Quy tắc nghiệp vụ P3:

- **P3.1 phiên OJT**: `phien_ojt` sinh ra từ hồ sơ ứng tuyển đã được DN tiếp nhận; mỗi SV chỉ 1 phiên / đợt; trạng thái `DangThucTap → DaHoanThanh / Rut` (rút bắt buộc có `lyDoNghi`); phiên đã có nhật ký/bài nộp thì **không xoá được** (409).
- **P3.2 / P3.3 nhật ký tuần**: SV nộp theo tuần 1–20 (ngoài khoảng → 422), mỗi tuần 1 bản (trùng → 409). Mentor duyệt kèm điểm 0–10; GV đánh giá tổng hợp sau khi mentor duyệt. Mentor chưa duyệt quá **7 ngày** thì GV được **duyệt thay** (`laDuyetThay = true` + `lyDoDuyetThay`, điểm ghi vào `DanhGiaGiangVien`); chưa đủ 7 ngày → 409. Nhật ký đã duyệt thì không sửa / xoá.
- **P3.4 lịch nộp**: mỗi đợt 1 lịch / loại (`DeCuong`, `NhatKy`, `BieuMauKy`, `BaoCao`); `hanNop` phải sau `ngayBatDauNop`. **Khoá lịch** (`daKhoa = true`) chuyển bài nộp `Muon` → `Khoa`, chặn nộp tiếp (409), ghi audit `KHOA_DIEM`; mở khoá ghi `MO_HAN`.
- **P3.5 bài nộp**: `trangThaiNop = DungHan` nếu nộp ≤ `hanNop`, ngược lại `Muon`. Mỗi lần nộp tạo **phiên bản mới** (`phienBan = max + 1`, tính cả bản đã xoá mềm); chỉ bản mới nhất là `laPhienBanHienTai`. Xoá bản hiện tại → bản trước được khôi phục. Chỉ nhận `.pdf/.png/.jpg/.jpeg` ≤ 5MB. **Không có bước duyệt bài nộp**: GV/mentor xem và **chấm điểm 0–10 + nhận xét** (`PATCH /bai-nop/{id}/cham`); Giáo vụ/Admin chỉ xem; bài đã có điểm thì SV không xoá được (409).
- **P3.6 doanh nghiệp ngoài**: SV nộp tờ trình (mỗi SV 1 tờ trình / đợt, trừ tờ trình bị từ chối). Giáo vụ duyệt → nếu chưa gắn `maDoanhNghiep` thì hệ thống **tự tạo `doanh_nghiep`** từ thông tin tờ trình (bắt buộc MST); MST đã tồn tại thì gắn vào DN đó; từ chối bắt buộc có `lyDoTuChoi` (thiếu → 422).
- **P3.7 hồ sơ SV**: SV chỉ thao tác trên hồ sơ của mình; Giáo vụ/Admin chỉ **đọc** và **xác minh** chứng chỉ. Chứng chỉ đã xác minh thì không sửa/xoá (409); điểm chứng chỉ `numeric(4,2)` → 100 trả 422, mức độ kỹ năng 0–10 → 11 trả 422. Khai lại kỹ năng đã xoá mềm sẽ **khôi phục** bản ghi cũ thay vì tạo mới.
- **P3.8 hồ sơ cá nhân (CV)**: 1 SV có **nhiều CV** (`ho_so_ca_nhan`), mỗi CV có tiêu đề, vị trí mong muốn, thư giới thiệu và tham chiếu kỹ năng/kinh nghiệm/chứng chỉ đã khai; ứng tuyển bắt buộc chọn CV. GV/Giáo vụ/Admin xem được CV để xét hồ sơ.
- DataScope: SV thấy dữ liệu của mình; **HR thấy toàn bộ hồ sơ của DN**, Mentor chỉ thấy hồ sơ/phiên/bài nộp **được gán**; GV thấy phiên mình phụ trách; truy cập chéo trả **404**. `LanhDaoKhoa/TrungKhoa/TrungBoMon` xem toàn bộ nhưng không ghi, **không xem bài nộp** (GET `/bai-nop` → 403).

## API đã có (P4 — rubric & chấm điểm)

| Method | Endpoint | Quyền |
|--------|----------|-------|
| GET | `/api/v1/rubrics` | Đã đăng nhập |
| GET | `/api/v1/rubrics/{maBoRubric}` | Đã đăng nhập |
| POST | `/api/v1/rubrics` | Admin, GiaoVu, TrungBoMon |
| PUT | `/api/v1/rubrics/{maBoRubric}` | Admin, GiaoVu, TrungBoMon |
| PATCH | `/api/v1/rubrics/{maBoRubric}/trang-thai` | Admin, GiaoVu, TrungBoMon |
| DELETE | `/api/v1/rubrics/{maBoRubric}` | Admin, GiaoVu, TrungBoMon |
| POST | `/api/v1/rubrics/{maBoRubric}/tieu-chi` | Admin, GiaoVu, TrungBoMon |
| PUT | `/api/v1/rubrics/{maBoRubric}/tieu-chi/{maTieuChi}` | Admin, GiaoVu, TrungBoMon |
| DELETE | `/api/v1/rubrics/{maBoRubric}/tieu-chi/{maTieuChi}` | Admin, GiaoVu, TrungBoMon |
| GET | `/api/v1/danh-gia-thuc-tap` | Đã đăng nhập (DataScope; lãnh đạo → 403) |
| GET | `/api/v1/danh-gia-thuc-tap/{maDanhGia}` | Đã đăng nhập (DataScope; lãnh đạo → 403) |
| POST | `/api/v1/danh-gia-thuc-tap` | NhanVienDN (Mentor/CaHai) |
| PUT | `/api/v1/danh-gia-thuc-tap/{maDanhGia}` | NhanVienDN (Mentor/CaHai) |
| PATCH | `/api/v1/danh-gia-thuc-tap/{maDanhGia}/xac-nhan` | Admin, GiaoVu |
| DELETE | `/api/v1/danh-gia-thuc-tap/{maDanhGia}` | Admin, GiaoVu |
| GET | `/api/v1/danh-gia-san-pham` | Đã đăng nhập (DataScope; lãnh đạo → 403) |
| GET | `/api/v1/danh-gia-san-pham/{maDanhGia}` | Đã đăng nhập (DataScope; lãnh đạo → 403) |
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
- **Phân quyền P4**: chỉ **Mentor** (`CaHai` cũng được) thuộc đúng DN của phiên được chấm phiếu DN; **HR thuần không chấm điểm** (403). Giảng viên phụ trách chấm phiếu GV và quyết định điểm tổng kết. **Lãnh đạo khoa/Trung khoa/Trung bộ môn không xem phiếu chấm** (`GET /danh-gia-thuc-tap`, `/danh-gia-san-pham` → 403), chỉ xem điểm tổng kết + dashboard.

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

- **P5.1 thông báo**: mọi thao tác nghiệp vụ chính tự phát thông báo trong ứng dụng + email: mời/kết quả phỏng vấn, bài tuyển dụng được duyệt/trả về (→ **toàn bộ nhân viên DN**, gồm HR và Mentor), nhật ký được duyệt / không duyệt / duyệt thay (→ SV), nhắc hạn nộp trước **3 ngày** (`GioiHanP5.SoNgayNhacHanNop`), điểm được công bố khi khoá (→ SV). Gửi thủ công truyền **đúng một** trong `maNguoiDung` hoặc `vaiTro` (cả hai/rỗng → 422). Job nhắc hạn nộp chống gửi trùng theo `(người dùng, loại sự kiện, URL)`; lỗi gửi mail **không** làm hỏng nghiệp vụ (`daGuiMail = false`, thông báo vẫn lưu).
- **P5.2 audit log**: `nhat_ky_he_thong` ghi THEM/SUA/XOA/GHI_DE/MO_HAN/KHOA_DIEM; tra cứu lọc theo `tenBang`, `hanhDong`, `maNguoiDung`, `tuNgay`/`denNgay`, `tuKhoa`. Hành động sai → 422. Không audit chính bảng `nhat_ky_he_thong` và `thong_bao`; không log mật khẩu/token/nội dung file.
- **P5.3 bảo mật**: sai mật khẩu **5 lần → khoá 15 phút** lưu trong **Redis** (`ojt:dang-nhap-sai:*`, `ojt:dang-nhap-khoa:*`, TTL 900s) — không ghi bộ đếm vào DB; Redis tắt thì tự dùng bộ đếm in-memory.
- **P5.4 Docker**: `backend/Dockerfile` (multi-stage, cổng 80) + `docker-compose.yml` chạy full stack; API đọc cấu hình qua biến môi trường (`ConnectionStrings__Default`, `Redis__*`, `Smtp__*`).

### Test Console (UI test bằng chuột)

http://localhost:5080/test — 18 mục, **164 nút**, không cần gõ lệnh:

| Mục | Nội dung |
|-----|----------|
| 1–2 | Đăng nhập, token, đổi mật khẩu, refresh, đăng xuất, **cảnh báo hạn đổi mật khẩu** |
| 3 | Quản lý tài khoản (tạo GV/SV/DN, sửa, khoá, xoá, import, lấy mã hồ sơ) |
| 4–5 | Case lỗi auth/upload, kiểm tra envelope |
| 6–8 | Đợt OJT, bài tuyển dụng (HR đăng), ứng tuyển: **tạo/chọn CV**, gán mentor, trừ slot |
| 9 | **P3.1 phiên thực tập** — tạo / sửa / chi tiết / đổi trạng thái / rút / xoá |
| 10 | **P3.2–P3.3 nhật ký tuần** — nộp, sửa, mentor duyệt, GV đánh giá, GV duyệt thay |
| 11 | **P3.4–P3.5 lịch & bài nộp** — tạo lịch, khoá/mở khoá, nộp nhiều phiên bản, **chấm điểm 0–10**, xoá |
| 12 | **P3.6 tờ trình DN ngoài** — nộp, duyệt (tự tạo DN), từ chối |
| 13 | **P3.7 hồ sơ SV** — chứng chỉ (xác minh), kỹ năng, kinh nghiệm |
| 14 | **P4.1 bộ rubric** — tạo/sửa/xoá, thêm/sửa/xoá tiêu chí, bật/ngưng, case lỗi trọng số |
| 15 | **P4.2–P4.3 chấm điểm** — bảng điểm tiêu chí, chấm DN/GV, sửa phiếu, xác nhận, case lỗi |
| 16 | **P4.4–P4.7 điểm tổng kết** — chốt, ghi đè/bỏ ghi đè, khoá/mở khoá, dashboard, xuất CSV, SV xem điểm |
| 17 | **P5.1 thông báo** — danh sách/đếm chưa đọc/chi tiết, đánh dấu đã đọc, gửi thủ công hoặc theo vai trò, job nhắc hạn nộp, xoá, case lỗi 401/403/404/422 |
| 18 | **P5.2 audit log** — tra cứu/lọc theo bảng + hành động + từ khoá, chi tiết giá trị cũ/mới, case lỗi 403/404/422 |

Gợi ý thứ tự test P3: đăng nhập Admin (mục 1) → mục 3 tạo tài khoản SV/GV/DN mới (ghi lại email/mật khẩu) → đổi mật khẩu lần đầu → **mục 8 SV tạo CV rồi nộp hồ sơ** (bắt buộc chọn CV) → đăng nhập `hr01@gmail.com` mời PV, nhập kết quả và **chọn Mentor** → mục 9 lấy mã hồ sơ + tạo phiên → đăng nhập SV nộp nhật ký (mục 10) và bài (mục 11) → mentor duyệt nhật ký → GV đánh giá nhật ký và **chấm điểm bài nộp** → mục 12 nộp + duyệt tờ trình → mục 13 hồ sơ SV.

Gợi ý test HR/Mentor: HR (`hr01@gmail.com`) đăng bài + duyệt hồ sơ + gán mentor; Mentor (`mentor01@gmail.com`) chỉ thấy hồ sơ/phiên được gán, duyệt nhật ký và chấm điểm. Mentor thử đăng bài hoặc HR thử chấm điểm → **403**.

Gợi ý thứ tự test P4: Admin tạo 2 bộ rubric DN/GV ở **mục 14** (chọn loại rồi bấm *Tạo bộ rubric*) → tạo phiên ở **mục 9** → đăng nhập mentor, mục 14 nạp rubric DN rồi **mục 15** bấm *Chấm DN* → đăng nhập GV, nạp rubric GV, *Chấm GV* → **mục 16** *Chốt điểm* (GV) → Admin *Khoá / công bố*, xem *Dashboard*, *Xuất CSV* → đăng nhập SV, *SV xem điểm của tôi*.

Gợi ý thứ tự test P5: đăng nhập Admin → **mục 17** dán mã người dùng (hoặc chọn vai trò) rồi *Gửi thông báo* → mở http://localhost:8025 xem mail → đăng nhập người nhận, *Danh sách thông báo của tôi*, *Đánh dấu đã đọc*, *Xoá* → quay lại Admin, *Chạy job nhắc hạn nộp* (tạo trước 1 lịch nộp còn ≤ 3 ngày ở mục 11) → **mục 18** *Danh sách nhật ký*, lọc theo bảng/hành động, *Chi tiết*. Thử luôn các nút case lỗi 401/403/404/422.

## Nhánh Git

| Nhánh | Mục đích |
|-------|----------|
| `main` | Bản ổn định / demo — nhánh chính, đã gộp đủ P1–P5 + frontend |
| `develop` | Nhánh tích hợp cũ (có thể đồng bộ lại từ `main` khi cần) |
| `feature/*` | Mỗi tính năng một nhánh, tách từ `main` |

Quy trình: tạo `feature/...` từ `main` → commit → push → Pull Request → merge vào `main`.
Sau khi merge: `git checkout main; git pull` để lấy bản mới nhất.
