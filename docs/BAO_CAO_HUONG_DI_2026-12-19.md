# Báo cáo hướng đi — các việc còn lại (nhóm B + C), 19/12/2026

> Phạm vi: làm các mục **B** (tính năng còn thiếu) theo luồng hoạt động hợp lý và cập nhật tài liệu
> mục **C**, riêng luồng Admin không tính. Nhóm A (chờ Khoa/bên ngoài) giữ nguyên, liệt kê ở cuối.

## 1. Nhắc hạn + digest việc (B5) — luồng đã chọn

**Nguyên tắc:** thông báo tốt không phải gửi nhiều, mà gửi đúng lúc cần hành động và không bao giờ lặp.

| Sự kiện | Người nhận | Khi nào | Chống trùng |
|---|---|---|---|
| Lịch nộp báo cáo sắp hết hạn | SV đang thực tập của đợt | Trước **7 ngày** + sát hạn **1 ngày** | Theo mốc nhắc (som/gan) |
| Hạn nộp điểm của đợt (`HanNopDiem`) | GVHD + mentor của các phiên trong đợt | Trước **7 ngày** + sát hạn **1 ngày** | Theo mốc nhắc |
| Nhật ký chờ duyệt quá 3 ngày | Mentor phụ trách phiên | Gộp 1 thông báo/mentor/**ngày** (kèm số lượng) | Theo ngày VN |
| Digest “việc cần xử lý hôm nay” | GVHD + mentor | Tối đa **1 lần/ngày/người**, chỉ khi còn nhật ký chờ/bài chưa chấm | Theo ngày VN |

Job nền 12 giờ/lần (`NhacHanNopHostedService`) + nút chạy thủ công ở trang Thông báo. Email
đi kèm theo cấu hình SMTP (production đang tắt SMTP nên hiện chỉ ghi thông báo trong web).

## 2. Nhập điểm hội đồng dạng lưới (B6) — luồng đã chọn

Giữ nguyên **blind** (chỉ thấy điểm của mình tới khi đủ người nhập) và endpoint cũ
(`PUT /diem-tong-ket/{maDiem}/diem-hoi-dong`): thêm chế độ lưới nhập điểm của mình cho nhiều SV
rồi “Lưu tất cả” (lưu tuần tự từng dòng, báo rõ dòng nào lỗi, không mất các dòng đã lưu thành công).
Cách nhập lẻ qua modal cũ giữ nguyên cho trường hợp sửa điểm một sinh viên.

## 3. Thống kê doanh nghiệp theo đợt (B7) — luồng đã chọn

`GET /doanh-nghiep/thong-ke?maDot=` (Giáo vụ/lãnh đạo/trưởng bộ môn, gồm kiêm nhiệm):
mỗi DN một dòng — bài tuyển dụng của đợt, hồ sơ ứng tuyển vào các bài đó, số phiên trong đợt,
điểm DN trung bình (chỉ phiếu đã chấm) và số phiếu đã chấm; sắp xếp theo số phiên giảm dần.
Hiển thị ở trang Doanh nghiệp ngay dưới danh sách, chọn đợt là xem.

## 4. Đồng bộ QLDT trực tiếp (B8) — luồng đã chọn: xem trước rồi mới ghi

Trang QLDT công khai không có API chính thức nên luồng chuẩn là **preview → confirm**, giống import Excel:

1. `POST /hoc-phan/dong-bo-qltd/xem-truoc`: backend tải trang danh mục lớp học phần của QLDT,
   bóc bảng, đối khớp với danh mục hiện tại theo **chữ số của mã QLDT** (khớp cả dạng `KD5505327`),
   trả danh sách kèm cờ “sẽ thay đổi” — **chưa ghi gì**.
2. `POST /hoc-phan/dong-bo-qltd/ap-dung`: áp dụng các dòng đã xem (tái dùng lõi import QLDT,
   có audit và báo lỗi từng dòng).

Đã kiểm chứng trên production: QLDT kỳ 226 có 1.561 dòng, khớp 2 học phần CNTT
(5505333/5505327, cùng ngày hiệu lực 04/01/2027; “sẽ thay đổi” vì tên QLDT đầy đủ “…CNTT”
hơn tên rút gọn trong hệ thống). Import Excel vẫn giữ làm đường dự phòng khi QLDT không tải được.

## 5. Những việc **không** làm trong đợt này (và lý do)

| Việc | Quyết định | Lý do |
|---|---|---|
| Chuyển lưu file lên MinIO (B10 cũ) | Hoãn | File hiện tại nhỏ (biểu mẫu ~187 KB, CV/bài nộp ≤5 MB/file); `bytea` trong DB đơn giản và đã chạy ổn. Đặt ngưỡng xem lại: khi tổng file > vài GB hoặc cần CDN/preview lớn tách sang MinIO theo đúng `IFileStorage` đã định hướng |
| Test Console `/test` | Giữ nguyên | Đã tắt ở production bằng env (`TestConsole__Enabled=false`); hữu ích khi kiểm thử API lúc bật env. Không đưa lên menu |
| Bài nộp cũ chỉ có URL | Giữ nguyên dữ liệu | File gốc của 2 bài cũ không nằm trên hệ thống nên không “tự sinh” file được; bài nộp mới dùng file đính kèm |
| Xóa `Untitled.png`, `docs/demo/` | Không tự xóa | File của người dùng trong máy, chưa rõ mục đích — chỉ ghi nhận ở mục C |
| ERD `.mdj` lên 47 bảng | Chưa làm | File mô hình cần công cụ ERD để xuất lại; đã ghi vào “Còn treo” của `AGENTS.md` |

## 6. Tài liệu đã cập nhật (nhóm C)

- `AGENTS.md`: 46 → **47 bảng**, 258 → **373 test**, nhắc hạn 7+1 ngày + digest/nhật ký quá hạn,
  quy tắc DB cho `muc_bieu_mau`/`ngay_hieu_luc`/file bài nộp, mục “Còn treo” viết lại theo hiện trạng.
- `docs/LUONG_ACTOR_VA_NGHIEP_VU.md`: sửa quy tắc biểu mẫu (file thật theo mục), thêm **Mục 8** mô tả các luồng mới.
- `KEHOACH_CODE_OJT.md`: thêm Mục 8 ghi thay đổi schema 18–19/12/2026 (giữ nguyên văn phong không dấu của file).
- File này (`BAO_CAO_HUONG_DI_2026-12-19.md`) là báo cáo hướng đi của đợt.

## 7. Kiểm chứng đã chạy

- Backend: **373 test pass** (thêm test: nhắc hạn nộp điểm + chống trùng, nhắc nhật ký quá hạn,
  digest 1 lần/ngày, thống kê DN theo đợt + chặn SV 403, parser bảng QLDT, file bài nộp đúng DataScope).
- Frontend: `npm run build` + `npm run lint` sạch.
- Production: đã migrate Neon (backup trước), deploy tại commit `431d733` (bao gồm cả đợt trước
  `cb7abdf`); gọi thử API thật — thống kê DN theo đợt, xem trước đồng bộ QLDT (1.561 dòng),
  chạy job nhắc hạn thủ công (mentor nhật ký = 1, digest = 1, đúng chống trùng).
- Giao diện: mở thử từng trang bằng tài khoản thật (Quyên/Phước/HR) — checklist Phân công,
  Việc cần xử lý, Trung tâm chấm điểm, Pipeline, Bài nộp theo lịch, menu tìm kiếm Ctrl+K đều đúng.

## 8. Còn lại (nhóm A — chờ bên ngoài, không tự làm được)

1. Đặt `Smtp__*` trên Vercel (hộp thư dùng chung của Khoa) để mail đi thật; người dùng tự đặt vì bảo mật.
2. Biểu mẫu mục **TTTN/TTCM** + mã CTĐT HKDN khóa 2026 + đề cương trọng số chính thức — chờ Khoa cấp.
3. Tài khoản lãnh đạo chính thống để demo thuần vai trò (hiện demo qua kiêm nhiệm).
4. Cập nhật ERD `.mdj` lên 47 bảng khi có công cụ/chuẩn mẫu của Khoa.

## 9. Dot 2 (19/12/2026) — D roi C roi B

- **D15** Duyet hang loat chi danh cho Mentor duyet thuong; GV duyet thay phai tung cai kem ly do (nut hang loat an voi GV, checkbox khoa).
- **D16** Digest cho GV chi dem nhat ky du dieu kien duyet thay (>=7 ngay mentor chua duyet); mentor dem moi nhat ky cho duyet.
- **D17** Canh bao vuot moc tai o hang doi viec can xu ly, pipeline tuyen dung va trung tam cham diem (tong that tu API thay vi am tham cat 100-200 dong).
- **D18** Timeline nhat ky phan biet tuan "sap toi" (chua bat dau phien) voi "chua nop" (da qua ma thieu).
- **D19** Diem tong ket an mac dinh nhom W (rut/ngung) bang cong tac, bat lai khi can ra soat.
- **D20+B8** Xem truoc dong bo QLDT liet ke tung truong thay doi (ten/ngay hieu luc/so TC cu -> moi) va dua ca dong chua co trong danh muc vao dien tao moi (chon loai mon HKDN/TTTN khi ap dung).
- **D21** O gan mentor nhanh o trang Phien chi liet ke mentor cua dung doanh nghiep cua phien.
- **C11** Them `public/favicon.ico` (icon dung logo) — het 404 favicon.
- **C12** Trung tam cham diem goi dung endpoint `/rubrics` (truoc day goi `/rubric` nen luon 404 va strip rubric luon trong); tai khoan DN khong con goi `/hoi-dong` (403) va the Hoi dong giai thich dung vai tro DN.
- **C13** Sua du lieu demo: dot HKy 127 doi `HKII` -> `HK2` qua API.
- **C14** Tang do dac hieu CSS Steps tren mobile de rule thang AntD (tuy nhien Steps tu chuyen doc nen van doc ro).
- **B10** Phan bo xep loai A-F da co san tren trang Diem tong ket (tag theo mau tu `phanBoXepLoai`) — khong can lam them.
- **B con lai chua lam (co chu dich):** MinIO (doi nguong dung luong), Test Console (giu, da tat o production), bang tren mobile giu cuon ngang trong khung (chua lam dang card rieng tung trang).

## 10. Dot 2b (19/12/2026) — D roi C roi B

- **D15** Duyet hang loat chi danh cho Mentor duyet thuong; GV duyet thay phai tung cai kem ly do.
- **D16** Digest cho GV chi dem nhat ky du dieu kien duyet thay (>=7 ngay); mentor dem moi nhat ky cho duyet.
- **D17** Canh bao vuot moc tai (100-200 dong) o hang doi viec can xu ly, pipeline tuyen dung va trung tam cham diem; so lieu dung tong that tu API.
- **D18** Timeline nhat ky phan biet tuan "sap toi" (phien chua bat dau) voi "chua nop".
- **D19** Diem tong ket an mac dinh nhom W bang cong tac.
- **D20+B8** Xem truoc dong bo QLDT liet ke tung truong thay doi (ten/ngay hieu luc/so TC cu -> moi) va dua hoc phan CNTT chua co trong danh muc vao dien tao moi (chon loai HKDN/TTTN khi ap dung, khong gom ca 1.561 dong toan truong).
- **D21** O gan mentor nhanh loc theo dung doanh nghiep cua phien.
- **C11** Them favicon.ico (dung logo) — het 404.
- **C12** Sua loi that: Trung tam cham diem goi sai endpoint `/rubric` (dung la `/rubrics`) nen strip rubric luon trong; tai khoan DN khong con goi `/hoi-dong` bi 403, the Hoi dong giai thich dung vai tro DN.
- **C13** Sua du lieu demo HKII -> HK2 qua API.
- **C14** Tang do dac hieu CSS Steps mobile (`.ant-steps .ant-steps-item-title`) de rule thang AntD.
- **B9** DataTable co renderMobileCard: man hinh hep hien dang the xep chong thay bang cuon ngang; da ap cho Phien thuc tap, Diem tong ket, Bai nop.
- **B6** Tang luu tru `IFileStorage`: mac dinh van luu bytea trong DB; dat `Storage__Provider=Minio` (+Endpoint/AccessKey/SecretKey/Bucket/UseSSL) thi Bieu mau va Bai nop luu file len Minio/S3, DB chi giu `file_key` (migration `20261220_file_key.sql`). CV van o che do bytea (chua chuyen trong dot nay).
- **B7** Go Test Console khoi ban build (xoa `wwwroot/test-console.html`, block khoi dong va cau hinh `TestConsole` trong appsettings); Swagger chi mo o Development nhu cu.
- **B10** Phan bo xep loai A-F da co san tren trang Diem tong ket — khong phai lam them.
