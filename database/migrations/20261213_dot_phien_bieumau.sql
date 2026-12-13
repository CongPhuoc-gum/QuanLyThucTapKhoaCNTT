-- ============================================================================
-- Đợt 2A: nền đợt/phiên/biểu mẫu (gộp 1 file, chạy SAU 20261213_de_xuat_doanh_nghiep.sql)
--   docker cp database\migrations\20261213_dot_phien_bieumau.sql ojt_pg:/tmp/
--   docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/20261213_dot_phien_bieumau.sql
--
-- Bảng 35 -> 37 (+dot_thanh_phan_diem, +bieu_mau). Idempotent + 1 transaction.
-- Lưu ý: phien_ojt.ma_don_sv chỉ thêm cột nullable ở đợt này — FK tới don_sv thêm ở Đợt 2B.
-- *** Áp migration này TRƯỚC khi deploy backend Đợt 2A. ***
-- ============================================================================

BEGIN;

-- A1: ngay_chot_danh_sach đã có từ schema gốc ở đa số volume; thêm IF NOT EXISTS cho an toàn.
ALTER TABLE dot_ojt ADD COLUMN IF NOT EXISTS ngay_chot_danh_sach DATE;

-- A4: trọng số động của đợt (chỉ lưu cấu hình, công thức điểm đổi ở Đợt 3).
CREATE TABLE IF NOT EXISTS dot_thanh_phan_diem (
    ma_thanh_phan_diem CHAR(36) PRIMARY KEY,
    ma_dot CHAR(36) NOT NULL,
    ten_thanh_phan VARCHAR(150) NOT NULL,
    loai_nguoi_cham VARCHAR(20) NOT NULL CHECK (loai_nguoi_cham IN ('DoanhNghiep','GiangVienHD','HoiDong','TruongBoMon')),
    trong_so INT NOT NULL CHECK (trong_so > 0 AND trong_so <= 100),
    thu_tu INT NOT NULL DEFAULT 0,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_dot_thanh_phan_ma_dot') THEN
        ALTER TABLE dot_thanh_phan_diem ADD CONSTRAINT fk_dot_thanh_phan_ma_dot
            FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
    END IF;
END $$;

CREATE UNIQUE INDEX IF NOT EXISTS ux_dot_thanh_phan_ten
    ON dot_thanh_phan_diem(ma_dot, ten_thanh_phan) WHERE da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_dot_thanh_phan_dot
    ON dot_thanh_phan_diem(ma_dot) WHERE da_xoa = FALSE;

-- Backfill mặc định cho đợt cũ chưa có cấu hình: DoanhNghiep 30 + GiangVienHD 70
-- (khớp snapshot trọng số cũ trên dot_ojt/diem_tong_ket — GENERATED chưa đổi ở đợt này).
INSERT INTO dot_thanh_phan_diem (ma_thanh_phan_diem, ma_dot, ten_thanh_phan, loai_nguoi_cham, trong_so, thu_tu)
SELECT md5(d.ma_dot || ':tp1'), d.ma_dot, 'Doanh nghiệp chấm', 'DoanhNghiep', 30, 1
FROM dot_ojt d
WHERE d.da_xoa = FALSE
  AND NOT EXISTS (SELECT 1 FROM dot_thanh_phan_diem t WHERE t.ma_dot = d.ma_dot AND t.da_xoa = FALSE);

INSERT INTO dot_thanh_phan_diem (ma_thanh_phan_diem, ma_dot, ten_thanh_phan, loai_nguoi_cham, trong_so, thu_tu)
SELECT md5(d.ma_dot || ':tp2'), d.ma_dot, 'Giảng viên hướng dẫn', 'GiangVienHD', 70, 2
FROM dot_ojt d
WHERE d.da_xoa = FALSE
  AND NOT EXISTS (SELECT 1 FROM dot_thanh_phan_diem t WHERE t.ma_dot = d.ma_dot AND t.loai_nguoi_cham = 'GiangVienHD' AND t.da_xoa = FALSE);

-- B1/B2: phiên chính/phụ — backfill dữ liệu cũ = phiên chính.
ALTER TABLE phien_ojt ADD COLUMN IF NOT EXISTS la_phien_chinh BOOLEAN NOT NULL DEFAULT TRUE;
ALTER TABLE phien_ojt ADD COLUMN IF NOT EXISTS ma_don_sv CHAR(36);

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'uk_phien_ojt_sinh_vien_dot') THEN
        ALTER TABLE phien_ojt DROP CONSTRAINT uk_phien_ojt_sinh_vien_dot;
    END IF;
END $$;

CREATE UNIQUE INDEX IF NOT EXISTS ux_phien_chinh_sv_dot
    ON phien_ojt(ma_sinh_vien, ma_dot) WHERE la_phien_chinh AND da_xoa = FALSE;
CREATE INDEX IF NOT EXISTS idx_phien_ojt_sv_dot
    ON phien_ojt(ma_sinh_vien, ma_dot) WHERE da_xoa = FALSE;

-- B5: cờ phỏng vấn của tin + nguồn tiếp nhận hồ sơ.
ALTER TABLE bai_tuyen_dung ADD COLUMN IF NOT EXISTS can_phong_van BOOLEAN NOT NULL DEFAULT TRUE;
ALTER TABLE ho_so_ung_tuyen ADD COLUMN IF NOT EXISTS nguon_tiep_nhan VARCHAR(30);

-- D1: danh mục biểu mẫu (link ngoài giai đoạn này).
CREATE TABLE IF NOT EXISTS bieu_mau (
    ma_bieu_mau CHAR(36) PRIMARY KEY,
    ten_bieu_mau VARCHAR(150) NOT NULL,
    loai VARCHAR(20) NOT NULL CHECK (loai IN ('KeHoach','NhatKy','BaoCao','DanhGiaDn','GiayGioiThieu')),
    file_url VARCHAR(255),
    ghi_chu VARCHAR(500),
    thu_tu INT NOT NULL DEFAULT 0,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

INSERT INTO bieu_mau (ma_bieu_mau, ten_bieu_mau, loai, file_url, ghi_chu, thu_tu) VALUES
    ('b1e10000-0000-0000-0000-000000000001', 'PL.04 — Kế hoạch thực tập', 'KeHoach', NULL, 'Link biểu mẫu do Khoa cung cấp (chưa có — bổ sung sau).', 1),
    ('b1e10000-0000-0000-0000-000000000002', 'PL.05 — Nhật ký thực tập', 'NhatKy', NULL, 'Link biểu mẫu do Khoa cung cấp (chưa có — bổ sung sau).', 2),
    ('b1e10000-0000-0000-0000-000000000003', 'PL.06 — Báo cáo thực tập', 'BaoCao', NULL, 'Link biểu mẫu do Khoa cung cấp (chưa có — bổ sung sau).', 3),
    ('b1e10000-0000-0000-0000-000000000004', 'PL.07 — Phiếu chấm điểm doanh nghiệp', 'DanhGiaDn', NULL, 'Link biểu mẫu do Khoa cung cấp (chưa có — bổ sung sau).', 4),
    ('b1e10000-0000-0000-0000-000000000005', 'BM.05 — Giấy giới thiệu', 'GiayGioiThieu', NULL, 'Link biểu mẫu do Khoa cung cấp (chưa có — bổ sung sau).', 5)
ON CONFLICT (ma_bieu_mau) DO NOTHING;

-- D2: lịch báo cáo — GVHD riêng + biểu mẫu; thay UNIQUE toàn phần bằng 2 partial.
ALTER TABLE lich_bao_cao ADD COLUMN IF NOT EXISTS ma_giang_vien CHAR(36);
ALTER TABLE lich_bao_cao ADD COLUMN IF NOT EXISTS ma_bieu_mau CHAR(36);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_lich_bao_cao_ma_giang_vien') THEN
        ALTER TABLE lich_bao_cao ADD CONSTRAINT fk_lich_bao_cao_ma_giang_vien
            FOREIGN KEY (ma_giang_vien) REFERENCES giang_vien(ma_giang_vien);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_lich_bao_cao_ma_bieu_mau') THEN
        ALTER TABLE lich_bao_cao ADD CONSTRAINT fk_lich_bao_cao_ma_bieu_mau
            FOREIGN KEY (ma_bieu_mau) REFERENCES bieu_mau(ma_bieu_mau);
    END IF;
    IF EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'uk_lich_bao_cao_ma_dot_loai') THEN
        ALTER TABLE lich_bao_cao DROP CONSTRAINT uk_lich_bao_cao_ma_dot_loai;
    END IF;
END $$;

CREATE UNIQUE INDEX IF NOT EXISTS ux_lich_chung_dot_loai
    ON lich_bao_cao(ma_dot, loai) WHERE ma_giang_vien IS NULL AND da_xoa = FALSE;
CREATE UNIQUE INDEX IF NOT EXISTS ux_lich_rieng_dot_loai_gv
    ON lich_bao_cao(ma_dot, loai, ma_giang_vien) WHERE ma_giang_vien IS NOT NULL AND da_xoa = FALSE;

COMMIT;
