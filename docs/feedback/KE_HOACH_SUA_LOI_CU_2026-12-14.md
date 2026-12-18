# Kế hoạch sửa lỗi cũ trước khi làm việc mới — 14/12/2026

Nguyên tắc (theo yêu cầu): sửa lỗi cũ/hành vi sai trước, việc pending sau. Mỗi đợt sửa → kiểm tra độc lập → đạt mới sang đợt tiếp.

## A. LỖI CŨ PHẢI SỬA TRƯỚC (từ rà soát 14/12, có bằng chứng file:dòng)

| # | Lỗi | Ảnh hưởng | Cách sửa |
|---|---|---|---|
| 1 | Đổi chỗ không hoàn slot tin cũ (`DonSvService.cs:309-322`, `:291-300`) | Mỗi lần đổi chỗ đốt vĩnh viễn 1 chỉ tiêu của tin cũ | Hoàn 1 slot (so_luong_con_lai++, PhienBan++, mở lại DangTuyen) đúng 1 lần tại điểm TuChoi/Rut + test assert slot |
| 2 | Route/menu Lịch báo cáo thiếu TrungBoMon/LanhDaoKhoa (`App.tsx:180`, `navigation.tsx:170`) | Chính vai trò quản trị mốc chung không vào được trang | Thêm 2 vai trò vào route + menu |
| 3 | SV hủy hồ sơ xong không nộp lại được cùng tin (`UngTuyenService.cs:218-222` vs unique toàn phần) | SV tự hủy rồi muốn nộp lại bị 409 vĩnh viễn | TaoAsync khôi phục bản ghi xoá mềm như ThemTrucTiep (reset CV/trạng thái ChoDuyet/ngày/nội dung) |
| 4 | GVHD không sửa/xoá được lịch riêng của mình | Chỉ tạo được, sửa phải nhờ TBM | Thêm PUT/DELETE `/lich-bao-cao/ca-nhan/{id}` scoped theo GV đăng nhập + kiểm tra không muộn hơn mốc chung + nút UI |
| 5 | Ma trận xuất file bất nhất: Excel thiếu TrungKhoa/TrungBoMon; CSV controller (GiaoVu/Admin) lệch service (DuocXemToanBo); CSV thiếu cột thành phần + filename chưa sanitize | Trưởng khoa/TBM không xuất được file nộp Phòng Đào tạo | Đồng bộ: Excel + CSV mở cho DuocXemToanBo (gồm GiaoVu/Admin); CSV thêm cột thành phần động + sanitize tên file |
| 6 | Race random confirm (không khóa dòng tin) + Random GVHD gồm phiên phụ | Hai lần chốt đồng thời có thể vượt slot 1; GVHD bị gán cho phiên phụ | FOR UPDATE các tin trong transaction confirm; lọc phiên chính ở random GVHD |
| 7 | Nợ kỹ thuật nhỏ: MapAsync hội đồng tự tính TB inline; MiniXlsxWriter chưa lọc ký tự XML không hợp lệ; comment TODO lỗi thời | Rủi ro lệch sau này | Dùng chung helper TB; lọc control-chars khi Escape; dọn comment |

Không xếp lỗi (đã bác/không lỗi): picker PhienOjt/Xác minh chứng chỉ (chỉ vai trò gọi được API mới mở form), cấu trúc MiniXlsxWriter (hợp lệ), catch nuốt lỗi best-effort có chủ đích, legacy diem_tong=0.00, blind hội đồng với điều phối xem được, mail lỗi không hỏng nghiệp vụ.

## B. CHƯA LÀM (pending — làm sau khi sửa lỗi cũ)

| Hạng mục | Hiện trạng | Vướng |
|---|---|---|
| Link biểu mẫu thật (PL.04–PL.07, BM.05) | file_url NULL trong seed | Chờ Khoa cung cấp link/file |
| Mã CTĐT HKDN khóa 2026 | ma_ctdt NULL (…0003) | Chờ Khoa |
| Đề cương trọng số chính thức | Mặc định DN30/GVHD70, TBM tự thêm lúc tạo đợt | Chờ đề cương CNTT |
| SMTP thật | Enabled=false (mail chỉ log; Giáo vụ gửi tay bằng mật khẩu 1 lần) | Chờ Gmail app-password |
| Dashboard DN theo kỳ + gợi ý ngừng hợp tác | Có danh sách/uy tín/nút chức năng cơ bản | Chưa làm UI thống kê theo kỳ |
| Nút Đồng bộ QLDT | Mới có cột ma_qldt hiển thị | Chờ duyệt làm nút thủ công + preview |
| ERD .mdj 45 bảng | File gốc còn 34 bảng để tham chiếu | Cập nhật StarUML khi cần nộp báo cáo |
| Kịch bản demo | docs/demo chưa commit, mô tả quyền cũ | Cập nhật theo ma trận mới khi demo lại |
| Nhập điểm hội đồng E2E trên UI | Cần đợt có thành phần HoiDong (đợt demo chưa có) | Test cùng đợt test mới hoặc chờ đề cương có HĐ |
| Hiệu năng thống kê (N+1) | Đúng số, chậm ở đợt lớn | Tối ưu sau khi sửa lỗi đúng/sai |
| jti blacklist khi logout | Token sống tới hết 30' | Tính năng nhỏ, cân nhắc sau |

## Ghi chú quyết định GỬI MAIL (18/12/2026)

- Thư cảm ơn/thông báo nhân danh Khoa: hướng chuẩn lâu dài là gửi từ **hộp thư Khoa** (shared mailbox, vd. `khoacntt@ute.udn.vn` do trường cấp, bật SMTP AUTH) — hệ thống chỉ đổi biến môi trường `Smtp__*`, không sửa code; thư hiển thị From là Khoa, ký tên lãnh đạo/TBM trong nội dung.
- **Không** lưu mật khẩu/app-password hộp thư cá nhân của Trưởng khoa vào cấu hình Vercel để gửi thay mặt (rủi ro mạo danh; Microsoft 365 thường chặn SMTP mật khẩu thường khi có MFA).
- Kênh “Soạn bằng email của tôi” (mailto) đã có trong chức năng Gửi thư DN để lãnh đạo tự gửi từ mail trường của mình khi chưa có hộp thư Khoa/SMTP.
- Gmail hệ thống riêng chỉ là phương án tạm để demo mail đi thật (FromName đặt “Khoa Công nghệ số - UTE”).

## Thứ tự thực hiện
1. Đợt sửa A1–A7 (một lượt sửa → một lượt kiểm tra độc lập → commit + deploy).
2. Sau đó xử lý B theo ưu tiên: test nhập điểm hội đồng E2E (tạo đợt test có thành phần HoiDong) → dashboard DN theo kỳ → nút Đồng bộ QLDT (nếu duyệt) → ERD/kịch bản demo. Các mục chờ Khoa (link biểu mẫu, mã CTĐT, đề cương, SMTP) làm ngay khi có dữ liệu.
