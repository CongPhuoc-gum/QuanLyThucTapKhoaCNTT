-- ============================================================================
-- Đợt 3A: bảng diem_thanh_phan + bỏ GENERATED diem_tong (giữ nguyên giá trị cũ)
--         + dot_ojt.han_nop_diem (chạy SAU 20261213_phancong_donsv.sql)
--   docker cp database\migrations\20261213_diem_thanh_phan.sql ojt_pg:/tmp/
--   docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/20261213_diem_thanh_phan.sql
--
-- Bảng 39 -> 40. Idempotent + 1 transaction.
-- *** Áp migration này TRƯỚC khi deploy backend Đợt 3A. ***
-- ============================================================================

BEGIN;

-- 1) Hạn nộp điểm của đợt (NULL = chưa đặt hạn, nhập điểm bình thường).
ALTER TABLE dot_ojt ADD COLUMN IF NOT EXISTS han_nop_diem TIMESTAMPTZ;

-- 2) Bảng điểm thành phần tùy chỉnh (UNIQUE toàn phần như danh_gia_*).
CREATE TABLE IF NOT EXISTS diem_thanh_phan (
    ma_diem_thanh_phan CHAR(36) PRIMARY KEY,
    ma_diem_tong_ket CHAR(36) NOT NULL,
    ma_thanh_phan CHAR(36) NOT NULL,
    ma_nguoi_nhap CHAR(36),
    diem NUMERIC(5,2) NOT NULL CHECK (diem BETWEEN 0 AND 100),
    ghi_chu VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_diem_thanh_phan_ma_diem_tong_ket') THEN
        ALTER TABLE diem_thanh_phan ADD CONSTRAINT fk_diem_thanh_phan_ma_diem_tong_ket
            FOREIGN KEY (ma_diem_tong_ket) REFERENCES diem_tong_ket(ma_diem) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_diem_thanh_phan_ma_thanh_phan') THEN
        ALTER TABLE diem_thanh_phan ADD CONSTRAINT fk_diem_thanh_phan_ma_thanh_phan
            FOREIGN KEY (ma_thanh_phan) REFERENCES dot_thanh_phan_diem(ma_thanh_phan_diem);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_diem_thanh_phan_ma_nguoi_nhap') THEN
        ALTER TABLE diem_thanh_phan ADD CONSTRAINT fk_diem_thanh_phan_ma_nguoi_nhap
            FOREIGN KEY (ma_nguoi_nhap) REFERENCES nguoi_dung(ma_nguoi_dung);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'uk_diem_thanh_phan_diem_thanh_phan') THEN
        ALTER TABLE diem_thanh_phan ADD CONSTRAINT uk_diem_thanh_phan_diem_thanh_phan
            UNIQUE (ma_diem_tong_ket, ma_thanh_phan);
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS idx_diem_thanh_phan_diem ON diem_thanh_phan(ma_diem_tong_ket) WHERE da_xoa = FALSE;

-- 3) Bỏ GENERATED diem_tong nhưng GIỮ NGUYÊN giá trị cũ chính xác từng bản ghi:
--    đổi tên cột GENERATED -> legacy, thêm cột thường mới, copy ngược, bỏ cột cũ.
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = 'diem_tong_ket'
          AND column_name = 'diem_tong'
          AND is_generated = 'ALWAYS'
    ) THEN
        ALTER TABLE diem_tong_ket RENAME COLUMN diem_tong TO diem_tong_legacy;
        ALTER TABLE diem_tong_ket ADD COLUMN diem_tong NUMERIC(5,2);
        UPDATE diem_tong_ket SET diem_tong = diem_tong_legacy;
        ALTER TABLE diem_tong_ket DROP COLUMN diem_tong_legacy;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'chk_diem_tong_ket_diem_tong') THEN
        ALTER TABLE diem_tong_ket ADD CONSTRAINT chk_diem_tong_ket_diem_tong
            CHECK (diem_tong IS NULL OR diem_tong BETWEEN 0 AND 100);
    END IF;
END $$;

COMMIT;
