-- 2026-11-25: Vai trò phụ (kiêm nhiệm) + chức vụ giảng viên.
-- - nguoi_dung.vai_tro_phu: danh sách vai trò phụ, cách nhau bởi dấu phẩy.
--   Hiện chỉ dùng cho tài khoản Giảng viên/Giáo vụ kiêm lãnh đạo
--   (LanhDaoKhoa, TrungKhoa, TrungBoMon) để mở quyền đọc toàn bộ.
-- - giang_vien.chuc_vu: chức vụ thực tế (Phó Trưởng khoa, Phó Trưởng Bộ môn...).
-- Chạy trên volume cũ; volume mới đã có sẵn trong database/schema.sql.

ALTER TABLE nguoi_dung ADD COLUMN IF NOT EXISTS vai_tro_phu VARCHAR(100);
ALTER TABLE giang_vien ADD COLUMN IF NOT EXISTS chuc_vu VARCHAR(100);
