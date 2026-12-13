# Hướng giải quyết chuẩn cho các điểm lấn cấn — 13/12/2026

Đề xuất để duyệt trước khi code. Nguyên tắc chung: sửa ở tầng dữ liệu/service trước, giao diện theo sau; không đổi hành vi cũ nếu không cần.

## 1. SV làm 2 DN — bỏ UNIQUE toàn phần của phiên

**Chuẩn:** tách 2 khái niệm đang bị gộp:
- *Đăng ký học phần theo đợt*: vẫn 1 SV = 1 học phần/đợt (giữ nguyên `dang_ky_mon`).
- *Phiên thực tập (placement)*: 1 SV có thể có nhiều phiên/đợt, nhưng **tối đa 1 phiên chính** tính điểm.

Cách làm:
- Thêm cột `phien_ojt.la_phien_chinh BOOLEAN NOT NULL DEFAULT TRUE` (+ `ma_don_sv` truy vết đơn cho phép).
- Thay `UNIQUE (ma_sinh_vien, ma_dot)` bằng **partial unique**: `UNIQUE (ma_sinh_vien, ma_dot) WHERE la_phien_chinh AND da_xoa = FALSE`.
- Mọi truy vấn chấm điểm tổng (`diem_tong_ket` theo SV+đợt) chỉ đọc phiên chính; phiên phụ vẫn nộp nhật ký/bài nộp bình thường, điểm của phiên phụ hiển thị riêng để tham khảo, **không vào công thức**.
- Phiên chính bị `Rut`/`Ngung`: TBM bấm "chuyển phiên phụ lên chính" (có audit) — partial unique vẫn đảm bảo không bao giờ có 2 phiên chính cùng lúc.
- Import Excel phiên: mặc định tạo phiên chính; dòng trùng SV+đợt đã có phiên chính thì báo lỗi dòng như hiện tại.

## 2. Trọng số động lúc tạo đợt + điểm tổng

Đã chốt: **không chờ đề cương** — ngay lúc tạo đợt, TBM dùng nút "+" tự thêm đầu điểm, sửa tên + % tùy ý (VD DN 30% + GVHD 30% + thêm đầu điểm khác...). Vì số đầu điểm là động (N), cột GENERATED tính theo bảng con là không thể, nên:

**Phương án đề xuất (chuẩn lâu dài):**
- Bảng mới `dot_thanh_phan_diem` (đợt, tên thành phần, người chấm: DoanhNghiep/GiangVienHD/HoiDong/TruongBoMon, trọng số %, thứ tự). Lúc tạo đợt, hệ thống điền sẵn 2 dòng mẫu DN 30% + GVHD 70% để TBM sửa/thêm/bớt; tổng phải = 100% mới lưu. Khóa sửa trọng số sau khi đã có điểm đầu tiên (tránh đổi trọng số giữa chừng làm lệch điểm đã công bố).
- Hai đầu điểm lõi DN + GVHD vẫn chấm qua phiếu rubric hiện có (`danh_gia_thuc_tap`, `danh_gia_san_pham`) — hệ thống ánh xạ chúng vào 2 thành phần có loại người chấm tương ứng; Hội đồng và các đầu điểm thêm dùng bảng `diem_thanh_phan` (bản ghi điểm × thành phần, kèm người nhập).
- Bỏ GENERATED: `diem_tong` thành cột thường, **service tính lại trong cùng transaction** mỗi lần nhập/sửa một đầu điểm (tổng trọng số × điểm, thiếu thành phần có trọng số > 0 → điểm tự động null/xếp loại I như hiện tại). Bù lại bằng test đối chiếu công thức cũ cho trường hợp 2–3 thành phần và migration backfill: đợt cũ tự sinh 2 dòng thành phần DN 30/GV 70 → điểm không đổi.
- Đánh đổi: mất chốt chặn toàn vẹn ở tầng DB (trước đây DB tự tính), đổi lại linh hoạt đúng nghiệp vụ "TBM tự thêm"; toàn vẹn giữ bằng transaction + validate tổng = 100 + test.
- HEAD: Hội đồng là 1 thành phần có loại người chấm `HoiDong`; số GV hội đồng do TBM chọn lúc chia hội đồng (mặc định gợi ý 3), điểm thành phần hội đồng = trung bình các GV đã nhập.

## 3. Một đầu mối tạo doanh nghiệp

**Chuẩn:** 1 service nội bộ `TaoDoanhNghiepTuNguon(nguồn, dữ liệu)` dùng chung cho 4 đường hiện có (đề xuất duyệt, tờ trình DN ngoài duyệt, import phiên, Giáo vụ tạo tay) — **nhưng người tạo bản ghi DN là Giáo vụ** ở mọi đường chủ động:
- Giáo vụ tạo DN từ dữ liệu đề xuất/tờ trình đã duyệt (màn hình điền sẵn, GV xác nhận) → DN sinh ra là **`DangHopTac` luôn** (đã duyệt = hợp tác, không có trạng thái "chờ hợp tác"). Cấp tài khoản HR/Mentor là bước ngay sau đó; "chưa có tài khoản đăng nhập" hiển thị bằng số tài khoản của DN = 0 (dashboard nhắc Giáo vụ), không dùng cột trạng thái chờ.
- Import phiên Excel: Giáo vụ/TBM import → DN chưa có cũng do Giáo vụ xác nhận tạo trong lúc import, vào thẳng `DangHopTac`.
- Chống trùng 2 lớp: trùng `ma_so_thue` (đã chuẩn hóa khoảng trắng/chữ hoa) → dùng lại DN cũ, cảnh báo; trùng tên+email liên hệ → cảnh báo mềm.
- Ngừng hợp tác → `NgungHopTac` + khóa đăng nhập nhân viên; hợp tác lại được thì mở lại. Chuyển trạng thái kiểm trong service, có audit.

## 4. Sửa quyền ở 5 chỗ

**Chuẩn của dự án:** controller chặn thô theo vai trò (kể cả kiêm nhiệm nhờ claim JWT), service kiểm DataScope chi tiết. Sửa đúng 2 lớp này:
- Duyệt/trả tin: `GiaoVu, Admin` → `TrungBoMon, Admin`.
- Tạo/sửa đợt: `GiaoVu, Admin` → `TrungBoMon, Admin` (Giáo vụ chuyển sang nạp SV như đã chốt).
- Lịch báo cáo: mốc chung `TrungBoMon, Admin`; lịch riêng GVHD qua endpoint riêng, `ma_giang_vien` lấy từ hồ sơ GV đăng nhập (không cho nhập tay người khác).
- Khóa/chốt điểm: `GiaoVu, Admin` → `LanhDaoKhoa, Admin`. GVHD giữ nguyên quyền nhập điểm thành phần + ghi đè có lý do trước khi chốt.
- Duyệt tờ trình DN ngoài: `GiaoVu, Admin` → `TrungBoMon, LanhDaoKhoa, Admin`.
- Kiêm nhiệm: service dùng helper `CoVaiTro(role)` trên `CacVaiTro` thay vì chỉ vai trò chính; audit ghi cả `vaiTroChinh` + vai trò đang thao tác. Mỗi endpoint thêm test: vai trò chính, kiêm nhiệm, sai quyền 403, đúng quyền sai phạm vi 404.

## 4b. Slot thiếu lúc chốt danh sách + random bắt buộc

- **Xin DN mở thêm chỉ tiêu**: khi tổng slot trống của các tin không PV nhỏ hơn số SV chưa có việc, TBM chọn từng tin (kể cả tin đã hết slot/đã đóng) và bấm gửi yêu cầu tăng chỉ tiêu kèm số SV cần thêm → thông báo + mail cho HR phụ trách tin. HR bấm "Đồng ý tăng thêm" và nhập số lượng → hệ thống cộng `so_luong`/`so_luong_con_lai`, mở lại tin `DangTuyen`. HR từ chối thì ghi lý do; TBM random sau khi có DN đồng ý (hoặc random phần đã có slot trước, phần thiếu xử lý sau).
- **Random là bắt buộc**: hồ sơ sinh ra từ random chốt danh sách đánh dấu nguồn (`nguon_tiep_nhan = RandomChotDanhSach`). SV không tự hủy, DN không tự từ chối được các hồ sơ này (service chặn + hướng dẫn liên hệ TBM); muốn đổi chỗ phải qua đơn đổi chỗ do TBM duyệt. Đã trừ slot trong transaction như đường thêm trực tiếp hiện có.

## 5. Định nghĩa "SV đã có việc"

**Chuẩn:** suy ra từ dữ liệu, không thêm cột trạng thái mới. Đã đối chiếu code: `TiepNhan` là trạng thái kết quả cuối (DN không thể mời PV sau TiepNhan; GV thêm trực tiếp cũng set `TiepNhan`). Định nghĩa:
- **Đã có việc**: có phiên chính thuộc đợt (chưa Rut/Ngung) **hoặc** hồ sơ ứng tuyển `TiepNhan` **hoặc** tờ trình DN ngoài đã duyệt.
- **Đang xử lý**: hồ sơ `ChoDuyet`/`MoiPV`.
- **Chưa có việc**: còn lại — đây là nhóm đưa vào random.
- **Random chỉ chạy ở bước chốt danh sách** (đã chốt): tới ngày chốt, TBM xem nhóm chưa có việc, chọn các DN **không phỏng vấn còn slot** và random toàn bộ SV chưa có việc vào các slot còn lại. SV có việc rồi không đụng vào. Tuyển dụng bình thường trước đó không đổi: DN yêu cầu PV thì SV vẫn phỏng vấn như thường; tin không PV thì SV tự thấy và tự nộp.
- Random áp dụng tạo hồ sơ `TiepNhan` (đã trừ `so_luong_con_lai` trong transaction như đường thêm trực tiếp hiện có) → SV chuyển nhóm "đã có việc (chờ DN gán mentor/tạo phiên)".

## 6. Cờ "không phỏng vấn" + cặp ngày của đợt

- `bai_tuyen_dung` thêm `can_phong_van BOOLEAN NOT NULL DEFAULT TRUE` (tin cũ không đổi hành vi). Form đăng bài thêm ô tick "Không phỏng vấn — tuyển thẳng theo chỉ tiêu". Random chốt danh sách chỉ lấy tin: đã duyệt + thuộc đợt + `can_phong_van = false` + còn slot + DN đang hợp tác.
- Ngày đợt: giữ `ngay_bat_dau/ngay_ket_thuc` là **khung đợt** (mặc định +5 tháng, sửa được); ẩn cặp `ngay_bat_dau_thuc_tap/ngay_ket_thuc_thuc_tap` trên giao diện (để cột DB, bỏ qua ở code mới). Ngày thực tế của phiên lấy theo thứ tự: Excel import → DN khai báo → mặc định ngày bắt đầu khung đợt.

## 7. Biểu mẫu: link trước, file sau

- Giai đoạn này: bảng `bieu_mau` (tên, loại, ghi chú, `file_url`) seed PL.04–PL.07 + BM.05 với link Khoa cung cấp; `lich_bao_cao` thêm `ma_bieu_mau` nullable (chưa gắn thì dùng `file_mau_url` cũ).
- Upload file thật lên hệ thống (bytea như CV, tối đa 4 MB) làm ở đợt sau khi có MinIO hoặc nhu cầu thật — tránh ôm rủi ro lưu trữ lúc này.

## 8. Thang điểm Hội đồng — GV nhập 0–10

- Cả 3 GV hội đồng nhập **0–10** trên giao diện (đồng bộ phiếu DN/GVHD đang dùng /10).
- Lưu trữ nội bộ quy về 0–100 như mọi đầu điểm khác: điểm từng GV ×10; điểm hội đồng = trung bình cộng (làm tròn 2 chữ số ở tầng lưu, công thức GENERATED tự xử lý); chỉ tính khi đủ **tất cả** thành viên hội đồng đã nhập.
- Nhập độc lập: API không trả điểm của GV khác cho đến khi đủ người; ghi audit (ai nhập, lúc nào); quá mốc nộp điểm hoặc đã chốt điểm thì khóa nhập.

## Việc còn cần cô/khoa cung cấp

- Link tải 6 biểu mẫu (hoặc file .docx để upload sau).
- Đề cương chi tiết HKDN/TTTN của CNTT để chốt trọng số mặc định từng môn (trước mắt giữ DN 30/GV 70/HĐ 0 điền sẵn, TBM sửa lúc tạo đợt).
