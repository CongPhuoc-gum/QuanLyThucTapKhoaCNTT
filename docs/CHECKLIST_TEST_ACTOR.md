# Checklist test chức năng theo Actor — Hệ thống OJT (production)

Cách dùng: đăng nhập từng tài khoản, đi lần lượt các mục của actor đó, tick `[x]` khi đạt; ghi chú kết quả khác mong đợi vào cuối mục. Tài khoản + mật khẩu chung `Abc123456@` xem `docs/TAI_KHOAN_DEMO.txt` (file cục bộ, không commit). Web: https://ojt-ute.vercel.app

**Lưu ý về mail:** hệ thống có gửi mail tự động theo sự kiện (đánh dấu `[MAIL]` dưới đây) nhưng **production đang tắt SMTP** nên mail chỉ ghi log — trên giao diện sẽ hiện “Chưa gửi được mail” ở các điểm cấp tài khoản. Muốn thấy mail thật: mở local (docker compose + MailHog http://localhost:8025) hoặc bật SMTP trên Vercel bằng Gmail App Password (biến `Smtp__Enabled=true`, `Smtp__Host/Port/UserName/Password/FromEmail`).

---

## 1. Admin — `admin@ute.udn.vn`

- [ ] Đăng nhập → Tổng quan hiện số liệu toàn hệ thống
- [ ] Tài khoản người dùng: tạo tài khoản mới (nhận mật khẩu trả 1 lần), sửa vai trò phụ kiêm nhiệm, khóa/mở khóa, đặt lại mật khẩu về mặc định
- [ ] Import Excel tài khoản hàng loạt (file mẫu → xem trước → bỏ qua trùng → tải kết quả)
- [ ] Nhật ký hệ thống: lọc theo bảng/hành động/người dùng/thời gian, xem giá trị cũ/mới
- [ ] Tạo đợt + cấu hình trọng số động như Trưởng bộ môn (quyền khẩn cấp)
- [ ] Duyệt bài tuyển dụng / duyệt đề xuất DN / khóa điểm thay thế khi cần
- [ ] Cấu hình biểu mẫu (thêm link + ghi chú), xem toàn bộ các trang của mọi vai trò

## 2. Giáo vụ — `giaovu01@ute.udn.vn` (và `pqnhi@ute.udn.vn`)

- [ ] Menu KHÔNG có: Phân công đợt, nút Tạo đợt, nút Duyệt bài, nút Khóa điểm (đã chuyển cho TBM/Trưởng khoa)
- [ ] Đợt thực tập → Đăng ký học phần: import Excel danh sách SV vào đợt (SV chưa có tài khoản được tạo tự động, có thông báo trong hệ thống)
- [ ] Import Excel phiên thực tập (mẫu quyết định phân công) — dòng trùng SV+đợt báo riêng
- [ ] Đề xuất doanh nghiệp → Tạo đề xuất (khối DN + HR + Mentor) → trạng thái “Chờ duyệt”
- [ ] Sau khi đề xuất được duyệt → Tạo doanh nghiệp (vào Đang hợp tác) → Cấp tài khoản: hiện mật khẩu 1 lần `[MAIL]` 2 mail riêng HR/Mentor (production SMTP tắt → hiện “Chưa gửi được mail”, gửi tay bằng kênh khác)
- [ ] Doanh nghiệp → cảnh báo “Chưa có tài khoản đăng nhập” ở DN chưa cấp TK; cột Hoạt động (phiên/tin/kỳ gần nhất), cột Uy tín DN
- [ ] Bài tuyển dụng → Đóng bài sai nội dung (DN nhận thông báo); xem được Bài nộp (chỉ xem)
- [ ] Xuất Excel điểm ở trang Điểm tổng kết

## 3. Trưởng bộ môn — `trungbomon@ute.udn.vn` (tài khoản dùng chung) và cô Quyên `nthquyen@ute.udn.vn` (Phó Trưởng Bộ môn kiêm nhiệm — phải thấy đủ chức năng như chính thống)

- [ ] Tạo đợt: tên tự sinh từ học phần, ngày bắt đầu, kết thúc mặc định +5 tháng, ngày chốt danh sách, hạn nộp điểm
- [ ] Trọng số động: nút “+” thêm đầu điểm (tên/người chấm/%) — tổng ≠100% bị chặn; đã có điểm đầu tiên → sửa trọng số bị khóa 409
- [ ] Bài tuyển dụng → Duyệt / Trả về (kèm lý do) — Giáo vụ duyệt thử phải bị cấm
- [ ] Đề xuất doanh nghiệp → Duyệt (duyệt lần 2 bị chặn), Từ chối bắt buộc lý do
- [ ] Tờ trình DN ngoài → Duyệt / Từ chối
- [ ] Phân công đợt: chọn đợt → 3 nhóm (Đã có việc / Đang xử lý / Chưa có việc) đúng dữ liệu; Random chốt danh sách → xem trước → xác nhận (lưu ý: xác nhận sẽ tạo hồ sơ thật — chỉ xác nhận trên đợt/tin test); khi thiếu slot bấm “Xin thêm chỉ tiêu” gửi DN
- [ ] Random GVHD: xem trước cân bằng tải, không GV nào vượt số SV tối đa
- [ ] Hội đồng chấm điểm: Tạo hội đồng (chọn nhiều GV), gán sinh viên vào hội đồng
- [ ] Đơn của sinh viên: Duyệt đơn Làm thêm (tạo phiên phụ không tính điểm) / Đổi chỗ (phiên chính cũ thành Rút, hoàn slot tin cũ); Từ chối bắt buộc lý do
- [ ] Lịch nộp báo cáo: Tạo/Sửa/Khóa mốc chung; tạo được lịch riêng cho GVHD không nằm ở quyền này (GVHD tự tạo)
- [ ] Nhập điểm thành phần loại “Trưởng bộ môn” ở trang Điểm tổng kết (nếu đợt có cấu hình)
- [ ] Doanh nghiệp → Ngừng hợp tác (bị chặn khi DN còn SV đang thực tập); Thống kê điểm + Xuất Excel/CSV

## 4. Trưởng khoa — `trungkhoa@ute.udn.vn` (dùng chung) và thầy Võ Trung Hùng `vthung@ute.udn.vn` (Phó Hiệu trưởng phụ trách Khoa, demo vai Trưởng khoa)

- [ ] Xem toàn bộ: Đợt, Bài tuyển, Phiên, Nhật ký, Tờ trình, Điểm tổng kết, Thống kê, Hội đồng (chỉ xem), Lịch báo cáo (chỉ xem)
- [ ] Thống kê điểm theo đợt: tổng bản ghi / đã công bố / TB / min–max / phân bố A–F hiển thị đúng
- [ ] Xuất Excel + Xuất CSV điểm — tải được file (SV/GV thường bị chặn 403)
- [ ] KHÔNG có nút: Khóa điểm, Duyệt đề xuất DN, Tạo đợt (các quyền ghi này thuộc Lãnh đạo khoa/Trưởng bộ môn/Admin — xem mục 5)
- [ ] Không mở được trang Chấm điểm quá trình/sản phẩm (phiếu chi tiết) — gọi API trực tiếp cũng bị chặn

## 5. Lãnh đạo khoa — `lanhdaokhoa@ute.udn.vn` (dùng chung) và cô Lệ `htmle@ute.udn.vn` (Phó Trưởng khoa phụ trách, kiêm nhiệm Lãnh đạo khoa + Trưởng khoa)

- [ ] Khóa / Mở khóa công bố điểm ở Điểm tổng kết → sinh viên thấy điểm sau khi khóa
- [ ] Duyệt đề xuất DN và tờ trình DN ngoài (ai duyệt trước tính; bấm duyệt lần 2 báo lỗi)
- [ ] Duyệt đơn sinh viên (cùng Trưởng bộ môn)
- [ ] Ngừng hợp tác doanh nghiệp; Xuất Excel/CSV điểm; xem Thống kê điểm
- [ ] Cô Lệ đăng nhập: thấy cả quyền GV (phiên của mình, chấm sản phẩm) lẫn quyền lãnh đạo (khóa điểm, duyệt) trên cùng một tài khoản

## 6. Giảng viên hướng dẫn (GVHD) — `gv001@gv.ute.udn.vn` (Trần Văn Giảng), `htmle@`, `nthquyen@`

- [ ] Phiên thực tập: chỉ thấy phiên mình phụ trách (phiên người khác mở chi tiết → không thấy/404)
- [ ] Nhật ký tuần: Duyệt nhật ký của SV mình; duyệt thay khi mentor chưa duyệt
- [ ] Chấm điểm sản phẩm theo rubric (0–10 từng tiêu chí + nhận xét)
- [ ] Điểm tổng kết: Chốt điểm SV của mình sau khi đủ 2 phiếu; Ghi đè điểm kèm lý do bắt buộc
- [ ] Hội đồng: mở trang Hội đồng → nhập điểm 0–10 cho SV thuộc hội đồng mình là thành viên; xem trạng thái “đã nhập x/y” nhưng **không** thấy điểm của GV khác trước khi đủ người; đủ người → thấy TB hội đồng
- [ ] Lịch nộp báo cáo → “Tạo lịch cho nhóm của tôi” (hạn không muộn hơn mốc chung; sửa/xóa được lịch của mình)
- [ ] Bài nộp của SV mình: xem + chấm điểm/nhận xét (không có bước duyệt bài nộp)
- [ ] Xác minh chứng chỉ: chỉ Giáo vụ/Admin làm được (GV mở trang này phải bị chặn đúng thiết kế)

## 7. Sinh viên — `sv001@sv.ute.udn.vn` (Lê Thị Sinh Viên) và các MSSV khác

- [ ] Học phần đã đăng ký: thấy học phần đợt mình được nạp
- [ ] CV ứng tuyển: tạo nhiều CV (file PDF hoặc dựng trên web), sửa thông tin CV
- [ ] Bảng tin/Bài tuyển dụng: xem tin, chọn 1 CV để ứng tuyển (tin có phỏng vấn → chờ LSX/PV; tin không PV → nộp thẳng)
- [ ] Hồ sơ ứng tuyển của tôi: theo dõi trạng thái; hủy được hồ sơ thường; hủy xong nộp lại cùng tin được
- [ ] Phân công đợt: SV chưa có việc tới ngày chốt bị random bắt buộc (không tự hủy được hồ sơ random — thử hủy sẽ báo lỗi liên hệ Trưởng bộ môn)
- [ ] Phiên của tôi: mentor + GVHD hiển thị; Nhật ký tuần tạo/sửa theo tuần; Bài nộp nộp theo lịch (nộp quá hạn bị đánh dấu muộn)
- [ ] Đơn của tôi: nộp đơn Đổi chỗ (bắt buộc chọn tin đích) / Làm thêm DN thứ 2 (chọn tin hoặc khai tên DN), theo dõi trạng thái chờ duyệt
- [ ] Điểm của tôi: **không** thấy điểm khi chưa khóa công bố; thấy điểm + xếp loại sau khi khóa
- [ ] Feedback DN: sau khi phiên hoàn thành → đánh giá 1–5 sao + nhận xét (gửi lần 2 bị chặn)
- [ ] Thông báo: mở trung tâm thông báo, đánh dấu đã đọc `[MAIL]` các sự kiện (mời PV, duyệt nhật ký, nhắc hạn, công bố điểm) gửi kèm mail khi SMTP bật

## 8. HR doanh nghiệp — `hr01@gmail.com` (Nguyễn Thu Hồng, Sao Việt)

- [ ] Bài tuyển dụng: tạo bài mới (tick “Không phỏng vấn” khi tuyển thẳng), sửa bài chờ duyệt, đóng bài khi đã đủ chỉ tiêu (đóng sớm khi còn slot bị chặn)
- [ ] Hồ sơ ứng tuyển: xem hồ sơ DN mình, mời phỏng vấn, ghi kết quả PV, Tiếp nhận (trừ slot) / Từ chối (kèm lý do)
- [ ] Gán mentor cho SV được tiếp nhận (bắt buộc chọn nếu DN đã có mentor)
- [ ] Phân công/Hội đồng không có trong menu (đúng vai)
- [ ] Doanh nghiệp: nút “Thêm nhân viên” chỉ hiện trên dòng DN của mình — thêm HR/Mentor mới nhận `[MAIL]` tài khoản riêng
- [ ] Nhận yêu cầu “mở thêm chỉ tiêu” từ Trưởng bộ môn → Đồng ý + nhập số tăng (tin tự mở lại) hoặc Từ chối kèm lý do
- [ ] Không chấm điểm / không duyệt nhật ký được (menu và API đều chặn)

## 9. Mentor doanh nghiệp — `mentor01@gmail.com` (Phạm Minh Mentor)

- [ ] Chỉ thấy phiên/hồ sơ được gán cho mình; phiên của mentor khác không mở được
- [ ] Nhật ký tuần: Duyệt / Không duyệt kèm nhận xét
- [ ] Chấm điểm quá trình theo rubric (điểm này chỉ là đề xuất, GVHD quyết định điểm tổng)
- [ ] Không đăng bài, không xét hồ sơ ứng tuyển, không gán mentor, không thêm nhân viên (thử thao tác sẽ bị chặn)

## 10. Kiểm tra chéo (âm tính — làm thử phải bị chặn)

- [ ] Giáo vụ bấm Duyệt bài tuyển dụng / Tạo đợt / Khóa điểm → không có nút hoặc bị 403
- [ ] Sinh viên mở trực tiếp URL các trang quản trị (phân công, hội đồng, tài khoản) → bị chặn về 403/trang chủ
- [ ] HR mở hồ sơ của DN khác → không thấy (404)
- [ ] Token lãnh đạo thuần gọi API xem phiếu chấm chi tiết → bị chặn (danh sách rỗng/404)
- [ ] Mọi vai trò: đổi mật khẩu ở Tài khoản của tôi hoạt động; quên mật khẩu → Giáo vụ/Admin bấm “Đặt lại mật khẩu”

---

### Ghi chú khi test
- Dữ liệu TEST đã tạo trước đó trên production: DN “Công ty TEST 14/12 (sẽ xóa)” (đã ngừng hợp tác, 2 tài khoản test bị khóa theo), Hội đồng “HĐ TEST 14/12” ở đợt TTTN HK2 2026-2027 kèm SV Đoàn Ngọc Kỳ đã nhập đủ điểm hội đồng (TB 85), trọng số đợt HK2 đã hoàn về DN30/GVHD70. Cứ test thêm thoải mái, ghi rõ chữ TEST khi tạo dữ liệu mới.
- Chức năng `[MAIL]`: production đang tắt SMTP — nhìn thấy ở giao diện là thông báo trong hệ thống + ghi chú “Chưa gửi được mail”. Muốn xác minh mail thật: chạy local docker (MailHog http://localhost:8025) hoặc cấp Gmail App Password để bật SMTP trên Vercel.
