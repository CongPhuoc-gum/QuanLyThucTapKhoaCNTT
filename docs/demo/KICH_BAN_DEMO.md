# Kịch bản demo OJT (15–20 phút)

## 0. Chuẩn bị sẵn

- Chrome tab 1: `https://ojt-ute.vercel.app` — đang đăng nhập **Admin**, ở màn **Đợt thực tập**.
- Đợt trống để demo import: **Đợt demo import Excel 2026-2027** (dòng thứ 3 trong danh sách đợt).
- Chrome tab 2: Neon Console — đang mở project `ojt-ute`, bảng `chung_chi_ngoai_ngu`.
- Notepad: `docs/TAI_KHOAN_DEMO.txt` (đã mở sẵn).
- Thư mục Excel: `docs/demo/` (đã mở sẵn).
- Mật khẩu chung: `Abc123456@`.

## 1. Tổng quan hệ thống (2 phút)

- Giới thiệu 8 vai trò: Sinh viên, Giảng viên, Giáo vụ, Nhân viên DN (HR/Mentor), Admin, Lãnh đạo khoa, Trưởng khoa, Trưởng bộ môn.
- Mở **Tổng quan** của Admin: số tài khoản, đợt, phiên, bài tuyển dụng.
- Mở **Nhật ký hệ thống**: minh họa audit log ghi giá trị cũ/mới.

## 2. Tuyển dụng (3 phút)

- Đăng nhập HR: `hr01@gmail.com`.
- Mở **Bài tuyển dụng**: có 3 bài mới thuộc đợt **Thực tập tốt nghiệp HK2 2026-2027**:
  - Thực tập sinh Phát triển Web (ReactJS) — 3 chỉ tiêu, còn 1, hạn nộp 18/12/2026.
  - Thực tập sinh Kiểm thử phần mềm (QA/QC) — 2/2, đã tự đóng, hạn nộp 19/12/2026.
  - Thực tập sinh Phân tích nghiệp vụ (BA) — 2 chỉ tiêu, còn 1, hạn nộp 20/12/2026.
- Mở **Hồ sơ ứng tuyển**: 5 hồ sơ mới đã được mời phỏng vấn và tiếp nhận, gán mentor **Phạm Minh Mentor**.
- Giải thích: HR đăng bài → Giáo vụ duyệt → sinh viên thấy trên trang chủ → HR xét duyệt.
- 3 bài này đã được chuyển về đúng đợt TTTN để đồng bộ với 5 phiên và 5 hồ sơ ứng tuyển.

> Nếu bị hỏi vì sao QA đã đóng: hệ thống tự đóng khi tiếp nhận đủ 2/2 chỉ tiêu. Muốn mở lại thì tăng số lượng hoặc tạo bài mới.

## 3. Đăng ký học phần theo đợt (2 phút)

- Đăng nhập lại Admin/Giáo vụ.
- Mở **Đợt thực tập**:
  - Đợt thật **Thực tập tốt nghiệp HK2 2026-2027** đang có **TTTN 8** (đã có 8 đăng ký).
  - Đợt trống **Đợt demo import Excel 2026-2027** có **TTTN 0** — dùng để import thật trong buổi demo.
- **Cách trình diễn (khuyến nghị):** bấm **Đăng ký học phần** trên dòng **Đợt demo import Excel 2026-2027**:
  - Chọn học phần **Thực tập tốt nghiệp**.
  - Mở **Import Excel** → chọn file `Excel-1-DangKyHocPhan-TTTN-HK2-2026-2027.xlsx` → xem trước 8 dòng.
  - Bấm **Import 8 dòng** để tạo thật; kết quả hiện 8 thành công, 0 lỗi.
- **Cách chỉ xem dữ liệu có sẵn:** mở đợt thật → **Đăng ký học phần** → Import Excel → xem trước rồi **Hủy** (tránh trùng).

## 4. Phiên thực tập — phần trọng tâm (5 phút)

- Mở **Phiên thực tập**, lọc đợt **Thực tập tốt nghiệp HK2 2026-2027**.
- Có 5 phiên: Hoàng Anh, Nhật Duy, Thanh Hưng, Khánh Huyền, Đăng Khoa.
- Mở chi tiết 1 phiên: doanh nghiệp, mentor, GVHD, thời gian, trạng thái.
- Giải thích luồng tạo phiên:
  1. Có đợt thực tập chưa kết thúc/khoá.
  2. Sinh viên đã có tài khoản + (nên) đã đăng ký học phần.
  3. Doanh nghiệp đã có trong hệ thống; DN ngoài phải có tờ trình được duyệt.
  4. Sinh viên được doanh nghiệp tiếp nhận (hoặc Giáo vụ thêm trực tiếp).
  5. Chọn Mentor + GVHD → lưu phiên.
- Mở **Import Excel** → chọn file `Excel-2-PhanCong-PhienThucTap-TTTN-HK2-2026-2027.xlsx`:
  - Chọn đợt **Đợt demo import Excel 2026-2027** (nếu đã import file 1 vào đợt này), bật **Chỉ nhận sinh viên đã đăng ký học phần**.
  - Xem trước 5 dòng; giải thích tự tạo tài khoản SV/doanh nghiệp/mentor nếu thiếu.
  - Bấm **Import 5 dòng** để tạo thật.
  - Nếu chỉ muốn xem trên đợt thật: chọn đợt thật, xem trước rồi **Hủy** (dữ liệu đã import sẵn).

> Nếu bị hỏi vì sao trạng thái là “Đang thực tập” dù ngày bắt đầu 05/01/2027: hệ thống đặt trạng thái mặc định khi tạo phiên. Đây là điểm nên nâng cấp: tự động chuyển trạng thái theo ngày.

## 5. Nhật ký và chấm điểm (3 phút)

- Đăng nhập Mentor: `mentor01@gmail.com` → duyệt nhật ký tuần.
- Đăng nhập GV: `gv001@gv.ute.udn.vn` → chấm điểm quá trình, xem bài nộp, ghi đè điểm tổng kết (có lý do).
- Đăng nhập Sinh viên: `sv001@sv.ute.udn.vn` → xem điểm đã công bố.

## 6. Lãnh đạo xem báo cáo (2 phút)

- Đăng nhập `lanhdaokhoa@ute.udn.vn` hoặc `trungkhoa@ute.udn.vn`.
- Mở **Thống kê điểm**, **Đợt thực tập**, **Tờ trình DN ngoài**.
- Nhấn mạnh: lãnh đạo chỉ đọc, không xem bài nộp/phiếu chấm.

## 7. CSDL Neon (2 phút)

- Chuyển sang tab Neon Console.
- Đang mở project `ojt-ute`, bảng `chung_chi_ngoai_ngu`.
- Có thể mở thêm bảng `phien_ojt`, `dang_ky_mon`, `bai_tuyen_dung`, `lan_import` để đối chiếu dữ liệu vừa demo.

## Câu hỏi thường gặp

| Câu hỏi | Trả lời |
|---|---|
| Vì sao 2 bài tuyển dụng cũ biến mất? | Hạn nộp 09/12/2026, hết ngày hôm nay là ẩn khỏi trang chủ. 3 bài mới hạn 18–20/12/2026 vẫn còn. |
| Vì sao có đợt “Đợt demo import Excel 2026-2027”? | Đợt trống tạo riêng để import Excel thật trong buổi demo, không ảnh hưởng đợt chính thức. |
| Vì sao 3 bài tuyển dụng nằm trong đợt TTTN? | Đã chuyển về đúng đợt để đồng bộ với 5 phiên và 5 hồ sơ ứng tuyển của đợt này. |
| Vì sao có 8 đăng ký nhưng chỉ 5 phiên? | 3 sinh viên còn lại chưa được phân công doanh nghiệp. |
| Vì sao QA/QC đã đóng? | Đã tiếp nhận đủ 2/2 chỉ tiêu, hệ thống tự đóng. |
| Phiên có bắt buộc phải từ hồ sơ ứng tuyển? | Không. Có thể tạo tay hoặc import Excel; nếu có hồ sơ thì nên liên kết để tra cứu. |
| Có xoá dữ liệu demo cũ không? | Không. Chỉ thêm mới. |
