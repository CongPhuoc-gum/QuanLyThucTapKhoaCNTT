# Luồng hoạt động theo Actor & Nghiệp vụ hệ thống OJT

**Hệ thống Quản lý Thực tập tốt nghiệp (OJT) — Khoa Công nghệ thông tin**
Phiên bản chốt 14/12/2026 (sau 4 đợt nâng cấp theo góp ý báo cáo 09/12/2026).
Mọi sơ đồ vẽ bằng Mermaid (xem được trên GitHub/VS Code). Tài liệu này mô tả **đúng hành vi hiện tại của hệ thống đã triển khai**, không phải kế hoạch tương lai.

---

## 1. Nguyên tắc nền tảng

1. **Một con người = một email = một tài khoản.** Vai trò nội bộ doanh nghiệp (HR/Mentor/Cả hai) là *khả năng* gắn trên tài khoản, không phải mỗi vai trò một tài khoản.
2. **Kiêm nhiệm lãnh đạo:** Giảng viên/Giáo vụ/Admin có thể kiêm Trưởng bộ môn / Trưởng khoa / Lãnh đạo khoa bằng *vai trò phụ* — JWT chứa nhiều claim vai trò. Quyền **đọc** mở theo cả vai trò phụ; quyền **ghi** chủ yếu kiểm theo tập vai trò hợp nhất nhưng **phạm vi dữ liệu (DataScope) không đổi** (ví dụ GV kiêm Trưởng bộ môn vẫn chỉ chấm phiên của mình). Một số ít đường cũ (quản lý rubric, xác nhận phiếu, gửi thông báo thủ công, xác minh chứng chỉ) vẫn kiểm theo vai trò chính. Các thao tác ghi then chốt (duyệt, cấp tài khoản, chấm, khóa điểm, phân công) đều vào nhật ký hệ thống kèm vai trò chính + vai trò đang thao tác.
3. **Trả 404 thay vì 403 khi truy cập chéo dữ liệu** của người khác (trừ Admin) — không lộ tồn tại của bản ghi.
4. **Mỗi sinh viên/đợt có tối đa 1 phiên chính** tính điểm. Phiên phụ (làm thêm doanh nghiệp thứ 2) nộp nhật ký/bài như thường nhưng **không vào điểm tổng**; Trưởng bộ môn chuyển phiên phụ lên chính khi phiên chính bị rút/ngừng (có audit).
5. **Mail lỗi không bao giờ làm hỏng nghiệp vụ:** mọi sự kiện gửi mail/thông báo đều bọc try/catch; khi SMTP tắt, hệ thống chỉ ghi log và Giáo vụ gửi lại bằng mật khẩu hiển thị 1 lần.
6. **Mật khẩu cấp lần đầu giống nhau cho mọi tài khoản** (`Abc123456@` cấu hình hệ thống), đăng nhập dùng ngay, **không bắt đổi lần đầu**; quá hạn đổi mật khẩu 7 ngày chỉ cảnh báo, không khóa tài khoản. Sai mật khẩu ≥ 5 lần khóa tạm 15 phút (Redis), ≥ 10 lần khóa tài khoản.

## 2. Sơ đồ tổng quan các Actor

```mermaid
flowchart TD
    subgraph LanhDao["Lãnh đạo & điều phối"]
        TK["Trưởng khoa<br/>(TrungKhoa)"]
        LDK["Lãnh đạo khoa<br/>(LanhDaoKhoa)"]
        TBM["Trưởng bộ môn<br/>(TrungBoMon)"]
    end
    GVU["Giáo vụ<br/>(GiaoVu)"]
    GV["Giảng viên hướng dẫn<br/>(GiangVien)"]
    SV["Sinh viên<br/>(SinhVien)"]
    HR["HR doanh nghiệp<br/>(NhanVienDN · HR)"]
    MN["Mentor doanh nghiệp<br/>(NhanVienDN · Mentor)"]
    AD["Quản trị hệ thống<br/>(Admin)"]

    TBM -->|tạo đợt, duyệt tin, random phân công| HE["Hệ thống OJT"]
    TK -->|xem toàn bộ · thống kê · xuất Excel| HE
    LDK -->|duyệt, khóa công bố điểm, xuất Excel| HE
    GVU -->|nạp SV, tạo DN + cấp tài khoản DN| HE
    GV -->|duyệt nhật ký, chấm sản phẩm, hội đồng| HE
    SV -->|ứng tuyển, nhật ký, bài nộp, đơn, feedback| HE
    HR -->|đăng tin, xét hồ sơ, gán mentor| HE
    MN -->|duyệt nhật ký, chấm quá trình| HE
    AD -->|toàn bộ quyền khẩn cấp + cấu hình| HE
```

## 3. Luồng hoạt động theo từng Actor

### 3.1 Trưởng bộ môn (TrungBoMon) — người điều phối trung tâm

> Ánh xạ chức danh thật (trang đội ngũ Khoa Công nghệ số): ThS. Nguyễn Thị Hà Quyên là **Phó Trưởng Bộ môn CNTT** (`nthquyen@ute.udn.vn`), kiêm nhiệm vai trò Trưởng bộ môn trong hệ thống và thực hiện các chức năng này.

**Trách nhiệm:** sở hữu kỳ thực tập từ lúc mở đợt đến khi chốt điểm cùng Trưởng khoa.

```mermaid
flowchart TD
    A["Tạo đợt: chọn học phần<br/>tự sinh tên + ngày chốt danh sách<br/>ngày kết thúc mặc định +5 tháng"] --> B["Cấu hình trọng số động<br/>nút + thêm đầu điểm<br/>tổng phải = 100%"]
    B --> C["Duyệt / trả bài tuyển dụng"]
    C --> D["Duyệt đề xuất doanh nghiệp<br/>hoặc tờ trình DN ngoài"]
    D --> E["Tới ngày chốt danh sách"]
    E --> F["Màn Phân công: chọn hết SV chưa có việc<br/>Random vào slot còn lại của tin không phỏng vấn<br/>Xem trước → Xác nhận (bắt buộc)"]
    F --> G{"Slot không đủ?"}
    G -->|Có| H["Gửi yêu cầu DN nhận thêm<br/>HR đồng ý + nhập số tăng → mở lại tin"]
    G -->|Không| I["Random GVHD cân bằng theo tải<br/>tôn trọng số SV tối đa"]
    H --> I
    I --> J["Lập hội đồng + gán SV<br/>Tạo lịch mốc chung + biểu mẫu"]
    J --> K["Duyệt đơn đổi chỗ / làm thêm DN của SV"]
    K --> L["Nhập thành phần điểm loại Trưởng bộ môn<br/>(nếu đợt có cấu hình)"]
    L --> M["Ngừng hợp tác DN khi cần<br/>(chặn khi còn SV đang thực tập)"]
```

- Tạo/sửa/đổi trạng thái/xóa đợt; cấu hình trọng số đầu điểm (khóa sửa sau khi đã có điểm đầu tiên).
- Duyệt/trả bài tuyển dụng; duyệt đề xuất doanh nghiệp và tờ trình DN ngoài (cùng Trưởng khoa/Lãnh đạo khoa — ai duyệt trước tính, người duyệt sau nhận thông báo).
- Điều hành chốt danh sách bằng random bắt buộc; gửi yêu cầu doanh nghiệp mở thêm chỉ tiêu; random GVHD.
- Lập hội đồng chấm điểm (tự chọn số GV), gán sinh viên vào hội đồng.
- Tạo mốc chung lịch nộp báo cáo; duyệt đơn của sinh viên; chuyển phiên phụ lên chính khi cần.

### 3.2 Trưởng khoa (TrungKhoa) và Lãnh đạo khoa (LanhDaoKhoa)

```mermaid
flowchart TD
    A["Xem toàn bộ: đợt, bài tuyển, phiên,<br/>nhật ký, tờ trình, điểm, thống kê"] --> B["Duyệt đề xuất DN / tờ trình DN ngoài<br/>(Lãnh đạo khoa)"]
    A --> C["Khóa / mở khóa công bố điểm<br/>(Lãnh đạo khoa + Admin)"]
    C --> D["Xuất Excel tổng hợp nộp Phòng Đào tạo<br/>(cả 3 vai trò lãnh đạo + Giáo vụ)"]
    A --> E["Xem thống kê điểm theo đợt<br/>TB · min/max · phân bố A/B/C/D/F"]
    B --> F["Ngừng hợp tác doanh nghiệp<br/>(Lãnh đạo khoa + Trưởng bộ môn)"]
```

- Phạm vi đọc: toàn bộ hệ thống (trừ Phiếu chấm chi tiết và Bài nộp của từng sinh viên). Cả Trưởng khoa và Lãnh đạo khoa đều xem được danh sách Hội đồng và trang Lịch báo cáo (chỉ đọc; quản trị hội đồng/mốc chung vẫn là Trưởng bộ môn/Admin).
- Ánh xạ chức danh thật: TS. Hoàng Thị Mỹ Lệ là **Phó Trưởng khoa phụ trách** (`htmle@ute.udn.vn`, kiêm nhiệm Lãnh đạo khoa + Trưởng khoa trong hệ thống); ThS. Nguyễn Văn Phát là **Phó Trưởng khoa** (`nvphat@ute.udn.vn`, kiêm nhiệm tương tự); PGS.TS. Võ Trung Hùng là **Phó Hiệu trưởng** trực tiếp chỉ đạo Khoa Công nghệ số (`vthung@ute.udn.vn`, tài khoản demo vai Trưởng khoa).
- Phân biệt quyền ghi: **Lãnh đạo khoa** khóa/mở khóa công bố điểm và ngừng hợp tác; **Trưởng khoa** hiện chỉ ở phạm vi xem + xuất Excel (điểm cần lưu ý khi mô tả trách nhiệm trong báo cáo).

### 3.3 Giáo vụ (GiaoVu) — vận hành, không còn điều phối

```mermaid
flowchart TD
    A["Nạp sinh viên vào đợt<br/>Import Excel đăng ký học phần"] --> B["Hệ thống tự tạo tài khoản SV chưa có<br/>và gửi thông báo cho từng SV"]
    A --> C["Import Excel phiên thực tập<br/>(mẫu quyết định phân công)"]
    D["Đề xuất DN đã được duyệt"] --> E["Tạo hồ sơ doanh nghiệp<br/>vào thẳng Đang hợp tác"]
    E --> F["Cấp tài khoản HR + Mentor<br/>2 mail riêng · mật khẩu hiện 1 lần"]
    F --> G["Đặt lại mật khẩu về mặc định<br/>khi người dùng quên"]
    H["Quản lý danh mục biểu mẫu (link + ghi chú)"] --> I["Đóng bài tuyển dụng sai nội dung<br/>(quyền khẩn cấp, có thông báo DN)"]
```

- Giáo vụ **không** tạo đợt, không duyệt tin/tờ trình/đề xuất, không khóa điểm (đã chuyển cho Trưởng bộ môn/Trưởng khoa từ Đợt 0) — tránh mô tả sai vai trò này trong báo cáo.
- Là người tạo bản ghi doanh nghiệp và cấp tài khoản đăng nhập cho doanh nghiệp đối tác (HR tự thêm nhân viên sau đó).

### 3.4 Giảng viên hướng dẫn (GiangVien)

```mermaid
flowchart TD
    A["Nhận phân công GVHD<br/>(random cân bằng hoặc được chỉ định)"] --> B["Xem phiên của mình"]
    B --> C["Duyệt nhật ký tuần<br/>duyệt thay mentor quá 7 ngày"]
    B --> D["Chấm điểm sản phẩm (rubric 0–10)<br/>Chốt điểm + ghi đè có lý do"]
    B --> E["Tạo lịch nộp riêng<br/>không muộn hơn mốc chung"]
    F["Là thành viên hội đồng"] --> G["Nhập điểm hội đồng 0–10 blind<br/>đủ mọi người mới tính trung bình"]
    D --> H["Sau khi Trưởng khoa khóa điểm:<br/>sinh viên mới thấy điểm"]
```

- Chỉ thấy phiên có `ma_giang_vien` của mình (DataScope). Chấm điểm phiếu của phiên người khác → 404.
- Mỗi người tối đa số sinh viên hướng dẫn cấu hình trên hồ sơ (hệ thống tôn trọng khi random, mặc định trần 15).

### 3.5 Sinh viên (SinhVien)

```mermaid
flowchart TD
    A["Xem đợt + tin tuyển dụng"] --> B{"Tin có yêu cầu phỏng vấn?"}
    B -->|Có| C["Nộp CV đã chọn → chờ xét → mời phỏng vấn → kết quả"]
    B -->|Không| D["Tự nộp CV ứng tuyển"]
    C --> E["Doanh nghiệp tiếp nhận"]
    D --> E
    E --> F["Có phiên thực tập<br/>mentor + GVHD hướng dẫn"]
    F --> G["Nộp nhật ký tuần + bài nộp theo lịch"]
    G --> H["Được chấm: DN (quá trình)<br/>GVHD (sản phẩm) · Hội đồng (nếu có)"]
    H --> I["Xem điểm sau khi đã khóa công bố"]
    F --> J["Feedback doanh nghiệp 1 lần<br/>sau khi hoàn thành phiên"]
    F --> K["Nộp đơn đổi chỗ / làm thêm DN thứ 2<br/>chờ Trưởng bộ môn duyệt"]
    L["Chưa có việc tới ngày chốt"] --> M["Bị random bắt buộc vào slot còn lại<br/>không tự hủy được"]
```

- Được random bắt buộc khi chưa có việc tới ngày chốt — muốn đổi chỗ phải nộp đơn.
- Chỉ thấy điểm khi đợt đã khóa công bố.

### 3.6 HR doanh nghiệp (NhanVienDN · vai trò nội bộ HR)

```mermaid
flowchart TD
    A["Nhận tài khoản từ Giáo vụ<br/>(mail riêng chứa tài khoản + mật khẩu)"] --> B["Đăng bài tuyển dụng<br/>chọn: có phỏng vấn / không phỏng vấn"]
    B --> C["Bài được Trưởng bộ môn duyệt"]
    C --> D["Xét hồ sơ: mời phỏng vấn → kết quả<br/>tiếp nhận / từ chối"]
    D --> E["Gán mentor cho SV được tiếp nhận<br/>(bắt buộc nếu DN đã có mentor)"]
    E --> F["Phản hồi yêu cầu mở thêm chỉ tiêu<br/>đồng ý + nhập số tăng"]
    G["Tự thêm nhân viên DN mình"] --> H["Đóng bài khi đã tuyển đủ chỉ tiêu"]
```

- HR thuần **không** duyệt nhật ký, **không** chấm điểm.

### 3.7 Mentor doanh nghiệp (NhanVienDN · vai trò nội bộ Mentor)

```mermaid
flowchart TD
    A["Được HR gán cho sinh viên/phiên"] --> B["Xem sinh viên được gán"]
    B --> C["Duyệt / không duyệt nhật ký tuần"]
    C --> D["Chấm điểm quá trình (rubric 0–10)<br/>chỉ là đề xuất — GVHD quyết định"]
    B --> E["Không đăng bài, không xét hồ sơ,<br/>không gán mentor, không tự thêm nhân viên"]
```

- Mentor chưa có email chỉ là hồ sơ hướng dẫn (không đăng nhập được) cho tới khi được cấp tài khoản.
- Ai giữ cả hai vai trò dùng một tài khoản `CaHai` làm được cả việc HR lẫn Mentor.

### 3.8 Quản trị hệ thống (Admin)

Có quyền của Trưởng bộ môn/Lãnh đạo khoa/Giáo vụ trong hầu hết thao tác điều phối và vận hành (duyệt tin, tạo đợt, duyệt đề xuất/tờ trình, khóa điểm, cấp tài khoản, cấu hình biểu mẫu), quản lý tài khoản và xem nhật ký hệ thống. Hai ngoại lệ theo thiết kế: Admin không nhập điểm hội đồng thay giảng viên thành viên (blind) và không duyệt nhật ký hộ mentor/GVHD. Mọi thao tác ghi của Admin đều vào nhật ký hệ thống.

---

## 4. Luồng xuyên suốt của một kỳ thực tập (end-to-end)

```mermaid
flowchart TD
    A["1. TBM tạo đợt<br/>học phần + ngày chốt + trọng số động"] --> B["2. Giáo vụ nạp SV<br/>import đăng ký · gửi thông báo"]
    B --> C["3. Doanh nghiệp: đề xuất → duyệt<br/>Giáo vụ tạo DN + cấp tài khoản HR/Mentor"]
    C --> D["4. HR đăng tin<br/>TBM duyệt bài (có/không phỏng vấn)"]
    D --> E["5. SV ứng tuyển tự do<br/>phỏng vấn theo yêu cầu DN"]
    E --> F["6. Ngày chốt: SV chưa có việc<br/>→ random bắt buộc vào slot còn lại<br/>thiếu slot → xin DN mở thêm"]
    F --> G["7. Tạo phiên + gán mentor<br/>Random GVHD + lập hội đồng"]
    G --> H["8. Thực tập: nhật ký tuần,<br/>bài nộp theo lịch mốc"]
    H --> I["9. Chấm điểm: DN quá trình<br/>GVHD sản phẩm · Hội đồng blind 0–10"]
    I --> J["10. GVHD chốt điểm từng SV<br/>Trưởng khoa khóa công bố"]
    J --> K["11. Xuất Excel nộp Phòng Đào tạo<br/>SV xem điểm + feedback DN"]
```

## 5. Nghiệp vụ hệ thống

### 5.1 Doanh nghiệp đối tác (vòng đời)

```mermaid
stateDiagram-v2
    [*] --> DangHopTac: Từ đề xuất đã duyệt (Giáo vụ tạo hồ sơ)
    [*] --> ChoPhepTaoTaiKhoan: Từ tờ trình DN ngoài duyệt / import phiên
    DangHopTac --> NgungHopTac: TBM/Lãnh đạo khoa ngừng hợp tác
    NgungHopTac --> [*]
```

Quy tắc: đề xuất do GV/Giáo vụ/Admin nộp (khối DN + khối HR + khối Mentor, email mentor tùy chọn) → Trưởng bộ môn hoặc Lãnh đạo khoa duyệt (ai trước tính; gửi mail cảm ơn) → Giáo vụ tạo hồ sơ doanh nghiệp — **đã duyệt là hợp tác ngay**, không có trạng thái “chờ hợp tác” — chống trùng theo mã số thuế chuẩn hóa → cấp 2 tài khoản (HR/Mentor, hai mail riêng; cùng email → 1 tài khoản Cả hai; mentor thiếu email → hồ sơ chưa đăng nhập) → ngừng hợp tác bị **chặn khi còn sinh viên đang thực tập**. “Chưa có tài khoản đăng nhập” thể hiện bằng số tài khoản = 0 trên màn Doanh nghiệp, không dùng cột trạng thái chờ.

### 5.2 Bài tuyển dụng và chỉ tiêu (slot)

- Trạng thái: **Chờ duyệt → Đang tuyển → Đã đóng** (hết chỉ tiêu hoặc DN đóng khi đủ); bài bị trả về (TraVe) để doanh nghiệp sửa rồi gửi duyệt lại; bài đã xử lý chuyển **Đã khóa** thì không mở lại được. Giáo vụ/Admin đóng được mọi bài đã duyệt để xử lý spam/nội dung sai (có thông báo DN).
- `so_luong_con_lai` trừ đúng 1 lần mỗi hồ sơ được tiếp nhận, trong transaction; hoàn lại đúng 1 lần khi hồ sơ/phiên bị hủy bỏ vì đổi chỗ đã duyệt.
- Thiếu slot lúc chốt danh sách: Trưởng bộ môn gửi yêu cầu kèm số cần thêm (kể cả tin đã đóng) → HR đồng ý và nhập số tăng → cộng vào tổng và còn lại, mở lại tin; từ chối phải ghi lý do.

### 5.3 Hồ sơ ứng tuyển

Trạng thái: `ChoDuyet → MoiPV → TiepNhan`, hoặc `TuChoi`. Nguồn tiếp nhận ghi trên hồ sơ: nộp thường, được thêm trực tiếp, random chốt danh sách, đơn đổi chỗ, đơn làm thêm.

- **“Đã có việc”** = có phiên chính đang hoạt động **hoặc** hồ sơ `TiepNhan` **hoặc** tờ trình DN ngoài đã duyệt. `ChoDuyet/MoiPV` = đang xử lý.
- Hồ sơ từ random chốt danh sách là **bắt buộc**: sinh viên không tự hủy, doanh nghiệp không tự từ chối/mời phỏng vấn lại được — muốn đổi phải qua đơn do Trưởng bộ môn duyệt.
- Sinh viên hủy hồ sơ thường xong nộp lại được cùng tin (hệ thống khôi phục bản ghi đã hủy).

### 5.4 Phiên thực tập (chính / phụ)

- Mỗi sinh viên/đợt tối đa **1 phiên chính**. Phiên phụ chỉ sinh ra từ đơn “làm thêm doanh nghiệp thứ 2” đã duyệt: nộp nhật ký/bài như thường, điểm hiển thị riêng để tham khảo, **không vào điểm tổng**.
- Phiên chính bị rút/ngừng → Trưởng bộ môn chuyển phiên phụ lên chính (đổi cờ trong một transaction, có audit).
- Bị random bắt buộc vẫn phải đi đủ quy trình: doanh nghiệp gán mentor → tạo phiên → random/chỉ định GVHD.

### 5.5 Nhật ký tuần và bài nộp

- Mentor duyệt/không duyệt nhật ký; quá 7 ngày mentor chưa duyệt thì **giảng viên duyệt thay** (ghi cờ duyệt thay + lý do).
- Bài nộp theo lịch mốc (mốc chung của Trưởng bộ môn hoặc lịch riêng của GVHD không muộn hơn mốc chung); nộp quá hạn bị đánh dấu muộn.
- Bài nộp **không có bước duyệt**: GVHD/mentor chấm hoặc nhận xét trực tiếp; Giáo vụ/Admin chỉ xem; lãnh đạo không xem bài nộp.

### 5.6 Điểm số và xếp loại

Trọng số là **động theo đợt**: lúc tạo đợt, Trưởng bộ môn thêm/bớt đầu điểm bằng nút “+” (tên, người chấm DoanhNghiep/GiangVienHD/HoiDong/TruongBoMon, %), tổng phải = 100%; khóa sửa trọng số sau khi đã có điểm đầu tiên. Mặc định điền sẵn DN 30 / GVHD 70.

- Điểm lõi DN/GVHD lấy từ phiếu rubric của **phiên chính**; các đầu điểm còn lại lưu ở bảng điểm thành phần. Điểm tổng tự động = Σ(trọng số × điểm thành phần)/100, hệ thống tính lại trong cùng transaction mỗi lần ghi điểm. Thiếu bất kỳ thành phần nào có trọng số > 0 → tổng null, xếp loại **I** (chưa đủ điểm).
- **Hội đồng:** Trưởng bộ môn tự chọn số thành viên lúc lập hội đồng (gợi ý 3). Mỗi GV nhập **0–10 độc lập (blind)** — không thấy điểm nhau cho tới khi đủ mọi người; điểm hội đồng = trung bình × 10 về thang 100.
- **Quyết định cuối thuộc giảng viên:** điểm doanh nghiệp chỉ mang tính đề xuất; GVHD chốt điểm từng sinh viên và được ghi đè điểm tổng kèm lý do bắt buộc trước khi khóa.
- **Hạn nộp điểm của đợt:** quá hạn thì chấm/nhập mọi đầu điểm bị chặn (409); riêng việc khóa công bố vẫn làm được sau hạn.
- **Xếp loại chữ (thang 100):** A ≥ 85, B ≥ 70, C ≥ 55, D ≥ 40, F < 40; **W** khi rút/ngừng; **I** khi thiếu đầu điểm. Điểm chỉ hiển thị cho sinh viên khi đã khóa công bố.
- Xuất Excel tổng hợp theo đúng các thành phần động của đợt để nộp Phòng Đào tạo; thống kê điểm (trung bình/min/max/phân bố A–F) chỉ tính trên các bản đã công bố.

### 5.7 Đơn của sinh viên

Hai loại: **Đổi chỗ** (bắt buộc chọn tin đích đang tuyển để trừ chỉ tiêu; duyệt xong phiên chính cũ thành Rút, hoàn slot tin cũ, tạo phiên chính mới) và **Làm thêm doanh nghiệp thứ 2** (duyệt xong tạo phiên phụ). Một sinh viên/đợt chỉ có một đơn đang chờ cho mỗi loại. Trưởng bộ môn hoặc Lãnh đạo khoa duyệt; từ chối bắt buộc lý do.

### 5.8 Tài khoản, bảo mật và nhật ký

- Giáo vụ cấp tài khoản doanh nghiệp theo đề xuất; HR/CaHai tự thêm nhân viên cho doanh nghiệp mình (Mentor thuần không được).
- Đặt lại mật khẩu về mặc định bởi Admin/Giáo vụ; khóa/mở tài khoản; sai mật khẩu bị khóa tạm 15 phút (lưu Redis, tắt Redis thì dự phòng bộ nhớ).
- Các thao tác tạo/sửa/xóa/duyệt/chấm/khóa then chốt đều ghi nhật ký hệ thống (giá trị cũ/mới dạng JSON; các đường điều phối, phân công, chấm điểm và khóa điểm còn ghi kèm vai trò chính + vai trò đang thao tác); không ghi mật khẩu/token/nội dung file.
- Thông báo trong hệ thống phát sinh cho mọi sự kiện chính: mời/kết quả phỏng vấn, bài duyệt/trả, nhật ký duyệt/không duyệt/duyệt thay, nhắc hạn nộp trước 3 ngày, công bố điểm, duyệt đề xuất, random phân công, yêu cầu mở thêm chỉ tiêu.

### 5.9 Các chức năng hỗ trợ khác

- **Quản lý rubric:** Giáo vụ/Admin tạo bộ rubric theo đợt (tiêu chí kèm trọng số, tổng = 100%); doanh nghiệp và giảng viên hướng dẫn chấm theo rubric thang 0–10.
- **CV của sinh viên:** nhiều CV (tải file PDF tối đa 4MB hoặc dựng nội dung trên web, kèm kỹ năng/kinh nghiệm/chứng chỉ); khi ứng tuyển luôn chọn đúng 1 CV qua hộp thoại chọn hồ sơ. Chưa có mẫu CV riêng của doanh nghiệp kèm tin (chờ làm khi có nhu cầu).
- **Nhật ký tuần:** sinh viên tạo/sửa theo tuần; mentor duyệt/không duyệt kèm nhận xét; quá 7 ngày giảng viên duyệt thay (ghi cờ + lý do). **Bài nộp:** nộp file theo lịch mốc (chung/riêng), nộp lại được; giảng viên/mentor chấm 0–10 + nhận xét, không qua bước duyệt.
- **Xác minh chứng chỉ:** Giáo vụ/Admin xác minh chứng chỉ ngoại ngữ trong hồ sơ sinh viên.
- **Thêm sinh viên trực tiếp:** giảng viên/giáo vụ thêm sinh viên vào bài đã duyệt (hồ sơ TiepNhan, còn chỗ thì trừ slot) bỏ qua hạn nộp.
- **Nhập thành phần điểm tùy chỉnh theo loại người chấm:** loại TrưởngBoMon do Trưởng bộ môn/Admin nhập; loại GiangVienHD-thứ-2 do GVHD của phiên; loại DoanhNghiep-thứ-2 do Mentor/Cả hai đúng doanh nghiệp.
- **Import Excel:** tài khoản hàng loạt (tối đa 500 dòng, có cột vai trò phụ kiêm nhiệm, tùy chọn bỏ qua trùng); import phiên theo mẫu quyết định phân công (tự tạo tài khoản SV/DN và hồ sơ mentor chưa đăng nhập khi thiếu); import đăng ký học phần theo đợt (kèm cả trong lúc tạo đợt).
- **Trung tâm thông báo:** chuông thông báo, đánh dấu đã đọc/đã đọc tất cả, lọc chưa đọc. **Việc nền:** job nhắc hạn nộp trước 3 ngày (cấu hình tần suất).
- **Dashboard theo vai trò:** trang Tổng quan hiển thị số liệu theo phạm vi dữ liệu của từng vai trò. **Test Console** `/test`: màn kiểm thử API trực tiếp, mặc định tắt trên production.

## 6. Ma trận quyền theo hành động

| Hành động | Trưởng bộ môn | Trưởng khoa | Lãnh đạo khoa | Giáo vụ | GVHD | Sinh viên | HR | Mentor | Admin |
|---|---|---|---|---|---|---|---|---|---|
| Tạo/sửa đợt, trọng số | ● | | | | | | | | ● |
| Duyệt/trả bài tuyển dụng | ● | | | | | | | | ● |
| Duyệt đề xuất DN / tờ trình | ● | | ● | | | | | | ● |
| Tạo DN + cấp tài khoản DN | | | | ● | | | | | ● |
| Nạp SV / import phiên | | | | ● | | | | | ● |
| Random chốt + random GVHD | ● | | | | | | | | ● |
| Xin DN mở thêm slot | ● | | | | | | | | ● |
| Phản hồi xin thêm slot | | | | | | | ● | | |
| Lập hội đồng + gán SV | ● | | | | | | | | ● |
| Nhập điểm hội đồng (0–10) | | | | | ●¹ | | | | |
| Đăng/sửa/đóng bài tuyển dụng | | | |² | | | ● | | ●² |
| Xét hồ sơ, gán mentor | | | | | | | ● | | |
| Duyệt nhật ký | | | | | ● | | | ● | |
| Chấm quá trình (DN) | | | | | | | | ● | |
| Chấm sản phẩm + chốt điểm SV | | | | | ● | | | | ● |
| Khóa/mở khóa công bố điểm | | | ● | | | | | | ● |
| Xuất Excel điểm | ● | ● | ● | ● | | | | | ● |
| Tạo mốc chung lịch nộp | ● | | | | | | | | ● |
| Tạo lịch riêng nhóm mình | | | | | ● | | | | |
| Duyệt đơn SV | ● | | ● | | | | | | ● |
| Feedback DN | | | | | | ● | | | |
| Ngừng hợp tác DN | ● | | ● | | | | | | ● |
| Xuất CSV điểm | ● | ● | ● | ● | | | | | ● |
| Tạo/sửa/xóa biểu mẫu | | | | ● | | | | | ● |
| Xác minh chứng chỉ SV | | | | ● | | | | | ● |
| Đặt lại mật khẩu / khóa tài khoản / import tài khoản | | | | ● | | | | | ● |
| Thêm nhân viên DN mình | | | | | | | ●⁴ | | |
| Nhập thành phần tùy chỉnh | ●⁵ | | | | ●⁶ | | | ●⁷ | ● |
| Sửa/xóa lịch riêng của mình | | | | | ● | | | | |
| Xem chi tiết điểm hội đồng từng GV | ● | ● | ● | | | | | | ● |
| Xem toàn bộ dashboard/thống kê | ● | ● | ● | ●³ | | | | | ● |

¹ Chỉ khi là thành viên hội đồng của sinh viên đó. ² Giáo vụ/Admin đóng bài khẩn cấp khi sai nội dung (không đăng bài thay DN). ³ Giáo vụ xem để vận hành, kể cả bài nộp (chỉ xem). ⁴ HR hoặc Cả hai của chính doanh nghiệp (Mentor thuần không được). ⁵ Loại thành phần TrưởngBoMon. ⁶ Loại GiangVienHD-thứ-2 của phiên mình phụ trách. ⁷ Loại DoanhNghiep-thứ-2 của đúng doanh nghiệp (Mentor/Cả hai).

## 7. Quy tắc nghiệp vụ đã chốt (khóa quyết định)

1. Doanh nghiệp do Giáo vụ tạo; đã duyệt là hợp tác (vào Đang hợp tác), “chưa có tài khoản” báo bằng số tài khoản = 0.
2. Cấp tài khoản: HR và Mentor là hai người thì hai tài khoản, hai mail riêng; cùng email thì một tài khoản Cả hai.
3. Tuyển dụng thường giữ nguyên (có phỏng vấn hay không theo tin đăng); random chỉ là bước cuối lúc chốt danh sách cho sinh viên chưa có việc vào slot còn lại của tin không phỏng vấn, và là **bắt buộc**.
4. Slot thiếu thì xin doanh nghiệp mở thêm — không ép vượt chỉ tiêu.
5. Trọng số động ngay lúc tạo đợt bằng nút “+”, không chờ đề cương; giảng viên hội đồng nhập thang 0–10.
6. Biểu mẫu có file thật tải lên hệ thống và chia theo mục (Học kỳ doanh nghiệp / Thực tập tốt nghiệp / TTCM + mục tự tạo); mẫu chuẩn được nhân bản thành bản riêng của từng đợt khi tạo đợt (chỉ đúng mục theo loại học phần của đợt). Bộ PL.04–PL.07/BM.05 (HKDN) đã nạp sẵn; mục TTTN/TTCM chờ Khoa cấp mẫu.
7. Một sinh viên một đợt: một học phần, một phiên chính tính điểm; phiên phụ không tính điểm.
8. Vai trò lãnh đạo thuần không xem phiếu chấm chi tiết (cả giao diện lẫn API) và bài nộp; giảng viên kiêm vai trò lãnh đạo vẫn xem phiếu của phiên mình phụ trách như GVHD. Sinh viên chỉ thấy điểm sau khóa công bố.

## 8. Bổ sung 19/12/2026 — luồng mới trên giao diện

1. **Menu trái**: tìm chức năng (ô tìm kiếm + Ctrl+K), badge quyền đang dùng (vai trò chính + vai trò phụ), công tắc ẩn/hiện menu vai trò phụ (**chỉ giao diện** — quyền backend không đổi), nhóm menu thu gọn/mở rộng được.
2. **Tạo đợt (wizard 3 bước)**: chọn học phần → tự điền học kỳ/năm học + ngày hiệu lực QLDT (khóa nhập tay), xem trước tên đợt; bước mốc thời gian (gồm thời gian thực tập tại DN) mặc định theo ngày hiệu lực; bước trọng số động (như cũ) + rà soát trước khi lưu. Backend chặn ngày bắt đầu đợt trước ngày hiệu lực QLDT (422). Import SV tách riêng ở nút “Đăng ký học phần” của từng đợt.
3. **Ngày hiệu lực QLDT**: Giáo vụ import Excel danh mục lớp học phần của QLDT, hoặc đồng bộ trực tiếp có **xem trước khác biệt** rồi mới áp dụng (chỉ khi xác nhận). Đối khớp theo mã QLDT (chỉ_so khớp cả dạng có tiền tố KD).
4. **Biểu mẫu theo mục**: mục HKDN/TTTN/TTCM + mục tự tạo; file thật ≤5 MB tải lên mẫu chuẩn một lần; tạo đợt tự nhân bản đúng mục của học phần đợt (đợt cũ nhân bổ sung bằng nút ở trang Biểu mẫu, không nhân trùng). Tạo lịch báo cáo tự gợi ý biểu mẫu của đợt theo loại lịch; SV tải biểu mẫu ngay tại dòng lịch/bài nộp.
5. **Phân công đợt**: checklist tiến độ chốt đợt (đã có việc → random chốt → gán GVHD → xin thêm slot) tính từ dữ liệu thật, cảnh báo khi thiếu slot mà chưa gửi yêu cầu DN.
6. **Việc cần xử lý** (không có mục Admin): hàng đợi tập trung theo quyền — nhật ký chờ duyệt (duyệt nhanh + duyệt hàng loạt, GV duyệt thay khi mentor quá 7 ngày), bài nộp chưa chấm, đơn SV chờ duyệt, hồ sơ ứng tuyển mới.
7. **Nộp bài theo lịch (SV)**: checklist mốc nộp của đợt ngay đầu trang Bài nộp (hạn, biểu mẫu, đã nộp/chưa nộp, điểm), nộp bằng **file đính kèm thật** (hoặc URL ngoài như cũ); GV/mentor tải file và chấm ngay tại bảng.
8. **Trung tâm chấm điểm**: chọn đợt + phiên → đủ 4 đầu điểm (DN quá trình, GV sản phẩm, Hội đồng, Tổng kết) + tiến độ x/4 + nút đi tới trang chấm tương ứng. Nhập điểm hội đồng có thêm **dạng lưới**: nhập điểm của mình cho nhiều SV rồi lưu tất cả (vẫn blind, lưu từng dòng qua endpoint cũ).
9. **Pipeline tuyển dụng (HR)**: chế độ xem theo cột trạng thái thay bảng; Mentor thuần không còn menu Bài tuyển dụng (chỉ xem hồ sơ/phiên được gán).
10. **Nhắc hạn mở rộng**: lịch nộp nhắc 7 ngày + sát hạn 1 ngày (SV); hạn nộp điểm đợt nhắc 7/1 ngày cho GVHD+mentor; mentor được nhắc khi còn nhật ký chờ quá 3 ngày (gộp theo ngày); digest “việc cần xử lý hôm nay” cho GVHD/mentor tối đa 1 lần/ngày/người và chỉ khi còn việc chờ.
11. **Thống kê doanh nghiệp theo đợt** (trang Doanh nghiệp): bài/hồ sơ/phiên/điểm DN trung bình/số phiếu đã chấm của từng DN trong đợt đã chọn (Giáo vụ/lãnh đạo/trưởng bộ môn).

## 9. Bổ sung 20/12/2026 — triển khai thông báo theo cấp & mail HTML

1. **Triển khai theo đợt** (nút “Triển khai theo đợt” ở trang Thông báo): Trưởng bộ môn gửi cho GVHD của đợt, toàn bộ SV đang thực tập của đợt, Mentor của đợt hoặc nhân viên DN liên kết với đợt; Giảng viên gửi cho **nhóm sinh viên mình hướng dẫn** và **Mentor của các phiên đó** trong đợt đã chọn. Backend kiểm tra phạm vi theo đợt/phiên (GV không gửi chéo được sang nhóm của GV khác); Giáo vụ/Admin giữ luồng gửi theo người/vai trò như cũ.
2. **Người gửi**: thông báo ghi `MaNguoiGui` (null = hệ thống tự động); người nhận thấy “Từ: …” trên web và trong mail. Mail HTML có header trường/khoa, lời chào theo tên, nút “Mở trong hệ thống OJT” trỏ link tuyệt đối đúng đợt/mốc, footer liên hệ; bản text thuần đi kèm.
3. **Theo dõi mail**: pixel mở mail + redirect click có ký HMAC hạn 30 ngày; cột Email trên trang Thông báo hiện Đã gửi → Đã mở mail → Đã bấm link; nút **Gửi lại mail** cho từng thông báo; gửi SMTP tự thử lại 3 lần; job nhắc hạn tự dọn thông báo đã xóa mềm quá 30 ngày.
4. **Link đúng chỗ**: thông báo lịch nộp trỏ `/lich-bao-cao?maDot=…&maLich=…`, hội đồng trỏ `/hoi-dong?maDot=…`, nhắc hạn nộp điểm trỏ `/diem-tong-ket?maDot=…&nhac=…` — các trang đích tự lọc theo đợt từ link. Duyệt hàng loạt chỉ dành cho Mentor duyệt thường; GV duyệt thay xử lý từng nhật ký kèm lý do. Digest của GV chỉ đếm nhật ký đủ điều kiện duyệt thay (≥7 ngày).

## 10. Sơ đồ luồng theo actor (bản vẽ 22/12/2026)

Xem `docs/LUONG_ACTOR_SODO_2026-12-22.md`: luồng tổng theo đợt + sơ đồ riêng cho Giáo vụ, Sinh viên, HR, Mentor, Giảng viên, Trưởng bộ môn và Lãnh đạo (đối chiếu menu production + quyền backend).

## 11. Kế hoạch làm lại các luồng còn dở (21–23/12/2026)

Chi tiết và thứ tự kiểm chứng xem `docs/KEHOACH_NGAY_MAI_2026-12-21.md`: (1) gộp hồ sơ gốc cho CV, (2) phân trang server thật cho hàng đợi/pipeline/trung tâm chấm, (3) hàng đợi gửi mail + thống kê theo dõi theo đợt, (4) nhân bản rubric từ đợt trước, (5) import tài khoản có tiến độ, (6) mẫu lý do duyệt thay nhanh.
