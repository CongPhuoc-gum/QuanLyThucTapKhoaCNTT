-- File đính kèm thật cho chứng chỉ ngoại ngữ (scan) và nhật ký tuần (ảnh/PDF <= 4MB, bytea như bài nộp).
ALTER TABLE chung_chi_ngoai_ngu ADD COLUMN IF NOT EXISTS ten_file_scan varchar(150);
ALTER TABLE chung_chi_ngoai_ngu ADD COLUMN IF NOT EXISTS content_type_file_scan varchar(100);
ALTER TABLE chung_chi_ngoai_ngu ADD COLUMN IF NOT EXISTS du_lieu_file_scan bytea;
ALTER TABLE nhat_ky_tuan ADD COLUMN IF NOT EXISTS ten_file_dinh_kem varchar(150);
ALTER TABLE nhat_ky_tuan ADD COLUMN IF NOT EXISTS content_type_file_dinh_kem varchar(100);
ALTER TABLE nhat_ky_tuan ADD COLUMN IF NOT EXISTS du_lieu_file_dinh_kem bytea;
