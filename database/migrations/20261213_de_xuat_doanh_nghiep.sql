-- ============================================================================
-- Đề xuất doanh nghiệp + cột nguon_goc cho doanh_nghiep (Đợt 1)
-- Chạy trên volume đã có dữ liệu (sau 20261213_ma_hoc_phan_qldt.sql):
--   docker cp database\migrations\20261213_de_xuat_doanh_nghiep.sql ojt_pg:/tmp/
--   docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/20261213_de_xuat_doanh_nghiep.sql
--
-- Bảng thứ 35: 34 → 35. Chỉ thêm bảng/cột mới, không phá ràng buộc cũ.
-- doanh_nghiep.nguon_goc: đường tạo cũ giữ NULL, đường từ đề xuất ghi 'DeXuat'.
-- *** Áp migration này TRƯỚC khi deploy backend Đợt 1 (EF truy vấn cột mới). ***
-- ============================================================================

BEGIN;

ALTER TABLE doanh_nghiep ADD COLUMN IF NOT EXISTS nguon_goc VARCHAR(20);

CREATE TABLE IF NOT EXISTS de_xuat_doanh_nghiep (
    ma_de_xuat CHAR(36) PRIMARY KEY,
    ma_nguoi_de_xuat CHAR(36) NOT NULL,
    ten_doanh_nghiep VARCHAR(150) NOT NULL,
    ma_so_thue VARCHAR(15) NOT NULL,
    dia_chi VARCHAR(255),
    email_lien_he VARCHAR(100),
    dien_thoai_lien_he VARCHAR(15),
    nguoi_lien_he VARCHAR(150),
    website VARCHAR(200),
    ho_ten_hr VARCHAR(100) NOT NULL,
    email_hr VARCHAR(150) NOT NULL,
    dien_thoai_hr VARCHAR(15),
    ho_ten_mentor VARCHAR(100),
    email_mentor VARCHAR(150),
    dien_thoai_mentor VARCHAR(15),
    so_sv_du_kien INT CHECK (so_sv_du_kien IS NULL OR so_sv_du_kien >= 0),
    ghi_chu VARCHAR(500),
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'ChoDuyet'
        CHECK (trang_thai IN ('ChoDuyet','DaDuyet','DaTuChoi')),
    ma_nguoi_duyet CHAR(36),
    ngay_duyet TIMESTAMPTZ,
    ly_do_tu_choi VARCHAR(500),
    ma_doanh_nghiep CHAR(36),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_de_xuat_ma_nguoi_de_xuat') THEN
        ALTER TABLE de_xuat_doanh_nghiep ADD CONSTRAINT fk_de_xuat_ma_nguoi_de_xuat
            FOREIGN KEY (ma_nguoi_de_xuat) REFERENCES nguoi_dung(ma_nguoi_dung);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_de_xuat_ma_nguoi_duyet') THEN
        ALTER TABLE de_xuat_doanh_nghiep ADD CONSTRAINT fk_de_xuat_ma_nguoi_duyet
            FOREIGN KEY (ma_nguoi_duyet) REFERENCES nguoi_dung(ma_nguoi_dung);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_de_xuat_ma_doanh_nghiep') THEN
        ALTER TABLE de_xuat_doanh_nghiep ADD CONSTRAINT fk_de_xuat_ma_doanh_nghiep
            FOREIGN KEY (ma_doanh_nghiep) REFERENCES doanh_nghiep(ma_doanh_nghiep);
    END IF;
END $$;

CREATE UNIQUE INDEX IF NOT EXISTS ux_de_xuat_ma_doanh_nghiep
    ON de_xuat_doanh_nghiep(ma_doanh_nghiep)
    WHERE ma_doanh_nghiep IS NOT NULL AND da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_de_xuat_nguoi_de_xuat
    ON de_xuat_doanh_nghiep(ma_nguoi_de_xuat) WHERE da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_de_xuat_trang_thai
    ON de_xuat_doanh_nghiep(trang_thai) WHERE da_xoa = FALSE;

COMMIT;
