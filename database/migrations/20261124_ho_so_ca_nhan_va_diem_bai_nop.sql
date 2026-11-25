-- =============================================================================
-- Hồ sơ cá nhân (CV) + điểm bài nộp
-- Áp cho volume PostgreSQL đã có dữ liệu (schema.sql đã cập nhật cho volume mới).
-- Chạy:
--   docker cp database\migrations\20261124_ho_so_ca_nhan_va_diem_bai_nop.sql ojt_pg:/tmp/m.sql
--   docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/m.sql
-- =============================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS ho_so_ca_nhan (
    ma_ho_so_ca_nhan CHAR(36) PRIMARY KEY,
    ma_sinh_vien CHAR(36) NOT NULL,
    tieu_de VARCHAR(150) NOT NULL,
    vi_tri_mong_muon VARCHAR(150),
    thu_gioi_thieu VARCHAR(2000),
    url_file_cv VARCHAR(255),
    ky_nang TEXT NOT NULL DEFAULT '[]',
    kinh_nghiem TEXT NOT NULL DEFAULT '[]',
    chung_chi TEXT NOT NULL DEFAULT '[]',
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

ALTER TABLE ho_so_ung_tuyen ADD COLUMN IF NOT EXISTS ma_ho_so_ca_nhan CHAR(36);

ALTER TABLE bai_nop ADD COLUMN IF NOT EXISTS diem NUMERIC(5,2);
ALTER TABLE bai_nop ADD COLUMN IF NOT EXISTS nguoi_cham CHAR(36);
ALTER TABLE bai_nop ADD COLUMN IF NOT EXISTS ngay_cham TIMESTAMPTZ;

-- Ràng buộc (thêm 1 lần)
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_ho_so_ca_nhan_ma_sinh_vien') THEN
        ALTER TABLE ho_so_ca_nhan ADD CONSTRAINT fk_ho_so_ca_nhan_ma_sinh_vien
            FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_ho_so_ung_tuyen_ma_ho_so_ca_nhan') THEN
        ALTER TABLE ho_so_ung_tuyen ADD CONSTRAINT fk_ho_so_ung_tuyen_ma_ho_so_ca_nhan
            FOREIGN KEY (ma_ho_so_ca_nhan) REFERENCES ho_so_ca_nhan(ma_ho_so_ca_nhan);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_bai_nop_nguoi_cham') THEN
        ALTER TABLE bai_nop ADD CONSTRAINT fk_bai_nop_nguoi_cham
            FOREIGN KEY (nguoi_cham) REFERENCES nguoi_dung(ma_nguoi_dung);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'ck_bai_nop_diem') THEN
        ALTER TABLE bai_nop ADD CONSTRAINT ck_bai_nop_diem CHECK (diem IS NULL OR (diem >= 0 AND diem <= 10));
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS ix_ho_so_ca_nhan_ma_sinh_vien ON ho_so_ca_nhan(ma_sinh_vien);

COMMIT;
