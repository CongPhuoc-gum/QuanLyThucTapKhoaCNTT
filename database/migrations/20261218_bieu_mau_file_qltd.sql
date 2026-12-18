-- Biểu mẫu: file thật (bytea) + bản riêng theo đợt; học phần: ngày hiệu lực QLDT.
-- Áp dụng cho DB đã có dữ liệu (volume/Neon cũ dùng file này; volume mới dùng schema.sql).

ALTER TABLE hoc_phan
    ADD COLUMN IF NOT EXISTS ngay_hieu_luc DATE;

ALTER TABLE bieu_mau
    ADD COLUMN IF NOT EXISTS ma_dot CHAR(36),
    ADD COLUMN IF NOT EXISTS ten_file VARCHAR(255),
    ADD COLUMN IF NOT EXISTS content_type VARCHAR(100),
    ADD COLUMN IF NOT EXISTS kich_thuoc BIGINT,
    ADD COLUMN IF NOT EXISTS du_lieu BYTEA;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'fk_bieu_mau_ma_dot'
    ) THEN
        ALTER TABLE bieu_mau
            ADD CONSTRAINT fk_bieu_mau_ma_dot
            FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS idx_bieu_mau_ma_dot ON bieu_mau(ma_dot) WHERE da_xoa = FALSE;

-- Mục biểu mẫu theo loại đợt/học phần (HKDN / TTTN / TTCM…) + cột ma_muc cho bieu_mau.
CREATE TABLE IF NOT EXISTS muc_bieu_mau (
    ma_muc CHAR(36) PRIMARY KEY,
    ten_muc VARCHAR(150) NOT NULL,
    loai_mon VARCHAR(30),
    mo_ta VARCHAR(500),
    thu_tu INT NOT NULL DEFAULT 0,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

ALTER TABLE bieu_mau
    ADD COLUMN IF NOT EXISTS ma_muc CHAR(36);

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'fk_bieu_mau_ma_muc'
    ) THEN
        ALTER TABLE bieu_mau
            ADD CONSTRAINT fk_bieu_mau_ma_muc
            FOREIGN KEY (ma_muc) REFERENCES muc_bieu_mau(ma_muc);
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS idx_bieu_mau_ma_muc ON bieu_mau(ma_muc) WHERE da_xoa = FALSE;

INSERT INTO muc_bieu_mau (ma_muc, ten_muc, loai_mon, mo_ta, thu_tu) VALUES
('d1e10000-0000-0000-0000-000000000001', 'Học kỳ doanh nghiệp', 'HocKyDoanhNghiep', 'Biểu mẫu tổ chức Học kỳ doanh nghiệp (PL.04–PL.07, BM.05).', 1),
('d1e10000-0000-0000-0000-000000000002', 'Thực tập tốt nghiệp', 'ThucTapTotNghiep', 'Biểu mẫu tổ chức Thực tập tốt nghiệp.', 2),
('d1e10000-0000-0000-0000-000000000003', 'Thực tập chuyên môn (TTCM)', 'TTCM', 'Biểu mẫu Thực tập chuyên môn theo chủ đề.', 3)
ON CONFLICT (ma_muc) DO NOTHING;

-- Biểu mẫu PL/BM hiện có đều là của Học kỳ doanh nghiệp.
UPDATE bieu_mau
SET ma_muc = 'd1e10000-0000-0000-0000-000000000001'
WHERE ma_muc IS NULL AND (ten_bieu_mau LIKE 'PL.%' OR ten_bieu_mau LIKE 'BM.%');
