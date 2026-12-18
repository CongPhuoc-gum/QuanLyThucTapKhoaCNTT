-- Bài nộp: file tải lên thật (bytea) thay cho việc chỉ dán đường dẫn file.
ALTER TABLE bai_nop
    ADD COLUMN IF NOT EXISTS content_type VARCHAR(100),
    ADD COLUMN IF NOT EXISTS du_lieu BYTEA;
