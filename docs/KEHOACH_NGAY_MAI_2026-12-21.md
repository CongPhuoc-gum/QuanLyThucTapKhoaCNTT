# Kế hoạch làm lại — các luồng vận hành còn dở (21/12/2026)

> Nguyên tắc chung cho mọi luồng sửa: **một việc = một màn hình đích**, có checklist tiến độ,
> hành động của bước hiện tại đặt ngay trên dòng/bản ghi, kiểm tra phạm vi ở backend (không chỉ ẩn nút).

## 1. CV sinh viên: gộp một hồ sơ gốc duy nhất (ưu tiên 1)

**Hiện tại dở ở đâu:** Kỹ năng/kinh nghiệm/chứng chỉ khai trùng ở 2 trang (Hồ sơ cá nhân và CV ứng tuyển);
sửa một chỗ, chỗ kia không đổi; CV trống 100% không có cảnh báo rõ.

**Luồng mới:**
1. **Hồ sơ cá nhân là nguồn sự thật duy nhất** (kỹ năng/kinh nghiệm/chứng chỉ khai 1 lần tại `/ho-so`).
2. **CV là bản xuất theo vị trí:** tạo CV = chọn vị trí mong muốn + thư giới thiệu + file PDF (tùy chọn);
   nội dung kỹ năng/kinh nghiệm/chứng chỉ **tự lấy từ hồ sơ cá nhân** tại thời điểm nộp (snapshot JSON như hiện tại),
   không còn ô chọn trùng trong form CV.
3. Thẻ CV giữ thanh % hoàn thiện, nhưng các mục “kỹ năng/kinh nghiệm/chứng chỉ” mờ khi hồ sơ cá nhân trống
   kèm nút dẫn sang `/ho-so` để bổ sung.
4. Thêm nút **“Sao chép thành CV mới”** để nhân bản nhanh CV cũ cho vị trí khác.

**Mở rộng dữ liệu:** không cần migration (JSON snapshot đã có); chỉ bỏ các ô chọn trùng khỏi form CV
và tự điền từ hồ sơ cá nhân khi tạo/sửa CV.

## 2. Hàng đợi & chấm điểm: bỏ giới hạn tải 100–200 dòng bằng phân trang server thật (ưu tiên 1)

**Hiện tại dở ở đâu:** Việc cần xử lý, Pipeline, Trung tâm chấm điểm tải tối đa 100–200 dòng rồi lọc ở máy;
đợt lớn sẽ thiếu phiếu/hồ sơ mà không báo rõ.

**Luồng mới:**
1. Các API danh sách đã phân trang sẵn — frontend chuyển sang **phân trang server** (trang hiện tại + tổng số):
   Việc cần xử lý giữ 4 hàng đợi dạng bảng phân trang; Pipeline giữ dạng cột nhưng **tải theo từng cột/trạng thái**
   (mỗi cột 1 truy vấn phân trang, nút “Tải thêm”); Trung tâm chấm điểm tìm phiên theo **tìm kiếm tên/MSSV**
   thay vì tải hết danh sách phiên.
2. Bỏ helper `taiHetTheoTrang` ở 3 màn này (vẫn giữ helper cho các ô chọn nhỏ như danh mục đợt).
3. Test: đợt >200 phiên vẫn tìm thấy phiên ở trang sau; tổng số trên thẻ Việc cần xử lý khớp API.

## 3. Thông báo: retry xong vòng gửi (ưu tiên 2)

**Hiện tại dở ở đâu:** gửi mail đã có retry 3 lần + pixel mở/click + nút gửi lại, nhưng **chưa có hàng đợi gửi**:
SMTP sập tạm thời là mất mail; chưa có thống kê riêng “đã gửi/bật lại/mở/click” theo đợt để TBM rà soát.

**Luồng mới:**
1. Thêm hàng đợi gửi mail trong DB (thông báo chưa gửi mail được xếp hàng, job nền gửi lại theo nhịp,
   tối đa N lần rồi đánh dấu thất bại để Giáo vụ gửi lại bằng tay).
2. Trang Thông báo (Giáo vụ) thêm thẻ thống kê theo đợt: đã gửi / đã mở / đã bấm link / thất bại.
3. Giữ nguyên các điểm đã tốt: mail HTML, link đúng đợt/mốc, chống trùng theo ngày/mốc nhắc.

## 4. Rubric: nhân bản từ đợt trước (ưu tiên 2)

**Hiện tại dở ở đâu:** mỗi đợt phải dựng lại bộ tiêu chí từ đầu; đợt mới trống rubric nên lúc chấm phải quay lại tạo.

**Luồng mới:**
1. Ở trang Rubric và trong wizard Tạo đợt: nút **“Nhân bản rubric từ đợt trước”** (chọn đợt nguồn →
   sao chép cả bộ DN/GV kèm tiêu chí, trạng thái Nháp để TBM sửa trọng số).
2. Trung tâm chấm điểm hiện rubric đang áp dụng + nút đổi rubric ngay tại thẻ đầu điểm (đã có dải hiển thị,
   bổ sung hành động đổi).
3. Bộ đã dùng để chấm vẫn bị khóa sửa/xóa như hiện tại.

## 5. Tài khoản người dùng: import theo lô có tiến độ (ưu tiên 3)

**Hiện tại dở ở đâu:** import Excel xử lý đồng bộ một mạch; file vài trăm dòng chờ lâu không thấy tiến độ,
lỗi từng dòng chỉ thấy sau khi xong hết.

**Luồng mới:**
1. Tách 2 bước rõ ràng: **kiểm tra file** (đọc + báo lỗi từng dòng trước khi ghi) → **xác nhận import**
   (chỉ dòng hợp lệ mới ghi, dòng lỗi giữ nguyên để sửa file).
2. Import chạy theo lô nhỏ có thanh tiến độ và nút hủy; kết quả cuối giữ nguyên báo cáo từng dòng như hiện tại.
3. Cấp lẻ giữ nguyên (mật khẩu mặc định chung, gửi mail 1 lần).

## 6. Nhật ký tuần: duyệt thay có mẫu lý do sẵn (ưu tiên 3)

**Hiện tại dở ở đâu:** GV duyệt thay phải gõ tay lý do từng nhật ký dù lý do thực tế chỉ xoay quanh
“mentor quá hạn 7 ngày / mentor chưa phản hồi”.

**Luồng mới:**
1. Ô lý do duyệt thay thêm **lựa chọn nhanh**: Empresa/Mentor quá hạn duyệt, Mentor cần GV xác nhận thay,
   Khác (nhập tay) — kèm số ngày quá hạn tính tự động trên dòng.
2. Duyệt hàng loạt **vẫn chỉ dành cho Mentor** (đã chốt ở D15); GV duyệt thay từng cái như hiện tại.

## 7. Không làm trong đợt này (giữ nguyên quyết định cũ)

- MinIO/SMTP thật, biểu mẫu TTTN/TTCM, mã CTĐT 2026 + đề cương, tài khoản lãnh đạo chính thống, ERD `.mdj`:
  chờ Khoa/bạn cấp dữ liệu (nhóm A), code đã sẵn sàng theo cấu hình env.
- Bảng mobile dạng thẻ: đã phủ 9 bảng chính; các bảng còn lại giữ cuộn ngang trong khung.

## Thứ tự thực hiện đề xuất

| Ngày | Việc | Kiểm chứng |
|---|---|---|
| 21/12 sáng | Mục 1 (gộp hồ sơ gốc cho CV) | Phước: sửa kỹ năng ở Hồ sơ → CV tự cập nhật, % hoàn thiện đúng |
| 21/12 chiều | Mục 2 (phân trang server hàng đợi/pipeline/trung tâm chấm) | Đợt >200 phiên tìm thấy phiếu ở trang sau |
| 22/12 sáng | Mục 4 (nhân bản rubric) + Mục 6 (mẫu lý do duyệt thay) | Tạo đợt mới có rubric nháp từ đợt trước; duyệt thay 2 chạm |
| 22/12 chiều | Mục 3 (hàng đợi mail + thống kê) | Tắt SMTP tạm thời → mail vào hàng đợi → bật lại tự gửi; thẻ thống kê đúng số |
| 23/12 | Mục 5 (import có tiến độ) + rà soát responsive cuối | Import 300 dòng có tiến độ, lỗi từng dòng rõ; 390px không tràn |

---

## Ket qua thuc hien (21/12/2026)

- Muc 1 (gop ho so goc cho CV): DA LAM (commit 2ee2742) — CV chi con la ban xuat theo vi tri, snapshot tu dong tu ho so ca nhan khi luu.
- Muc 2 (phan trang server): DA LAM MOT PHAN — hang doi viec can xu ly da chuyen sang usePagedList that (4 bang phan trang server); Pipeline va Trung tam cham diem van tai het theo trang (toi da 2.000) kem canh bao ro rang.
- Muc 3 (hang doi mail): DA LAM — bang hang_doi_mail + job nen gui lai (gian cach tang dan, toi da 5 lan) + retry 3 lan luc gui truc tiep + pixel mo/click + nut gui lai mail.
- Muc 4 (nhan ban rubric): DA LAM (commit 2f8eca1) — nut Nhan ban o trang Rubric, ban sao o trang thai tap ngung de sua trong so.
- Muc 5 (import co tien do): DA LAM (commit 830cd05) — import theo lo 100 dong co thanh tien do va nut Huy, bao cao gop cuoi cung.
- Muc 6 (mau ly do duyet thay): DA LAM (commit 830cd05) — chon nhanh ly do + hien thi so ngay qua han mentor ngay tren modal.
