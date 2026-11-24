-- ============================================================================
-- Chuyển các UNIQUE toàn phần sang UNIQUE partial (WHERE da_xoa = FALSE)
--
-- Lý do: bảng nghiệp vụ xoá mềm, nếu UNIQUE toàn phần thì bản ghi đã xoá vẫn
-- chiếm email / CCCD / mã số, khiến việc cấp lại tài khoản bị lỗi 500.
-- File này dành cho volume PostgreSQL đã có dữ liệu; volume mới chỉ cần chạy
-- database/schema.sql (đã cập nhật sẵn).
-- ============================================================================

-- nguoi_dung
ALTER TABLE nguoi_dung DROP CONSTRAINT IF EXISTS nguoi_dung_email_key;
ALTER TABLE nguoi_dung DROP CONSTRAINT IF EXISTS nguoi_dung_cccd_key;
DROP INDEX IF EXISTS idx_nguoi_dung_email;
CREATE UNIQUE INDEX ux_nguoi_dung_email ON nguoi_dung(email) WHERE da_xoa = FALSE;
CREATE UNIQUE INDEX ux_nguoi_dung_cccd ON nguoi_dung(cccd)
    WHERE da_xoa = FALSE AND cccd IS NOT NULL;

-- sinh_vien
ALTER TABLE sinh_vien DROP CONSTRAINT IF EXISTS sinh_vien_ma_so_sinh_vien_key;
DROP INDEX IF EXISTS idx_sinh_vien_ma_so;
CREATE UNIQUE INDEX ux_sinh_vien_ma_so ON sinh_vien(ma_so_sinh_vien) WHERE da_xoa = FALSE;

-- giang_vien
ALTER TABLE giang_vien DROP CONSTRAINT IF EXISTS giang_vien_ma_so_giang_vien_key;
DROP INDEX IF EXISTS idx_giang_vien_ma_so;
CREATE UNIQUE INDEX ux_giang_vien_ma_so ON giang_vien(ma_so_giang_vien) WHERE da_xoa = FALSE;

-- giao_vu
ALTER TABLE giao_vu DROP CONSTRAINT IF EXISTS giao_vu_ma_so_can_bo_key;
DROP INDEX IF EXISTS idx_giao_vu_ma_so;
CREATE UNIQUE INDEX ux_giao_vu_ma_so ON giao_vu(ma_so_can_bo) WHERE da_xoa = FALSE;

-- doanh_nghiep
ALTER TABLE doanh_nghiep DROP CONSTRAINT IF EXISTS doanh_nghiep_ma_so_thue_key;
DROP INDEX IF EXISTS idx_doanh_nghiep_mst;
CREATE UNIQUE INDEX ux_doanh_nghiep_mst ON doanh_nghiep(ma_so_thue) WHERE da_xoa = FALSE;
