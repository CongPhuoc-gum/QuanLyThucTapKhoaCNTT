-- ============================================================================
-- 2026-11-25 — Tách vai trò nội bộ HR / Mentor trong doanh nghiệp
--   * nhan_vien_dn.vai_tro_noi_bo  : HR | Mentor | CaHai (mặc định CaHai)
--   * bai_tuyen_dung.ma_hr_phu_trach: HR đăng bài
--   * ho_so_ung_tuyen.ma_mentor    : HR gán mentor sau khi lọc hồ sơ
-- Idempotent: chạy lại không lỗi.
-- ============================================================================

BEGIN;

ALTER TABLE nhan_vien_dn
    ADD COLUMN IF NOT EXISTS vai_tro_noi_bo VARCHAR(20) NOT NULL DEFAULT 'CaHai';

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'chk_nhan_vien_dn_vai_tro_noi_bo'
    ) THEN
        ALTER TABLE nhan_vien_dn
            ADD CONSTRAINT chk_nhan_vien_dn_vai_tro_noi_bo
            CHECK (vai_tro_noi_bo IN ('HR','Mentor','CaHai'));
    END IF;
END $$;

ALTER TABLE bai_tuyen_dung
    ADD COLUMN IF NOT EXISTS ma_hr_phu_trach CHAR(36);

ALTER TABLE ho_so_ung_tuyen
    ADD COLUMN IF NOT EXISTS ma_mentor CHAR(36),
    ADD COLUMN IF NOT EXISTS ngay_gan_mentor TIMESTAMPTZ;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'fk_bai_tuyen_dung_ma_hr_phu_trach'
    ) THEN
        ALTER TABLE bai_tuyen_dung
            ADD CONSTRAINT fk_bai_tuyen_dung_ma_hr_phu_trach
            FOREIGN KEY (ma_hr_phu_trach) REFERENCES nhan_vien_dn(ma_nhan_vien);
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'fk_ho_so_ung_tuyen_ma_mentor'
    ) THEN
        ALTER TABLE ho_so_ung_tuyen
            ADD CONSTRAINT fk_ho_so_ung_tuyen_ma_mentor
            FOREIGN KEY (ma_mentor) REFERENCES nhan_vien_dn(ma_nhan_vien);
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS idx_ho_so_ung_tuyen_ma_mentor ON ho_so_ung_tuyen(ma_mentor);
CREATE INDEX IF NOT EXISTS idx_bai_tuyen_dung_ma_hr_phu_trach ON bai_tuyen_dung(ma_hr_phu_trach);

-- Dữ liệu cũ: mọi nhân viên DN đang dùng chung quyền → CaHai để không vỡ luồng.
UPDATE nhan_vien_dn SET vai_tro_noi_bo = 'CaHai' WHERE vai_tro_noi_bo IS NULL;

COMMIT;
