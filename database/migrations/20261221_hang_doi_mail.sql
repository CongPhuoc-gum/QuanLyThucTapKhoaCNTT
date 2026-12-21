-- Hang doi gui mail ben vung: job nen gui lai khi SMTP loi tam thoi.
CREATE TABLE IF NOT EXISTS hang_doi_mail (
    ma_hang_doi CHAR(36) PRIMARY KEY,
    ma_thong_bao CHAR(36),
    den_email VARCHAR(150) NOT NULL,
    tieu_de VARCHAR(150) NOT NULL,
    noi_dung VARCHAR(1000) NOT NULL,
    url_di_den VARCHAR(255),
    ten_nguoi_nhan VARCHAR(150),
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'ChoDuyet' CHECK (trang_thai IN ('ChoDuyet','GuiThanhCong','DaThatBai')),
    so_lan_thu INT NOT NULL DEFAULT 0,
    lan_thu_tiep_theo TIMESTAMPTZ,
    ngay_gui_thanh_cong TIMESTAMPTZ,
    loi_cuoi VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE INDEX IF NOT EXISTS idx_hang_doi_mail_trang_thai ON hang_doi_mail(trang_thai, lan_thu_tiep_theo) WHERE da_xoa = FALSE;
