-- Đồng bộ Danh mục học phần theo QLDT kỳ HK2 2026-2027 (ngày hiệu lực 04/01/2027).
-- Chỉ giữ đúng 3 mã môn của Bộ môn CNTT đã chốt; các mã khác (5516103…) bỏ ra khỏi danh mục hoạt động.

UPDATE dang_ky_mon
SET ma_hoc_phan = 'abababab-0000-0000-0000-000000000001'
WHERE ma_hoc_phan = 'abababab-0000-0000-0000-000000000003';

UPDATE hoc_phan SET da_xoa = TRUE, ngay_sua = CURRENT_TIMESTAMP WHERE ma_qldt = '5516103';

UPDATE hoc_phan
SET ten_hoc_phan = 'Thực tập Tốt nghiệp CNTT', loai_mon = 'ThucTapTotNghiep',
    hoc_ky = 'HK2', nam_hoc = '2026-2027', so_tin_chi = 3, ma_ctdt = 'KD505327',
    khoa_ap_dung = 'CNS', ngay_hieu_luc = DATE '2027-01-04', ngay_sua = CURRENT_TIMESTAMP
WHERE ma_qldt = '5505327';

UPDATE hoc_phan
SET ten_hoc_phan = 'Học kỳ doanh nghiệp CNTT', loai_mon = 'HocKyDoanhNghiep',
    hoc_ky = 'HK2', nam_hoc = '2026-2027', so_tin_chi = 3, ma_ctdt = 'KD505133',
    khoa_ap_dung = 'CNS', ngay_hieu_luc = DATE '2027-01-04', ngay_sua = CURRENT_TIMESTAMP
WHERE ma_qldt = '5505333';

UPDATE hoc_phan
SET ten_hoc_phan = 'Đồ Án Kiểm thử phần mềm', loai_mon = 'HocKyDoanhNghiep',
    hoc_ky = 'HK2', nam_hoc = '2026-2027', so_tin_chi = 2, ma_ctdt = '226DAKTPM01',
    khoa_ap_dung = 'CNS', ngay_hieu_luc = DATE '2027-01-04', ngay_sua = CURRENT_TIMESTAMP
WHERE ma_qldt = '5505322';
