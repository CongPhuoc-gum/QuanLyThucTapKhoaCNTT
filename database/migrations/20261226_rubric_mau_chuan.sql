-- Mau rubric chuan: bo_rubric.ma_dot NULL = mau TBM tao san, chon gan vao dot luc Tao dot
-- (nhan ban sang dot qua POST /rubrics/nhan-ban, khong cham truc tiep bang bo mau).
ALTER TABLE bo_rubric ALTER COLUMN ma_dot DROP NOT NULL;
