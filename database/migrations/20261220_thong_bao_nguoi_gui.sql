-- Nguoi gui thong bao (TBM/GV trien khai theo dot); null = he thong tu dong.
ALTER TABLE thong_bao
    ADD COLUMN IF NOT EXISTS ma_nguoi_gui CHAR(36);

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'fk_thong_bao_ma_nguoi_gui'
    ) THEN
        ALTER TABLE thong_bao
            ADD CONSTRAINT fk_thong_bao_ma_nguoi_gui
            FOREIGN KEY (ma_nguoi_gui) REFERENCES nguoi_dung(ma_nguoi_dung);
    END IF;
END $$;
