# Kế hoạch xử lý sau báo cáo — 13/12/2026

Nguyên tắc: giữ nguyên stack/schema hiện có (34 bảng), chỉ mở rộng. Mỗi đợt làm xong đều có test + chạy demo được, không làm một mạch dài rồi mới vỡ.

## Phương án sửa theo giai đoạn + phân công (chốt 13/12)

Quy trình mỗi giai đoạn: **Người sửa code → xong thì Người kiểm tra rà diff + chạy test độc lập → đạt mới sang giai đoạn sau**. Không commit khi kiểm tra chưa đạt.

| Giai đoạn | Nội dung chính | Sửa | Kiểm tra |
|---|---|---|---|
| **Đợt 0 — Dọn nền** | Mã HP QLDT/CTĐT + seed; quyền duyệt tin/tạo đợt/duyệt tờ trình/chốt điểm theo ma trận mới; kiêm nhiệm ghi qua `CacVaiTro`; ẩn 2 field form đã chốt bỏ | Subagent implementer | Subagent checker (độc lập, chạy test) |
| **Đợt 1 — DN + cấp tài khoản** | Bảng `de_xuat_doanh_nghiep`; GV tạo DN `DangHopTac` + cấp TK HR/Mentor, 2 mail riêng; HR tự thêm NV; ngừng hợp tác bị chặn khi còn phiên đang chạy; màn DN + cảnh báo DN chưa có TK | Subagent implementer | Subagent checker |
| **Đợt 2 — Đợt + phân công** | Tạo đợt: tên tự sinh, ngày chốt danh sách, nút “+” thêm đầu điểm động; GV nạp SV + mail; random bắt buộc lúc chốt vào tin không PV còn slot + xin DN mở thêm slot; random GVHD cân bằng; `la_phien_chinh` + đơn SV; biểu mẫu link+ghi chú + lịch riêng GVHD | Subagent implementer | Subagent checker |
| **Đợt 3 — Điểm** | `dot_thanh_phan_diem` + `diem_thanh_phan`, bỏ GENERATED (service tính trong transaction, khóa sửa trọng số khi đã có điểm); hội đồng TBM chọn số GV, nhập 0–10 blind, đủ người mới tính trung bình; Trưởng khoa chốt + xuất Excel; feedback DN | Subagent implementer | Subagent checker |

Đã chốt hết (không còn điểm treo): biểu mẫu giai đoạn đầu = link URL + ghi chú; random bắt buộc (SV/DN không tự hủy, đổi chỗ qua đơn); slot thiếu → xin DN mở thêm, DN nhập số tăng; trọng số động ngay lúc tạo đợt; GV hội đồng nhập 0–10.

## TRẠNG THÁI: HOÀN THÀNH 13/12 (cả 4 đợt đã qua nghiệm thu độc lập)

- Đợt 0 (mã HP + quyền + kiêm nhiệm + form): 272 test · Đợt 1 (đề xuất DN + cấp TK): 292 · Đợt 2A (nền đợt/phiên/biểu mẫu/lịch): 303→305 (kèm integration test Postgres thật cho promote) · Đợt 2B (phân công/random/đơn): 319 · Đợt 3A (trọng số động, bỏ GENERATED bảo toàn tuyệt đối): 326 · Đợt 3B (hội đồng + feedback + Excel + thống kê): 338 test cuối, build+lint sạch.
- Schema: 34 → **45 bảng**. Thứ tự áp migration bắt buộc (trước khi deploy backend mới):
  1. `20261213_ma_hoc_phan_qldt.sql`
  2. `20261213_de_xuat_doanh_nghiep.sql`
  3. `20261213_dot_phien_bieumau.sql`
  4. `20261213_phancong_donsv.sql`
  5. `20261213_diem_thanh_phan.sql`
  6. `20261213_hoi_dong_feedback.sql`
- Chưa commit, chưa áp lên Neon/DB demo thật (mới kiểm chứng trên DB tạm Postgres). Còn nợ không chặn: UI thống kê DN theo kỳ đầy đủ, nút Đồng bộ từ QLDT (chờ duyệt), mã CTĐT HKDN khóa 2026 + link biểu mẫu + đề cương trọng số chính thức chờ Khoa.

## Đợt 0 — Dọn nền (nhỏ, an toàn)

1. **Mã học phần**: bảng `hoc_phan` thêm `ma_qldt`, `ma_ctdt`, `khoa_ap_dung`, trọng số mặc định (`trong_so_dn/gvhd/hd_mac_dinh`), `link_ctdt`. Seed: HKDN CNTT 5505333/KD505133, TTTN CNTT 5505327/KD505327 (kỳ hiện tại) + HKDN khóa 2026: 5516103.
2. **Giữ nguyên trọng số hiện tại ở đợt này**: DN/GVHD như cũ (30/70 theo snapshot). Trọng số **động N đầu điểm** làm ở Đợt 2–3 (xem mục dưới) — không đụng cột GENERATED ở Đợt 0 để tránh vỡ điểm demo.
3. **Kiêm nhiệm ghi được**: mở quyền ghi cho vai trò phụ Lãnh đạo (TBM/Trưởng khoa) qua `CacVaiTro`; audit ghi rõ vai trò đang dùng. Quyền GVHD giữ DataScope (chỉ SV của mình).
4. **Duyệt tin tuyển dụng**: chuyển từ Giáo vụ → **Trưởng bộ môn** (+ kiêm nhiệm TBM, Admin giữ quyền khẩn cấp). Giáo vụ chỉ xem.
5. Form tạo đợt/phiên: ẩn trường "ngày công bố điểm", "thời gian thực tập tại DN" (giữ cột DB, không xoá dữ liệu).

## Đợt 1 — Doanh nghiệp + cấp tài khoản (phần mới cốt lõi)

1. Bảng mới `de_xuat_doanh_nghiep`: người đề xuất, thông tin DN + khối HR + khối Mentor, số SV dự kiến, trạng thái, người duyệt + thời điểm duyệt, FK tới `doanh_nghiep` tạo ra khi duyệt.
2. **Duyệt DN**: TBM/Trưởng khoa (kể cả kiêm nhiệm) — ai duyệt trước tính (duyệt lần 2 → 409). Duyệt xong: **gửi mail cảm ơn**, thông báo Giáo vụ. Giáo vụ tạo bản ghi `doanh_nghiep` từ dữ liệu đề xuất (điền sẵn, xác nhận 1 chạm) → DN vào thẳng `DangHopTac` (đã duyệt = hợp tác).
3. **Giáo vụ cấp tài khoản**: màn hình chi tiết đề xuất DN có nút "Tạo tài khoản HR + Mentor" → tạo 2 `nguoi_dung` (mật khẩu mặc định `Abc123456@` như hiện tại) + 2 `nhan_vien_dn`, **gửi 2 mail riêng** chỉ gồm tài khoản/mật khẩu/hướng dẫn đăng nhập. Thiếu mentor → tạo 1 tài khoản `CaHai` + cảnh báo. Trả mật khẩu 1 lần cho Giáo vụ xem để gửi lại bằng tay nếu mail lỗi. DN chưa có tài khoản nào thì dashboard hiện cảnh báo để Giáo vụ cấp.
4. **HR tự thêm nhân viên** sau đó: endpoint cho HR/CaHai của chính DN tạo tài khoản nhân viên DN mới + gửi mail.
5. **Ngừng hợp tác**: TBM/Trưởng khoa dừng hợp tác từ dashboard DN → khóa đăng nhập toàn bộ nhân viên DN + gửi mail thông báo; dữ liệu cũ giữ nguyên.
6. **Màn hình Doanh nghiệp mới** (thay vì rải rác như hiện tại): danh sách DN + tab đề xuất chờ duyệt, thống kê theo kỳ (SV đã nhận, số tin, feedback trung bình, kỳ hoạt động gần nhất) → gợi ý "3 kỳ không hoạt động" cho TBM/Trưởng khoa quyết định dừng hợp tác.

## Đợt 2 — Đợt thực tập, phân công, lịch nộp

1. **Tạo đợt (TBM)**: chọn học phần → tự sinh tên đợt (Học phần + HK + năm học), ngày bắt đầu chọn tay, kết thúc mặc định +5 tháng sửa được, **ngày chốt danh sách chọn ngay lúc tạo**. Trọng số động: điền sẵn DN 30% + GVHD 70%, bấm “+” tự thêm đầu điểm (tên, người chấm DN/GVHD/Hội đồng/TBM, %), tổng = 100% mới lưu; khóa sửa sau điểm đầu tiên. Tạo xong thông báo Giáo vụ.
2. **Giáo vụ nạp SV**: import Excel vào đợt (đã có) → SV chưa có tài khoản thì tạo + **gửi mail thông báo đã đăng ký đợt**.
3. **Màn hình phân công (TBM)**: SV của đợt chia 2 nhóm đã có việc (có phiên chính chưa Rut/Ngung, hoặc hồ sơ `TiepNhan`, hoặc tờ trình DN ngoài đã duyệt) vs chưa có việc (có lọc) — tuyển thường vẫn PV/nộp bình thường. **Tới ngày chốt danh sách**, TBM chọn hết SV chưa có việc → lọc tin DN **không PV còn slot** → **random xem trước** vào slot còn lại (không vượt chỉ tiêu; SV có việc không đụng vào) → xác nhận tạo hồ sơ `TiepNhan` **bắt buộc** (đánh dấu `nguon_tiep_nhan = RandomChotDanhSach`: SV không tự hủy, DN không tự từ chối; đổi chỗ qua đơn). **Slot thiếu** → TBM gửi yêu cầu DN nhận thêm (kể cả tin đã hết slot/đã đóng, thông báo + mail HR); HR đồng ý + nhập số tăng → cộng `so_luong`/`so_luong_con_lai`, mở lại `DangTuyen`; từ chối ghi lý do.
4. **Random GVHD**: chọn tập GV đợt → random cân bằng theo số SV hiện tại của mỗi GV → xem trước → xác nhận mới ghi vào phiên. Thông báo cho GV + SV + DN.
5. **Đơn của SV**: bảng `don_sv` (đổi chỗ / làm thêm DN thứ 2, lý do) — TBM/Trưởng khoa duyệt. Làm thêm DN → tạo **phiên phụ** (`la_phien_chinh = false`), không tính điểm.
6. **Lịch nộp báo cáo + biểu mẫu**: bảng `bieu_mau` (PL.04–PL.07, BM.05) lưu **link URL + ghi chú** ở giai đoạn này (upload file thật để sau); mở rộng `lich_bao_cao` sẵn có (`ma_giang_vien` nullable, `ma_bieu_mau` nullable): TBM tạo mốc chung, GVHD tạo lịch riêng nhóm mình không muộn hơn mốc chung. Thông báo SV/GV.

## Đợt 3 — Điểm hội đồng, chốt điểm, feedback

1. **Hội đồng**: TBM tự chọn số GV thành viên lúc chia (mặc định gợi ý 3) + danh sách SV. Mỗi GV nhập độc lập **0–10** (không thấy điểm nhau, API không lộ cho đến khi đủ người); đủ tất cả thành viên → điểm hội đồng = trung bình ×10 về thang 100 nội bộ. Thiếu người hiện "đang chờ".
2. **Mốc nộp điểm + chốt điểm**: đợt có `han_nop_diem`; quá hạn khóa nhập điểm. Trưởng khoa duyệt chốt → khóa điểm (SV xem được), xuất **Excel tổng hợp nhiều môn** để nộp Phòng Đào tạo. Thống kê điểm số (trung bình, min/max, % thiếu điểm); **A/B/C/D/F tạm chưa làm** như đã chốt.
3. **Feedback DN**: SV đã hoàn thành phiên feedback 1 lần (mức hài lòng + nhận xét); điểm uy tín DN = trung bình feedback, hiện trên dashboard DN cho TBM/Trưởng khoa.
4. **Mẫu CV của DN**: tin tuyển dụng đính kèm mẫu CV riêng (tùy chọn) + cờ yêu cầu; SV xem mẫu khi ứng tuyển, không có mẫu riêng thì dùng CV hệ thống như hiện tại.

## Kiểm thử & hoàn thành (theo AGENTS.md)

- Mỗi đợt: unit test cho quy tắc chính (duyệt DN lần 2 → 409; cấp tài khoản gửi 2 mail tách; trọng số tổng ≠100 → 422; random không vượt chỉ tiêu + không sót SV chưa có việc; hội đồng thiếu 1 GV chưa chốt; quá mốc nộp điểm không nhập được).
- API happy path + lỗi 401/403/404/409/422; audit mọi thao tác duyệt/cấp tài khoản/chấm/chốt.
- Migration áp cả PostgreSQL local (docker) và Neon; cập nhật `database/schema.sql` + đồng bộ.

## Xử lý "vừa HR vừa Mentor" cho chuẩn (một người 2 vai trò)

Nguyên tắc: **1 con người = 1 email = 1 tài khoản**. Vai trò nội bộ là *khả năng* gắn trên tài khoản đó (`vai_tro_noi_bo`: HR / Mentor / CaHai), không phải mỗi vai trò/một tài khoản. Hệ thống hiện tại đã có đúng mô hình này (1 `nhan_vien_dn` ↔ 1 `nguoi_dung`, email unique, `CaHai` làm được cả 2 việc).

Quy tắc cấp tài khoản (Giáo vụ tạo) — **chốt cách 1: 2 người, 2 tài khoản, 2 mail riêng**:
- HR và Mentor là **2 người** (2 email khác nhau) → cấp 2 tài khoản riêng (1 HR + 1 Mentor), gửi mail tài khoản riêng cho từng người tới đúng email của họ. Đây là luồng mặc định/chuẩn.
- HR và Mentor **cùng một người** (cùng email) → hệ thống tự gộp: chỉ cấp **1 tài khoản `CaHai`**, gửi 1 mail; màn hình cảnh báo "Người này giữ cả HR + Mentor". Không tạo 2 tài khoản trùng email (vỡ unique email, login lẫn lộn).
- Mentor **chưa có email** → cấp tài khoản `CaHai` cho HR, đồng thời lưu hồ sơ mentor chưa đăng nhập (tên + SĐT, `ma_nguoi_dung = NULL` như cơ chế import phiên hiện tại); có email sau thì nâng hồ sơ đó lên tài khoản.
- Kiểm tra quyền theo khả năng: `làm HR` = HR hoặc CaHai; `làm Mentor` = Mentor hoặc CaHai (menu frontend đã lọc đúng cách này). Mentor thuần không đăng/sửa bài, không gán mentor, không xét hồ sơ; HR thuần không duyệt nhật ký, không chấm điểm.
- Mentor được gán có thể chính là HR của DN (kể cả tự gán khi `CaHai` tiếp nhận mà không chọn mentor — quy tắc hiện có).
- Đổi vai trò sau này (người đó chỉ còn làm Mentor, DN có HR mới): Giáo vụ/HR sửa `vai_tro_noi_bo` + audit; bài tuyển dụng cũ vẫn giữ `ma_hr_phu_trach` trỏ đúng người đã đăng.
- Một email chỉ thuộc **một** DN (mã nhân viên gắn 1 DN trong JWT); người làm cho 2 DN phải dùng 2 email khác nhau — hệ thống báo lỗi rõ thay vì âm thầm gộp.

Hiển thị: trong danh sách nhân sự của DN, người `CaHai` hiện 2 thẻ kỹ năng **HR + Mentor** cạnh tên (thay vì 1 thẻ "Cả hai") để nhìn là hiểu người này làm được việc gì.

## Đã chốt trước khi code (13/12)

1. Trọng số: **N đầu điểm động ngay lúc tạo đợt** (nút “+” của TBM), không chờ đề cương, không khóa 3 đầu điểm.
2. Random: chỉ ở bước chốt danh sách, **bắt buộc**, vào slot còn lại của tin không PV; SV có việc rồi không đụng vào.
3. Thứ tự: Đợt 0 → 1 → 2 → 3, mỗi đợt sửa xong qua kiểm tra độc lập mới sang đợt sau.
