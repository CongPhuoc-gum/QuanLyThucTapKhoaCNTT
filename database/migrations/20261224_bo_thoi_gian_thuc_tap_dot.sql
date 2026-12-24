-- 24/12/2026 (góp ý của giảng viên):
-- 1) Bỏ thời gian thực tập cấp đợt: mỗi sinh viên thực tập một khoảng khác nhau,
--    thời gian thực tế nằm ở từng phien_ojt (ngay_bat_dau/ngay_ket_thuc của phiên).
-- 2) Hạn nộp điểm cuối cùng của đợt = ngay_ket_thuc + 1 tháng (ngay_ket_thuc mặc định
--    = ngay_bat_dau + 5 tháng học phần, tức hạn = ngày bắt đầu môn học + 6 tháng).
--    Đợt cũ chưa đặt han_nop_diem thì điền theo quy tắc này, cuối ngày 23:59:59 giờ VN;
--    đợt đã đặt hạn tay thì giữ nguyên.

ALTER TABLE dot_ojt DROP COLUMN IF EXISTS ngay_bat_dau_thuc_tap;
ALTER TABLE dot_ojt DROP COLUMN IF EXISTS ngay_ket_thuc_thuc_tap;

UPDATE dot_ojt
SET han_nop_diem = ((ngay_ket_thuc + INTERVAL '1 month') + INTERVAL '23 hours 59 minutes 59 seconds')
    AT TIME ZONE 'Asia/Ho_Chi_Minh'
WHERE han_nop_diem IS NULL AND da_xoa = FALSE;
