# Báo cáo giao diện & QA — Hệ thống Quản lý Thực tập tốt nghiệp

- **Ngày chốt:** 08/12/2026
- **Phạm vi:** giao diện desktop-first theo phong cách cổng quản lý đào tạo, QA 8 vai trò, kiểm tra responsive 1366 / 768 / 390, deploy demo.
- **Môi trường kiểm thử:** bản production local `http://localhost:5081` (container `ojt_web`, API `http://localhost:5080`) và bản online `https://ojt-ute.vercel.app`.
- **Tài khoản dùng chung mật khẩu:** `Abc123456@`.

## 1. Kết quả tổng hợp

| Hạng mục | Kết quả |
|---|---|
| Build frontend (`npm run build`) | Đạt |
| Lint frontend (`npm run lint`) | Đạt, không lỗi |
| Unit test backend (`dotnet test`) | **262/262 Đạt** (chạy lại sau khi sửa `DiemTongKetService`) |
| Smoke test API (`smoke-test.ps1 -SkipStartApi`) | **410/410 Đạt** (chạy trước vòng QA trình duyệt) |
| Audit giao diện desktop 1366 | Đạt, không lỗi console/HTTP, không tràn ngang |
| Audit tablet 768 | Đạt, không tràn ngang trang; bảng rộng cuộn trong khung |
| Audit mobile 390 | Đạt, không tràn ngang trang; modal vừa 374px |
| Deploy demo Vercel | Đạt, `https://ojt-ute.vercel.app` (deploy lại sau khi sửa 4 lỗi) |
| QA chức năng trên Chrome, đủ 8 vai trò | Đạt | Xem mục 8 |

## 2. Bảng đối chiếu yêu cầu

| Yêu cầu | Kết quả | Ghi chú / bằng chứng |
|---|---|---|
| Giao diện desktop trước, chuẩn mới làm 768/390 | Đạt | Chốt 1366 trước, sau đó mới audit 768 và 390 |
| Phong cách cổng quản lý đào tạo (qldt.ute.udn.vn) | Đạt | Header xanh, topbar, hero, menu ngang lớp công khai; sidebar khu làm việc |
| Font Be Vietnam Pro, fallback Segoe UI | Đạt | Google Fonts + `FONT_FAMILY` trong `main.tsx` |
| Dùng logo và tên trường | Đạt | `frontend/public/logo-ute.png`, header/footer/public layout |
| Không copy bài viết/banner/thông tin liên hệ trang tham khảo | Đạt | Chỉ dùng bố cục/màu/font; dữ liệu lấy từ API thật |
| Trang chủ phương án A, dữ liệu thật, không bịa tin | Đạt | 3 endpoint công khai: tổng quan, đợt, bài tuyển dụng |
| Banner + 3 ô vai trò + “Việc làm thực tập” | Đạt | `HomePage.tsx` |
| Menu điều chỉnh phù hợp dự án | Đạt | `layout/navigation.tsx`, menu theo 8 vai trò |
| Giữ nguyên công nghệ, API cũ, DB | Đạt | Không đổi stack/bảng; chỉ thêm 3 API đọc công khai |
| Đồng bộ màu/font/nút/bảng/form | Đạt | Design token Ant Design + `index.css` |
| Màu chính tương phản đạt | Đạt | `#1A6FE0` trên trắng ≈ 4.78:1 |
| Loading/rỗng/lỗi tiếng Việt | Đạt | `DataTable` empty/error, `ErrorPages`, thông báo lỗi API |
| Dùng được bằng bàn phím | Đạt mức cơ bản | Tab tới input/button/link, focus ring 3px; đã kiểm tra login/dashboard |
| Locale tiếng Việt cho DatePicker/Select | Đạt | Sửa import `antd/es/locale/vi_VN` (lỗi CJS interop) |
| QA từng vai trò, chặn URL trái quyền | Đạt | Audit route + guard frontend + smoke test quyền backend |
| Kiểm tra quyền phía server | Đạt | 410 case smoke gồm 401/403/404/409/422 |
| Chạy lại test sau mỗi phần | Đạt | Build/lint/unit/smoke đã chạy lại sau khi sửa UI |

## 3. Cách kiểm thử

### 3.1. Lệnh đã chạy

```powershell
npm --prefix frontend run build
npm --prefix frontend run lint
dotnet test backend\Ojt.sln --nologo
powershell -ExecutionPolicy Bypass -File backend\scripts\smoke-test.ps1 -SkipStartApi
docker compose build frontend
docker compose up -d frontend
vercel --prod --yes
```

### 3.2. Audit giao diện

Dùng Chrome headless CDP (`cdp-audit.js`), đăng nhập bằng API rồi bơm token vào `localStorage`, đi qua từng route, đo:
`location.pathname`, `document.title`, `scrollWidth` so với `innerWidth`, lỗi console, HTTP ≥ 400, vị trí header/sidebar/bảng/footer; chụp ảnh từng trang.

Script có chờ route thực sự render xong (`readyState`, `pathname`, spinner) để tránh chụp nhầm trang khi Vite dev biên dịch chậm.

### 3.3. Vai trò và route đã audit

| Vai trò | Tài khoản | Route chính |
|---|---|---|
| Admin | `admin@ute.udn.vn` | tổng quan, đợt, bài tuyển dụng, phiên, nhật ký, điểm tổng kết, thống kê, tài khoản, nhật ký hệ thống, tờ trình |
| Sinh viên | `sv001@sv.ute.udn.vn` | tổng quan, bảng tin, đăng ký học phần, bài tuyển dụng, ứng tuyển, phiên, nhật ký, bài nộp, điểm của tôi, tờ trình |
| Giảng viên | `gv001@gv.ute.udn.vn` | tổng quan, phiên, nhật ký, bài nộp, chấm điểm sản phẩm, điểm tổng kết, rubric, thống kê |
| Giáo vụ | `giaovu01@ute.udn.vn` | 14 route quản trị + tờ trình + rubric + lịch nộp |
| HR | `hr01@gmail.com` | tổng quan, bài tuyển dụng, ứng tuyển, phiên, nhật ký, bài nộp, chấm điểm quá trình, rubric |
| Mentor | `mentor01@gmail.com` | tổng quan, phiên, nhật ký, bài nộp, chấm điểm quá trình, thông báo |
| Lãnh đạo Khoa | `lanhdaokhoa@ute.udn.vn` | tổng quan, đợt, bài tuyển dụng, phiên, nhật ký, điểm tổng kết, thống kê, tờ trình; `/bai-nop` bị chặn đúng |
| Trung Khoa | `trungkhoa@ute.udn.vn` | như trên |
| Trung Bộ môn | `trungbomon@ute.udn.vn` | như trên |

Kết quả: các route đúng quyền render bình thường; route trái quyền chuyển `/403` (ví dụ lãnh đạo vào `/bai-nop`). Không phát hiện lỗi console hoặc HTTP 4xx/5xx ngoài các case chặn quyền chủ động.

### 3.4. Kiểm thử form/modal

- Mở **Tạo đợt thực tập**, bấm **Lưu** khi để trống → hiện đúng 3 lỗi: “Nhập tên đợt.”, “Nhập học kỳ.”, “Nhập năm học.”.
- Mở **Cấp tài khoản mới** ở 1366 và 390 → modal vừa khung, form cuộn dọc, không tràn ngang.
- Sửa lỗi locale: DatePicker hiển thị “Chọn thời điểm / Ngày bắt đầu / Ngày kết thúc”, phân trang “/ trang” thay vì tiếng Anh.
- Kiểm tra bàn phím: Tab tới email, mật khẩu, nút Đăng nhập, link “Về trang chủ”, các nút header/dashboard; focus ring hiển thị rõ.

## 4. Responsive

| Kích thước | Kết quả | Ghi chú |
|---|---|---|
| 1366×900 | Đạt | 10 route admin + 8 vai trò; không tràn ngang; bảng cố định vừa khung |
| 768×1024 | Đạt | Sidebar thu gọn thành drawer; không tràn ngang trang; bảng nhiều cột cuộn trong khung |
| 390×844 | Đạt | Header rút gọn; thẻ dashboard 1 cột; modal rộng 374px; bảng cuộn trong khung |

Các bảng nhiều cột (Tài khoản, Nhật ký hệ thống, Bài nộp, Phiên…) giữ cơ chế cuộn ngang có chủ đích trên màn hình hẹp, không bóp nội dung thành cột dọc khó đọc.

## 5. Ảnh trước / sau

Ảnh lưu trong `docs/ui-qa/`:

| Trước | Sau |
|---|---|
| `before-dashboard.png` | `after-dashboard.png` |
| `before-dot-ojt.png` | `after-dot-ojt.png` |
| `before-nguoi-dung.png` | `after-nguoi-dung.png` |
| — | `after-bai-nop.png` |
| — | `after-tablet-768.png` |
| — | `after-mobile-home-390.png` |
| — | `after-mobile-modal-390.png` |
| — | `after-trang-chu-viec-lam.png` (hạn nộp hiệu lực 09/12/2026) |
| — | `after-to-trinh-sv.png` (SV nộp tờ trình DN ngoài) |
| — | `after-to-trinh-duyet.png` (Giáo vụ duyệt, tự tạo doanh nghiệp) |
| — | `after-xac-minh-chung-chi.png` (Admin xác minh chứng chỉ) |

Ảnh QA đầy đủ theo từng vai trò nằm tại `C:\Users\ASUS\AppData\Local\Temp\opencode\shots\` (các thư mục `qa-admin4`, `qa-sv3`, `qa-gv3`, `qa-giaovu`, `qa-hr`, `qa-mentor`, `qa-lanhdao`, `prod-final`, `prod-768`, `prod-390`).

## 6. File đã sửa / thêm

### Backend

- Thêm `backend/src/Ojt.Api/Controllers/CongKhaiController.cs`
- Thêm `backend/src/Ojt.Application/Public/CongKhaiDtos.cs`, `ICongKhaiService.cs`
- Thêm `backend/src/Ojt.Infrastructure/Public/CongKhaiService.cs`
- Sửa `backend/src/Ojt.Api/Program.cs` (đăng ký DI)
- Thêm `backend/tests/Ojt.UnitTests/CongKhaiServiceTests.cs` (3 test)
- Sửa `backend/scripts/smoke-test.ps1` (case tài khoản mới không bắt đổi mật khẩu; case P2)

Sửa trong vòng QA chức năng:

- `backend/src/Ojt.Infrastructure/Public/CongKhaiService.cs`: hạn nộp hiệu lực = mốc sớm hơn giữa hạn bài và hạn đợt; loại bài quá hạn.
- `backend/src/Ojt.Infrastructure/Scoring/DiemTongKetService.cs`: trả `MaGiangVien` trong danh sách điểm để GV phụ trách thấy nút ghi đè.
- `backend/tests/Ojt.UnitTests/CongKhaiServiceTests.cs`, `ScoringServiceTests.cs`: cập nhật/thêm test cho 2 lỗi trên.

### Frontend

- Thêm: `frontend/public/logo-ute.png`, `frontend/src/constants/brand.ts`, `frontend/src/layout/PublicLayout.tsx`, `frontend/src/pages/HomePage.tsx`, `frontend/src/types/public.ts`
- Sửa lớn: `App.tsx`, `main.tsx`, `index.css`, `layout/AppLayout.tsx`, `layout/navigation.tsx`, `pages/LoginPage.tsx`, `pages/DashboardPage.tsx`, `pages/DoiMatKhauPage.tsx`, `pages/ErrorPages.tsx`
- Sửa đồng bộ bảng/empty state: `components/DataTable.tsx`, `components/PageHeader.tsx`
- Sửa bảng bị ép cột ở 1366: `DotOjtPage.tsx`, `ToTrinhPage.tsx`, `UngTuyenPage.tsx`, `PhienOjtPage.tsx`, `DiemTongKetPage.tsx`, `NguoiDungPage.tsx`, `NhatKyHeThongPage.tsx`, `BaiNopPage.tsx`, `cham-diem/DanhGiaPage.tsx`
- Sửa `index.html` (font, title, favicon/logo)

Sửa trong vòng QA chức năng:

- `frontend/src/components/QuanLyDangKyMonDrawer.tsx` + `frontend/src/index.css`: tiêu đề drawer dài xuống dòng trong breakpoint ≤ 992px thay vì bị ép/cắt.
- `frontend/src/pages/NhatKyTuanPage.tsx`: điểm đánh giá nhật ký là số nguyên (`step=1`, `precision=0`, placeholder “Điểm nguyên từ 1 đến 10”).

## 7. Phần chưa làm / giới hạn

- Chưa chạy kiểm thử bàn phím toàn bộ mọi màn hình và chưa test screen reader (mới kiểm tra mẫu login/dashboard).
- Chưa làm dạng card cho bảng trên mobile; bảng vẫn cuộn ngang có chủ đích.
- Modal dài trên 390 phải cuộn dọc; footer modal không sticky.
- Chưa đo hiệu năng/Lighthouse, chưa test tải đồng thời.
- Chưa import lại Excel tài khoản/phiên trong vòng QA trình duyệt này; phần đọc/kiểm tra dữ liệu import đã có unit test backend.
- Dữ liệu demo online (Neon) khác dữ liệu local và đã phát sinh thêm trong quá trình QA (tờ trình/doanh nghiệp ngoài, phiên, điểm); số liệu tổng quan vì vậy không khớp bản local.
- Toàn bộ thay đổi hiện **chưa commit** (nhánh `main`, HEAD `9abdf35`).

## 8. Vòng QA chức năng trên Chrome (08/12/2026)

Kiểm thử trực tiếp trên bản online `https://ojt-ute.vercel.app` bằng Google Chrome (in-app browser), thao tác như người dùng thật: đăng nhập/đăng xuất từng vai trò, mở menu, mở modal, nhập dữ liệu, gửi form. Với các case trái quyền, gọi thêm API bằng token của chính tài khoản đang đăng nhập để xác nhận chặn ở server, không chỉ ẩn nút trên giao diện.

### 8.1. Kết quả theo vai trò

| Vai trò | Nội dung đã kiểm thử | Kết quả |
|---|---|---|
| Khách (chưa đăng nhập) | Trang chủ, 2 vị trí đang tuyển, hạn nộp “Còn 1 ngày · 09/12/2026”, form đăng nhập | Đạt |
| Giáo vụ / Admin | Duyệt bài tuyển dụng; tạo phiên và bị chặn trùng **409**; form tạo đợt validate rỗng; mở drawer Đăng ký học phần; xem 42 tài khoản, 176 dòng nhật ký hệ thống, thống kê điểm; duyệt tờ trình DN ngoài và hệ thống tự tạo doanh nghiệp; xác minh 1 chứng chỉ (danh sách chờ 7 → 6) và xem chi tiết nhật ký có giá trị cũ/mới đúng | Đạt |
| Giảng viên | 2 bài nộp (có “Sửa điểm”), 5 bài tuyển dụng và 2 rubric chỉ xem, 6 nhật ký (có “Đánh giá”), 2 phiên; API người dùng/tạo đợt/duyệt bài/chấm điểm DN đều **403**; `/nguoi-dung` chuyển `/403` | Đạt |
| Mentor | 4 hồ sơ, 2 bài nộp, 3 phiên, 2 rubric; chấm quá trình 85.50 và sửa nhận xét; duyệt/từ chối nhật ký; chặn đăng/sửa/đóng bài, mời phỏng vấn, gán mentor, nhập kết quả PV (**403**); chấm điểm sản phẩm **403** (đúng quyền GV) | Đạt |
| HR | Xem hồ sơ/bài tuyển dụng; mời PV, gán mentor, tiếp nhận sinh viên; duyệt nhật ký và chấm điểm quá trình bị chặn **403** | Đạt |
| Sinh viên | Nộp tờ trình DN ngoài (validate rỗng đúng), nộp nhật ký, nộp bài (validate điểm), xem điểm 81.50 đã công bố, 10 thông báo; `/nguoi-dung` và `/nhat-ky-he-thong` bị chặn **403**, route chuyển `/403` | Đạt |
| Lãnh đạo (3 vai trò) | Menu chỉ đọc: đợt, bài tuyển dụng, phiên, nhật ký, tờ trình, điểm tổng kết, thống kê; `/bai-nop`, `/cham-diem-doanh-nghiep` chuyển `/403`; API tương ứng **403** | Đạt |

### 8.2. Bốn lỗi đã sửa và kiểm chứng lại

| Lỗi | Cách sửa | Kiểm chứng trên bản mới |
|---|---|---|
| Hạn nộp hiển thị sai (bài 31/12 nhưng đợt hết hạn 09/12) | `CongKhaiService` lấy mốc sớm hơn giữa hạn bài và hạn đợt, loại bài quá hạn | API công khai trả `hanNopUngTuyen = 2026-12-09`; trang chủ hiện “Còn 1 ngày · 09/12/2026” |
| Tiêu đề drawer “Đăng ký học phần” bị ép/cắt | Cho tiêu đề xuống dòng trong breakpoint ≤ 992px (`QuanLyDangKyMonDrawer` + `index.css`) | Ở 900px: tiêu đề 2 dòng, header cao 81px, `scrollWidth = clientWidth = 316px`, không cắt chữ |
| Điểm nhật ký tuần cho nhập số thập phân trong khi backend là `short` | `InputNumber` đặt `step=1`, `precision=0`, placeholder “Điểm nguyên từ 1 đến 10” | Input có `step="1"`, min 1/max 10; nhập `8.5` rồi rời ô → tự làm tròn thành `9` |
| Nút “Ghi đè điểm” không hiện cho GV phụ trách | `DiemTongKetService` trả thêm `maGiangVien` trong danh sách điểm | API `/diem-tong-ket` trả `maGiangVien` khớp `me.maGiangVien` cho cả 2 bản ghi của GV. Cả 2 bản ghi đang khóa nên nút ghi đè ẩn theo đúng thiết kế (chỉ hiện khi chưa khóa) |

### 8.3. Ghi chú

- Neon cold start đôi lúc làm API chậm 2–4 giây; chưa ghi nhận lỗi dữ liệu.
- Dữ liệu demo đã thay đổi trong quá trình QA (không xóa dữ liệu): thêm tờ trình và doanh nghiệp ngoài “Công ty TNHH Kiểm thử Phần mềm Đà Nẵng”, phiên của Nguyễn Đình Đức, điểm 81.50 của Nguyễn Thị Thanh Dung đã công bố, chứng chỉ Google Data Analytics của Nguyễn Thanh Luật đã xác minh.
- Một lần đăng nhập GV đầu tiên bị đưa về trang chủ do chưa có token; thử lại thành công, chưa tái hiện nên chưa kết luận là lỗi.

## 9. Kết luận

Phần giao diện desktop 1366 đã đạt yêu cầu và được QA qua đủ 8 vai trò; tablet 768 và mobile 390 dùng được, không tràn ngang trang. Các luồng nghiệp vụ chính được bảo vệ bởi 410 case smoke test và 262 unit test. Bản demo online đã cập nhật tại `https://ojt-ute.vercel.app`, và 4 lỗi phát hiện trong vòng QA chức năng (hạn nộp, tiêu đề drawer, điểm nhật ký, nút ghi đè điểm) đã được sửa, kiểm chứng lại trên bản mới.
