-- Migration 20261223: danh mục ngành của trường + cột ma_nganh (sinh_vien, bai_tuyen_dung)
-- và đổi tên hiển thị CNTT/Công nghệ thông tin -> Công nghệ số trong danh mục học phần.
-- Nguồn danh sách ngành: https://ute.udn.vn/GioiThieu/7/Tong-quan-cac-chuyen-nganh.aspx (CTĐT 2022)

CREATE TABLE IF NOT EXISTS nganh (
    ma_nganh CHAR(36) PRIMARY KEY,
    ten_nganh VARCHAR(150) NOT NULL,
    ten_khoa VARCHAR(150),
    thu_tu INT NOT NULL DEFAULT 0,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_nganh_ten
    ON nganh (ten_nganh) WHERE da_xoa = FALSE;

ALTER TABLE sinh_vien ADD COLUMN IF NOT EXISTS ma_nganh CHAR(36);
ALTER TABLE bai_tuyen_dung ADD COLUMN IF NOT EXISTS ma_nganh CHAR(36);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_sinh_vien_nganh') THEN
        ALTER TABLE sinh_vien ADD CONSTRAINT fk_sinh_vien_nganh
            FOREIGN KEY (ma_nganh) REFERENCES nganh (ma_nganh) ON DELETE SET NULL;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_bai_nganh') THEN
        ALTER TABLE bai_tuyen_dung ADD CONSTRAINT fk_bai_nganh
            FOREIGN KEY (ma_nganh) REFERENCES nganh (ma_nganh) ON DELETE SET NULL;
    END IF;
END $$;

INSERT INTO nganh (ma_nganh, ten_nganh, ten_khoa, thu_tu) VALUES
    ('a17a0000-0000-0000-0000-000000000001', 'Công nghệ Kỹ thuật Cơ khí', 'Khoa Cơ khí', 1),
    ('a17a0000-0000-0000-0000-000000000002', 'Công nghệ Kỹ thuật Ô tô', 'Khoa Cơ khí', 2),
    ('a17a0000-0000-0000-0000-000000000003', 'Công nghệ Kỹ thuật Nhiệt', 'Khoa Cơ khí', 3),
    ('a17a0000-0000-0000-0000-000000000004', 'Công nghệ Kỹ thuật Cơ Điện tử', 'Khoa Cơ khí', 4),
    ('a17a0000-0000-0000-0000-000000000005', 'Công nghệ Kỹ thuật Điện - Điện tử', 'Khoa Điện - Điện tử', 5),
    ('a17a0000-0000-0000-0000-000000000006', 'Công nghệ Kỹ thuật Điện tử - Viễn thông', 'Khoa Điện - Điện tử', 6),
    ('a17a0000-0000-0000-0000-000000000007', 'Công nghệ Kỹ thuật Điều khiển và Tự động hóa', 'Khoa Điện - Điện tử', 7),
    ('a17a0000-0000-0000-0000-000000000008', 'Công nghệ số', 'Khoa Công nghệ số', 8),
    ('a17a0000-0000-0000-0000-000000000009', 'Công nghệ Kỹ thuật Xây dựng', 'Khoa Kỹ thuật Xây dựng', 9),
    ('a17a0000-0000-0000-0000-000000000010', 'Công nghệ Kỹ thuật Giao thông', 'Khoa Kỹ thuật Xây dựng', 10),
    ('a17a0000-0000-0000-0000-000000000011', 'Kỹ thuật Cơ sở Hạ tầng', 'Khoa Kỹ thuật Xây dựng', 11),
    ('a17a0000-0000-0000-0000-000000000012', 'Công nghệ kỹ thuật Kiến trúc', 'Khoa Kỹ thuật Xây dựng', 12),
    ('a17a0000-0000-0000-0000-000000000013', 'Công nghệ Kỹ thuật Môi trường', 'Khoa Công nghệ Hóa học - Môi trường', 13),
    ('a17a0000-0000-0000-0000-000000000014', 'Kỹ thuật Thực phẩm', 'Khoa Công nghệ Hóa học - Môi trường', 14),
    ('a17a0000-0000-0000-0000-000000000015', 'Công nghệ Vật liệu', 'Khoa Công nghệ Hóa học - Môi trường', 15),
    ('a17a0000-0000-0000-0000-000000000016', 'Sinh học ứng dụng', 'Khoa Công nghệ Hóa học - Môi trường', 16),
    ('a17a0000-0000-0000-0000-000000000017', 'Sư phạm Kỹ thuật công nghiệp', 'Khoa Sư phạm Công nghiệp', 17)
ON CONFLICT (ma_nganh) DO NOTHING;

-- Đổi tên khoa hiển thị: CNTT / Công nghệ thông tin -> Công nghệ số (tên học phần + mã khoa áp dụng)
UPDATE hoc_phan
SET ten_hoc_phan = REPLACE(REPLACE(ten_hoc_phan, 'Công nghệ thông tin', 'Công nghệ số'), 'CNTT', 'Công nghệ số'),
    khoa_ap_dung = CASE WHEN khoa_ap_dung = 'CNTT' THEN 'CNS' ELSE khoa_ap_dung END,
    ngay_sua = CURRENT_TIMESTAMP
WHERE ten_hoc_phan LIKE '%CNTT%' OR ten_hoc_phan LIKE '%Công nghệ thông tin%' OR khoa_ap_dung = 'CNTT';
