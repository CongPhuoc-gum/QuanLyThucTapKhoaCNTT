-- Cho phép mở nhiều học phần (HKDN / TTTN / TTCM) trong cùng một học kỳ / năm học
-- miễn là tên đợt khác nhau (tên mặc định được sinh từ tên học phần liên kết QLDT).
-- Thay ràng buộc toàn phần UNIQUE (hoc_ky, nam_hoc) bằng UNIQUE (hoc_ky, nam_hoc, ten_dot).
ALTER TABLE dot_ojt DROP CONSTRAINT IF EXISTS uk_dot_ojt_hoc_ky_nam_hoc;
ALTER TABLE dot_ojt ADD CONSTRAINT uk_dot_ojt_hoc_ky_nam_hoc_ten_dot UNIQUE (hoc_ky, nam_hoc, ten_dot);
