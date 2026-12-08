-- ============================================================================
-- Đăng ký học phần theo đợt (Học kỳ doanh nghiệp / Thực tập tốt nghiệp)
-- Chạy trên volume đã có dữ liệu:
--   docker cp database\migrations\20261126_dang_ky_mon_theo_dot.sql ojt_pg:/tmp/
--   docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/20261126_dang_ky_mon_theo_dot.sql
--
-- Bảng dang_ky_mon trước đây chưa được code sử dụng, không có dòng dữ liệu.
-- Migration bổ sung cột bắt buộc ma_dot và bỏ các dòng cũ không xác định được đợt.
-- ============================================================================

BEGIN;

-- 1. hoc_phan: loại môn, học kỳ, năm học, số tín chỉ
ALTER TABLE hoc_phan ADD COLUMN IF NOT EXISTS loai_mon VARCHAR(20) NOT NULL DEFAULT 'HocKyDoanhNghiep';
ALTER TABLE hoc_phan ADD COLUMN IF NOT EXISTS hoc_ky VARCHAR(10);
ALTER TABLE hoc_phan ADD COLUMN IF NOT EXISTS nam_hoc VARCHAR(10);
ALTER TABLE hoc_phan ADD COLUMN IF NOT EXISTS so_tin_chi SMALLINT;

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'chk_hoc_phan_loai_mon') THEN
        ALTER TABLE hoc_phan ADD CONSTRAINT chk_hoc_phan_loai_mon
            CHECK (loai_mon IN ('HocKyDoanhNghiep', 'ThucTapTotNghiep'));
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'chk_hoc_phan_so_tin_chi') THEN
        ALTER TABLE hoc_phan ADD CONSTRAINT chk_hoc_phan_so_tin_chi
            CHECK (so_tin_chi BETWEEN 1 AND 20);
    END IF;
END $$;

-- 2. dang_ky_mon: gắn đợt + trạng thái + ngày hệ thống
ALTER TABLE dang_ky_mon ADD COLUMN IF NOT EXISTS ma_dot CHAR(36);
ALTER TABLE dang_ky_mon ADD COLUMN IF NOT EXISTS trang_thai VARCHAR(20) NOT NULL DEFAULT 'DaDangKy';
ALTER TABLE dang_ky_mon ADD COLUMN IF NOT EXISTS ngay_tao TIMESTAMPTZ;
ALTER TABLE dang_ky_mon ADD COLUMN IF NOT EXISTS ngay_sua TIMESTAMPTZ;

-- Bảng chưa được dùng ở phiên bản trước; dòng cũ không có đợt nên không thể giữ lại.
DELETE FROM dang_ky_mon WHERE ma_dot IS NULL;

UPDATE dang_ky_mon SET ngay_tao = CURRENT_TIMESTAMP WHERE ngay_tao IS NULL;
ALTER TABLE dang_ky_mon ALTER COLUMN ngay_tao SET NOT NULL;
ALTER TABLE dang_ky_mon ALTER COLUMN ngay_tao SET DEFAULT CURRENT_TIMESTAMP;
ALTER TABLE dang_ky_mon ALTER COLUMN ma_dot SET NOT NULL;

-- Chuyển ngày đăng ký cũ (nếu còn) sang ngày tạo rồi bỏ cột trùng.
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = 'dang_ky_mon'
          AND column_name = 'ngay_dang_ky'
    ) THEN
        UPDATE dang_ky_mon SET ngay_tao = ngay_dang_ky WHERE ngay_dang_ky IS NOT NULL;
        ALTER TABLE dang_ky_mon DROP COLUMN ngay_dang_ky;
    END IF;
END $$;

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'chk_dang_ky_mon_trang_thai') THEN
        ALTER TABLE dang_ky_mon ADD CONSTRAINT chk_dang_ky_mon_trang_thai
            CHECK (trang_thai IN ('DaDangKy', 'DaHuy'));
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_dang_ky_mon_ma_dot') THEN
        ALTER TABLE dang_ky_mon ADD CONSTRAINT fk_dang_ky_mon_ma_dot
            FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot);
    END IF;
END $$;

CREATE UNIQUE INDEX IF NOT EXISTS ux_hoc_phan_ten_loai
    ON hoc_phan(ten_hoc_phan, loai_mon, hoc_ky, nam_hoc) WHERE da_xoa = FALSE;
CREATE UNIQUE INDEX IF NOT EXISTS ux_dang_ky_mon_sv_dot
    ON dang_ky_mon(ma_sinh_vien, ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_dang_ky_mon_dot
    ON dang_ky_mon(ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_dang_ky_mon_hoc_phan
    ON dang_ky_mon(ma_hoc_phan) WHERE da_xoa = FALSE;

-- 3. Hai học phần chuẩn dùng cho mọi đợt
INSERT INTO hoc_phan (ma_hoc_phan, ten_hoc_phan, loai_mon, hoc_ky, nam_hoc, so_tin_chi, mo_ta)
VALUES
    ('abababab-0000-0000-0000-000000000001', 'Học kỳ doanh nghiệp', 'HocKyDoanhNghiep', NULL, NULL, 3,
     'Sinh viên đăng ký học kỳ doanh nghiệp tại doanh nghiệp đối tác.'),
    ('abababab-0000-0000-0000-000000000002', 'Thực tập tốt nghiệp', 'ThucTapTotNghiep', NULL, NULL, 6,
     'Sinh viên đăng ký thực tập tốt nghiệp và làm đồ án/khóa luận tốt nghiệp.')
ON CONFLICT (ma_hoc_phan) DO NOTHING;

COMMIT;
