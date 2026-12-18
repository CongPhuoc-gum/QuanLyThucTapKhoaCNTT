-- ============================================================================
-- SEED DATA — Hệ thống OJT (P0.10)
-- Chạy sau khi đã áp schema.sql (dùng docker cp để giữ nguyên UTF-8):
--   docker cp database\seed.sql ojt_pg:/tmp/seed.sql
--   docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/seed.sql
--
-- Tài khoản mẫu (mật khẩu đã hash BCrypt, cost 11):
--   Mật khẩu mặc định của mọi tài khoản: Abc123456@
--   admin@ute.udn.vn        (Admin)
--   giaovu01@ute.udn.vn     (GiaoVu)
--   gv001@gv.ute.udn.vn     (GiangVien)
--   sv001@sv.ute.udn.vn     (SinhVien)
--   mentor01@gmail.com      (NhanVienDN — loại Mentor)
--   hr01@gmail.com          (NhanVienDN — loại HR)
--   lanhdaokhoa@ute.udn.vn  (LanhDaoKhoa, chỉ xem)
--   trungkhoa@ute.udn.vn    (TrungKhoa, chỉ xem)
--   trungbomon@ute.udn.vn   (TrungBoMon, chỉ xem)
-- Người dùng tự đổi mật khẩu trong màn hình Tài khoản của tôi.
--
-- Idempotent: dùng ON CONFLICT DO NOTHING nên chạy lại không lỗi, không nhân đôi.
-- ============================================================================

BEGIN;

-- ---------------------------------------------------------------------------
-- 1. Doanh nghiệp
-- ---------------------------------------------------------------------------
INSERT INTO doanh_nghiep (
    ma_doanh_nghiep, ten_doanh_nghiep, ma_so_thue, linh_vuc, website,
    email_lien_he, so_dien_thoai_lien_he, dia_chi_tru_so, tinh_thanh,
    loai_doanh_nghiep, trang_thai, ngay_bat_dau_hop_tac, ghi_chu
) VALUES (
    'eeeeeeee-0000-0000-0000-000000000001',
    'Công ty TNHH Phần mềm Sao Việt',
    '0401234567',
    'Công nghệ thông tin',
    'https://saoviet.example.com',
    'tuyendung@saoviet.example.com',
    '0236388888',
    '48 Cao Thắng, Hải Châu',
    'Đà Nẵng',
    'LienKet',
    'DangHopTac',
    CURRENT_DATE,
    'Doanh nghiệp đối tác mẫu'
) ON CONFLICT (ma_doanh_nghiep) DO NOTHING;

-- ---------------------------------------------------------------------------
-- 2. Người dùng (email luôn chữ thường)
-- ---------------------------------------------------------------------------
INSERT INTO nguoi_dung (
    ma_nguoi_dung, ho_ten, email, vai_tro, mat_khau_hash, phai_doi_mat_khau,
    gioi_tinh, so_dien_thoai, trang_thai, ngay_cap_tai_khoan, ngay_tao
) VALUES
('11111111-1111-1111-1111-111111111111', 'Quản trị hệ thống', 'admin@ute.udn.vn', 'Admin',
 '$2a$11$L6jounr92jZiXhYooyPhwOSaoyPVOcuqMvB.yrfu.DLtBKQxhvxLy', FALSE,
 'Nam', '0905000001', 'HoatDong', CURRENT_DATE, NOW()),

('22222222-2222-2222-2222-222222222222', 'Nguyễn Thị Giáo Vụ', 'giaovu01@ute.udn.vn', 'GiaoVu',
 '$2a$11$L6jounr92jZiXhYooyPhwOSaoyPVOcuqMvB.yrfu.DLtBKQxhvxLy', FALSE,
 'Nữ', '0905000002', 'HoatDong', CURRENT_DATE, NOW()),

('33333333-3333-3333-3333-333333333333', 'Trần Văn Giảng', 'gv001@gv.ute.udn.vn', 'GiangVien',
 '$2a$11$L6jounr92jZiXhYooyPhwOSaoyPVOcuqMvB.yrfu.DLtBKQxhvxLy', FALSE,
 'Nam', '0905000003', 'HoatDong', CURRENT_DATE, NOW()),

('44444444-4444-4444-4444-444444444444', 'Lê Thị Sinh Viên', 'sv001@sv.ute.udn.vn', 'SinhVien',
 '$2a$11$L6jounr92jZiXhYooyPhwOSaoyPVOcuqMvB.yrfu.DLtBKQxhvxLy', FALSE,
 'Nữ', '0905000004', 'HoatDong', CURRENT_DATE, NOW()),

('55555555-5555-5555-5555-555555555555', 'Phạm Minh Mentor', 'mentor01@gmail.com', 'NhanVienDN',
 '$2a$11$L6jounr92jZiXhYooyPhwOSaoyPVOcuqMvB.yrfu.DLtBKQxhvxLy', FALSE,
 'Nam', '0905000005', 'HoatDong', CURRENT_DATE, NOW()),

('99999999-9999-9999-9999-999999999999', 'Nguyễn Thu Hồng', 'hr01@gmail.com', 'NhanVienDN',
 '$2a$11$L6jounr92jZiXhYooyPhwOSaoyPVOcuqMvB.yrfu.DLtBKQxhvxLy', FALSE,
 'Nữ', '0905000009', 'HoatDong', CURRENT_DATE, NOW()),

-- 3 vai trò lãnh đạo (chỉ xem toàn bộ, không ghi) — mật khẩu mặc định Abc123456@
('66666666-6666-6666-6666-666666666666', 'Lãnh đạo khoa', 'lanhdaokhoa@ute.udn.vn', 'LanhDaoKhoa',
 '$2a$11$L6jounr92jZiXhYooyPhwOSaoyPVOcuqMvB.yrfu.DLtBKQxhvxLy', FALSE,
 'Nam', '0905000006', 'HoatDong', CURRENT_DATE, NOW()),

('77777777-7777-7777-7777-777777777777', 'Trưởng khoa', 'trungkhoa@ute.udn.vn', 'TrungKhoa',
 '$2a$11$L6jounr92jZiXhYooyPhwOSaoyPVOcuqMvB.yrfu.DLtBKQxhvxLy', FALSE,
 'Nữ', '0905000007', 'HoatDong', CURRENT_DATE, NOW()),

('88888888-8888-8888-8888-888888888888', 'Trưởng bộ môn', 'trungbomon@ute.udn.vn', 'TrungBoMon',
 '$2a$11$L6jounr92jZiXhYooyPhwOSaoyPVOcuqMvB.yrfu.DLtBKQxhvxLy', FALSE,
 'Nam', '0905000008', 'HoatDong', CURRENT_DATE, NOW())
ON CONFLICT (ma_nguoi_dung) DO NOTHING;

-- Giáo vụ cấp tài khoản cho GV/SV/DN (chạy sau khi đã có bản ghi giao_vu — xem mục 3)

-- ---------------------------------------------------------------------------
-- 3. Hồ sơ kế thừa 1-1
-- ---------------------------------------------------------------------------
INSERT INTO giao_vu (ma_giao_vu, ma_nguoi_dung, ma_so_can_bo, bo_phan, chuc_vu)
VALUES ('cccccccc-0000-0000-0000-000000000001', '22222222-2222-2222-2222-222222222222',
        'GVU001', 'Phòng Đào tạo', 'Chuyên viên giáo vụ')
ON CONFLICT (ma_giao_vu) DO NOTHING;

INSERT INTO giang_vien (ma_giang_vien, ma_nguoi_dung, ma_so_giang_vien, hoc_vi, bo_mon, chuyen_mon, so_sinh_vien_toi_da)
VALUES ('bbbbbbbb-0000-0000-0000-000000000001', '33333333-3333-3333-3333-333333333333',
        'GV001', 'Thạc sĩ', 'Công nghệ phần mềm', 'Kỹ thuật phần mềm', 15)
ON CONFLICT (ma_giang_vien) DO NOTHING;

INSERT INTO sinh_vien (ma_sinh_vien, ma_nguoi_dung, ma_so_sinh_vien, lop, khoa, nganh_hoc, he_dao_tao, diem_tich_luy)
VALUES ('aaaaaaaa-0000-0000-0000-000000000001', '44444444-4444-4444-4444-444444444444',
        '2112345', '21CNTT1', 'Khoa Công nghệ số', 'Công nghệ thông tin', 'ChinhQuy', 3.25)
ON CONFLICT (ma_sinh_vien) DO NOTHING;

INSERT INTO nhan_vien_dn (ma_nhan_vien, ma_doanh_nghiep, ma_nguoi_dung, chuc_danh, bo_phan, nam_kinh_nghiem, so_sinh_vien_huong_dan_toi_da, trang_thai_huong_dan, vai_tro_noi_bo)
VALUES ('dddddddd-0000-0000-0000-000000000001', 'eeeeeeee-0000-0000-0000-000000000001',
        '55555555-5555-5555-5555-555555555555', 'Trưởng nhóm phát triển', 'Phòng Kỹ thuật', 6, 5, 'SanSang', 'Mentor')
ON CONFLICT (ma_nhan_vien) DO NOTHING;

INSERT INTO nhan_vien_dn (ma_nhan_vien, ma_doanh_nghiep, ma_nguoi_dung, chuc_danh, bo_phan, nam_kinh_nghiem, so_sinh_vien_huong_dan_toi_da, trang_thai_huong_dan, vai_tro_noi_bo)
VALUES ('dddddddd-0000-0000-0000-000000000002', 'eeeeeeee-0000-0000-0000-000000000001',
        '99999999-9999-9999-9999-999999999999', 'Chuyên viên tuyển dụng', 'Phòng Nhân sự', 4, 0, 'SanSang', 'HR')
ON CONFLICT (ma_nhan_vien) DO NOTHING;

-- Chạy lại trên volume cũ: ép đúng loại nhân viên cho dữ liệu mẫu
-- (migration đặt mặc định CaHai cho toàn bộ nhân viên đang có).
UPDATE nhan_vien_dn SET vai_tro_noi_bo = 'Mentor'
WHERE ma_nhan_vien = 'dddddddd-0000-0000-0000-000000000001';
UPDATE nhan_vien_dn SET vai_tro_noi_bo = 'HR'
WHERE ma_nhan_vien = 'dddddddd-0000-0000-0000-000000000002';

-- Giáo vụ cấp tài khoản cho GV/SV/DN (lưu vết người cấp)
UPDATE nguoi_dung
SET ma_giao_vu_cap = 'cccccccc-0000-0000-0000-000000000001'
WHERE ma_nguoi_dung IN (
    '33333333-3333-3333-3333-333333333333',
    '44444444-4444-4444-4444-444444444444',
    '55555555-5555-5555-5555-555555555555',
    '99999999-9999-9999-9999-999999999999'
) AND ma_giao_vu_cap IS NULL;

-- ---------------------------------------------------------------------------
-- 4. Đợt thực tập
-- ---------------------------------------------------------------------------
INSERT INTO dot_ojt (
    ma_dot, ten_dot, hoc_ky, nam_hoc, ngay_bat_dau, ngay_ket_thuc,
    han_ung_tuyen, ngay_chot_danh_sach, ngay_bat_dau_thuc_tap, ngay_ket_thuc_thuc_tap,
    trang_thai, trong_so_diem_doanh_nghiep, trong_so_giang_vien, nguoi_tao, ghi_chu
) VALUES (
    'ffffffff-0000-0000-0000-000000000001',
    'Thực tập tốt nghiệp HK1 2026-2027',
    'HK1', '2026-2027',
    CURRENT_DATE, CURRENT_DATE + 120,
    CURRENT_DATE + 14, CURRENT_DATE + 21, CURRENT_DATE + 28, CURRENT_DATE + 112,
    'DangDienRa', 30, 70, '22222222-2222-2222-2222-222222222222',
    'Đợt thực tập mẫu'
) ON CONFLICT (ma_dot) DO NOTHING;

-- ---------------------------------------------------------------------------
-- 4b. Học phần & đăng ký môn mẫu (HKDN / TTTN theo đợt)
-- ---------------------------------------------------------------------------
INSERT INTO hoc_phan (ma_hoc_phan, ten_hoc_phan, loai_mon, hoc_ky, nam_hoc, ma_qldt, ma_ctdt, khoa_ap_dung, so_tin_chi, mo_ta) VALUES
('abababab-0000-0000-0000-000000000001', 'Học kỳ doanh nghiệp', 'HocKyDoanhNghiep', NULL, NULL, '5505333', 'KD505133', 'CNTT', 3,
 'Sinh viên đăng ký học kỳ doanh nghiệp tại doanh nghiệp đối tác.'),
('abababab-0000-0000-0000-000000000002', 'Thực tập tốt nghiệp', 'ThucTapTotNghiep', NULL, NULL, '5505327', 'KD505327', 'CNTT', 3,
 'Sinh viên đăng ký thực tập tốt nghiệp và làm đồ án/khóa luận tốt nghiệp.'),
('abababab-0000-0000-0000-000000000003', 'Học kỳ doanh nghiệp khóa 2026', 'HocKyDoanhNghiep', NULL, NULL, '5516103', NULL, 'CNTT', 3,
 'Học kỳ doanh nghiệp dành cho khóa nhập học 2026.')
ON CONFLICT (ma_hoc_phan) DO UPDATE SET
    ten_hoc_phan = EXCLUDED.ten_hoc_phan,
    loai_mon = EXCLUDED.loai_mon,
    hoc_ky = EXCLUDED.hoc_ky,
    nam_hoc = EXCLUDED.nam_hoc,
    ma_qldt = EXCLUDED.ma_qldt,
    ma_ctdt = EXCLUDED.ma_ctdt,
    khoa_ap_dung = EXCLUDED.khoa_ap_dung,
    so_tin_chi = EXCLUDED.so_tin_chi,
    mo_ta = EXCLUDED.mo_ta;

INSERT INTO muc_bieu_mau (ma_muc, ten_muc, loai_mon, mo_ta, thu_tu) VALUES
('d1e10000-0000-0000-0000-000000000001', 'Học kỳ doanh nghiệp', 'HocKyDoanhNghiep', 'Biểu mẫu tổ chức Học kỳ doanh nghiệp (PL.04–PL.07, BM.05).', 1),
('d1e10000-0000-0000-0000-000000000002', 'Thực tập tốt nghiệp', 'ThucTapTotNghiep', 'Biểu mẫu tổ chức Thực tập tốt nghiệp.', 2),
('d1e10000-0000-0000-0000-000000000003', 'Thực tập chuyên môn (TTCM)', 'TTCM', 'Biểu mẫu Thực tập chuyên môn theo chủ đề.', 3)
ON CONFLICT (ma_muc) DO NOTHING;

INSERT INTO bieu_mau (ma_bieu_mau, ten_bieu_mau, loai, file_url, ghi_chu, thu_tu, ma_muc) VALUES
('b1e10000-0000-0000-0000-000000000001', 'PL.04 — Kế hoạch thực tập', 'KeHoach', NULL, 'Link biểu mẫu do Khoa cung cấp (chưa có — bổ sung sau).', 1, 'd1e10000-0000-0000-0000-000000000001'),
('b1e10000-0000-0000-0000-000000000002', 'PL.05 — Nhật ký thực tập', 'NhatKy', NULL, 'Link biểu mẫu do Khoa cung cấp (chưa có — bổ sung sau).', 2, 'd1e10000-0000-0000-0000-000000000001'),
('b1e10000-0000-0000-0000-000000000003', 'PL.06 — Báo cáo thực tập', 'BaoCao', NULL, 'Link biểu mẫu do Khoa cung cấp (chưa có — bổ sung sau).', 3, 'd1e10000-0000-0000-0000-000000000001'),
('b1e10000-0000-0000-0000-000000000004', 'PL.07 — Phiếu chấm điểm doanh nghiệp', 'DanhGiaDn', NULL, 'Link biểu mẫu do Khoa cung cấp (chưa có — bổ sung sau).', 4, 'd1e10000-0000-0000-0000-000000000001'),
('b1e10000-0000-0000-0000-000000000005', 'BM.05 — Giấy giới thiệu', 'GiayGioiThieu', NULL, 'Link biểu mẫu do Khoa cung cấp (chưa có — bổ sung sau).', 5, 'd1e10000-0000-0000-0000-000000000001')
ON CONFLICT (ma_bieu_mau) DO NOTHING;

INSERT INTO dang_ky_mon (ma_dang_ky, ma_sinh_vien, ma_hoc_phan, ma_dot, trang_thai) VALUES
('abababab-0000-0000-0000-000000000101', 'aaaaaaaa-0000-0000-0000-000000000001',
 'abababab-0000-0000-0000-000000000002', 'ffffffff-0000-0000-0000-000000000001', 'DaDangKy')
ON CONFLICT (ma_dang_ky) DO NOTHING;

-- ---------------------------------------------------------------------------
-- 5. Danh mục kỹ năng
-- ---------------------------------------------------------------------------
INSERT INTO danh_muc_ky_nang (ma_danh_muc_ky_nang, ten_ky_nang, nhom_ky_nang, mo_ta) VALUES
('90000000-0000-0000-0000-000000000001', 'C# / .NET', 'CongNghe', 'Lập trình C# và ASP.NET Core'),
('90000000-0000-0000-0000-000000000002', 'React', 'CongNghe', 'Xây dựng giao diện với React'),
('90000000-0000-0000-0000-000000000003', 'PostgreSQL', 'CongNghe', 'Thiết kế và truy vấn CSDL quan hệ'),
('90000000-0000-0000-0000-000000000004', 'Tiếng Anh', 'NgoaiNgu', 'Giao tiếp và đọc tài liệu tiếng Anh'),
('90000000-0000-0000-0000-000000000005', 'Làm việc nhóm', 'Mem', 'Phối hợp và giao tiếp trong nhóm')
ON CONFLICT (ma_danh_muc_ky_nang) DO NOTHING;

-- ---------------------------------------------------------------------------
-- 6. Rubric mẫu (tổng trọng số mỗi bộ = 100)
-- ---------------------------------------------------------------------------
INSERT INTO bo_rubric (ma_bo_rubric, ma_dot, loai, ten_bo, mo_ta, nguoi_tao) VALUES
('10000000-0000-0000-0000-000000000001', 'ffffffff-0000-0000-0000-000000000001', 'DN',
 'Rubric doanh nghiệp đánh giá', 'Thái độ, kỹ năng, kết quả công việc', '22222222-2222-2222-2222-222222222222'),
('20000000-0000-0000-0000-000000000002', 'ffffffff-0000-0000-0000-000000000001', 'GV',
 'Rubric giảng viên chấm sản phẩm', 'Báo cáo, sản phẩm, bảo vệ', '22222222-2222-2222-2222-222222222222')
ON CONFLICT (ma_bo_rubric) DO NOTHING;

INSERT INTO tieu_chi_rubric (ma_tieu_chi, ma_bo_rubric, ten_tieu_chi, mo_ta, trong_so, thu_tu) VALUES
('30000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', 'Ý thức kỷ luật', 'Đi làm đúng giờ, tuân thủ nội quy', 20, 1),
('30000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000001', 'Kỹ năng chuyên môn', 'Khả năng đáp ứng công việc', 40, 2),
('30000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000001', 'Kết quả công việc', 'Chất lượng và tiến độ', 30, 3),
('30000000-0000-0000-0000-000000000004', '10000000-0000-0000-0000-000000000001', 'Kỹ năng mềm', 'Giao tiếp, làm việc nhóm', 10, 4),
('30000000-0000-0000-0000-000000000005', '20000000-0000-0000-0000-000000000002', 'Nội dung báo cáo', 'Đầy đủ, chính xác, logic', 30, 1),
('30000000-0000-0000-0000-000000000006', '20000000-0000-0000-0000-000000000002', 'Sản phẩm thực tập', 'Chất lượng sản phẩm bàn giao', 40, 2),
('30000000-0000-0000-0000-000000000007', '20000000-0000-0000-0000-000000000002', 'Bảo vệ và trả lời câu hỏi', 'Hiểu sâu sản phẩm của mình', 30, 3)
ON CONFLICT (ma_tieu_chi) DO NOTHING;

-- ---------------------------------------------------------------------------
-- 7. Lịch nộp báo cáo mẫu
-- ---------------------------------------------------------------------------
INSERT INTO lich_bao_cao (ma_lich, ma_dot, loai, tieu_de, mo_ta, ngay_bat_dau_nop, han_nop, bat_buoc, nguoi_tao) VALUES
('70000000-0000-0000-0000-000000000001', 'ffffffff-0000-0000-0000-000000000001', 'DeCuong',
 'Nộp đề cương thực tập', 'Đề cương có xác nhận của doanh nghiệp',
 CURRENT_DATE, CURRENT_DATE + 14, TRUE, '22222222-2222-2222-2222-222222222222'),
('70000000-0000-0000-0000-000000000002', 'ffffffff-0000-0000-0000-000000000001', 'NhatKy',
 'Nộp nhật ký tuần 4', 'Nhật ký 4 tuần đầu',
 CURRENT_DATE + 21, CURRENT_DATE + 28, TRUE, '22222222-2222-2222-2222-222222222222'),
('70000000-0000-0000-0000-000000000003', 'ffffffff-0000-0000-0000-000000000001', 'BaoCao',
 'Nộp báo cáo tốt nghiệp', 'Báo cáo cuối kỳ + sản phẩm',
 CURRENT_DATE + 90, CURRENT_DATE + 105, TRUE, '22222222-2222-2222-2222-222222222222')
ON CONFLICT (ma_lich) DO NOTHING;

COMMIT;

-- Kiểm tra nhanh sau khi seed:
-- SELECT vai_tro, COUNT(*) FROM nguoi_dung GROUP BY vai_tro;
-- SELECT COUNT(*) FROM sinh_vien;
