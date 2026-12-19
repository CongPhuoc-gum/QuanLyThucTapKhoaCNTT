# Bộ file demo - Hệ thống OJT

Thư mục này chứa 2 file Excel dùng để trình diễn luồng **đăng ký học phần theo đợt** và **tạo phiên thực tập** trên hệ thống.

## 1. File Excel đăng ký học phần

**File:** `Excel-1-DangKyHocPhan-TTTN-HK2-2026-2027.xlsx`

- Sheet dữ liệu: `Dang ky mon`
- 8 sinh viên lớp 22SK1, học phần **Thực tập tốt nghiệp**.
- Dùng tại: **Đợt thực tập → nút "Đăng ký học phần" → Import Excel**.
- Chọn học phần **Thực tập tốt nghiệp**, tải file lên và xem trước.
- Đợt thật **Thực tập tốt nghiệp HK2 2026-2027** đã có đủ 8 đăng ký nên import lại sẽ bị bỏ qua (trùng).
- Muốn import thật để trình diễn: chọn đợt trống **Đợt demo import Excel 2026-2027**.

## 2. File Excel phân công phiên thực tập

**File:** `Excel-2-PhanCong-PhienThucTap-TTTN-HK2-2026-2027.xlsx`

- Sheet dữ liệu: `Phan cong OJT`
- 5 sinh viên, doanh nghiệp **Công ty TNHH Phần mềm Sao Việt**, mentor **Phạm Minh Mentor**, GVHD **Trần Văn Giảng**.
- Dùng tại: **Phiên thực tập → nút "Import Excel"**.
- Chọn đợt, bật tùy chọn **Chỉ nhận sinh viên đã đăng ký học phần trong đợt**, tải file lên.
- Đợt thật đã có 5 phiên nên import lại sẽ bị bỏ qua (trùng).
- Muốn import thật: chọn đợt trống **Đợt demo import Excel 2026-2027** (sau khi đã import file 1 vào đợt này).

## 3. Dữ liệu mẫu đã được tạo sẵn trên hệ thống

Đợt **Thực tập tốt nghiệp HK2 2026-2027** (mã `cfab6d62-ba0c-4316-b1e6-f974550f853c`):

- 15/12/2026 – 15/04/2027
- Hạn ứng tuyển: 20/12/2026
- Thực tập: 05/01/2027 – 05/04/2027
- 8 sinh viên đăng ký học phần Thực tập tốt nghiệp
- 5 phiên thực tập tại Công ty TNHH Phần mềm Sao Việt
- 5 hồ sơ ứng tuyển mới vào 3 bài tuyển dụng ReactJS / QA-QC / BA
- 2 CV mới cho Phan Thị Khánh Huyền và Nguyễn Đăng Khoa
- 3 bài tuyển dụng ReactJS / QA-QC / BA đã được chuyển về đúng đợt này (hạn nộp 18–20/12/2026)
- QA/QC đã tiếp nhận đủ 2/2 nên tự đóng; ReactJS còn 1 chỉ tiêu, BA còn 1 chỉ tiêu
- 2 bài tuyển dụng cũ thuộc đợt HK1 có hạn nộp 09/12/2026 (hết ngày hôm nay sẽ ẩn khỏi trang chủ)

Đợt trống **Đợt demo import Excel 2026-2027** (mã `eba905d5-b75b-4b9a-add2-be710fb04977`):

- Học kỳ `Demo`, năm học 2026-2027; cùng khoảng ngày với đợt TTTN
- 0 đăng ký, 0 phiên — dùng để import Excel thật trong buổi demo

## 4. Lưu ý khi demo

- Không import lại 2 file này vào **cùng một đợt** sau khi đã import, vì hệ thống sẽ báo trùng và bỏ qua.
- Muốn demo tạo mới thật: dùng đợt trống **Đợt demo import Excel 2026-2027** — import file 1 trước, rồi file 2 với tùy chọn **Chỉ nhận sinh viên đã đăng ký học phần trong đợt**.
- Đợt demo chỉ dùng được một lần; muốn demo lại thì tạo đợt trống mới (học kỳ nhãn khác, ví dụ `Demo2`).
- File Excel chỉ là dữ liệu mẫu, có thể sửa họ tên/MSSV/doanh nghiệp để phù hợp buổi báo cáo.

## 5. Tài khoản demo

Xem file `../TAI_KHOAN_DEMO.txt` (mở bằng Notepad).
