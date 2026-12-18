-- ============================================================================
-- Gửi thư cho doanh nghiệp: bảng lich_su_thu_dn (chạy SAU 20261213_hoi_dong_feedback.sql)
--   docker cp database\migrations\20261213_lich_su_thu_dn.sql ojt_pg:/tmp/
--   docker exec -i ojt_pg psql -U postgres -d ojt -f /tmp/20261213_lich_su_thu_dn.sql
--
-- Bảng 45 -> 46. Idempotent + 1 transaction.
-- *** Áp migration này TRƯỚC khi deploy backend chức năng gửi thư. ***
-- ============================================================================

BEGIN;

CREATE TABLE IF NOT EXISTS lich_su_thu_dn (
    ma_thu CHAR(36) PRIMARY KEY,
    ma_doanh_nghiep CHAR(36) NOT NULL,
    ma_nguoi_gui CHAR(36) NOT NULL,
    ten_nguoi_gui VARCHAR(200) NOT NULL,
    chuc_vu_nguoi_gui VARCHAR(200),
    email_dich VARCHAR(150) NOT NULL,
    tieu_de VARCHAR(255) NOT NULL,
    noi_dung VARCHAR(4000) NOT NULL,
    kenh VARCHAR(20) NOT NULL CHECK (kenh IN ('HeThong','MailCaNhan')),
    mau_thu VARCHAR(30) NOT NULL CHECK (mau_thu IN ('CamOnHopTac','CamOnTiepNhanSV','ThongBaoChung','TuyChinh')),
    trang_thai VARCHAR(20) NOT NULL CHECK (trang_thai IN ('DaGui','DaMoSoanMail','ChuaGuiDuocMail')),
    ngay_gui TIMESTAMPTZ NOT NULL,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_lich_su_thu_dn_ma_doanh_nghiep') THEN
        ALTER TABLE lich_su_thu_dn ADD CONSTRAINT fk_lich_su_thu_dn_ma_doanh_nghiep
            FOREIGN KEY (ma_doanh_nghiep) REFERENCES doanh_nghiep(ma_doanh_nghiep) ON DELETE CASCADE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_lich_su_thu_dn_ma_nguoi_gui') THEN
        ALTER TABLE lich_su_thu_dn ADD CONSTRAINT fk_lich_su_thu_dn_ma_nguoi_gui
            FOREIGN KEY (ma_nguoi_gui) REFERENCES nguoi_dung(ma_nguoi_dung);
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS idx_lich_su_thu_dn_dn
    ON lich_su_thu_dn(ma_doanh_nghiep) WHERE da_xoa = FALSE;

COMMIT;
