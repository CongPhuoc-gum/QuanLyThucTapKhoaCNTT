-- 24/12/2026: cách tạo CV thứ 2 — gắn link hồ sơ năng lực số (giữ song song file PDF/nội dung web).
ALTER TABLE ho_so_ca_nhan ADD COLUMN IF NOT EXISTS url_ho_so_nang_luc_so VARCHAR(500);
