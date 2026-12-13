# Góp ý buổi báo cáo — 09/12/2026

Nguồn: ghi chú nhanh của bạn sau buổi báo cáo tối 09/12/2026 (voice-to-text, còn thô).
Mục đích: tóm tắt lại ý cô theo từng actor để chốt trước khi sửa hệ thống. **Chưa code.**

---

## 1. Trưởng khoa / Khoa

- Hệ thống **phải có Khoa** (đơn vị quản lý); mọi việc SV đi doanh nghiệp đều phải qua khoa — giáo vụ và khoa đều thấy.
- **Điểm do trưởng khoa up lên** (công bố điểm thuộc khoa, không phải giáo vụ).
- Cùng trưởng bộ môn **gửi thông báo / thư mời hội thảo cho doanh nghiệp**:
  - Chọn được danh sách DN: DN có trong hệ thống **hoặc** nhập email ngoài.
  - Gửi mail mời + mail cảm ơn.
- **Dashboard**: tổng số doanh nghiệp, tổng đợt đã triển khai, thống kê mỗi môn bao nhiêu SV, DN nhận nhiều SV nhất (coi là DN quan trọng nhất), thống kê DN nhận nhiều / không nhận SV.

## 2. Trưởng bộ môn (vai trò trung tâm mới)

- **Duyệt doanh nghiệp** do GV đề xuất (thay giáo vụ).
- **Duyệt tin tuyển dụng** của doanh nghiệp (thay giáo vụ).
- Nhận thông báo khi GV đề nghị DN; thấy DN **đã có trong hệ thống hay chưa**; nếu trùng DN đang hợp tác với khoa thì **cảnh báo trùng**.
- Chốt **số SV tối đa** DN được nhận:
  - Duyệt → gửi mail cảm ơn + **cấp tài khoản đăng nhập** để DN đăng tin.
  - Không duyệt → khoa chủ động phân chia SV.
- **Phân công GVHD**:
  - Danh sách SV theo kỳ, hiện **trúng tuyển ở đâu / chưa trúng tuyển** (có lọc).
  - Chọn DN **có sẵn trong data** hoặc **DN mới**.
  - GV nhận phân công biết mình hướng dẫn SV nào và DN nào.
- Thấy **SV không đăng ký được**, có thể **tự thêm SV**.
- Thấy DN **không cần phỏng vấn** nhận nhiều SV, hiển thị **số lượng tối đa**; kiểm tra không vượt chỉ tiêu. Có PV thì khác; không PV thì nhận hết; chưa có DN thì TBM tự thêm.
- **Random SV vào từng DN** khi được chọn; DN nhận thông báo.
- Đặt **lịch nộp báo cáo** cho SV.
- Panel trái: **Phụ lục – Biểu mẫu** (upload kèm ghi chú).
- Cùng trưởng khoa gửi thông báo/hội thảo cho DN.

## 3. Giáo vụ

- Quản lý **danh mục học phần**, có **link danh mục học phần**; bổ sung môn **"Thực tập công nghệ mới – KTPM"**.
- **Tạo đợt**:
  - Chọn **học phần + năm học + học kỳ trước** → **tự sinh tên đợt** từ 3 thông tin.
  - Thời gian đợt: **+5 tháng**.
  - **Import SV ngay khi tạo đợt**.
- Danh sách đợt có **lọc theo học kỳ**, mặc định **năm hiện tại**.
- Đăng ký học phần **đã có ngày bắt đầu**.
- Tạo đợt xong → tin tuyển dụng **khớp đợt tự động hiện** bên SV.
- Không duyệt tin DN nữa (chuyển TBM); **làm theo trưởng bộ môn, chỉ xử lý**.
- Bỏ field **"thời gian thực tập tại doanh nghiệp"**.
- Bỏ **"ngày công bố điểm"**.
- Thấy đơn xin thực tập 2 DN của SV (cùng khoa).

## 4. Giảng viên / GVHD

- Được **đăng ký / đề xuất doanh nghiệp**: upload thông tin DN, ghi chú liên hệ, gửi đề nghị lên TBM duyệt (VD cô Dung, cô Nhi).
- Khi tạo đợt, GV nhận thông báo về đề nghị DN của mình.
- Nhận phân công: biết mình hướng dẫn **SV nào – DN nào**.
- **Gửi thông báo riêng** cho SV/DN.
- **Duyệt báo cáo hàng loạt** trước khi báo cáo hội đồng.
- Chấm điểm GVHD; phần **trọng số có nút "+"** để thêm đầu điểm/cột.
- Thấy **danh bạ 3 bên** (GV – DN – SV biết nhau).

## 5. Sinh viên

- Đăng nhập xem **học phần đã học**, DN đang thực tập.
- Muốn thực tập thêm DN khác: **làm đơn xin phép**; DN duyệt → được **request 2 DN nếu thời gian không trùng** → làm song song 2 DN.
- **Không tự qua doanh nghiệp**, phải qua khoa; giáo vụ + khoa đều thấy.
- SV **đã học xong** vẫn nhận thông tin bài tuyển dụng.
- Có tài khoản → nhận **mail** khi DN đăng tin.
- Được chọn/random vào DN, nhận thông báo.
- Nộp báo cáo theo lịch TBM; xem biểu mẫu + ghi chú.
- **Feedback sau đợt thực tập**.

## 6. Doanh nghiệp / Nhà tuyển dụng

- Đăng tin tuyển dụng; tin do **TBM duyệt** (không phải giáo vụ).
- Được duyệt hợp tác → nhận **mail cảm ơn + tài khoản** đăng nhập.
- Nhận thông báo khi SV được phân/random vào; thấy SV và GVHD.
- Chấm điểm quá trình (đề xuất) cùng GVHD và hội đồng.
- Được dùng **mẫu CV riêng** của DN; không có thì dùng mẫu chung.
- Nhận mail mời hội thảo, thư cảm ơn.
- Khai báo **số SV tối đa**; không PV thì nhận theo chỉ tiêu.

## 7. Hội đồng chấm

- Chấm báo cáo, thêm **1 đầu điểm hội đồng**.
- Tổng điểm gồm **DN + GVHD + Hội đồng**, khoảng **5 cột điểm**.

## 8. Hệ thống / Admin

- Cấu hình **đầu điểm – trọng số** (5 cột, GV bấm "+" thêm cột).
- Quản lý **danh mục học phần + link**.
- **Thông báo/email** theo sự kiện (DN đăng tin, phân công, duyệt DN, hội thảo...).
- **Dashboard thống kê**.

---

## Thay đổi trên form/màn hình (tổng hợp)

| Màn hình | Thay đổi |
|---|---|
| Tạo đợt | Chọn học phần + năm học + học kỳ → auto tên đợt; thời gian +5 tháng; import SV; lọc học kỳ mặc định năm hiện tại |
| Đăng ký học phần | Có ngày bắt đầu |
| Phiên thực tập | Bỏ "thời gian thực tập tại doanh nghiệp" |
| Điểm | Bỏ "ngày công bố điểm"; thêm ~5 cột điểm; trọng số có nút "+"; trưởng khoa up điểm |
| Doanh nghiệp | Duyệt chuyển từ giáo vụ → TBM; cấp tài khoản qua mail |
| Tin tuyển dụng | TBM duyệt; khớp đợt thì tự hiện cho SV; gửi mail SV |
| Đợt | Lọc theo học kỳ |
| Dashboard | Tổng DN, tổng đợt, SV/môn, DN nhận nhiều/không nhận |
| Biểu mẫu | Panel phụ lục + ghi chú khi upload |

---

## Điểm cần chốt (mình chưa chắc)

1. "Tự động lấy 3 thông tin ra tên đợt" = **học phần + năm học + học kỳ**?
2. "+5 tháng" tính từ **ngày bắt đầu đợt** hay ngày kết thúc đăng ký?
3. **5 cột điểm** gồm những đầu điểm nào (DN, GVHD, Hội đồng, báo cáo, quá trình...)?
4. "Trưởng khoa up điểm" là **upload file** hay **chốt/công bố điểm** trên hệ thống?
5. SV làm **2 DN**: DN nào chấm? kiểm tra trùng thời gian thế nào?
6. "SV đã học xong vẫn nhận tin" = **cựu SV** vẫn dùng tài khoản?
7. "Không cho SV qua DN, phải qua khoa" = **cấm SV tự liên hệ DN**, mọi đề xuất qua khoa?
8. Hội đồng gồm ai, có **tài khoản đăng nhập** riêng không?
9. "Random SV vào DN" là **random thật** hay TBM chọn rồi hệ thống gán?
10. "Mẫu CV riêng của DN" là **upload template** hay chỉ chọn mẫu có sẵn?
11. "Trưởng bộ môn xem được SV không đăng ký được" = SV **không đăng ký được học phần** (bị chặn) hay SV **chưa đăng ký**?
12. Trùng DN "đang hợp tác với khoa" — cảnh báo **mềm** hay **chặn** không cho gửi?

---

## Ghi chú gốc (nguyên văn)

> Danh mục học phần-- học phần ( có môn thực tập công nghệ mới - KTPM
> Phải có link danh mục học phần.
> Ở phần tạo oợt thực tập
> Thì sẽ chọn học phần năm học học kỳ trước, tự động lấy 3 tt ra cái tên oợt
> Thời gian lấy +5 tháng
> Khi đnăg ký học phần đã có ngày bắt đầu
> Bỏ thời gian thực tập tại doanh nghiệp
> Bỏ ngày công bố điểm
>
> Điểm là cần doanh nghiệp gvhd hội đồng chấm báo cáo Phải cho tạo chỗ chấm iiểm tầm 5 cột
> Trong trọng số gv được bấm dấu cộng, được them chỗ gv á
> Chỗ tạo đợt up sinh viên
>
> Chỗ đợt phải có lọc theo học kỳ mặc định năm hiện tại
>
> Giáo vụ tạo oợt thì tự động các tin tuyển dụngg hiện nếu khớp với đợt tuyển thì bên sinh viên sẽ tự động hiện
>
> Khi sv có tài khoản trên đây thì nhà tuyển dụng đăng thì gửi mail
> Khi sv đăng nhập thì sv xem uược học phần đã học, đang làm cty này muốn xin phép cty khác thì làm oơn xin uược, nếu doanh nghiệp duyệt thì uược request làm 2 doanh nghiệp nếu thgian k trùng nếu làm uược thì làm song hành 2 doanh nghiệp
> K cho sv qua doanh ngheoep thì phải qua khoa, gvu và khoa đều thấy
>
> Sv đã học xong vẫn uược nhân thông tin của bài tuyển dung, giáo vụ, làm theo trưởng bộ môn đưa xuống, gvu chỉ xử lý
> Phải có khoa, điểm phải trưởng khoa up lên
>
> Trưởng bộ môn thông báo có danh sách, đến hạn đến ngày phân công người hướng dẫn
> Thì phải hiện sinh viên của kỳ, trúng tuyển ở đâu chưa trúng tuyển thì lọc
> 1 option doanh nghiệp đã có trong data 2 là chưa có
> Gv nhận được thì biết hd ai và biết doanh nghiệp hướng dẫn ai
> Phân công gv hướng dẫn
>
> Lưu ý: cho phép gv, đăng ký liên hệ được doanh nghiệp(cô dung quen được doanh nghiệp)
> Được up thôgn tin doanh nghiệp lên, có cô nhi đề nghị doanh nghiệp cho sv thực tập
> Khi tạoợt thì gv ccx nhậnơợc thông báo là được đề nghị doanh nghiệp - trưởng bộ môn sẽ thấy doanh nghiệp đã có hoặc chưa ?, lúc gv đẩy lên thì sẽ thông báo trùng là đang hợp tác với khoa.
> Trưởng bộ môn duyệt
> Số sv tối đa sẽ nhận được là bao nhiêu
> Nếu chốt uược duyệt thì gửi mail cảm ơn oồng thời là gửi tài khoản đăng nhập để đăng tin tuyển dung, nếu không khoa sẽ chủ động phân chia sinh viên
>
> Trưởng bộ môn xem uược sinh viên k đăng ký uược. Trưởng bộ moon thấy được doanh nghiệp k cần pv doanh nghiệp nhân nhiều sv, hiển thị doanh nghiệp nhận số lượng tối đa. Nếu A nhập 10 bạn, . phải kiểm tra có vượt quá k. Nếu có pv thì khác. Nếu k pv thì ai cũngơợc nếu chưa có thì trưởng bộ môn xem uược và tự them.
>
> sinh viên nếu dược chọn thì sẽ random. Vào từng doanh nghiệp. Doanh nghiệp cũng nhận thông báo. với vai trò là trưởng bộ môn bên panel trái là phụ lục cần thiết mấy cái biểu mẫu.. Biểu mẫu khi up lên là có ghi chú.
> Gv dn sv biết nhau thì trên giao diện thấy mấy cái ng còn lại.
>
> Cái lịch nộp thì cho trưởng bộ môn
> Gv có thể gửi tb riêng
> Doanh nghiệp đnăg thì tươngr bộ môn duyệt k phải giáo vụ
> Gv duyệt cho báo cáo duyệt hang loạt trước khi báo cáo hội oồng
>
> Trưởng khoa với trưởng bộ môn gửi tb cho doanh nghiệp gửi hội thảoo mời cho doanh nghiệp. Chọn được danh sách doanh nghiệp vừa hệ thống vừa email.gửi cảm ơn
> Trang dashboard có tổng doanh nghiệp tổng đợt đã triển khai. Thống kê á, mõio môn bao nhiêu sv.
> thống kê doanh nghiệp nhận nhiều sv nhất thì là doanh nhgiệp quan trọng nhất.
> Thống kê theo là nhận nhiều sv hoặc là k nhận.
> Cho sv feedback sau đợt thực tập.
>
> Nếu doanh nghiệp đăng có thể theo mẫu cv của doanh nghiệp khác nhau nếu k có thì
>
> Vẽ lại luồng hoạt động
