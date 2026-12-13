# Khái quát chức năng từng actor — sau báo cáo 09/12/2026 (bản chốt ý của bạn 12/12/2026)

Trạng thái: **chưa code**, chỉ chốt nghiệp vụ. Nguồn biểu mẫu: `Downloads/` (PL.04, PL.05, PL.06, PL.07, BM.05, DS Hội đồng HK125) + Quyết định HKDN HK1 2025-2026 kèm danh sách 150 SV.

## Biểu mẫu đã có (tải sẵn, dùng làm mẫu trong hệ thống)

| File | Nội dung | Hệ thống dùng vào đâu |
|---|---|---|
| Phụ lục 04 — Kế hoạch HKDN | Kế hoạch từng tuần, DN xác nhận, GVHD xác nhận | Mẫu nộp đầu đợt thực tập |
| Phụ lục 05 — Nhật ký công việc HKDN | Nhật ký theo ngày/tuần, kế hoạch tuần, kết quả | Đối chiếu tính năng nhật ký hiện tại |
| Phụ lục 06 — Báo cáo HKDN | Bìa báo cáo, trang nhận xét GVHD, trang nhận xét DN | Mẫu báo cáo cuối kỳ |
| Phụ lục 07 — Phiếu nhận xét DN | 5 tiêu chí: chuyên cần 1.5 + thái độ 1.5 + tiếp cận vấn đề 2 + giải quyết vấn đề 2 + kết quả 3 = **/10** | **Rubric mặc định cho điểm DN** khi tạo đợt |
| BM.05-QT.12-ĐT — Giấy giới thiệu | 2 biến thể: 1 SV / danh sách SV; ký bởi Trưởng phòng Đào tạo | Hệ thống chỉ xuất **bản dự thảo** (số/ký do PĐT), không tự ký |
| DS Hội đồng HK125 | Danh sách SV báo cáo theo Hội đồng (phòng), kèm DN + GVHD | Mẫu chia hội đồng hiện tại của khoa |

Quyết định HKDN HK1 2025-2026 (annex 150 SV): cột STT / Họ tên / MSSV / Đơn vị thực tập / Địa chỉ / Thời gian thực tập (13/10/2025–12/01/2026) / GVHD. **Chưa có** mentor + email mentor + SĐT trong annex → các cột này phải bổ sung từ DN/GV khi lập phiên, không lấy từ quyết định được.

Trang QLDT công khai (qldt.ute.udn.vn): chỉ có **CTĐT theo khóa đào tạo (PDF 2017–2026)** và thông báo; **không có API**, không hiện mã học phần từng kỳ ở trang công khai. → Hệ thống tự quản danh mục học phần (mã môn + tên + tín chỉ + link CTĐT); môn mới nhập mã mới, môn cũ chọn lại. Danh sách SV vẫn import Excel từ QLDT như hiện tại.

---

## 1. Trưởng khoa (LanhDaoKhoa)

- **Duyệt đề xuất DN** của GV/TBM (đề xuất gồm: tên DN, email, SĐT, người đại diện, số SV dự kiến). Trùng DN đang hợp tác → cảnh báo trùng.
- Duyệt xong → **gửi mail cảm ơn + thông tin tài khoản cho DN** (xem quyết định ở mục “Câu hỏi mở” bên dưới).
- **Khóa / mở tài khoản DN**: theo dõi DN các kỳ gần đây nhận nhiều/ít SV; DN 3 kỳ liên tiếp không hoạt động → hệ thống **gợi ý khóa**, trưởng khoa quyết định (không tự khóa).
- **Mail hàng loạt**: mẫu thư cảm ơn, mời họp/hội thảo DN; gửi cho DN trong hệ thống hoặc email ngoài.
- Thống kê DN nhận nhiều/ít SV theo kỳ.
- **Chốt điểm**: đặt mốc thời gian nộp điểm; GVHD nhập điểm trên web → trưởng khoa duyệt 1 lần để chốt.
- **Duyệt đơn của SV**: đổi chỗ thực tập, xin làm thêm DN thứ 2.
- Cùng TBM quản lý DN, hội thảo.

## 2. Trưởng bộ môn (TrungBoMon) — actor vận hành chính

- **Tạo đợt thực tập**: chọn học phần (danh mục, có mã môn) → hệ thống tự điền tên đợt từ *học phần + học kỳ + năm học*; ngày bắt đầu chọn tay, **ngày kết thúc mặc định = bắt đầu +5 tháng** (sửa được); nhập **trọng số điểm** tại đây (DN %, GV %, tùy môn thêm đầu điểm bằng nút “+”, tổng phải = 100%).
- Tạo đợt xong → **thông báo giáo vụ** để nạp danh sách SV.
- **Duyệt đề xuất DN** của GV (như trưởng khoa). DN do trưởng khoa/TBM tự đề xuất → duyệt luôn, vẫn thông báo cho GV liên quan.
- **Duyệt tin tuyển dụng** (thay giáo vụ).
- **Phân công**: xem SV của kỳ đã có việc ở đâu / chưa có việc (có lọc); SV làm DN ngoài (tờ trình duyệt) tính là đã có việc + có mentor/nơi làm. SV chưa có việc → lọc tin DN **không yêu cầu PV/CV/kinh nghiệm, nhận số lượng lớn** (hiển thị chỉ tiêu tối đa) → chọn DN → **random SV vào DN** còn chỉ tiêu.
- **Tạo phiên thực tập**: xuất/chọn danh sách SV theo DN như mẫu quyết định → chọn tập GVHD → **random GVHD** (cân tải số SV/GV).
- **Tạo đợt nộp báo cáo**: chọn môn + ngày nộp + biểu mẫu (PL.04–PL.07, BM.05) → thông báo GVHD; GVHD triển khai với SV được giao, tổng hợp nộp lên.
- Duyệt cùng trưởng khoa: đơn xin làm 2 DN / đổi chỗ của SV, tờ trình DN ngoài.
- Panel trái: Phụ lục – Biểu mẫu (upload kèm ghi chú).

## 3. Giảng viên / GVHD (GiangVien)

- **Đề xuất doanh nghiệp**: thông tin DN + số SV tuyển dự kiến + email + SĐT + người đại diện → gửi TBM/trưởng khoa duyệt; thấy trạng thái đề xuất của mình.
- Nhận thông báo khi tạo đợt (về đề xuất DN của mình) và khi được phân công.
- Nhận phân công: danh sách **SV mình hướng dẫn + DN của từng SV**.
- **Gửi thông báo riêng** cho SV/DN được phân công.
- Duyệt **nhật ký/báo cáo của SV hàng loạt** trước hội đồng; **tổng hợp báo cáo** của nhóm mình nộp lên theo lịch TBM.
- Thấy thông tin **3 bên**: SV – DN – GVHD (kênh liên lạc chung của phiên).
- Chấm điểm phần GVHD theo trọng số của đợt; là **thành viên hội đồng** khi đến đợt báo cáo.

## 4. Sinh viên (SinhVien)

- Xem **học phần đã học** có liên quan đến thực tập.
- Tin tuyển dụng: SV **trong đợt** thấy tin đúng đợt/thời gian lên trước, tin khác ở dưới; SV đã học xong vẫn nhận/xem tin (mục việc làm chung).
- Ứng tuyển như hiện tại (chọn 1 CV). Muốn làm chỗ khác/đổi chỗ/làm thêm DN thứ 2 → **làm đơn xin phép** (TBM/trưởng khoa duyệt); làm 2 nơi chỉ khi thời gian không trùng và được duyệt.
- Nhận thông báo + mail: có đợt mới, được thêm vào DN (khi random), được phân **GVHD nào + thông tin DN**.
- Nộp báo cáo theo lịch TBM và lịch riêng của GVHD/mentor; nhận biểu mẫu.
- **Feedback DN sau đợt** (DN được đánh giá cao → tăng uy tín hiển thị).
- CV/kỹ năng: **SV tự điền** kỹ năng/kinh nghiệm (mở rộng danh mục gợi ý, cho tự thêm); hệ thống **không tự đọc PDF** để suy ra kỹ năng.

## 5. Giáo vụ (GiaoVu) — thu hẹp còn vận hành

- **Nạp danh sách SV từ QLDT** (Excel) vào đợt TBM đã tạo: SV đã có tài khoản thì thôi, chưa có → tạo tài khoản + **gửi mail thông báo đã đăng ký đợt**.
- **Cấp lại mật khẩu** khi SV quên; khóa/mở tài khoản SV khi cần.
- Không còn duyệt tin tuyển dụng / DN (chuyển TBM + trưởng khoa); không công bố điểm.
- Đề xuất thêm phù hợp: quản lý **danh mục học phần + link CTĐT** (dữ liệu nền cho TBM tạo đợt), theo dõi SV chưa kích hoạt tài khoản, xuất danh sách/phụ lục theo đợt.

## 6. Doanh nghiệp (NhanVienDN: HR + Mentor)

- Đăng tin tuyển dụng; **TBM duyệt**; khai báo **số SV tối đa** của tin/phiên.
- Được duyệt hợp tác → mail cảm ơn + tài khoản (quyết định ở dưới).
- Nhận thông báo khi SV được phân/random vào; thấy danh sách SV + GVHD của DN mình.
- **Chấm điểm quá trình** theo Phụ lục 07 (5 tiêu chí DN), là đầu điểm DN trong trọng số của đợt.
- Tin đăng có thể **đính kèm mẫu CV riêng**; không có mẫu riêng thì dùng CV hệ thống của SV như hiện tại.
- Nhận mail mời hội thảo, thư cảm ơn.
- HR thêm mentor cho DN mình (mentor có tài khoản riêng khi DN cung cấp danh sách).

## 7. Hội đồng (không phải tài khoản mới)

- Đến đợt báo cáo: **TBM chia hội đồng** (VD 2 hội đồng × 3 GV), phân SV vào từng hội đồng theo GVHD báo cáo như mẫu DS Hội đồng HK125 → GV nhập điểm hội đồng.
- Thành viên hội đồng vẫn là tài khoản **Giảng viên** hiện có, chỉ thêm vai trò “thành viên Hội đồng X” trong đợt đó (không tạo role đăng nhập mới).
- Điểm tổng cuối = các đầu điểm của đợt (DN + GVHD + Hội đồng + … theo trọng số TBM nhập lúc tạo đợt).

## 8. Hệ thống / Admin

- Danh mục học phần (mã môn, tên, tín chỉ, loại, link CTĐT QLDT).
- Mẫu biểu mẫu PL.04–PL.07, BM.05 theo đợt/môn.
- Mail hàng loạt + thông báo theo sự kiện.
- Dashboard: tổng DN, tổng đợt, SV/môn, DN nhận nhiều/không nhận, phân bố điểm A–F (%) khi chốt.
- Audit mọi thao tác duyệt/chấm/khóa.

---

## Quyết định cho 2 câu hỏi bạn đang lưỡng lự

### A. Gửi tài khoản DN thế nào sau khi duyệt?
**Khuyến nghị: cấp 1 tài khoản HR đại diện trước + DN tự bổ sung mentor.**
- Lý do: lúc đề xuất, hệ thống chỉ có email người đại diện, **chưa biết mentor là ai**. Gửi sẵn 2 tài khoản (HR + Mentor) trong 1 mail → lộ mật khẩu, khó thu hồi, sai người.
- Cách làm: mail duyệt hợp tác chứa (1) thư cảm ơn, (2) link kích hoạt/đặt lại mật khẩu cho tài khoản HR của người đại diện (thay vì mật khẩu chữ trong mail), (3) hướng dẫn HR vào hệ thống thêm nhân viên Mentor của DN (khoa cấp tài khoản cho từng mentor khi DN gửi danh sách, hoặc HR tự mời).
- Nếu DN nhỏ, chưa tách HR/Mentor → cấp tài khoản `CaHai` cho người đại diện (đúng mô hình hiện tại), sau này tách khi có danh sách.
- Không dùng “đợi DN rep mail xin tài khoản” làm luồng chính (chậm, dễ sót); rep mail chỉ là cách DN gửi danh sách mentor bổ sung.

### B. Trưởng khoa “up điểm” / duyệt điểm ra sao?
**Khuyến nghị: nhập điểm trên web là nguồn chính; Excel chỉ là đầu ra tổng hợp.**
- TBM/trưởng khoa đặt **mốc nộp điểm**; GVHD + DN + Hội đồng nhập điểm trên web theo trọng số của đợt.
- Hết mốc → hệ thống **khóa nhập điểm**, trưởng khoa mở màn hình duyệt chốt: xem theo môn/đợt/hội đồng — số lượng + % mức điểm (A/B/C/D/F theo quy chế trường), điểm trung bình, danh sách thiếu điểm/bất thường.
- Trưởng khoa **duyệt = chốt + khóa điểm** (không sửa từng dòng; cần sửa thì ghi đè có lý do + audit).
- Hệ thống **xuất Excel tổng hợp 1 file** (gộp các môn, lọc được) để nộp Phòng Đào tạo — đây là sản phẩm cuối, không phải cách nhập.
- Nếu hội đồng chấm trên giấy: thư ký hội đồng nhập hộ điểm hội đồng từ biên bản (vẫn trên web, có ghi người nhập), không upload Excel rời để tránh lệch MSSV.

---

## Chỗ mình thấy chưa hợp lý / cần chốt thêm

1. **Hai cấp cùng duyệt DN (TBM + trưởng khoa)** dễ tắc và trùng quyền. Nên: **1 trong 2 duyệt là đủ** (ai duyệt trước tính), người còn lại nhận thông báo + có quyền khóa DN. Trưởng khoa/TBM tự đề xuất thì người đó duyệt luôn.
2. **Tự động khóa DN sau 3 kỳ** không nên tự khóa: DN có thể không đăng tin nhưng vẫn nhận SV qua phân công. Hệ thống chỉ **cảnh báo** “3 kỳ không hoạt động”, trưởng khoa quyết định khóa tài khoản đăng nhập (dữ liệu cũ không xóa).
3. **Random** phải cân bằng, không thuần ngẫu nhiên: SV→DN chỉ trong SV chưa có việc × DN còn chỉ tiêu × đúng đợt; GVHD random phải cân số SV/GV; chia hội đồng cân số SV/phòng. Random xong phải **xem trước → xác nhận mới gửi thông báo**, cho hủy làm lại trước khi thông báo.
4. **Làm 2 DN trong 1 học phần**: cần chốt DN nào tính điểm quá trình. Đề xuất: chỉ **1 phiên chính** tính điểm học phần; DN thứ 2 là phiên phụ (nhận xét/feedback, không tính đầu điểm) — nếu không sẽ vỡ trọng số.
5. **+5 tháng** là khung của đợt; phiên thực tế trong quyết định mẫu chỉ ~3 tháng (13/10/2025–12/01/2026). Bỏ nhập tay “thời gian thực tập tại DN” ở form phiên được, nhưng hệ thống vẫn phải giữ **ngày bắt đầu/kết thúc thực tế của phiên** (lấy từ đợt/DN khai báo) để kiểm tra trùng thời gian khi SV xin làm 2 nơi. Các mốc nộp báo cáo/nộp điểm là ngày riêng, đừng gộp vào ngày kết thúc đợt.
6. **Mã học phần**: QLDT công khai không có API/mã từng kỳ → không tự động lấy từ web trường được. Cần bạn/khoa cung cấp **mã môn chính xác** của HKDN, TTTN và môn mới (Kiểm thử phần mềm?) từ CTĐT khóa hiện hành; mình không đoán mã.
7. **Giấy giới thiệu BM.05** do Trưởng phòng Đào tạo ký → hệ thống chỉ xuất dự thảo để in/ký, không đóng dấu điện tử thay.
8. **SV đã học xong nhận tin**: tách 2 kênh — tin đúng đợt (SV trong đợt) và tin việc làm chung (cựu SV); mail chỉ gửi tin **đã duyệt + còn hạn** để tránh spam.
9. **Feedback DN**: chỉ SV **đã hoàn thành phiên** được feedback 1 lần; hiển thị cho trưởng khoa/TBM và điểm uy tín tổng hợp cho DN, không bêu tên SV.
10. **Lịch nộp**: TBM đặt mốc chung; GVHD đặt lịch riêng cho nhóm mình **không muộn hơn mốc chung**. GVHD tổng hợp = xuất ZIP/gói file theo nhóm GVHD.

## Chốt bổ sung 13/12/2026

1. **Duyệt DN**: TBM và trưởng khoa cùng duyệt được — **ai duyệt trước thì tính**, người kia nhận thông báo. DN do TBM/trưởng khoa tự đề xuất → duyệt luôn.
2. **Ngừng hợp tác DN** (không phải khóa đăng nhập): DN không nhận SV, không đăng bài nhiều kỳ, hoặc feedback xấu → TBM/trưởng khoa xem **dashboard** (SV đã nhận theo kỳ, số tin đăng, điểm feedback) → quyết định **dừng hợp tác + gửi mail** cho DN. Dữ liệu cũ giữ nguyên.
3. **Random**: duyệt phương án random có cân bằng (SV→DN theo chỉ tiêu, GVHD cân số SV).
4. **Ý 5 (thời gian)**: hiểu lại như sau — form tạo phiên **bỏ ô nhập tay** "thời gian thực tập tại doanh nghiệp"; hệ thống tự lấy khung đợt (bắt đầu +5 tháng). Nhưng dữ liệu ngày thực tế của từng phiên vẫn phải lưu (lấy từ đợt/DN khai) vì Giấy giới thiệu/QĐ cần ngày thật và để kiểm tra trùng thời gian khi SV xin làm DN thứ 2.
5. **Kiêm nhiệm 1 tài khoản nhiều vai trò** (VD cô Quyên vừa là Giảng viên vừa là Trưởng bộ môn, như cột "Vai trò phụ" trong Excel import):
   - Hệ thống **đã có sẵn** cơ chế: cột `vai_tro_phu`, JWT chứa nhiều role, menu mở theo vai trò phụ.
   - Cần chỉnh: quyền **ghi** của vai trò phụ (Trưởng khoa/Trưởng bộ môn/Trung Bộ môn) được dùng thật (tạo đợt, duyệt DN...) trong phạm vi kiêm nhiệm; quyền GVHD (chỉ chấm/hướng dẫn SV của mình) giữ nguyên DataScope; audit ghi rõ vai trò đang dùng.
   - Gán kiêm nhiệm qua: import Excel (cột Vai trò phụ), sửa tài khoản màn hình Tài khoản, trường chức vụ thực tế (VD Phó Trưởng Bộ môn).

### Tính điểm tra từ web trường (qldt.ute.udn.vn) — 13/12/2026

Đã vào QLDT kiểm tra: mục Quy chế – Văn bản có **Quy chế đào tạo từ khóa 2021 trở về sau** (18 trang) và CTĐT đại học theo khóa (PDF scan).

- **Điều 9.5 Quy chế**: *"Đối với các học phần thực tập, đồ án: điểm thành phần để tính điểm tổng kết học phần do Bộ môn quản lý học phần quy định hoặc thực hiện theo các quy định hiện hành của Trường."* → **trọng số HKDN/TTTN không đăng trên web**, bộ môn quy định trong **đề cương chi tiết học phần**. Không tự lấy trọng số từ QLDT được; cần Khoa/Bộ môn cấp đề cương chi tiết 2 môn.
- Điều 9.1: mỗi học phần đánh giá qua **≥3 điểm thành phần** (HP <2 TC thì ≥2).
- Điều 9.2 + Điều 12.2: điểm tổng = tổng (điểm thành phần × trọng số), làm tròn 1 chữ số thập phân, quy thành điểm chữ theo **Thông tư 08/2021/TT-BGDĐT**; quy đổi thang 4: A=4, B=3, C=2, D=1, F=0. (Thang chữ TT08 thường dùng: A 8.5–10, B 7.0–8.4, C 5.5–6.9, D 4.0–5.4, F <4.0 — cần PĐT xác nhận trước khi hard-code.)
- **CTĐT CNTT khóa 2025** (file trên QLDT): HK7 **KD505133 Học kỳ doanh nghiệp CNTT (3 TC)**; HK9 **KD505327 Thực tập Tốt nghiệp CNTT (3 TC)**, KD505323 Đồ án Tốt nghiệp CNTT (12 TC). "Kiểm thử phần mềm" trong CTĐT là KD505322 Đồ án Kiểm thử phần mềm (HK6, 2 TC) — là đồ án môn học, không phải đợt thực tập.
- Kết luận áp dụng tự động: seed **danh mục học phần** (mã + tên + tín chỉ) từ CTĐT → TBM chọn môn khi tạo đợt thì tự hiện mã + số TC + **trọng số mặc định của học phần** (cấu hình 1 lần trong danh mục), đợt nào cũng tự điền, vẫn sửa được lúc tạo. Trọng số mặc định chờ đề cương chi tiết của bộ môn; tạm thời giữ mặc định hiện tại của hệ thống (DN 30% / GV 70%) làm mẫu điền sẵn.

### Mã học phần CNTT — đối chiếu QLDT (13/12/2026)

Trang công khai "Danh mục lớp học phần" của QLDT hiện cả **mã số QLDT (7 chữ số)** lẫn tên lớp. Đối chiếu với CTĐT CNTT khóa 2025:

| Mã QLDT (số) | Mã CTĐT | Tên học phần | Tín chỉ |
|---|---|---|---|
| 5505333 | KD505133 | Học kỳ doanh nghiệp CNTT | 3 |
| 5505327 | KD505327 | Thực tập Tốt nghiệp CNTT | 3 |
| 5505323 | KD505323 | Đồ án Tốt nghiệp CNTT | 12 (không phải đợt thực tập, không seed vào danh mục đợt) |

**Đề xuất lưu cả 2 mã** trong bảng `hoc_phan` (thêm cột `ma_qldt`, `ma_ctdt`; khóa chính UUID giữ nguyên cho hệ thống):
- Hiển thị chính: mã QLDT số (dùng trong đề cương chi tiết, vd bản XC dùng 5506154) → dễ đối khớp khi import danh sách từ QLDT.
- Mã CTĐT hiển thị kèm trong ngoặc/dòng phụ để tra CTĐT theo khóa.
- Dropdown tạo đợt hiện: `5505333 · KD505133 — Học kỳ doanh nghiệp CNTT (3 TC)`.

**Đề cương chi tiết của Khoa Công nghệ số**: không đăng công khai trên QLDT (chỉ có CTĐT tóm tắt, PLO và danh mục lớp). Mẫu của Khoa Kỹ thuật Xây dựng (HKDN XC, mã 5506154) cho thấy cấu trúc chuẩn gồm: kế hoạch đánh giá 3 thành phần **Doanh nghiệp 30% / GVHD 40% / Hội đồng bảo vệ 30%**, rubric DN/GVHD/Hội đồng theo CLO, thang mức F/D/C/B/A. Đây chỉ là **tham khảo cấu trúc** — trọng số của CNTT phải lấy từ đề cương chính thức của khoa (theo Điều 9.5 Quy chế, bộ môn quy định), không copy trọng số của khoa khác. Điểm DN của CNTT đã có mẫu riêng là Phụ lục 07.

### Chốt 13/12/2026 (đợt 3) — cấp tài khoản DN

**Cấp 2 tài khoản khi duyệt hợp tác: 1 HR + 1 Mentor.**
- Form đề xuất DN có 2 khối: *Người liên hệ/HR* (bắt buộc: họ tên + email + SĐT) và *Mentor hướng dẫn* (họ tên + email + SĐT; có thể bổ sung sau).
- Duyệt xong hệ thống tạo DN + 2 tài khoản: HR (`vai_tro_noi_bo = HR`) và Mentor (`Mentor`), **gửi mail riêng từng người tới email của chính người đó** (không gửi chung 1 mail chứa 2 mật khẩu).
- Thiếu thông tin mentor lúc duyệt → cấp 1 tài khoản `CaHai` cho người đại diện + cảnh báo "chưa có mentor"; bổ sung mentor sau (HR tự thêm hoặc gửi danh sách cho khoa) thì cấp tiếp tài khoản Mentor.
- Cùng 1 người kiêm HR + Mentor (cùng email) → chỉ cấp 1 tài khoản `CaHai`, không tạo trùng (email unique).
- Mentor chỉ có tên + SĐT (chưa có email) → lưu hồ sơ `nhan_vien_dn` như hiện tại (không đăng nhập được), có email là cấp tài khoản ngay.
- Sau tài khoản đầu, **HR tự thêm nhân viên DN** (HR/Mentor khác) trong hệ thống; khoa chỉ cấp 2 tài khoản đầu lúc duyệt.

### Chốt 13/12/2026 (đợt 4) — Giáo vụ cấp tài khoản DN

Thay tự động cấp lúc duyệt bằng **Giáo vụ tạo + gửi mail tài khoản** (tách 2 mail):
- **Mail cảm ơn**: hệ thống gửi **ngay khi TBM/Trưởng khoa duyệt** DN (nằm ở bước duyệt, mẫu thư cố định của khoa) — Giáo vụ không đụng vào mail này.
- **Mail tài khoản/mật khẩu**: Giáo vụ chỉ tạo tài khoản và gửi đúng thông tin đăng nhập (tài khoản + mật khẩu + hướng dẫn đăng nhập) cho từng người; không kèm nội dung cảm ơn.
- Luồng: GV/TBM/Trưởng khoa đề xuất DN → TBM/Trưởng khoa **duyệt** (hệ thống gửi mail cảm ơn + thông báo Giáo vụ) → **Giáo vụ tạo tài khoản HR + Mentor** (lấy thông tin từ đề xuất, bổ sung nếu thiếu bằng cách liên hệ DN) → bấm **"Gửi tài khoản"** → hệ thống gửi mail tài khoản riêng từng người và ghi trạng thái đã gửi.
- Trạng thái DN: `ChoDuyet` → `DaDuyet_ChoCapTaiKhoan` → `DangHopTac` (đã cấp tài khoản). DN đã duyệt mà quá hạn chưa cấp tài khoản thì hiện cảnh báo trên dashboard cho Giáo vụ/TBM.
- Giáo vụ cũng là người **cấp lại mật khẩu** cho DN khi quên (như đã làm cho SV), gửi lại mail.
- Ưu điểm so với tự động hoàn toàn: Giáo vụ kiểm chứng đúng email người nhận trước khi gửi, bổ sung được mentor còn thiếu, không tạo tài khoản rác khi đề xuất chưa đủ thông tin. Đánh đổi: chậm thêm 1 bước xử lý của giáo vụ.

### Chốt 13/12/2026 (đợt 2)

- **Mentor**: HR tự thêm (khoa cấp tài khoản HR đầu tiên cho DN; HR thêm nhân viên Mentor trong DN, có thể kèm danh sách để khoa cấp).
- **Duyệt DN**: 1 người duyệt là đủ — Trưởng bộ môn hoặc Trưởng khoa duyệt trước thì tính, người kia nhận thông báo.
- **SV làm 2 DN**: chỉ **1 DN chính** tính điểm học phần (1 phiên chính); DN thứ 2 là phiên phụ, không tính đầu điểm DN.
- **Mức điểm chữ A/B/C/D/F**: **tạm chưa làm** (không thống kê % A–F, không quy đổi chữ ở giai đoạn này). Vẫn chấm thang 0–10, điểm tổng làm tròn 1 chữ số thập phân theo Quy chế Điều 9.2.
- **Điểm hội đồng**: hội đồng gồm **3 GV**; **từng GV nhập điểm riêng** cho từng SV trong hội đồng của mình (độc lập, không thấy điểm của nhau tới khi đủ 3 người); **điểm hội đồng = trung bình cộng 3 điểm**, làm tròn 1 chữ số thập phân. Thiếu 1 người nhập thì hiện "đang chờ", chưa chốt. Thành viên hội đồng dùng tài khoản Giảng viên hiện có; TBM chia hội đồng/phòng + danh sách SV.

### Mã học phần mới nhất (CTĐT khóa 2026 trên QLDT)

CTĐT CNTT khóa 2026 (mới nhất trên QLDT, 53 trang scan):
- **Học kỳ doanh nghiệp CNTT: mã 5516103, 3 TC, HK8** (mã mới, thay KD505133 của CTĐT 2025).
- **Đồ án Tốt nghiệp CNTT: KD505323, 12 TC, HK9**.
- **Không còn học phần "Thực tập Tốt nghiệp CNTT" riêng** trong CTĐT 2026 (chỉ còn HKDN + ĐATN).
- TTCM Công nghệ mới: KD505328, 2 TC, HK8.

Đối chiếu danh mục lớp học phần kỳ hiện tại trên QLDT (HK226), CNTT vẫn đang mở:
- Học kỳ doanh nghiệp CNTT: **5505333** (3 TC, Bộ môn CNTT).
- Thực tập Tốt nghiệp CNTT: **5505327** (3 TC, Bộ môn CNTT).
- Đồ án Kiểm thử phần mềm: 5505322 (2 TC).

→ Mã thay đổi theo **khóa đào tạo/CTĐT áp dụng**. Thiết kế danh mục học phần: lưu `khoa_ap_dung` (khóa tuyển sinh) + `ma_qldt` + `ma_ctdt`; đợt thuộc khóa nào dùng mã của CTĐT khóa đó. Đợt demo/kỳ hiện tại dùng 5505333 + 5505327; đăng ký thêm 5516103 cho khóa 2026 khi tới kỳ.

## Cần bạn chốt

1. Đồng ý phương án tài khoản DN (mục A) không? Mentor do HR tự thêm hay khoa cấp sau khi DN gửi danh sách?
2. Đồng ý “1 người duyệt DN là đủ” (mục Chênh 1) hay bắt buộc TBM duyệt → trưởng khoa duyệt lại?
3. Làm 2 DN: DN phụ có tính điểm không (Chênh 4)?
4. Mức điểm A/B/C/D/F theo quy chế nào để dashboard % (cấu hình được, cần ngưỡng)?
5. Mã học phần chính xác của HKDN / TTTN / môn mới — lấy từ CTĐT khóa nào?
6. Hội đồng: điểm hội đồng do **thư ký nhập** hay cả 3 GV cùng nhập?
