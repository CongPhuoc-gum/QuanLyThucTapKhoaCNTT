-- ============================================================================
-- Đợt 3B: hội đồng chấm điểm + điểm hội đồng + feedback doanh nghiệp
-- (chạy SAU 20261213_diem_thanh_phan.sql)
--   docker cp database\migrations\20261213_hoi_dong_feedback.sql ojt_pg:/tmp/
--   docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/20261213_hoi_dong_feedback.sql
--
-- Bảng 40 -> 45 (+hoi_dong, +hoi_dong_thanh_vien, +hoi_dong_sinh_vien,
-- +diem_hoi_dong, +feedback_dn). Idempotent + 1 transaction.
-- *** Áp migration này TRƯỚC khi deploy backend Đợt 3B. ***
-- ============================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS hoi_dong (
    ma_hoi_dong CHAR(36) PRIMARY KEY,
    ma_dot CHAR(36) NOT NULL,
    ten_hoi_dong VARCHAR(150) NOT NULL,
    phong VARCHAR(100),
    ghi_chu VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS hoi_dong_thanh_vien (
    ma_hoi_dong_thanh_vien CHAR(36) PRIMARY KEY,
    ma_hoi_dong CHAR(36) NOT NULL,
    ma_giang_vien CHAR(36) NOT NULL,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS hoi_dong_sinh_vien (
    ma_hoi_dong_sinh_vien CHAR(36) PRIMARY KEY,
    ma_hoi_dong CHAR(36) NOT NULL,
    ma_sinh_vien CHAR(36) NOT NULL,
    ma_dot CHAR(36) NOT NULL,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS diem_hoi_dong (
    ma_diem_hoi_dong CHAR(36) PRIMARY KEY,
    ma_diem_tong_ket CHAR(36) NOT NULL,
    ma_giang_vien CHAR(36) NOT NULL,
    diem NUMERIC(4,2) NOT NULL CHECK (diem BETWEEN 0 AND 10),
    ghi_chu VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS feedback_dn (
    ma_feedback CHAR(36) PRIMARY KEY,
    ma_phien CHAR(36) NOT NULL,
    ma_sinh_vien CHAR(36) NOT NULL,
    ma_doanh_nghiep CHAR(36) NOT NULL,
    diem_hai_long INT NOT NULL CHECK (diem_hai_long BETWEEN 1 AND 5),
    nhan_xet VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_hoi_dong_ma_dot') THEN
        ALTER TABLE hoi_dong ADD CONSTRAINT fk_hoi_dong_ma_dot
            FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_hoi_dong_tv_ma_hoi_dong') THEN
        ALTER TABLE hoi_dong_thanh_vien ADD CONSTRAINT fk_hoi_dong_tv_ma_hoi_dong
            FOREIGN KEY (ma_hoi_dong) REFERENCES hoi_dong(ma_hoi_dong) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_hoi_dong_tv_ma_giang_vien') THEN
        ALTER TABLE hoi_dong_thanh_vien ADD CONSTRAINT fk_hoi_dong_tv_ma_giang_vien
            FOREIGN KEY (ma_giang_vien) REFERENCES giang_vien(ma_giang_vien);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_hoi_dong_sv_ma_hoi_dong') THEN
        ALTER TABLE hoi_dong_sinh_vien ADD CONSTRAINT fk_hoi_dong_sv_ma_hoi_dong
            FOREIGN KEY (ma_hoi_dong) REFERENCES hoi_dong(ma_hoi_dong) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_hoi_dong_sv_ma_sinh_vien') THEN
        ALTER TABLE hoi_dong_sinh_vien ADD CONSTRAINT fk_hoi_dong_sv_ma_sinh_vien
            FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_hoi_dong_sv_ma_dot') THEN
        ALTER TABLE hoi_dong_sinh_vien ADD CONSTRAINT fk_hoi_dong_sv_ma_dot
            FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_diem_hoi_dong_ma_diem_tong_ket') THEN
        ALTER TABLE diem_hoi_dong ADD CONSTRAINT fk_diem_hoi_dong_ma_diem_tong_ket
            FOREIGN KEY (ma_diem_tong_ket) REFERENCES diem_tong_ket(ma_diem) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_diem_hoi_dong_ma_giang_vien') THEN
        ALTER TABLE diem_hoi_dong ADD CONSTRAINT fk_diem_hoi_dong_ma_giang_vien
            FOREIGN KEY (ma_giang_vien) REFERENCES giang_vien(ma_giang_vien);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_feedback_dn_ma_phien') THEN
        ALTER TABLE feedback_dn ADD CONSTRAINT fk_feedback_dn_ma_phien
            FOREIGN KEY (ma_phien) REFERENCES phien_ojt(ma_phien) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_feedback_dn_ma_sinh_vien') THEN
        ALTER TABLE feedback_dn ADD CONSTRAINT fk_feedback_dn_ma_sinh_vien
            FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_feedback_dn_ma_doanh_nghiep') THEN
        ALTER TABLE feedback_dn ADD CONSTRAINT fk_feedback_dn_ma_doanh_nghiep
            FOREIGN KEY (ma_doanh_nghiep) REFERENCES doanh_nghiep(ma_doanh_nghiep) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'uk_hoi_dong_thanh_vien') THEN
        ALTER TABLE hoi_dong_thanh_vien ADD CONSTRAINT uk_hoi_dong_thanh_vien
            UNIQUE (ma_hoi_dong, ma_giang_vien);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'uk_hoi_dong_sinh_vien_sv_dot') THEN
        ALTER TABLE hoi_dong_sinh_vien ADD CONSTRAINT uk_hoi_dong_sinh_vien_sv_dot
            UNIQUE (ma_sinh_vien, ma_dot);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'uk_diem_hoi_dong_diem_gv') THEN
        ALTER TABLE diem_hoi_dong ADD CONSTRAINT uk_diem_hoi_dong_diem_gv
            UNIQUE (ma_diem_tong_ket, ma_giang_vien);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'uk_feedback_dn_ma_phien') THEN
        ALTER TABLE feedback_dn ADD CONSTRAINT uk_feedback_dn_ma_phien
            UNIQUE (ma_phien);
    END IF;
END $$;

CREATE UNIQUE INDEX IF NOT EXISTS ux_hoi_dong_ten_dot
    ON hoi_dong(ma_dot, ten_hoi_dong) WHERE da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_hoi_dong_dot
    ON hoi_dong(ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_hoi_dong_sv_hoi_dong
    ON hoi_dong_sinh_vien(ma_hoi_dong) WHERE da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_diem_hoi_dong_diem
    ON diem_hoi_dong(ma_diem_tong_ket) WHERE da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_feedback_dn_dn
    ON feedback_dn(ma_doanh_nghiep) WHERE da_xoa = FALSE;

COMMIT;
