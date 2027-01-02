-- Gắn cố định học phần QLDT với từng đợt OJT để không phải đoán qua số lượng đăng ký.
-- Mỗi đợt tương ứng 1 học phần (HKDN / TTTN / TTCM); 1 SV có thể đăng ký nhiều đợt khác nhau trong cùng học kỳ.
ALTER TABLE dot_ojt ADD COLUMN IF NOT EXISTS ma_hoc_phan CHAR(36) REFERENCES hoc_phan(ma_hoc_phan);

-- Backfill từ dang_ky_mon: lấy học phần có nhiều sinh viên đăng ký nhất trong đợt.
UPDATE dot_ojt d
SET ma_hoc_phan = x.ma_hoc_phan
FROM (
    SELECT DISTINCT ON (ma_dot) ma_dot, ma_hoc_phan
    FROM (
        SELECT ma_dot, ma_hoc_phan, COUNT(*) AS so_luong
        FROM dang_ky_mon
        WHERE da_xoa = FALSE
        GROUP BY ma_dot, ma_hoc_phan
    ) t
    ORDER BY ma_dot, so_luong DESC
) x
WHERE d.ma_dot = x.ma_dot AND d.ma_hoc_phan IS NULL;

CREATE INDEX IF NOT EXISTS idx_dot_ojt_ma_hoc_phan ON dot_ojt(ma_hoc_phan) WHERE ma_hoc_phan IS NOT NULL;
