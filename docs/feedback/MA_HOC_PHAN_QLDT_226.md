# Mã học phần QLDT — trích từ danh-muc-lop-hoc-phan (HK226, lấy 13/12/2026)

Nguồn: https://qldt1.ute.udn.vn/sinh-vien/danh-muc-lop-hoc-phan (trang công khai, bảng HTML server-render, không cần đăng nhập; tiêu đề hiển thị "226").

Cột trang QLDT: STT | Mã HP | Tên LHP | Tên Học Phần | Số TC | Giảng Viên | Thứ | Từ Tiết | Đến Tiết | Phòng | SLDK | Đã ĐK | Cấp | Ngày hiệu lực | Ghi chú.
Lưu ý: cột "Mã HP" của QLDT là mã QLDT (dạng số, VD 5505333); mã CTĐT (KD505133...) là hệ mã chương trình đào tạo — trang này chỉ hiện mã QLDT cho các môn CNTT bên dưới.

## CNTT (các môn hệ thống đợt dùng)

| Mã HP (QLDT) | Tên LHP | Tên học phần | Số TC | Giảng viên | SLDK/Đã ĐK | Ngày hiệu lực |
|---|---|---|---|---|---|---|
| 5505333 | 226HKDNCNTT01 | Học kỳ doanh nghiệp CNTT | 3.0 | Bộ môn CNTT | 100/17 | 04/01/2027 |
| 5505327 | 226TTTNCNTT01 | Thực tập Tốt nghiệp CNTT | 3.0 | Bộ môn CNTT | 200/117 | 04/01/2027 |
| 5505323 | 226DATNCNTTKS01 | Đồ án Tốt nghiệp CNTT | 12.0 | Bộ môn CNTT | 100/66 | 04/01/2027 |
| 5505141 | 226DTNIT01 | Đồ án tốt nghiệp CNTT | 10.0 | Bộ môn CNTT | 100/28 | 04/01/2027 |

Đối chiếu chốt cũ: HKDN CNTT QLDT 5505333 / CTĐT KD505133; TTTN CNTT QLDT 5505327 / CTĐT KD505327 — khớp mã QLDT trên trang. ĐATN CNTT khóa 2026: QLDT 5505323 (CTĐT KD505323, 12TC).

## TTCM CNTT (Thực tập chuyên môn theo chủ đề) — tra CTĐT CNTT trên QLDT

Nguồn CTĐT: mục Chương trình đào tạo → Đào tạo Đại học trên QLDT (`https://qldt1.ute.udn.vn/chuong-trinh-dao-tao/dai-hoc`, file PDF host `qldt.ute.udn.vn/Uploads/ChuongTrinhDaoTao/...`), bản "Công nghệ thông tin - Cử nhân" (6dd5cee1-...), bảng chương trình theo học kỳ (trang 16–17 của PDF):

| Mã HP (QLDT) | Tên học phần | Học kỳ | Số TC | Loại HP |
|---|---|---|---|---|
| 5505349 | TTCM Thiết kế Cơ sở dữ liệu | 5 | 2 | Bắt buộc - chuyên ngành |
| 5505328 | TTCM Công nghệ mới | 7 | 2 | Bắt buộc - chuyên ngành |
| 5505230 | TTCM Mạng diện rộng | 8 | 2 | Tự chọn bắt buộc - chuyên ngành |

Trên danh mục lớp HK226: 5505349 mở 2 LHP (226TTCMTKCSDL01/02, Bộ môn CNTT, ngày hiệu lực 04/01/2027); 5505230 mở LHP 226TMDR01 (80 chỗ, 0 đã đăng ký tại thời điểm tra). 5505328 (TTCM Công nghệ mới) không mở lớp ở HK226 trong bảng đã tra.

Bản chất: TTCM là học phần thực tập chuyên môn theo chủ đề công nghệ (2 TC, học tại trường theo tiết/phòng), liên kết với Đồ án phần mềm/Đồ án chuyên ngành — **không phải đợt thực tập tại DN** như HKDN (5505333, HK7) hay TTTN (5505327). Vì vậy không đưa TTCM vào danh mục học phần đợt (`hoc_phan.loai_mon` hiện chỉ HKDN/TTTN); muốn quản TTCM như một loại đợt riêng phải mở rộng `loai_mon` + đề cương riêng — quyết định riêng, chưa làm đợt này.

## Các khoa khác (tham khảo — HKDN/TTTN)

| Mã HP | Tên LHP | Tên học phần | TC | Ngày hiệu lực |
|---|---|---|---|---|
| 5506174 | 226HKDNXH01 | Học kỳ doanh nghiệp XH | 3.0 | 04/01/2027 |
| 5504231 | 226HKDNDL2001 | Học kỳ doanh nghiệp Động lực | 3.0 | 04/01/2027 |
| 5506191 | 226HKDNXD2001 | Học kỳ Doanh nghiệp XD | 3.0 | 04/01/2027 |
| 5506154 | 226HKDNXC01 | Học kỳ doanh nghiệp XC | 3.0 | 04/01/2027 |
| 5505330 | 226HKDNHTCCD01 | Học kỳ doanh nghiệp HTCCĐ | 3.0 | 04/01/2027 |
| 5505379 | 226HKDNTKVM01 | Học kỳ doanh nghiệp TKVM | 3.0 | 04/01/2027 |
| 5505269 | 226HKDNDTVT01-03 | Học kỳ doanh nghiệp ĐTVT | 3.0 | 04/01/2027 |
| 5504309/5504306... | (nhiều LHP ĐATN/TTTN từng khoa) | Thực tập tốt nghiệp các khoa (3–5 TC tùy khoa) | 3–5.0 | 04/01/2027 |

Đa số dòng có "Ngày hiệu lực" = 04/01/2027; một số LHP lẻ 15/02/2027, 08/03/2027, 11/01/2027.

## Cập nhật liên tục từ link này — khả thi tới đâu?

- Kỹ thuật: ĐƯỢC. Trang trả HTML tĩnh công khai, không đăng nhập, không API. Backend có thể định kỳ tải trang, bóc bảng `#tableLHP` và cập nhật `hoc_phan` (mã QLDT, tên, số TC) + mặc định ngày bắt đầu theo "Ngày hiệu lực".
- Nhưng KHÔNG nên để tự động ghi thẳng làm nguồn sự thật: (1) không có API/chính thức — cấu trúc HTML đổi là hỏng âm thầm; (2) "Ngày hiệu lực" là của từng lớp học phần, không phải ngày bắt đầu đợt thực tập (+5 tháng/khung đợt do TBM chốt); (3) tải trang lớn (~1.657 dòng) lặp lại gây tải cho QLDT; (4) mỗi học kỳ mã kỳ đổi (226 → kỳ tiếp) phải cấu hình theo.
- Hướng chuẩn đề xuất: nút "Đồng bộ từ QLDT" do Giáo vụ/TBM bấm (như luồng import Excel hiện có) — hệ thống tải trang, hiện xem trước khác biệt (mã mới/mã cũ/ngày hiệu lực), xác nhận mới ghi; lưu URL nguồn ở cấu hình. Tự động nền chỉ nên dừng ở mức "kiểm tra có thay đổi → thông báo", không tự ghi.
