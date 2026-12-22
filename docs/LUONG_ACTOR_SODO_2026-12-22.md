# Sơ đồ luồng hoạt động theo actor — hệ thống OJT (22/12/2026)

> Nguồn đối chiếu: `frontend/src/layout/navigation.tsx` + quyền backend (`[Authorize]` từng controller/service) + kiểm chứng production `1814d19` và stack local Docker (web `http://localhost:5081`, API `http://localhost:5080`).
> Ký hiệu: `▸` bước chính · `[G]` Giáo vụ · `[TBM]` Trưởng bộ môn · `[GV]` Giảng viên/GVHD · `[DN]` Doanh nghiệp · `[SV]` Sinh viên · `[Ad]` Admin.
> **Chốt mới:** Giáo vụ chỉ còn **Gửi mail/thông báo + cấp/đặt lại mật khẩu**; toàn bộ vận hành đợt đã chuyển **Trưởng bộ môn/Admin**.

## 1. Luồng tổng theo đợt (mũi tên chính)

```mermaid
flowchart LR
    A[Tạo đợt<br/>wizard + ngày hiệu lực QLDT<br/>[TBM]] --> B[Import SV đăng ký<br/>theo học phần · [TBM]]
    B --> C[DN đăng bài<br/>tuyển dụng dùng chung mọi đợt]
    C --> D[TBM/Admin duyệt bài<br/>trả về nếu sai]
    D --> E[SV ứng tuyển<br/>chọn 1 CV snapshot]
    E --> F[DN xét hồ sơ<br/>HR mời PV / gán Mentor]
    F --> G[Phân công đợt<br/>random chốt + random GVHD · [TBM]]
    G --> H[Phiên thực tập]
    H --> I[Nhật ký tuần<br/>Mentor duyệt / GV duyệt thay quá 7 ngày]
    H --> J[Lịch nộp + biểu mẫu<br/>SV nộp file theo mốc]
    I --> K[Chấm điểm<br/>DN quá trình · GV sản phẩm · Hội đồng blind]
    J --> K
    K --> L[Điểm tổng kết<br/>chốt → khóa công bố → SV xem]
    L --> M[Thống kê + xuất Excel điểm]
```

## 2. Luồng gửi mail nghiệp vụ (trang riêng Gửi mail)

```mermaid
flowchart TD
    subgraph Nguon[Lúc phát sinh nhu cầu]
        N1[Duyệt đề xuất DN mới · [TBM]] --> N2[Tạo DN + cấp tài khoản HR/Mentor · [TBM/Ad]]
        N3[TBM xin DN mở thêm chỉ tiêu] --> N4[DN đồng ý mở slot · [DN-HR]]
        N5[Cần thông báo SV/GV/DN] --> N6[Chọn mẫu nghiệp vụ]
    end
    N2 --> M1[Nút Gửi thư cảm ơn DN<br/>mở /gui-mail điền sẵn mẫu ThuCamOnDn]
    N4 --> M2[Nút Gửi thư cảm ơn mở slot<br/>mở /gui-mail điền sẵn mẫu CamOnMoThemSlot]
    M1 --> M3{Chọn người nhận}
    M2 --> M3
    N6 --> M3
    M3 -->|Người dùng hệ thống| M4[Điền biến trong ô nhập<br/>bấm Điền biến vào tiêu đề/nội dung]
    M3 -->|Email trực tiếp DN ngoài| M4
    M4 --> M5[Gửi mail HTML qua POST /thong-bao/gui-mail<br/>Giáo vụ / TBM / Admin]
    M5 --> M6{SMTP gửi được?}
    M6 -->|Có| M7[Người nhận nhận mail<br/>theo dõi mở/click]
    M6 -->|Không| M8[Xếp hang_doi_mail<br/>job nền tự gửi lại]
```

*Trang Gửi mail (`/gui-mail`) thuộc menu Tổng quan, chỉ Giáo vụ/TBM/Admin thấy và gọi được API (vai trò khác bị 403).*

## 3. Giáo vụ (GiaoVu) — chỉ còn 2 việc

```mermaid
flowchart TD
    GV[Đăng nhập Giáo vụ] --> M1[Tài khoản người dùng<br/>tạo lẻ / import Excel theo lô<br/>khóa · mở khóa · Đặt lại mật khẩu]
    GV --> M2[Gửi mail<br/>/gui-mail: chọn mẫu · điền biến<br/>gửi người dùng hệ thống hoặc email trực tiếp]
    GV --> M3[Thông báo<br/>gửi tay người/vai trò · chạy nhắc hạn<br/>gửi lại mail · theo dõi mở/click]
    GV --> M9[Nhật ký hệ thống<br/>tra cứu audit log]
    GV --> VX[Các trang xem toàn bộ<br/>Đợt · Doanh nghiệp · Phiên · Nhật ký<br/>Biểu mẫu · Thống kê điểm — chỉ đọc]
    M1 --> X1[Người dùng đăng nhập bằng<br/>mật khẩu mặc định chung]
    M2 --> X3[Người nhận: mail HTML của Khoa<br/>+ thông báo trong web nếu có tài khoản]
    M3 --> X3
```

**Giáo vụ KHÔNG còn (403 ở backend + ẩn nút ghi trên UI):** tạo/sửa đợt, import đăng ký học phần & QLDT, duyệt/trả/đóng bài tuyển dụng, tạo DN/cấp tài khoản DN từ đề xuất, tạo/import phiên, upload/sửa biểu mẫu, tạo/sửa rubric, xác nhận/xóa phiếu chấm, phân công đợt, tạo hội đồng, chấm điểm, duyệt nhật ký — tất cả đã chuyển **Trưởng bộ môn/Admin** (xem mục 8).

## 4. Sinh viên (SinhVien)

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

## 5. Doanh nghiệp — HR (NhanVienDN · HR/CaHai)

```mermaid
flowchart TD
    HR[Đăng nhập HR] --> H1[Bài tuyển dụng<br/>đăng / sửa / đóng khi đủ chỉ tiêu]
    HR --> H2[Hồ sơ ứng tuyển<br/>Bảng hoặc Pipeline theo trạng thái]
    H2 --> H3[Mời phỏng vấn → nhập kết quả<br/>tiếp nhận (trừ slot) hoặc từ chối]
    H3 --> H4[Gán Mentor cho hồ sơ/phiên]
    HR --> H5[Doanh nghiệp của tôi<br/>thêm nhân viên DN]
    HR --> H6[Biểu mẫu + Bộ rubric DN<br/>chỉ xem/phạm vi DN mình]
    HR --> H7[Yêu cầu mở thêm chỉ tiêu<br/>phản hồi đồng ý kèm số lượng / từ chối]
```

## 6. Doanh nghiệp — Mentor (NhanVienDN · Mentor/CaHai)

```mermaid
flowchart TD
    MN[Đăng nhập Mentor] --> N1[Việc cần xử lý<br/>nhật ký chờ duyệt của phiên được gán<br/>bài nộp chưa chấm]
    MN --> N2[Nhật ký tuần<br/>duyệt trong 7 ngày · quá hạn GV duyệt thay]
    MN --> N3[Chấm điểm quá trình<br/>theo rubric DN của đợt]
    MN --> N4[Hồ sơ ứng tuyển được gán<br/>chỉ xem, không xét/gán mentor]
    MN --> N5[Bài nộp của SV được gán<br/>tải file · chấm 0–10]
```

*Mentor thuần không có menu Bài tuyển dụng (đã ẩn). HR thuần không có menu Chấm điểm quá trình.*

## 7. Giảng viên hướng dẫn (GiangVien)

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

## 8. Trưởng bộ môn (TrungBoMon — gồm kiêm nhiệm qua vai trò phụ)

```mermaid
flowchart TD
    TBM[Đăng nhập TBM] --> T1[Tạo đợt + Import đăng ký học phần<br/>import/đồng bộ QLDT · ngày hiệu lực]
    TBM --> T2[Phân công đợt<br/>random chốt SV chưa có việc · random GVHD<br/>xin DN mở thêm chỉ tiêu]
    TBM --> T3[Duyệt bài tuyển dụng / trả về<br/>đóng khẩn cấp khi cần]
    TBM --> T4[Duyệt đề xuất DN / tờ trình DN ngoài<br/>tạo DN · cấp tài khoản HR/Mentor]
    TBM --> T5[Phiên thực tập<br/>tạo / import Excel · gán GVHD/Mentor]
    TBM --> T6[Biểu mẫu theo mục + Rubric<br/>upload file · nhân bản theo đợt]
    TBM --> T7[Lịch nộp mốc chung<br/>gắn biểu mẫu theo loại lịch]
    TBM --> T8[Wizard chia hội đồng<br/>3 bước · tạo hàng loạt nguyên tử]
    TBM --> T9[Xác nhận phiếu chấm<br/>xóa phiếu · khóa/mở điểm cùng Giáo vụ cũ]
    TBM --> T10[Thông báo triển khai + Gửi mail<br/>theo đợt cho GVHD · SV · Mentor · DN<br/>thư cảm ơn sau duyệt DN/mở slot]
    TBM --> T11[Thống kê DN theo đợt<br/>đọc toàn bộ: đợt/phiên/nhật ký/điểm]
```

*Quyền ghi luôn theo vai trò chính/không tràn sang kiêm nhiệm: TBM kiêm nhiệm vẫn chỉ chấm/duyệt phiên mình phụ trách như GV.*

## 9. Lãnh đạo khoa / Trưởng khoa / Trưởng trung tâm (chỉ đọc)

```mermaid
flowchart TD
    LD[Đăng nhập Lãnh đạo] --> R1[Tổng quan + Thống kê điểm<br/>đọc toàn bộ theo đợt]
    LD --> R2[Đợt · Bài tuyển dụng · Phiên · Nhật ký<br/>Lịch báo cáo · Biểu mẫu · Tờ trình · Đề xuất DN]
    LD --> R3[Điểm tổng kết + Trung tâm chấm<br/>chỉ xem đầu điểm đã tổng hợp]
    R1 -. KHÔNG xem .-> X[Phiếu chấm chi tiết từng tiêu chí<br/>Bài nộp chi tiết (cả giao diện lẫn API)]
```

## 10. Admin (quản trị hệ thống)

Toàn quyền vận hành đợt (như TBM) + quản lý tài khoản/đặt lại mật khẩu (như Giáo vụ) + Gửi mail/thông báo; không nhập điểm hội đồng thay GV thành viên (blind) và không duyệt nhật ký hộ. Admin không dùng Việc cần xử lý / Trung tâm chấm điểm.
