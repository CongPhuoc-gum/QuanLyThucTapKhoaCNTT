# Sơ đồ luồng hoạt động theo actor — hệ thống OJT (22/12/2026)

> Nguồn đối chiếu: menu thực tế trên production (đăng nhập từng tài khoản) + quyền backend.
> Ký hiệu: `▸` bước chính · `[G]` Giáo vụ thực hiện · `[TBM]` Trưởng bộ môn · `[GV]` Giảng viên · `[DN]` Doanh nghiệp · `[SV]` Sinh viên.

## 1. Luồng tổng theo đợt (mũi tên chính)

```mermaid
flowchart LR
    A[Tạo đợt<br/>wizard + ngày hiệu lực QLDT] --> B[Import SV đăng ký<br/>theo học phần]
    B --> C[DN đăng bài<br/>tuyển dụng dùng chung]
    C --> D[Giáo vụ duyệt bài]
    D --> E[SV ứng tuyển<br/>chọn 1 CV]
    E --> F[DN xét hồ sơ<br/>HR mời PV / gán Mentor]
    F --> G[Phân công đợt<br/>random chốt + random GVHD]
    G --> H[Phiên thực tập]
    H --> I[Nhật ký tuần<br/>Mentor duyệt / GV duyệt thay]
    H --> J[Lịch nộp + biểu mẫu<br/>SV nộp file theo mốc]
    I --> K[Chấm điểm<br/>DN quá trình · GV sản phẩm · Hội đồng]
    J --> K
    K --> L[Điểm tổng kết<br/>chốt → khóa công bố → SV xem]
    L --> M[Thống kê + xuất Excel điểm]
```

## 2. Giáo vụ (GiaoVu) — màn hình chính & thao tác

```mermaid
flowchart TD
    GV[Đăng nhập Giáo vụ] --> M1[Tài khoản người dùng<br/>tạo lẻ / import Excel theo lô<br/>khóa · mở khóa · Đặt lại mật khẩu]
    GV --> M2[Đợt thực tập<br/>wizard tạo đợt · import đăng ký học phần<br/>import/đồng bộ QLDT]
    GV --> M3[Bài tuyển dụng<br/>duyệt / trả về / đóng khẩn cấp]
    GV --> M4[Đề xuất doanh nghiệp<br/>tạo đề xuất → tạo DN → cấp HR/Mentor + mail]
    GV --> M5[Phiên thực tập<br/>tạo / import Excel / gán nhanh GVHD·Mentor]
    GV --> M6[Biểu mẫu theo mục<br/>upload file · nhân bản theo đợt]
    GV --> M7[Điểm tổng kết<br/>xác nhận phiếu → khóa công bố → xuất Excel]
    GV --> M8[Thông báo<br/>gửi tay / chạy nhắc hạn / gửi lại mail]
    GV --> M9[Nhật ký hệ thống + Xác minh chứng chỉ]
    M1 --> X1[Người dùng đăng nhập bằng<br/>mật khẩu mặc định chung]
    M4 --> X2[DN nhận mail tài khoản thật<br/>daGuiMail=true nếu SMTP gửi được]
    M8 --> X3[Người nhận: chuông web + mail HTML<br/>theo dõi mở/click]
```

**Giáo vụ KHÔNG có:** Phân công đợt (chỉ TBM/Admin), tạo hội đồng (chỉ TBM/Admin), chấm điểm (chỉ GV/Mentor), duyệt nhật ký (Mentor/GV), tạo đợt/duyệt bài/cấp tài khoản DN/biểu mẫu/phiếu chấm (đã chuyển TBM/Admin — Giáo vụ đổi đợt/duyệt bị 403 ở backend).

**Cập nhật Gửi mail (22/12):** Giáo vụ chỉ còn gửi thông báo + cấp/đặt lại mật khẩu. Trang riêng **Gửi mail** (`/gui-mail`, Giáo vụ/TBM/Admin): chọn mẫu (Thư cảm ơn DN, Cảm ơn mở thêm chỉ tiêu, thông báo SV/GV…), điền biến, gửi tới người dùng hệ thống hoặc email trực tiếp. Nút “Gửi thư cảm ơn” ở Đề xuất DN (sau duyệt) và Yêu cầu mở thêm chỉ tiêu (sau DN đồng ý) mở trang này đã điền sẵn.

## 3. Sinh viên (SinhVien)

```mermaid
flowchart TD
    SV[Đăng nhập SV] --> S1[Hồ sơ cá nhân<br/>nguồn duy nhất: kỹ năng · kinh nghiệm · chứng chỉ]
    SV --> S2[CV ứng tuyển<br/>bản xuất theo vị trí, tự snapshot từ hồ sơ cá nhân<br/>% hoàn thiện · file PDF tùy chọn]
    SV --> S3[Bảng tin việc làm<br/>ứng tuyển bằng 1 CV đã chọn]
    SV --> S4[Học phần đã đăng ký / Đơn xin đổi chỗ, làm thêm DN thứ 2]
    S4 --> S5[Phiên thực tập của tôi]
    S5 --> S6[Nhật ký tuần theo timeline<br/>tuần đã nộp/chờ duyệt/bị trả/sắp tới]
    S5 --> S7[Bài nộp theo lịch<br/>tải biểu mẫu ngay tại mốc · nộp file đính kèm]
    S7 --> S8[Điểm của tôi<br/>chỉ xem sau khi khóa công bố]
```

## 4. Doanh nghiệp — HR (NhanVienDN · HR/CaHai)

```mermaid
flowchart TD
    HR[Đăng nhập HR] --> H1[Bài tuyển dụng<br/>đăng / sửa / đóng khi đủ chỉ tiêu]
    HR --> H2[Hồ sơ ứng tuyển<br/>Bảng hoặc Pipeline theo trạng thái]
    H2 --> H3[Mời phỏng vấn → nhập kết quả<br/>tiếp nhận (trừ slot) hoặc từ chối]
    H3 --> H4[Gán Mentor cho hồ sơ/phiên]
    HR --> H5[Doanh nghiệp của tôi<br/>thêm nhân viên DN · thư gửi DN]
    HR --> H6[Biểu mẫu + Bộ rubric DN<br/>chỉ xem/phạm vi DN mình]
```

## 5. Doanh nghiệp — Mentor (NhanVienDN · Mentor/CaHai)

```mermaid
flowchart TD
    MN[Đăng nhập Mentor] --> N1[Việc cần xử lý<br/>nhật ký chờ duyệt của phiên được gán<br/>bài nộp chưa chấm]
    MN --> N2[Nhật ký tuần<br/>duyệt trong 7 ngày · quá hạn GV duyệt thay]
    MN --> N3[Chấm điểm quá trình<br/>theo rubric DN của đợt]
    MN --> N4[Hồ sơ ứng tuyển được gán<br/>chỉ xem, không xét/gán mentor]
    MN --> N5[Bài nộp của SV được gán<br/>tải file · chấm 0–10]
```

*Mentor thuần không có menu Bài tuyển dụng (đã ẩn). HR thuần không có menu Chấm điểm quá trình.*

## 6. Giảng viên hướng dẫn (GiangVien)

```mermaid
flowchart TD
    GVHD[Đăng nhập GV] --> G1[Việc cần xử lý<br/>duyệt thay khi mentor quá 7 ngày · bài nộp chưa chấm]
    GVHD --> G2[Phiên của tôi<br/>tiến độ nhật ký/bài nộp từng SV]
    GVHD --> G3[Lịch nộp<br/>lịch chung của đợt + lịch riêng nhóm mình]
    GVHD --> G4[Chấm điểm sản phẩm<br/>theo rubric GV của đợt]
    GVHD --> G5[Nhập điểm hội đồng (blind)<br/>thang 0–10 · dạng lưới nhiều SV]
    GVHD --> G6[Điểm tổng kết<br/>chốt/ghi đè kèm lý do cho phiên mình]
    GVHD --> G7[Thông báo<br/>triển khai cho SV của mình + Mentor của phiên]
```

## 7. Trưởng bộ môn (TrungBoMon — gồm kiêm nhiệm qua vai trò phụ)

```mermaid
flowchart TD
    TBM[Đăng nhập TBM] --> T1[Tạo đợt + Phân công đợt<br/>random chốt SV chưa có việc · random GVHD]
    TBM --> T2[Lịch nộp mốc chung<br/>gắn biểu mẫu theo loại lịch]
    TBM --> T3[Wizard chia hội đồng<br/>3 bước · tạo hàng loạt nguyên tử]
    TBM --> T4[Duyệt đề xuất DN / tờ trình DN ngoài]
    TBM --> T5[Rubric của đợt<br/>nhân bản nháp từ đợt trước]
    TBM --> T6[Thông báo triển khai<br/>cho GVHD · SV · Mentor · DN của đợt]
    TBM --> T7[Thống kê DN theo đợt<br/>đọc toàn bộ: đợt/phiên/nhật ký/điểm]
```

## 8. Lãnh đạo khoa / Trưởng khoa / Trưởng trung tâm (chỉ đọc)

```mermaid
flowchart TD
    LD[Đăng nhập Lãnh đạo] --> R1[Tổng quan + Thống kê điểm<br/>đọc toàn bộ theo đợt]
    LD --> R2[Đợt · Bài tuyển dụng · Phiên · Nhật ký<br/>Lịch báo cáo · Biểu mẫu · Tờ trình]
    LD --> R3[Điểm tổng kết + Trung tâm chấm<br/>chỉ xem đầu điểm đã tổng hợp]
    R1 -. KHÔNG xem .-> X[Phiếu chấm chi tiết từng tiêu chí<br/>Bài nộp chi tiết (cả giao diện lẫn API)]
```

## 9. Admin (quản trị hệ thống — ngoài phạm vi “không tính Admin” của báo cáo trước)

Toàn quyền như Giáo vụ + Phân công đợt + tạo hội đồng + quản lý tài khoản/khóa điểm; không nhập điểm hội đồng thay GV thành viên (blind) và không duyệt nhật ký hộ.
