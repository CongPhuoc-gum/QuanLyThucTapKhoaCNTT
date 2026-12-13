# Rà soát dự án hiện tại ↔ kế hoạch xử lý — 13/12/2026

Đối chiếu code thật (backend `Ojt.Api`/`Ojt.Infrastructure`, `database/schema.sql`, frontend) với các chốt nghiệp vụ.

## A. Đã có sẵn hơn dự kiến (kế hoạch nên tận dụng, đừng làm lại)

1. **Xếp loại A/B/C/D/F ĐÃ CÓ**: `XepLoaiDiem.Tinh` (A≥85, B≥70, C≥55, D≥40 theo thang 100 — khớp TT08), cột `diem_tong_ket.xep_loai`, lọc được ở màn hình điểm. Chốt "ABCDF tạm chưa làm" nên hiểu là *chưa đưa % lên dashboard Trưởng khoa đợt này*, giữ nguyên phần đã có.
2. **Lịch nộp báo cáo ĐÃ CÓ**: bảng `lich_bao_cao` (theo đợt, loại Đề cương/Nhật ký/Biểu mẫu kỳ/Báo cáo, hạn nộp, file mẫu dạng URL, khóa lịch). Kế hoạch **không tạo bảng mới**, chỉ mở rộng bảng này.
3. **Trạng thái doanh nghiệp ĐÃ CÓ**: `TrangThaiDoanhNghiep` = ChoPhepTaoTaiKhoan / DangHopTac / DungHopTac / NgungHopTac trên `doanh_nghiep.trang_thai` → dùng lại cho luồng ngừng hợp tác, không thêm cột trạng thái mới.
4. **Giáo vụ tạo tài khoản DN ĐÃ LÀM ĐƯỢC một phần**: `UserService` tạo `nguoi_dung` vai trò `NhanVienDN` kèm `nhan_vien_dn` (chọn được HR/Mentor/CaHai, bắt buộc chọn DN có sẵn), trả mật khẩu ban đầu 1 lần. Tính năng mới chỉ cần: luồng theo đề xuất đã duyệt + gửi mail tự động.
5. **Kiêm nhiệm**: JWT đã phát claim Role cho `vai_tro_phu` → các `[Authorize(Roles=...)]` tự nhận vai trò phụ. Phần "ghi theo vai trò chính" nằm rải rác ở từng service (kiểm tra `_currentUser.VaiTro == ...`) — phải rà từng chỗ khi mở quyền ghi cho TBM/Trưởng khoa kiêm nhiệm.

## B. Lấn cấn kỹ thuật — phải sửa kế hoạch

1. **Phiên thực tập UNIQUE (SV, đợt) toàn phần** (`uk_phien_ojt_sinh_vien_dot`, schema.sql:739): SV **không thể có 2 phiên trong 1 đợt** ở DB hiện tại. "Làm 2 DN / phiên phụ không tính điểm" bắt buộc đổi constraint thành partial `UNIQUE (ma_sinh_vien, ma_dot) WHERE la_phien_chinh AND da_xoa = FALSE` + thêm cột `la_phien_chinh`, và mọi chỗ đọc/ghi điểm phải lọc phiên chính. Import Excel phiên cũng đang giả định 1 SV = 1 phiên/đợt.
2. **Cột GENERATED `diem_tong`**: thêm đầu điểm Hội đồng phải DROP cột và tạo lại công thức trên Neon. An toàn nếu: bản ghi cũ thêm `trong_so_hoi_dong = 0` + backfill, đợt mới mới dùng trọng số 3 thành phần. CHECK `DN + GV = 100` trên `dot_ojt` cũng phải sửa thành `+ Hội đồng = 100`. Service `XepLoaiDiem.TinhDiemTuDong` (2 thành phần) phải mở rộng thành 3 (thiếu thành phần có trọng số > 0 → chưa đủ điểm).
3. **Biểu mẫu đính kèm**: `lich_bao_cao.file_mau_url` chỉ là đường dẫn URL ≤255 ký tự; hệ thống chưa có MinIO ở production (chỉ LocalFileStorage/bytea như file CV). Giai đoạn đầu: giữ link ngoài (drive/khoa đăng) + ghi chú; upload file thật (bytea như CV, ≤4MB) làm sau nếu cần.
4. **Ba đường tạo doanh nghiệp đang tồn tại song song**: (a) Giáo vụ tạo tài khoản DN trên màn Tài khoản, (b) duyệt tờ trình DN ngoài tự tạo DN (`ChoPhepTaoTaiKhoan`), (c) import phiên Excel tự tạo DN. Luồng đề xuất mới là đường thứ 4 → phải quy về cùng một đầu mối: DN mới sinh ra đều ở `ChoPhepTaoTaiKhoan`, Giáo vụ cấp tài khoản xong mới chuyển `DangHopTac`. Tờ trình DN ngoài duyệt xong cũng đi vào hàng chờ cấp tài khoản này.
5. **Quyền hiện tại lệch kế hoạch** (controller + service phải sửa đồng bộ):
   - Duyệt/trả tin tuyển dụng: đang `GiaoVu, Admin` → đổi `TrungBoMon` (+kiêm nhiệm qua claim), Admin giữ; GiaoVu chỉ xem.
   - Tạo/sửa đợt: đang `GiaoVu, Admin` → thêm `TrungBoMon`.
   - Lịch báo cáo: đang `GiaoVu, Admin` → TBM tạo mốc chung; GVHD tạo lịch riêng nhóm mình (cần cột `ma_giang_vien` nullable trên `lich_bao_cao`, UNIQUE hiện tại `(ma_dot, loai)` phải đổi thành partial theo GV).
   - Khóa/chốt điểm: đang `GiaoVu, Admin` → Trưởng khoa (+kiêm nhiệm)/Admin; GVHD giữ quyền nhập điểm thành phần + ghi đè có lý do như hiện tại.
   - Tờ trình DN ngoài duyệt: đang `GiaoVu, Admin` → TBM/Trưởng khoa duyệt (đã chốt).
6. **"Có việc" chưa có định nghĩa trong code**: trạng thái hồ sơ ứng tuyển chỉ có ChoDuyet / MoiPV / TiepNhan / TuChoi (không có trạng thái "đã nhận việc"); việc có phiên là bước riêng (`ma_ho_so_ung_tuyen` trên phiên). Màn phân công phải tự định nghĩa: *đã có việc* = có phiên **hoặc** hồ sơ ở TiepNhan/MoiPV; *chưa có việc* = còn lại. Random tạo hồ sơ `TiepNhan` thì DN vẫn phải xác nhận tiếp nhận như luồng thường.
7. **Tin tuyển dụng chưa có cờ "không phỏng vấn"**: `bai_tuyen_dung` chưa có cột nào thể hiện bỏ qua PV/kinh nghiệm → thêm `can_phong_van BOOLEAN` (+ cân nhắc `yeu_cau_kinh_nghiem`) để lọc cho random. `so_luong_con_lai` đã có cơ chế trừ slot + phiên bản chống trùng.
8. **Hai cặp ngày trong `dot_ojt` dễ nhầm**: `ngay_bat_dau/ngay_ket_thuc` (khung đợt) và `ngay_bat_dau_thuc_tap/ngay_ket_thuc_thuc_tap`. Chốt "+5 tháng" phải nói rõ áp vào cặp khung đợt; ngày thực tế của phiên vẫn lưu riêng trên `phien_ojt` (đã có cột, đang nullable).
9. **Mail tài khoản chứa mật khẩu**: gửi qua SMTP thật (MailHog dev / Gmail prod). Nếu `Smtp:Enabled = false` thì mail chỉ log — Giáo vụ vẫn thấy mật khẩu 1 lần trên màn hình để gửi bằng kênh khác. Audit không ghi mật khẩu (chỉ ghi đã gửi lúc nào, cho ai).

## C. Cần chốt thêm (chưa có trong các chốt trước)

1. **Thang điểm Hội đồng**: 3 GV nhập thang **0–10** (như phiếu DN/GVHD hiện tại, hệ thống quy đổi ×10) hay thang **100** thẳng (như mẫu XC)? Đề xuất: 0–10 cho đồng bộ màn hình chấm hiện có.
2. **Số thành viên hội đồng**: cố định 3 người (đúng ý đã chốt) hay cấu hình lúc tạo hội đồng (mặc định 3)? Đề xuất: cấu hình được, mặc định 3 — lỡ GV nghỉ/thay người vẫn xử lý được.
3. **Định nghĩa "có việc"** cho màn phân công: theo mục B6 ở trên có oke không?
4. **TTCM Công nghệ mới (KD505328)**: là môn học thường 2 TC, **không phải học phần đợt thực tập** → không đưa vào danh mục tạo đợt (chỉ HKDN/TTTN). Đề xuất giữ như vậy.
5. **Biểu mẫu file thật hay link**: giai đoạn đầu dùng link URL + ghi chú (mục B3) có chấp nhận được không, hay bắt buộc upload file .docx lên hệ thống ngay?
6. **Trọng số mặc định** khi chưa có đề cương CNTT: giữ DN 30 / GV 70 và Hội đồng 0% (đợt nào cần HĐ thì TBM nhập lúc tạo đợt) hay điền sẵn mẫu 30/40/30?

## E. Còn lấn cấn sau các chốt 13/12 (đợt rà soát cuối)

Đã chốt thêm: DN do Giáo vụ tạo (duyệt = `DangHopTac` luôn); random chỉ ở bước chốt danh sách cho SV chưa có việc vào slot còn lại của tin không PV; GV hội đồng nhập thang 0–10.

Còn lại:
1. **Tổng slot không đủ** *(đã chốt 13/12 đợt 2)*: không ép vượt chỉ tiêu và không tự thêm DN — TBM gửi **yêu cầu DN nhận thêm** (thông báo + mail cho HR của tin không PV, kể cả tin đã hết slot/đã đóng); DN đồng ý và nhập số lượng tăng thêm → hệ thống cộng vào `so_luong` + `so_luong_con_lai`, mở lại tin `DangTuyen`. DN từ chối/không phản hồi thì SV còn lại nằm trong danh sách chưa phân được cho TBM xử lý tay.
2. **SV bị random là bắt buộc** *(đã chốt)*: hồ sơ nguồn random không tự hủy/từ chối được phía SV hay DN (chặn ở service, báo liên hệ TBM); muốn đổi chỗ phải qua đơn đổi chỗ do TBM duyệt.
3. **Chuỗi random → phiên**: random chỉ tạo hồ sơ `TiepNhan`; sau đó DN gán mentor → tạo phiên → mới random GVHD lên phiên. Cần chốt ai tạo phiên hàng loạt ở bước này (đề xuất: TBM bấm tạo phiên từ các hồ sơ đã tiếp nhận trong đợt).
4. **Pool GVHD** *(đã chốt oke)*: toàn bộ GV bộ môn, tôn trọng "số SV hướng dẫn tối đa" trên hồ sơ GV; vượt thì báo, không tự vượt.
5. **Dừng hợp tác giữa kỳ** *(đã chốt oke)*: chặn khi DN còn phiên đang thực tập.
6. **Mốc ngày của đợt** *(đã chốt)*: ngày chốt danh sách chọn **ngay lúc tạo đợt** cùng ngày bắt đầu (+5 tháng); không đợi giai đoạn sau mới nhập.
7. **Trọng số lúc tạo đợt** *(đã chốt hướng)*: **không chờ đề cương** — ngay lúc tạo đợt, TBM tự điền và tự thêm đầu điểm bằng nút "+", sửa % tùy ý từ đầu tới cuối (không khóa 3 đầu điểm cố định). Cần chốt cách lưu N đầu điểm (xem HUONG_GIAI_QUYET mục 2).
8. **Biểu mẫu**: giai đoạn đầu dùng link URL + ghi chú (chưa upload file) — chờ xác nhận.
9. **Hội đồng** *(đã chốt)*: TBM tự chọn số thành viên lúc tạo hội đồng (mặc định gợi ý 3).

Phụ thuộc bên ngoài: đề cương chi tiết HKDN/TTTN của khoa (trọng số chính thức), link tải 6 biểu mẫu, cấu hình SMTP cho mail tài khoản khi chạy thật (tắt SMTP thì Giáo vụ vẫn thấy mật khẩu 1 lần để gửi kênh khác).

## D. Số bảng & dữ liệu demo

- Thêm tối đa ~6 bảng mới (đề xuất DN, đơn SV xin đổi chỗ/làm thêm, hội đồng + thành viên, điểm lẻ từng GV hội đồng, feedback DN) → 34 → ~40 bảng. Phải cập nhật `schema.sql`, migration Neon + local, ERD và tài liệu đếm bảng.
- Dữ liệu demo Neon hiện tại phải **backfill** khi migration (trọng số hội đồng = 0 cho bản ghi cũ) để điểm cũ không đổi.
