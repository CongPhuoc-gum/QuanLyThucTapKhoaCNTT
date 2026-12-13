-- ============================================================================
-- Mã học phần QLDT / CTĐT + khoa áp dụng (Đợt 0 — dọn nền)
-- Chạy trên volume đã có dữ liệu:
--   docker cp database\migrations\20261213_ma_hoc_phan_qldt.sql ojt_pg:/tmp/
--   docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/20261213_ma_hoc_phan_qldt.sql
--
-- Chỉ bổ sung cột cho bảng hoc_phan hiện có (34 bảng giữ nguyên, không phá
-- ràng buộc ux_hoc_phan_ten_loai cũ) + backfill mã cho 2 học phần seed chuẩn.
-- ============================================================================

BEGIN;

ALTER TABLE hoc_phan ADD COLUMN IF NOT EXISTS ma_qldt VARCHAR(20);
ALTER TABLE hoc_phan ADD COLUMN IF NOT EXISTS ma_ctdt VARCHAR(20);
ALTER TABLE hoc_phan ADD COLUMN IF NOT EXISTS khoa_ap_dung VARCHAR(100);

CREATE UNIQUE INDEX IF NOT EXISTS ux_hoc_phan_ma_qldt
    ON hoc_phan(ma_qldt) WHERE da_xoa = FALSE AND ma_qldt IS NOT NULL;

-- Mở rộng partial unique cũ theo khoa áp dụng (cùng tên/loại/kỳ/năm nhưng khác
-- khoa vẫn phân biệt được); giữ nguyên WHERE da_xoa = FALSE như bản cũ.
DROP INDEX IF EXISTS ux_hoc_phan_ten_loai;
CREATE UNIQUE INDEX ux_hoc_phan_ten_loai
    ON hoc_phan(ten_hoc_phan, loai_mon, hoc_ky, nam_hoc, khoa_ap_dung)
    WHERE da_xoa = FALSE;

-- Backfill 2 học phần seed chuẩn (HKDN / TTTN CNTT, 3 TC) — cập nhật tại chỗ,
-- giữ nguyên UUID/PK cũ.
UPDATE hoc_phan
SET ma_qldt = '5505333', ma_ctdt = 'KD505133', khoa_ap_dung = 'CNTT', so_tin_chi = 3
WHERE ma_hoc_phan = 'abababab-0000-0000-0000-000000000001';

UPDATE hoc_phan
SET ma_qldt = '5505327', ma_ctdt = 'KD505327', khoa_ap_dung = 'CNTT', so_tin_chi = 3
WHERE ma_hoc_phan = 'abababab-0000-0000-0000-000000000002';

-- HKDN khóa 2026 (chưa có mã CTĐT trong dữ liệu được cung cấp → để NULL).
INSERT INTO hoc_phan (ma_hoc_phan, ten_hoc_phan, loai_mon, hoc_ky, nam_hoc, ma_qldt, ma_ctdt, khoa_ap_dung, so_tin_chi, mo_ta)
VALUES
    ('abababab-0000-0000-0000-000000000003', 'Học kỳ doanh nghiệp khóa 2026', 'HocKyDoanhNghiep', NULL, NULL,
     '5516103', NULL, 'CNTT', 3, 'Học kỳ doanh nghiệp dành cho khóa nhập học 2026.')
ON CONFLICT (ma_hoc_phan) DO NOTHING;

COMMIT;
