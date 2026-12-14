# Kế hoạch ngày mai — 14/12/2026

## Trạng thái đóng ngày 13/12

- Đã sửa + nghiệm thu đủ 4 đợt (Đợt 0 → 3B), **338 test pass**, frontend build+lint sạch.
- Đã áp **6 migration lên Neon** (34 → 45 bảng, `SUM(diem_tong)` giữ nguyên 166.40), có backup trước: `neon-backup-20261213-172135.dump` (242KB, thư mục Temp\opencode).
- Đã commit `6f9613f` + push `main`; Vercel **deploy thủ công bằng CLI** (`vercel --prod --regions sin1`, deployment `ojt-1vr7xbauh-syn-group2`) vì project chưa nối Git auto-deploy. Đã xác minh production bằng API: `/health` ok, `/hoc-phan` trả `maQldt/maCtdt`, `/bieu-mau` 5 mẫu, `/de-xuat-doanh-nghiep` hoạt động. Trang chủ 200.
- Đã test UI bằng trình duyệt tới bước: đăng nhập Admin OK, 5 trang mới (`/phan-cong`, `/de-xuat-doanh-nghiep`, `/hoi-dong`, `/don-sv`, `/doanh-nghiep`) đều tải đúng. **Dừng giữa chừng ở màn Phân công** (tab nền bị đóng) — chưa test tương tác sâu.

## Việc ngày mai (theo thứ tự)

### 1. Test UI production theo đúng vai trò (ưu tiên số 1)
Tài khoản demo đều trong `docs/TAI_KHOAN_DEMO.txt` (mật khẩu chung `Abc123456@`). Lưu ý file đó ghi chú quyền cũ — quyền thật hiện tại: TBM duyệt tin/tạo đợt/duyệt đề xuất DN/random phân công; Trưởng khoa khóa điểm; Giáo vụ nạp SV + cấp tài khoản DN; GVHD chấm + nhập hội đồng nếu là thành viên.

- [ ] **Trưởng bộ môn** (`trungbomon@ute.udn.vn` — đã đăng nhập thử, tab bị đóng giữa chừng): vào Phân công → chọn đợt → xem 3 nhóm SV → mở Random chốt danh sách xem preview (KHÔNG bấm xác nhận lên dữ liệu demo thật nếu chưa sạch) → Random GVHD preview.
- [ ] **Giáo vụ** (`giaovu01@ute.udn.vn`): mở Đề xuất doanh nghiệp → tạo thử 1 đề xuất DN test → kiểm tra nút Tạo doanh nghiệp/Cấp tài khoản chỉ hiện sau khi TBM duyệt; xác nhận Giáo vụ KHÔNG còn nút tạo đợt/duyệt tin.
- [ ] **Hội đồng**: TBM tạo hội đồng thử (chọn đợt + 2–3 GV) → gán vài SV → 2 GV nhập điểm 0–10 xen kẽ, kiểm tra blind (GV1 không thấy điểm GV2) → đủ người kiểm tra điểm TB ở Điểm tổng kết.
- [ ] **SV** (`sv001@sv.ute.udn.vn`): Đơn của tôi (tạo đơn thử), phản hồi điểm ở mục Điểm của tôi.
- [ ] **Trưởng khoa** (`trungkhoa@ute.udn.vn` / `lanhdaokhoa@ute.udn.vn`): Thống kê điểm + nút Xuất Excel tổng hợp → mở file Excel tải về kiểm tra cột động/trọng số.
- [ ] Kiểm tra console/network trên các trang mới không lỗi 500/404 bất thường.

### 2. Chốt các điểm chờ người/Khoa (không chặn vận hành)
- [ ] Link tải thật 6 biểu mẫu (PL.04–PL.07, BM.05) để điền vào màn Biểu mẫu (hiện trống).
- [ ] Mã CTĐT của HKDN khóa 2026 (`ma_ctdt` đang NULL) — xin Khoa/CTĐT khóa 2026.
- [ ] Đề cương chi tiết HKDN/TTTN CNTT → trọng số chính thức (hiện TBM tự thêm lúc tạo đợt, mặc định DN 30/GVHD 70).
- [ ] SMTP thật cho mail tài khoản/mail cảm ơn (hiện tắt: Giáo vụ gửi tay bằng mật khẩu hiện 1 lần).
- [ ] Có bật Vercel Git auto-deploy (`vercel git connect`) không — hiện mỗi lần cập nhật phải chạy lại `vercel --prod --regions sin1`.

### 3. Nợ kỹ thuật nhỏ (không chặn demo)
- [ ] UI thống kê DN theo kỳ + cảnh báo "DN chưa có tài khoản" trên dashboard (mới có endpoint + cột uy tín).
- [ ] Đổi chỗ chưa hoàn slot cho tin cũ (đã ghi nhận từ nghiệm thu 2B).
- [ ] Preview random GVHD đang gồm cả phiên phụ chưa có GV.
- [ ] Cột thành phần tùy chỉnh trong CSV cũ (Excel đã đầy đủ — chỉ thiếu ở CSV dự phòng).
- [ ] File `.xlsx` đang là định dạng tối thiểu (mở tốt bằng Excel/LibreOffice) — cân nhắc ClosedXML nếu cần file đẹp để nộp Phòng Đào tạo.
- [ ] Cập nhật ERD `OJT_v4_ERD.mdj` lên 45 bảng (StarUML) nếu báo cáo cần hình ERD mới.
- [ ] Cập nhật kịch bản demo `docs/demo/KICH_BAN_DEMO.md` theo ma trận quyền mới (bản hiện tại còn ghi Giáo vụ tạo đợt/duyệt tin).
- [ ] Frontend local qua docker compose lỗi pull `node:22-alpine` (DNS máy) — production/Vercel không ảnh hưởng; xử lý cache/mạng khi cần chạy local full docker.

## Kết quả test UI production ngày 14/12 (đã chạy)

- [x] **Trưởng bộ môn**: Phân công đợt TTTN HK2 2026-2027 → 5 đã có việc / 3 chưa có việc / 3 tin; mở Random chốt danh sách (báo đúng: chưa có tin không-PV còn slot trong đợt demo — tin cũ đều dạng có phỏng vấn) và Random GVHD (không có phiên cần gán). Chưa test confirm random lên dữ liệu thật.
- [x] **Luồng Đề xuất DN trọn vẹn**: Giáo vụ tạo đề xuất TEST → TBM duyệt (15:46) → Giáo vụ tạo DN (`DangHopTac`) → Cấp tài khoản HR+Mentor (hiện mật khẩu 1 lần; mail "chưa gửi được" vì SMTP production tắt — đúng thiết kế). 2 tài khoản test có trong danh sách Tài khoản.
- [x] **Sinh viên**: tạo Đơn làm-thêm-DN-thứ-2 TEST (đích tin BA) → trạng thái Chờ duyệt; TBM thấy đơn kèm nút Duyệt/Từ chối. Chưa bấm duyệt (tránh tạo phiên phụ + trừ slot tin BA trên dữ liệu demo).
- [x] **Trưởng khoa**: Điểm tổng kết chọn đợt hiện thẻ thống kê đúng (Tổng 2, TB đã công bố 84.5, A:1 B:1). Nút Xuất Excel không hiện với tài khoản `trungkhoa` — theo ma trận đã chốt quyền xuất là Lãnh đạo khoa/Giáo vụ/Admin; đã test bằng `lanhdaokhoa` (toast "Đã xuất bảng điểm Excel") và đọc lại file qua API: đủ cột động + dữ liệu đúng.
- [x] **Hội đồng**: phát hiện lỗi thật — dropdown GV trống với Trưởng bộ môn (API `/nguoi-dung` chỉ mở Admin/Giáo vụ). Đã sửa bằng endpoint riêng `GET /hoi-dong/giang-vien` (commit `34a7b03`, test 339 pass, đã deploy lại `vercel --prod`); test lại trên UI: tạo được "HĐ TEST 14/12" với GV trong dropdown. Chưa test nhập điểm hội đồng end-to-end vì đợt demo chưa có thành phần Hội đồng trong trọng số (cần tạo đợt test có thành phần HoiDong hoặc TBM thêm thành phần trước khi có điểm).
- **Dữ liệu TEST đã tạo trên Neon** (để dọn khi cần): Công ty "Công ty TEST 14/12 (sẽ xóa)" MST 0312345999 + 2 tài khoản test.hr14@gmail.com / test.mentor14@gmail.com; HĐ TEST 14/12 ở đợt TTTN HK2; 1 đơn SV chờ duyệt của sv001 (lý do "Đơn test UI 14/12/2026...").

## Câu hỏi đã chốt hôm nay (để nhớ)
- "Sao lại là admin?" — `admin@ute.udn.vn` là **tài khoản seed có sẵn từ đầu** trong `database/seed.sql` (cùng 9 tài khoản demo), không phải tài khoản mới tạo trong các đợt sửa. Dùng để test là hợp lệ; demo chính nên dùng các tài khoản vai trò thật ở trên.
