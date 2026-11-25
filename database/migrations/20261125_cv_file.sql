-- 2026-11-25: Upload file CV (PDF) thay cho link Google Drive.
-- - ten_file_cv / loai_file_cv / kich_thuoc_file_cv: thông tin file gốc.
-- - du_lieu_file_cv: nội dung PDF (bytea), tải qua endpoint riêng để không
--   làm nặng danh sách hồ sơ. url_file_cv giữ lại cho dữ liệu cũ.
-- Chạy trên volume cũ; volume mới đã có sẵn trong database/schema.sql.

ALTER TABLE ho_so_ca_nhan ADD COLUMN IF NOT EXISTS ten_file_cv VARCHAR(255);
ALTER TABLE ho_so_ca_nhan ADD COLUMN IF NOT EXISTS loai_file_cv VARCHAR(100);
ALTER TABLE ho_so_ca_nhan ADD COLUMN IF NOT EXISTS kich_thuoc_file_cv INT;
ALTER TABLE ho_so_ca_nhan ADD COLUMN IF NOT EXISTS du_lieu_file_cv BYTEA;
