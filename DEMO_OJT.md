# Kịch bản demo OJT — 26/11/2026

> Tài liệu dành cho người trình bày. Trang giới thiệu dạng slide: **https://ojt-ute.vercel.app/gioi-thieu.html**

## 1. Trước khi bắt đầu (2 phút)

- [ ] Mở sẵn 2 tab: trang giới thiệu `/gioi-thieu.html` và ứng dụng `/`.
- [ ] Đăng nhập thử một tài khoản để API khởi động (lần đầu có thể chậm 5–10 giây).
- [ ] Bật toàn màn hình trình duyệt (F11) khi trình chiếu; trang giới thiệu có phím **F** để fullscreen.
- [ ] Kiểm tra âm lượng/ánh sáng; không cần mạng ngoài vì web đã chạy trên Vercel.
- [ ] Không nhập dữ liệu cá nhân thật vào môi trường demo.

**Tài khoản (tất cả dùng mật khẩu `Abc123456@`):**

| Vai trò | Email |
|---|---|
| Sinh viên | `sv001@sv.ute.udn.vn` |
| Giảng viên | `gv001@gv.ute.udn.vn` |
| Giáo vụ | `giaovu01@ute.udn.vn` |
| HR doanh nghiệp | `hr01@gmail.com` |
| Mentor doanh nghiệp | `mentor01@gmail.com` |
| Quản trị | `admin@ute.udn.vn` |

## 2. Dữ liệu demo đang có trên production

- **42 tài khoản** đủ 8 vai trò (có tài khoản lãnh đạo khoa/trưởng khoa/trưởng bộ môn chỉ đọc).
- **1 đợt** “Thực tập tốt nghiệp HK1 2026–2027”, đang diễn ra; hạn ứng tuyển 09/12/2026.
- **5 bài tuyển dụng**:
  - Backend .NET — đã duyệt, 3 chỉ tiêu, còn 1.
  - Frontend React — **bị trả về** (demo trạng thái từ chối duyệt).
  - Kiểm thử phần mềm — **chờ duyệt** (có thể duyệt trực tiếp khi demo).
  - Frontend React (đợt 2) — đã duyệt.
  - Phân tích dữ liệu — đã duyệt.
- **7 hồ sơ ứng tuyển**: 3 chờ duyệt, 1 mời phỏng vấn, 2 tiếp nhận, 1 từ chối.
- **2 phiên OJT** đang thực tập (cùng doanh nghiệp, cùng giảng viên, cùng mentor).
- **5 nhật ký tuần**: 3 đã duyệt, 2 chờ duyệt; đã có đánh giá của mentor và giảng viên.
- **1 bài nộp** báo cáo PDF đã chấm **8.5** kèm nhận xét.
- **1 điểm tổng kết**: 83.5 (doanh nghiệp) / 85.5 (giảng viên) → tự động 84.9 → giảng viên ghi đè **87.5**, xếp loại **A**, đã khoá và công bố.
- **1 tờ trình doanh nghiệp ngoài** đã duyệt, tự tạo doanh nghiệp.
- **148+ bản ghi audit** cho các thao tác thêm/sửa/duyệt/chấm/ghi đè/khoá.
- **CV PDF thật** của SV001 (90 KB) — tải lên/tải xuống được, kiểm tra giới hạn 4 MB.

### Các thao tác còn “chờ” để demo trực tiếp

| Vai trò | Thao tác | Kết quả kỳ vọng |
|---|---|---|
| Admin/Giáo vụ | Duyệt bài “Kiểm thử phần mềm” | Bài chuyển `DaDuyet`, doanh nghiệp nhận thông báo |
| HR | Mời phỏng vấn hồ sơ “Phan Quang Hoàng Anh” | Hồ sơ chuyển `MoiPV`, sinh viên nhận thông báo |
| Mentor | Duyệt nhật ký tuần 2 của SV001, tuần 3 của SV003 | Nhật ký `DaDuyet`, SV nhận thông báo |
| Giảng viên | Đánh giá nhật ký tuần 2 của SV003 | Lưu điểm/nhận xét của giảng viên |
| Giảng viên | Chấm điểm tổng kết cho SV003 | Tạo bản ghi điểm mới (nếu muốn demo thêm) |

## 3. Kịch bản 7 phút

### Mở đầu (1 phút)

Mở **https://ojt-ute.vercel.app/gioi-thieu.html**, trình bày slide 1–3:
- Bài toán: dữ liệu rời rạc, phân quyền thủ công, tổng hợp điểm mất thời gian.
- Giải pháp: một luồng khép kín, 8 vai trò, 34 bảng, 130 endpoint, 231 unit test.
- Nhấn mạnh: đây là bản chạy thật trên Vercel + Neon, không phải mock.

### 1. Sinh viên (1,5 phút)

Đăng nhập `sv001@sv.ute.udn.vn`:
1. **Hồ sơ cá nhân** → mở “CV Backend .NET” → bấm **Tải CV PDF** (file thật).
2. **Bảng tin** → mở bài “Thực tập sinh Backend .NET”; giới thiệu chỉ tiêu, yêu cầu, hạn nộp.
3. **Nhật ký tuần** → tuần 1 đã duyệt (mentor 8, GV 8), tuần 2 chờ duyệt.
4. **Điểm của tôi** → 87.5 – A, trạng thái đã khoá; thông báo có 1 tin chưa đọc.

> Nói: sinh viên chỉ thấy dữ liệu của mình; không thấy menu của vai trò khác.

### 2. Doanh nghiệp (1,5 phút)

Đăng nhập `hr01@gmail.com`:
1. **Bài tuyển dụng**: 5 bài ở 3 trạng thái (đã duyệt, chờ duyệt, trả về).
2. **Hồ sơ ứng tuyển**: 7 hồ sơ; mở hồ sơ của Lê Thị Sinh Viên để xem CV PDF và nội dung CV.
3. Mời phỏng vấn **Phan Quang Hoàng Anh** (chọn ngày trong tương lai) → hồ sơ chuyển `MoiPV`.

> Nói: HR thấy toàn bộ hồ sơ của doanh nghiệp mình; không thấy doanh nghiệp khác.

### 3. Mentor (1 phút)

Đăng nhập `mentor01@gmail.com`:
1. **Nhật ký tuần**: duyệt tuần 2 của SV001 và tuần 3 của SV003.
2. Mở **Chấm điểm** → xem phiếu doanh nghiệp của phiên mình phụ trách.

> Nói: mentor chỉ thấy phiên được gán; mỗi lần duyệt sinh thông báo cho sinh viên.

### 4. Giảng viên (1,5 phút)

Đăng nhập `gv001@gv.ute.udn.vn`:
1. **Nhật ký tuần**: đánh giá tuần 2 của SV003 (điểm + nhận xét).
2. **Bài nộp**: mở báo cáo đã chấm 8.5, xem nhận xét.
3. **Điểm tổng kết**: mở bản ghi của SV001 — 83.5 / 85.5 → 84.9 → ghi đè 87.5 có lý do, đã khoá.

> Nói: doanh nghiệp chấm quá trình (đề xuất), giảng viên quyết định điểm cuối; ghi đè bắt buộc lý do.

### 5. Quản trị (1 phút)

Đăng nhập `admin@ute.udn.vn`:
1. **Đợt thực tập**: thông tin đợt, trọng số 30/70, trạng thái.
2. **Tài khoản**: 42 tài khoản, có thể đặt lại mật khẩu.
3. **Nhật ký hệ thống**: 148+ bản ghi; lọc theo bảng/hành động/thời gian; mở chi tiết thấy giá trị cũ – mới.
4. (Tuỳ chọn) Duyệt bài “Kiểm thử phần mềm” đang chờ.

### Kết (30 giây)

Quay lại slide 8–9 của trang giới thiệu:
- 8 vai trò, 34 bảng, 130 endpoint, 231 test.
- Điểm khác biệt: DataScope, audit, CV PDF, chấm điểm có kiểm soát.
- Mời thầy/cô trải nghiệm bằng tài khoản demo.

## 4. Phương án dự phòng

- **API chậm lần đầu**: chờ 10–15 giây rồi tải lại; tránh đăng xuất/đăng nhập liên tục.
- **Một thao tác live bị lỗi do dữ liệu đã đổi**: chuyển sang xem trạng thái đã chuẩn bị (ví dụ hồ sơ đã tiếp nhận, điểm đã khoá).
- **Không có email**: môi trường production tắt SMTP; thông báo vẫn hiện trong ứng dụng, audit vẫn ghi.
- **Không xoá dữ liệu demo** trên production; nếu cần làm lại, chạy 2 script bên dưới (an toàn, bỏ qua bản ghi đã có).
- **Trang giới thiệu không mở**: dùng đúng đường dẫn `/gioi-thieu.html` (không phải `/gioi-thieu`).

## 5. Tạo lại / bổ sung dữ liệu demo

```powershell
# Bộ dữ liệu cơ bản (bài tuyển dụng, hồ sơ, phiên, nhật ký, bài nộp, điểm, tờ trình)
powershell -NoProfile -ExecutionPolicy Bypass -File backend\scripts\demo-seed.ps1 `
    -BaseUrl https://ojt-ute.vercel.app -NgayPhongVan '2026-11-26T09:00:00'

# Bổ sung: 2 bài tuyển dụng, 6 ứng viên + CV chi tiết, CV PDF, nhật ký cho phiên thứ 2
powershell -NoProfile -ExecutionPolicy Bypass -File backend\scripts\demo-enrich.ps1 `
    -BaseUrl https://ojt-ute.vercel.app
```

Cả hai script đều **idempotent**: chạy lại sẽ bỏ qua bản ghi đã tồn tại, chỉ bổ sung phần thiếu.

> Lưu ý: `demo-enrich.ps1` cần file `backend\scripts\demo-assets\cv-le-thi-sinh-vien.pdf`.
> Không chạy `docker compose down -v` trên môi trường có dữ liệu demo.

## 6. Câu hỏi thường gặp khi bảo vệ

- **Vì sao chọn ASP.NET Core + PostgreSQL?** Phù hợp Clean Architecture, EF Core mạnh, PostgreSQL hỗ trợ JSONB/partial index; Docker hoá đơn giản.
- **Phân quyền sâu đến đâu?** Kiểm tra trong handler, không chỉ controller; trả 404 khi truy cập chéo; JWT có claim vai trò chính + vai trò phụ.
- **Điểm doanh nghiệp có quyết định không?** Không — chỉ là điểm đề xuất; giảng viên chốt, được ghi đè nhưng phải ghi lý do và bị audit.
- **Có chống mất dữ liệu không?** Soft delete toàn hệ thống, audit log, unique index có điều kiện `da_xoa = FALSE`; dữ liệu demo có thể backup bằng `pg_dump`.
- **Vì sao không dùng Next.js/Redux?** Phạm vi đồ án ưu tiên React + Vite + Ant Design, giảm phức tạp; state cục bộ và Context là đủ.
