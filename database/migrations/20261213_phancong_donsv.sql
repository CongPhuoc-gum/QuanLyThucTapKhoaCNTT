-- ============================================================================
-- Đợt 2B: phân công + xin thêm slot + đơn SV (chạy SAU 20261213_dot_phien_bieumau.sql)
--   docker cp database\migrations\20261213_phancong_donsv.sql ojt_pg:/tmp/
--   docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/20261213_phancong_donsv.sql
--
-- Bảng 37 -> 39 (+yeu_cau_them_slot, +don_sv). Idempotent + 1 transaction.
-- FK phien_ojt.ma_don_sv -> don_sv thêm tại đợt này (2A chỉ có cột).
-- *** Áp migration này TRƯỚC khi deploy backend Đợt 2B. ***
-- ============================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS yeu_cau_them_slot (
    ma_yeu_cau CHAR(36) PRIMARY KEY,
    ma_bai CHAR(36) NOT NULL,
    ma_dot CHAR(36) NOT NULL,
    ma_nguoi_gui CHAR(36) NOT NULL,
    so_luong_can_them INT NOT NULL CHECK (so_luong_can_them > 0),
    ghi_chu VARCHAR(500),
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'ChoPhanHoi' CHECK (trang_thai IN ('ChoPhanHoi','DaChapNhan','DaTuChoi')),
    so_luong_them_thuc_te INT CHECK (so_luong_them_thuc_te IS NULL OR so_luong_them_thuc_te > 0),
    ly_do_tu_choi VARCHAR(500),
    ma_nguoi_phan_hoi CHAR(36),
    ngay_phan_hoi TIMESTAMPTZ,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS don_sv (
    ma_don CHAR(36) PRIMARY KEY,
    ma_sinh_vien CHAR(36) NOT NULL,
    ma_dot CHAR(36) NOT NULL,
    loai_don VARCHAR(20) NOT NULL CHECK (loai_don IN ('DoiCho','LamThemDNThu2')),
    ma_phien_hien_tai CHAR(36),
    ma_bai_dn_moi CHAR(36),
    ten_dn_moi VARCHAR(150),
    ly_do VARCHAR(1000) NOT NULL,
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'ChoDuyet' CHECK (trang_thai IN ('ChoDuyet','DaDuyet','DaTuChoi')),
    ma_nguoi_duyet CHAR(36),
    ngay_duyet TIMESTAMPTZ,
    ly_do_tu_choi VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_yeu_cau_ma_bai') THEN
        ALTER TABLE yeu_cau_them_slot ADD CONSTRAINT fk_yeu_cau_ma_bai
            FOREIGN KEY (ma_bai) REFERENCES bai_tuyen_dung(ma_bai) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_yeu_cau_ma_dot') THEN
        ALTER TABLE yeu_cau_them_slot ADD CONSTRAINT fk_yeu_cau_ma_dot
            FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_yeu_cau_ma_nguoi_gui') THEN
        ALTER TABLE yeu_cau_them_slot ADD CONSTRAINT fk_yeu_cau_ma_nguoi_gui
            FOREIGN KEY (ma_nguoi_gui) REFERENCES nguoi_dung(ma_nguoi_dung);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_yeu_cau_ma_nguoi_phan_hoi') THEN
        ALTER TABLE yeu_cau_them_slot ADD CONSTRAINT fk_yeu_cau_ma_nguoi_phan_hoi
            FOREIGN KEY (ma_nguoi_phan_hoi) REFERENCES nguoi_dung(ma_nguoi_dung);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_don_sv_ma_sinh_vien') THEN
        ALTER TABLE don_sv ADD CONSTRAINT fk_don_sv_ma_sinh_vien
            FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_don_sv_ma_dot') THEN
        ALTER TABLE don_sv ADD CONSTRAINT fk_don_sv_ma_dot
            FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_don_sv_ma_phien_hien_tai') THEN
        ALTER TABLE don_sv ADD CONSTRAINT fk_don_sv_ma_phien_hien_tai
            FOREIGN KEY (ma_phien_hien_tai) REFERENCES phien_ojt(ma_phien);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_don_sv_ma_bai_dn_moi') THEN
        ALTER TABLE don_sv ADD CONSTRAINT fk_don_sv_ma_bai_dn_moi
            FOREIGN KEY (ma_bai_dn_moi) REFERENCES bai_tuyen_dung(ma_bai);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_don_sv_ma_nguoi_duyet') THEN
        ALTER TABLE don_sv ADD CONSTRAINT fk_don_sv_ma_nguoi_duyet
            FOREIGN KEY (ma_nguoi_duyet) REFERENCES nguoi_dung(ma_nguoi_dung);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_phien_ojt_ma_don_sv') THEN
        ALTER TABLE phien_ojt ADD CONSTRAINT fk_phien_ojt_ma_don_sv
            FOREIGN KEY (ma_don_sv) REFERENCES don_sv(ma_don);
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS idx_yeu_cau_them_slot_bai
    ON yeu_cau_them_slot(ma_bai) WHERE da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_yeu_cau_them_slot_dot
    ON yeu_cau_them_slot(ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_don_sv_sv_dot_loai
    ON don_sv(ma_sinh_vien, ma_dot, loai_don) WHERE da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_don_sv_trang_thai
    ON don_sv(trang_thai) WHERE da_xoa = FALSE;

COMMIT;
