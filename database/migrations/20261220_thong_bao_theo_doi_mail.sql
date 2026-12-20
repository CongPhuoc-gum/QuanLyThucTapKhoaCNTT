-- Theo doi mo/click email thong bao (pixel 1x1 + redirect co ky).
ALTER TABLE thong_bao
    ADD COLUMN IF NOT EXISTS ngay_mo_mail TIMESTAMPTZ,
    ADD COLUMN IF NOT EXISTS ngay_click_mail TIMESTAMPTZ;
