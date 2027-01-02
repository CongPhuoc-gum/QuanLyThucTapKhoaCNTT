-- ============================================================================
-- SCHEMA SQL — Hệ thống OJT (Thực tập sinh tốt nghiệp)
-- Nguồn: ERD từ hình ảnh Model Explorer (34 bảng gốc) + de_xuat_doanh_nghiep (Đợt 1, 35 bảng)
-- + dot_thanh_phan_diem & bieu_mau (Đợt 2A, 37 bảng) + yeu_cau_them_slot & don_sv (Đợt 2B, 39 bảng)
-- + diem_thanh_phan (Đợt 3A, 40 bảng) + hoi_dong/hoi_dong_thanh_vien/hoi_dong_sinh_vien/diem_hoi_dong/feedback_dn (Đợt 3B, 45 bảng)
-- + lich_su_thu_dn (gửi thư DN, 46 bảng) + tài liệu thiết kế F:\DATN
-- CSDL: PostgreSQL 15+
-- Quy ước: Bảng snake_case, Cột snake_case, PK CHAR(36) UUID, soft delete da_xoa
-- Cách tạo: Tạo tất cả bảng trước, sau đó mới thêm FK bằng ALTER TABLE
-- ============================================================================

-- ============================================================================
-- BƯỚC 1: TẤT CẢ BẢNG (chỉ có PK, chưa có FK)
-- ============================================================================

-- NHÓM 1 — NGƯỜI DỤNG & TÀI KHOẢN (6 bảng)

CREATE TABLE nguoi_dung (
    ma_nguoi_dung CHAR(36) PRIMARY KEY,
    ho_ten VARCHAR(100) NOT NULL,
    email VARCHAR(150) NOT NULL,
    vai_tro VARCHAR(20) NOT NULL CHECK (vai_tro IN ('SinhVien','GiangVien','GiaoVu','NhanVienDN','Admin','LanhDaoKhoa','TrungKhoa','TrungBoMon')),
    -- Vai trò phụ (kiêm nhiệm), cách nhau bởi dấu phẩy; hiện dùng cho GV kiêm lãnh đạo.
    vai_tro_phu VARCHAR(100),
    mat_khau_hash VARCHAR(255),
    phai_doi_mat_khau BOOLEAN NOT NULL DEFAULT TRUE,
    gioi_tinh VARCHAR(10),
    ngay_sinh DATE,
    cccd VARCHAR(12),
    cccd_ngay_cap DATE,
    cccd_noi_cap VARCHAR(100),
    so_dien_thoai VARCHAR(15),
    anh_dai_dien VARCHAR(255),
    dia_chi_thuong_tru VARCHAR(255),
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'HoatDong' CHECK (trang_thai IN ('HoatDong','TamKhoa','DaKhoa')),
    ma_giao_vu_cap CHAR(36),
    ngay_cap_tai_khoan DATE,
    ma_nguoi_khoa CHAR(36),
    ngay_khoa TIMESTAMPTZ,
    ly_do_khoa VARCHAR(300),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE nganh (
    ma_nganh CHAR(36) PRIMARY KEY,
    ten_nganh VARCHAR(150) NOT NULL,
    ten_khoa VARCHAR(150),
    thu_tu INT NOT NULL DEFAULT 0,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE sinh_vien (
    ma_sinh_vien CHAR(36) PRIMARY KEY,
    ma_nguoi_dung CHAR(36) NOT NULL UNIQUE,
    ma_so_sinh_vien VARCHAR(15) NOT NULL,
    lop VARCHAR(15),
    khoa VARCHAR(100),
    nganh_hoc VARCHAR(100),
    ma_nganh CHAR(36),
    he_dao_tao VARCHAR(15),
    diem_tich_luy NUMERIC(4,2),
    url_cv VARCHAR(255),
    url_anh_the VARCHAR(255),
    ghi_chu VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE giang_vien (
    ma_giang_vien CHAR(36) PRIMARY KEY,
    ma_nguoi_dung CHAR(36) NOT NULL UNIQUE,
    ma_so_giang_vien VARCHAR(15) NOT NULL,
    hoc_vi VARCHAR(30),
    bo_mon VARCHAR(100),
    chuyen_mon VARCHAR(100),
    chuc_vu VARCHAR(100),
    so_sinh_vien_toi_da INT DEFAULT 15 CHECK (so_sinh_vien_toi_da BETWEEN 5 AND 20),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE giao_vu (
    ma_giao_vu CHAR(36) PRIMARY KEY,
    ma_nguoi_dung CHAR(36) NOT NULL UNIQUE,
    ma_so_can_bo VARCHAR(15) NOT NULL,
    bo_phan VARCHAR(100),
    chuc_vu VARCHAR(100),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE doanh_nghiep (
    ma_doanh_nghiep CHAR(36) PRIMARY KEY,
    ten_doanh_nghiep VARCHAR(150) NOT NULL,
    ma_so_thue VARCHAR(15) NOT NULL,
    linh_vuc VARCHAR(100),
    website VARCHAR(200),
    email_lien_he VARCHAR(100),
    so_dien_thoai_lien_he VARCHAR(15),
    dia_chi_tru_so VARCHAR(255),
    dia_chi_chi_nhanh_thuc_tap VARCHAR(255),
    tinh_thanh VARCHAR(50),
    anh_logo VARCHAR(255),
    gioi_thieu VARCHAR(1000),
    loai_doanh_nghiep VARCHAR(20) CHECK (loai_doanh_nghiep IN ('LienKet','NgoaiLienKet')),
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'ChoPhepTaoTaiKhoan' CHECK (trang_thai IN ('ChoPhepTaoTaiKhoan','DangHopTac','DungHopTac','NgungHopTac')),
    ngay_bat_dau_hop_tac DATE,
    ngay_ket_thuc_hop_tac DATE,
    ma_giao_vu_phu_trach CHAR(36),
    ghi_chu VARCHAR(500),
    -- Nguồn gốc bản ghi (vd. 'DeXuat' khi tạo từ bảng de_xuat_doanh_nghiep); đường tạo cũ để NULL.
    nguon_goc VARCHAR(20),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE nhan_vien_dn (
    ma_nhan_vien CHAR(36) PRIMARY KEY,
    ma_doanh_nghiep CHAR(36) NOT NULL,
    ma_nguoi_dung CHAR(36),
    chuc_danh VARCHAR(100),
    bo_phan VARCHAR(100),
    nam_kinh_nghiem INT,
    so_sinh_vien_huong_dan_toi_da INT,
    trang_thai_huong_dan VARCHAR(20),
    vai_tro_noi_bo VARCHAR(20) NOT NULL DEFAULT 'CaHai'
        CHECK (vai_tro_noi_bo IN ('HR','Mentor','CaHai')),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- NHÓM 2 — HỒ SƠ SINH VIÊN (4 bảng)

CREATE TABLE chung_chi_ngoai_ngu (
    ma_chung_chi CHAR(36) PRIMARY KEY,
    ma_sinh_vien CHAR(36) NOT NULL,
    ten_chung_chi VARCHAR(60),
    ngon_ngu VARCHAR(20),
    so_diem NUMERIC(4,2),
    cap_do VARCHAR(20),
    ngay_cap DATE,
    ngay_het_han DATE,
    noi_cap VARCHAR(100),
    url_file_scan VARCHAR(255),
    ten_file_scan VARCHAR(150),
    content_type_file_scan VARCHAR(100),
    du_lieu_file_scan BYTEA,
    trang_thai_xac_minh VARCHAR(20),
    nguoi_xac_minh CHAR(36),
    ghi_chu VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE danh_muc_ky_nang (
    ma_danh_muc_ky_nang CHAR(36) PRIMARY KEY,
    ten_ky_nang VARCHAR(100) UNIQUE NOT NULL,
    nhom_ky_nang VARCHAR(20),
    mo_ta VARCHAR(500),
    dang_hoat_dong BOOLEAN NOT NULL DEFAULT TRUE,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE ky_nang (
    ma_ky_nang CHAR(36) PRIMARY KEY,
    ma_sinh_vien CHAR(36) NOT NULL,
    ma_danh_muc_ky_nang CHAR(36) NOT NULL,
    muc_do SMALLINT,
    so_nam_kinh_nghiem NUMERIC(3,1),
    mo_ta VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE kinh_nghiem (
    ma_kinh_nghiem CHAR(36) PRIMARY KEY,
    ma_sinh_vien CHAR(36) NOT NULL,
    ten_cong_ty VARCHAR(150),
    vi_tri_lam_viec VARCHAR(100),
    linh_vuc VARCHAR(100),
    tu_ngay DATE,
    den_ngay DATE,
    mo_ta_cong_viec VARCHAR(1000),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- NHÓM 3 — ĐỢT THỰC TẬP & LỊCH (2 bảng)

CREATE TABLE dot_ojt (
    ma_dot CHAR(36) PRIMARY KEY,
    ten_dot VARCHAR(100) NOT NULL,
    hoc_ky VARCHAR(10) NOT NULL,
    nam_hoc VARCHAR(10) NOT NULL,
    ngay_bat_dau DATE NOT NULL,
    ngay_ket_thuc DATE NOT NULL,
    han_ung_tuyen DATE,
    ngay_chot_danh_sach DATE,
    han_nop_diem TIMESTAMPTZ,
    ngay_cong_bo_diem DATE,
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'ChuanBi' CHECK (trang_thai IN ('ChuanBi','DangDienRa','DaKetThuc','DaKhoa')),
    trong_so_diem_doanh_nghiep SMALLINT NOT NULL DEFAULT 30,
    trong_so_giang_vien SMALLINT NOT NULL DEFAULT 70,
    ma_hoc_phan CHAR(36),
    nguoi_tao CHAR(36),
    ghi_chu VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE dot_thanh_phan_diem (
    ma_thanh_phan_diem CHAR(36) PRIMARY KEY,
    ma_dot CHAR(36) NOT NULL,
    ten_thanh_phan VARCHAR(150) NOT NULL,
    loai_nguoi_cham VARCHAR(20) NOT NULL CHECK (loai_nguoi_cham IN ('DoanhNghiep','GiangVienHD','HoiDong','TruongBoMon')),
    trong_so INT NOT NULL CHECK (trong_so > 0 AND trong_so <= 100),
    thu_tu INT NOT NULL DEFAULT 0,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE muc_bieu_mau (
    ma_muc CHAR(36) PRIMARY KEY,
    ten_muc VARCHAR(150) NOT NULL,
    loai_mon VARCHAR(30),
    mo_ta VARCHAR(500),
    thu_tu INT NOT NULL DEFAULT 0,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE bieu_mau (
    ma_bieu_mau CHAR(36) PRIMARY KEY,
    ten_bieu_mau VARCHAR(150) NOT NULL,
    loai VARCHAR(20) NOT NULL CHECK (loai IN ('KeHoach','NhatKy','BaoCao','DanhGiaDn','GiayGioiThieu')),
    file_url VARCHAR(255),
    ghi_chu VARCHAR(500),
    thu_tu INT NOT NULL DEFAULT 0,
    ma_dot CHAR(36),
    ma_muc CHAR(36),
    ten_file VARCHAR(255),
    content_type VARCHAR(100),
    kich_thuoc BIGINT,
    du_lieu BYTEA,
    file_key VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE yeu_cau_them_slot (
    ma_yeu_cau CHAR(36) PRIMARY KEY,
    ma_bai CHAR(36) NOT NULL,
    ma_dot CHAR(36) NOT NULL,
    ma_nguoi_gui CHAR(36) NOT NULL,
    so_luong_can_them INT NOT NULL CHECK (so_luong_can_them > 0),
    ghi_chu VARCHAR(500),
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'ChoPhanHoi' CHECK (trang_thai IN ('ChoPhanHoi','DaChapNhan','DaTuChoi')),
    so_luong_them_thuc_te INT CHECK (so_luong_them_thuc_te IS NULL OR so_luong_them_thuc_te > 0),
    ly_do_tu_choi VARCHAR(500),
    ma_nguoi_phan_hoi CHAR(36),
    ngay_phan_hoi TIMESTAMPTZ,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE don_sv (
    ma_don CHAR(36) PRIMARY KEY,
    ma_sinh_vien CHAR(36) NOT NULL,
    ma_dot CHAR(36) NOT NULL,
    loai_don VARCHAR(20) NOT NULL CHECK (loai_don IN ('DoiCho','LamThemDNThu2')),
    ma_phien_hien_tai CHAR(36),
    ma_bai_dn_moi CHAR(36),
    ten_dn_moi VARCHAR(150),
    ly_do VARCHAR(1000) NOT NULL,
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'ChoDuyet' CHECK (trang_thai IN ('ChoDuyet','DaDuyet','DaTuChoi')),
    ma_nguoi_duyet CHAR(36),
    ngay_duyet TIMESTAMPTZ,
    ly_do_tu_choi VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE lich_bao_cao (
    ma_lich CHAR(36) PRIMARY KEY,
    ma_dot CHAR(36) NOT NULL,
    ma_giang_vien CHAR(36),
    ma_bieu_mau CHAR(36),
    loai VARCHAR(20) NOT NULL CHECK (loai IN ('DeCuong','NhatKy','BieuMauKy','BaoCao')),
    tieu_de VARCHAR(150) NOT NULL,
    mo_ta VARCHAR(500),
    file_mau_url VARCHAR(255),
    ngay_bat_dau_nop DATE,
    han_nop TIMESTAMPTZ NOT NULL,
    bat_buoc BOOLEAN NOT NULL DEFAULT TRUE,
    da_khoa BOOLEAN NOT NULL DEFAULT FALSE,
    nguoi_tao CHAR(36),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- NHÓM 4 — RUBRIC (2 bảng)

CREATE TABLE bo_rubric (
    ma_bo_rubric CHAR(36) PRIMARY KEY,
    ma_dot CHAR(36), -- NULL = mẫu chuẩn TBM tạo sẵn, chọn gắn vào đợt lúc Tạo đợt
    loai VARCHAR(20) NOT NULL CHECK (loai IN ('DN','GV')),
    ten_bo VARCHAR(150) NOT NULL,
    mo_ta VARCHAR(500),
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'DangHoatDong',
    nguoi_tao CHAR(36),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE tieu_chi_rubric (
    ma_tieu_chi CHAR(36) PRIMARY KEY,
    ma_bo_rubric CHAR(36) NOT NULL,
    ten_tieu_chi VARCHAR(150) NOT NULL,
    mo_ta VARCHAR(500),
    trong_so INT NOT NULL DEFAULT 0,
    thu_tu INT NOT NULL DEFAULT 0,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- NHÓM 5 — TUYỂN DỤNG & ỨNG TUYỂN (5 bảng)

CREATE TABLE bai_tuyen_dung (
    ma_bai CHAR(36) PRIMARY KEY,
    ma_dot CHAR(36) NOT NULL,
    ma_doanh_nghiep CHAR(36) NOT NULL,
    ma_hr_phu_trach CHAR(36),
    ma_nganh CHAR(36),
    ten_vi_tri VARCHAR(150) NOT NULL,
    mo_ta_cong_viec VARCHAR(1000),
    yeu_cau_chung VARCHAR(1000),
    so_luong INT NOT NULL CHECK (so_luong > 0),
    so_luong_con_lai INT NOT NULL CHECK (so_luong_con_lai >= 0),
    phien_ban INT NOT NULL DEFAULT 0,
    han_nop_ung_tuyen DATE,
    dia_diem VARCHAR(150),
    loai_hinh_lam_viec VARCHAR(20),
    muc_ho_tro VARCHAR(100),
    so_nam_kinh_nghiem_toi_thieu SMALLINT,
    mo_ta_kinh_nghiem VARCHAR(500),
    trang_thai_duyet VARCHAR(20) NOT NULL DEFAULT 'ChoDuyet' CHECK (trang_thai_duyet IN ('ChoDuyet','DaDuyet','TraVe')),
    nguoi_duyet CHAR(36),
    ngay_duyet TIMESTAMPTZ,
    ly_do_tra_ve VARCHAR(500),
    trang_thai_tuyen VARCHAR(20) NOT NULL DEFAULT 'DangTuyen' CHECK (trang_thai_tuyen IN ('DangTuyen','DaDong','DaKhoa')),
    can_phong_van BOOLEAN NOT NULL DEFAULT TRUE,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE yeu_cau_ky_nang (
    ma_yeu_cau CHAR(36) PRIMARY KEY,
    ma_bai CHAR(36) NOT NULL,
    ma_danh_muc_ky_nang CHAR(36) NOT NULL,
    muc_do_toi_thieu SMALLINT,
    bat_buoc BOOLEAN NOT NULL DEFAULT FALSE,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE yeu_cau_ngoai_ngu (
    ma_yeu_cau CHAR(36) PRIMARY KEY,
    ma_bai CHAR(36) NOT NULL,
    ngon_ngu VARCHAR(20) NOT NULL,
    diem_toi_thieu NUMERIC(4,2),
    cap_do_toi_thieu VARCHAR(20),
    bat_buoc BOOLEAN NOT NULL DEFAULT FALSE,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- Hồ sơ cá nhân (CV) — 1 sinh viên có nhiều CV để chọn khi ứng tuyển
CREATE TABLE ho_so_ca_nhan (
    ma_ho_so_ca_nhan CHAR(36) PRIMARY KEY,
    ma_sinh_vien CHAR(36) NOT NULL,
    tieu_de VARCHAR(150) NOT NULL,
    vi_tri_mong_muon VARCHAR(150),
    thu_gioi_thieu VARCHAR(2000),
    url_file_cv VARCHAR(255),
    url_ho_so_nang_luc_so VARCHAR(500),
    ten_file_cv VARCHAR(255),
    loai_file_cv VARCHAR(100),
    kich_thuoc_file_cv INT,
    du_lieu_file_cv BYTEA,
    file_key VARCHAR(500),
    ky_nang TEXT NOT NULL DEFAULT '[]',
    kinh_nghiem TEXT NOT NULL DEFAULT '[]',
    chung_chi TEXT NOT NULL DEFAULT '[]',
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE ho_so_ung_tuyen (
    ma_ho_so CHAR(36) PRIMARY KEY,
    ma_sinh_vien CHAR(36) NOT NULL,
    ma_bai CHAR(36) NOT NULL,
    ma_ho_so_ca_nhan CHAR(36),
    ma_mentor CHAR(36),
    ngay_gan_mentor TIMESTAMPTZ,
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'ChoDuyet' CHECK (trang_thai IN ('ChoDuyet','MoiPV','TiepNhan','TuChoi')),
    ngay_nop TIMESTAMPTZ,
    ngay_phong_van TIMESTAMPTZ,
    hinh_thuc_phong_van VARCHAR(20),
    ket_qua_phong_van VARCHAR(500),
    nguoi_quyet_dinh CHAR(36),
    ly_do_tu_choi VARCHAR(500),
    ngay_quyet_dinh TIMESTAMPTZ,
    nguon_tiep_nhan VARCHAR(30),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- NHÓM 6 — PHIÊN THỰC TẬP (1 bảng)

CREATE TABLE phien_ojt (
    ma_phien CHAR(36) PRIMARY KEY,
    ma_dot CHAR(36) NOT NULL,
    ma_sinh_vien CHAR(36) NOT NULL,
    ma_doanh_nghiep CHAR(36) NOT NULL,
    ma_nhan_vien CHAR(36),
    ma_giang_vien CHAR(36),
    ma_ho_so_ung_tuyen CHAR(36),
    vi_tri_thuc_tap VARCHAR(100),
    ngay_bat_dau DATE,
    ngay_ket_thuc DATE,
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'DangThucTap' CHECK (trang_thai IN ('DangThucTap','DaHoanThanh','Rut','BaoLuu','Ngung')),
    ly_do_nghi VARCHAR(500),
    ngay_nghi DATE,
    nguoi_xac_nhan CHAR(36),
    -- Phiên chính tính điểm (partial unique theo SV+đợt); ma_don_sv FK sẽ thêm ở Đợt 2B.
    la_phien_chinh BOOLEAN NOT NULL DEFAULT TRUE,
    ma_don_sv CHAR(36),
    ghi_chu VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- NHÓM 7 — NHẬT KÝ TUẦN & BÀI NỘP (5 bảng)

CREATE TABLE nhat_ky_tuan (
    ma_nhat_ky CHAR(36) PRIMARY KEY,
    ma_phien CHAR(36) NOT NULL,
    tuan INT NOT NULL CHECK (tuan BETWEEN 1 AND 20),
    ngay_nop TIMESTAMPTZ,
    noi_dung_cong_viec VARCHAR(2000),
    thanh_tich_duoc_duoc VARCHAR(1000),
    van_de_kho_khan VARCHAR(1000),
    ke_hoach_tuan_sau VARCHAR(1000),
    url_file_ky VARCHAR(255),
    ten_file_dinh_kem VARCHAR(150),
    content_type_file_dinh_kem VARCHAR(100),
    du_lieu_file_dinh_kem BYTEA,
    trang_thai_duyet VARCHAR(20) NOT NULL DEFAULT 'ChoDuyet' CHECK (trang_thai_duyet IN ('ChoDuyet','DaDuyet','KhongDuyet','GhiDe')),
    nguoi_duyet CHAR(36),
    ngay_duyet TIMESTAMPTZ,
    danh_gia_mentor SMALLINT,
    nhan_xet_mentor VARCHAR(500),
    danh_gia_giang_vien SMALLINT,
    nhan_xet_giang_vien VARCHAR(500),
    la_duyet_thay BOOLEAN NOT NULL DEFAULT FALSE,
    ly_do_duyet_thay VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE bai_nop (
    ma_bai_nop CHAR(36) PRIMARY KEY,
    ma_phien CHAR(36) NOT NULL,
    ma_lich CHAR(36) NOT NULL,
    phien_ban INT NOT NULL DEFAULT 1,
    la_phien_ban_hien_tai BOOLEAN NOT NULL DEFAULT TRUE,
    ten_goc_file VARCHAR(150),
    url_file VARCHAR(255),
    content_type VARCHAR(100),
    du_lieu BYTEA,
    file_key VARCHAR(500),
    ngay_nop TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    trang_thai_nop VARCHAR(20) NOT NULL DEFAULT 'DungHan' CHECK (trang_thai_nop IN ('DungHan','Muon','Khoa')),
    trang_thai_duyet VARCHAR(20) NOT NULL DEFAULT 'ChoDuyet' CHECK (trang_thai_duyet IN ('ChoDuyet','DaDuyet','KhongDuyet')),
    nguoi_duyet CHAR(36),
    ngay_duyet TIMESTAMPTZ,
    nhan_xet VARCHAR(1000),
    diem NUMERIC(5,2) CHECK (diem IS NULL OR (diem >= 0 AND diem <= 10)),
    nguoi_cham CHAR(36),
    ngay_cham TIMESTAMPTZ,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE tap_bai_nop (
    ma_tap_bai_nop CHAR(36) PRIMARY KEY,
    ma_bai_nop CHAR(36) NOT NULL,
    ten_tap VARCHAR(150),
    mo_ta VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE nhan_xet_bai_nop (
    ma_nhan_xet CHAR(36) PRIMARY KEY,
    ma_bai_nop CHAR(36) NOT NULL,
    nguoi_nhan_xet CHAR(36) NOT NULL,
    noi_dung VARCHAR(2000),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE nhap_xuat_bai_nop (
    ma_nhap_xuat CHAR(36) PRIMARY KEY,
    ma_bai_nop CHAR(36) NOT NULL,
    hanh_dong VARCHAR(20) NOT NULL,
    ngay_thuc_hien TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    nguoi_thuc_hien CHAR(36),
    ghi_chu VARCHAR(500),
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- NHÓM 8 — ĐÁNH GIÁ & ĐIỂM (3 bảng)

CREATE TABLE danh_gia_thuc_tap (
    ma_danh_gia CHAR(36) PRIMARY KEY,
    ma_phien CHAR(36) NOT NULL,
    ma_bo_rubric CHAR(36) NOT NULL,
    ma_nhan_vien_cham CHAR(36) NOT NULL,
    diem_chi_tiet JSON,
    diem_tong NUMERIC(5,2) NOT NULL CHECK (diem_tong BETWEEN 0 AND 100),
    nhan_xet VARCHAR(1000),
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'ChuaCham' CHECK (trang_thai IN ('ChuaCham','DaCham','DaXacNhan')),
    ngay_cham TIMESTAMPTZ,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE danh_gia_san_pham (
    ma_danh_gia CHAR(36) PRIMARY KEY,
    ma_phien CHAR(36) NOT NULL,
    ma_bo_rubric CHAR(36) NOT NULL,
    ma_giang_vien_cham CHAR(36) NOT NULL,
    diem_chi_tiet JSON,
    diem_tong NUMERIC(5,2) NOT NULL CHECK (diem_tong BETWEEN 0 AND 100),
    nhan_xet VARCHAR(1000),
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'ChuaCham' CHECK (trang_thai IN ('ChuaCham','DaCham','DaXacNhan')),
    ngay_cham TIMESTAMPTZ,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE diem_tong_ket (
    ma_diem CHAR(36) PRIMARY KEY,
    ma_dot CHAR(36) NOT NULL,
    ma_sinh_vien CHAR(36) NOT NULL,
    diem_thuc_tap NUMERIC(5,2) CHECK (diem_thuc_tap BETWEEN 0 AND 100),
    diem_san_pham NUMERIC(5,2) CHECK (diem_san_pham BETWEEN 0 AND 100),
    trong_so_doanh_nghiep SMALLINT NOT NULL DEFAULT 30,
    trong_so_giang_vien SMALLINT NOT NULL DEFAULT 70,
    -- Đợt 3A: service tính lại từ trọng số động trong transaction (không còn GENERATED);
    -- NULL khi còn thành phần có trọng số > 0 chưa có điểm.
    diem_tong NUMERIC(5,2) CHECK (diem_tong IS NULL OR diem_tong BETWEEN 0 AND 100),
    -- P4.4: giảng viên quyết định/ghi đè điểm tổng kết (NULL = dùng diem_tong tự động)
    diem_tong_dieu_chinh NUMERIC(5,2) CHECK (diem_tong_dieu_chinh BETWEEN 0 AND 100),
    xep_loai VARCHAR(2) CHECK (xep_loai IN ('A','B','C','D','F','W','I')),
    trang_thai_khoa VARCHAR(20) NOT NULL DEFAULT 'ChuaKhoa' CHECK (trang_thai_khoa IN ('ChuaKhoa','DaKhoa')),
    nguoi_khoa CHAR(36),
    ngay_khoa TIMESTAMPTZ,
    ly_do_sua_diem VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE hoi_dong (
    ma_hoi_dong CHAR(36) PRIMARY KEY,
    ma_dot CHAR(36) NOT NULL,
    ten_hoi_dong VARCHAR(150) NOT NULL,
    phong VARCHAR(100),
    ghi_chu VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE hoi_dong_thanh_vien (
    ma_hoi_dong_thanh_vien CHAR(36) PRIMARY KEY,
    ma_hoi_dong CHAR(36) NOT NULL,
    ma_giang_vien CHAR(36) NOT NULL,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE hoi_dong_sinh_vien (
    ma_hoi_dong_sinh_vien CHAR(36) PRIMARY KEY,
    ma_hoi_dong CHAR(36) NOT NULL,
    ma_sinh_vien CHAR(36) NOT NULL,
    ma_dot CHAR(36) NOT NULL,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE diem_hoi_dong (
    ma_diem_hoi_dong CHAR(36) PRIMARY KEY,
    ma_diem_tong_ket CHAR(36) NOT NULL,
    ma_giang_vien CHAR(36) NOT NULL,
    diem NUMERIC(4,2) NOT NULL CHECK (diem BETWEEN 0 AND 10),
    ghi_chu VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE feedback_dn (
    ma_feedback CHAR(36) PRIMARY KEY,
    ma_phien CHAR(36) NOT NULL,
    ma_sinh_vien CHAR(36) NOT NULL,
    ma_doanh_nghiep CHAR(36) NOT NULL,
    diem_hai_long INT NOT NULL CHECK (diem_hai_long BETWEEN 1 AND 5),
    nhan_xet VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE lich_su_thu_dn (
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

CREATE TABLE diem_thanh_phan (
    ma_diem_thanh_phan CHAR(36) PRIMARY KEY,
    ma_diem_tong_ket CHAR(36) NOT NULL,
    ma_thanh_phan CHAR(36) NOT NULL,
    ma_nguoi_nhap CHAR(36),
    diem NUMERIC(5,2) NOT NULL CHECK (diem BETWEEN 0 AND 100),
    ghi_chu VARCHAR(500),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- NHÓM 9 — DN NGOÀI LIÊN KẾT, ĐỀ XUẤT DN & HỌC PHẦN (4 bảng)

CREATE TABLE to_trinh_doanh_nghiep_ngoai (
    ma_to_trinh CHAR(36) PRIMARY KEY,
    ma_sinh_vien CHAR(36) NOT NULL,
    ma_dot CHAR(36) NOT NULL,
    ten_doanh_nghiep VARCHAR(150) NOT NULL,
    ma_so_thue VARCHAR(15),
    dia_chi VARCHAR(255),
    linh_vuc VARCHAR(100),
    vi_tri_thuc_tap VARCHAR(100),
    nguoi_huong_dan VARCHAR(100),
    chuc_vu_nguoi_huong_dan VARCHAR(100),
    email_nguoi_huong_dan VARCHAR(100),
    so_dien_thoai_nguoi_huong_dan VARCHAR(15),
    ly_do_chon VARCHAR(1000),
    trang_thai_duyet VARCHAR(20) NOT NULL DEFAULT 'ChoDuyet' CHECK (trang_thai_duyet IN ('ChoDuyet','DaDuyet','TuChoi')),
    nguoi_duyet CHAR(36),
    ngay_duyet TIMESTAMPTZ,
    ghi_chu_kiem_tra VARCHAR(500),
    ma_doanh_nghiep CHAR(36),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- GV/giáo vụ đề xuất doanh nghiệp; trưởng bộ môn/trưởng khoa duyệt, giáo vụ tạo doanh_nghiep + cấp tài khoản.
CREATE TABLE de_xuat_doanh_nghiep (
    ma_de_xuat CHAR(36) PRIMARY KEY,
    ma_nguoi_de_xuat CHAR(36) NOT NULL,
    ten_doanh_nghiep VARCHAR(150) NOT NULL,
    ma_so_thue VARCHAR(15) NOT NULL,
    dia_chi VARCHAR(255),
    email_lien_he VARCHAR(100),
    dien_thoai_lien_he VARCHAR(15),
    nguoi_lien_he VARCHAR(150),
    website VARCHAR(200),
    ho_ten_hr VARCHAR(100) NOT NULL,
    email_hr VARCHAR(150) NOT NULL,
    dien_thoai_hr VARCHAR(15),
    ho_ten_mentor VARCHAR(100),
    email_mentor VARCHAR(150),
    dien_thoai_mentor VARCHAR(15),
    so_sv_du_kien INT CHECK (so_sv_du_kien IS NULL OR so_sv_du_kien >= 0),
    ghi_chu VARCHAR(500),
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'ChoDuyet'
        CHECK (trang_thai IN ('ChoDuyet','DaDuyet','DaTuChoi')),
    ma_nguoi_duyet CHAR(36),
    ngay_duyet TIMESTAMPTZ,
    ly_do_tu_choi VARCHAR(500),
    ma_doanh_nghiep CHAR(36),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE hoc_phan (
    ma_hoc_phan CHAR(36) PRIMARY KEY,
    ten_hoc_phan VARCHAR(150) NOT NULL,
    -- HocKyDoanhNghiep / ThucTapTotNghiep: hai loại học phần sinh viên đăng ký theo đợt.
    loai_mon VARCHAR(20) NOT NULL DEFAULT 'HocKyDoanhNghiep'
        CHECK (loai_mon IN ('HocKyDoanhNghiep','ThucTapTotNghiep')),
    hoc_ky VARCHAR(10),
    nam_hoc VARCHAR(10),
    ma_qldt VARCHAR(20),
    ma_ctdt VARCHAR(20),
    khoa_ap_dung VARCHAR(100),
    so_tin_chi SMALLINT CHECK (so_tin_chi BETWEEN 1 AND 20),
    mo_ta VARCHAR(500),
    ngay_hieu_luc DATE,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- Đăng ký học phần theo đợt: giáo vụ import danh sách sinh viên đăng ký HKDN/TTTN.
CREATE TABLE dang_ky_mon (
    ma_dang_ky CHAR(36) PRIMARY KEY,
    ma_sinh_vien CHAR(36) NOT NULL,
    ma_hoc_phan CHAR(36) NOT NULL,
    ma_dot CHAR(36) NOT NULL,
    trang_thai VARCHAR(20) NOT NULL DEFAULT 'DaDangKy'
        CHECK (trang_thai IN ('DaDangKy','DaHuy')),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_sua TIMESTAMPTZ,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- NHÓM 10 — HỆ THỐNG (2 bảng)

CREATE TABLE thong_bao (
    ma_thong_bao CHAR(36) PRIMARY KEY,
    ma_nguoi_dung CHAR(36) NOT NULL,
    ma_nguoi_gui CHAR(36),
    loai_su_kien VARCHAR(40) NOT NULL,
    tieu_de VARCHAR(150) NOT NULL,
    noi_dung VARCHAR(1000) NOT NULL,
    url_di_den VARCHAR(255),
    da_doc BOOLEAN NOT NULL DEFAULT FALSE,
    da_gui_mail BOOLEAN NOT NULL DEFAULT FALSE,
    ngay_mo_mail TIMESTAMPTZ,
    ngay_click_mail TIMESTAMPTZ,
    ngay_doc TIMESTAMPTZ,
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE hang_doi_mail (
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

CREATE INDEX idx_hang_doi_mail_trang_thai ON hang_doi_mail(trang_thai, lan_thu_tiep_theo) WHERE da_xoa = FALSE;

CREATE TABLE nhat_ky_he_thong (
    ma_nhat_ky CHAR(36) PRIMARY KEY,
    ma_nguoi_dung CHAR(36),
    hanh_dong VARCHAR(20) NOT NULL CHECK (hanh_dong IN ('THEM','SUA','XOA','GHI_DE','MO_HAN','KHOA_DIEM')),
    ten_bang VARCHAR(50) NOT NULL,
    ma_ban_ghi VARCHAR(64) NOT NULL,
    mo_ta VARCHAR(500),
    gia_tri_cu JSON,
    gia_tri_moi JSON,
    dia_chi_ip VARCHAR(45),
    ngay_tao TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- NHÓM 11 — NHẬP/XUẤT DỮ LIỆU (1 bảng)

CREATE TABLE lan_import (
    ma_lan_import CHAR(36) PRIMARY KEY,
    ten_file VARCHAR(255) NOT NULL,
    loai_du_lieu VARCHAR(50) NOT NULL,
    tong_so_dong INT NOT NULL DEFAULT 0,
    thanh_cong INT NOT NULL DEFAULT 0,
    that_bai INT NOT NULL DEFAULT 0,
    file_ket_qua VARCHAR(255),
    nguoi_thuc_hien CHAR(36),
    ngay_thuc_hien TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    da_xoa BOOLEAN NOT NULL DEFAULT FALSE
);

-- ============================================================================
-- BƯỚC 2: THÊM TẤT CẢ FOREIGN KEY (sau khi đã tạo xong bảng)
-- ============================================================================

-- nguoi_dung
ALTER TABLE nguoi_dung ADD CONSTRAINT fk_nguoi_dung_ma_giao_vu_cap FOREIGN KEY (ma_giao_vu_cap) REFERENCES giao_vu(ma_giao_vu);
ALTER TABLE nguoi_dung ADD CONSTRAINT fk_nguoi_dung_ma_nguoi_khoa FOREIGN KEY (ma_nguoi_khoa) REFERENCES nguoi_dung(ma_nguoi_dung);

-- sinh_vien
ALTER TABLE sinh_vien ADD CONSTRAINT fk_sinh_vien_ma_nguoi_dung FOREIGN KEY (ma_nguoi_dung) REFERENCES nguoi_dung(ma_nguoi_dung) ON DELETE CASCADE;
ALTER TABLE sinh_vien ADD CONSTRAINT fk_sinh_vien_nganh FOREIGN KEY (ma_nganh) REFERENCES nganh(ma_nganh) ON DELETE SET NULL;

-- giang_vien
ALTER TABLE giang_vien ADD CONSTRAINT fk_giang_vien_ma_nguoi_dung FOREIGN KEY (ma_nguoi_dung) REFERENCES nguoi_dung(ma_nguoi_dung) ON DELETE CASCADE;

-- giao_vu
ALTER TABLE giao_vu ADD CONSTRAINT fk_giao_vu_ma_nguoi_dung FOREIGN KEY (ma_nguoi_dung) REFERENCES nguoi_dung(ma_nguoi_dung) ON DELETE CASCADE;

-- doanh_nghiep
ALTER TABLE doanh_nghiep ADD CONSTRAINT fk_doanh_nghiep_ma_giao_vu_phu_trach FOREIGN KEY (ma_giao_vu_phu_trach) REFERENCES giao_vu(ma_giao_vu);

-- nhan_vien_dn
ALTER TABLE nhan_vien_dn ADD CONSTRAINT fk_nhan_vien_dn_ma_doanh_nghiep FOREIGN KEY (ma_doanh_nghiep) REFERENCES doanh_nghiep(ma_doanh_nghiep) ON DELETE CASCADE;
ALTER TABLE nhan_vien_dn ADD CONSTRAINT fk_nhan_vien_dn_ma_nguoi_dung FOREIGN KEY (ma_nguoi_dung) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE de_xuat_doanh_nghiep ADD CONSTRAINT fk_de_xuat_ma_nguoi_de_xuat FOREIGN KEY (ma_nguoi_de_xuat) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE de_xuat_doanh_nghiep ADD CONSTRAINT fk_de_xuat_ma_nguoi_duyet FOREIGN KEY (ma_nguoi_duyet) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE de_xuat_doanh_nghiep ADD CONSTRAINT fk_de_xuat_ma_doanh_nghiep FOREIGN KEY (ma_doanh_nghiep) REFERENCES doanh_nghiep(ma_doanh_nghiep);

-- chung_chi_ngoai_ngu
ALTER TABLE chung_chi_ngoai_ngu ADD CONSTRAINT fk_chung_chi_ngoai_ngu_ma_sinh_vien FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
ALTER TABLE chung_chi_ngoai_ngu ADD CONSTRAINT fk_chung_chi_ngoai_ngu_nguoi_xac_minh FOREIGN KEY (nguoi_xac_minh) REFERENCES nguoi_dung(ma_nguoi_dung);

-- ky_nang
ALTER TABLE ky_nang ADD CONSTRAINT fk_ky_nang_ma_sinh_vien FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
ALTER TABLE ky_nang ADD CONSTRAINT fk_ky_nang_ma_danh_muc_ky_nang FOREIGN KEY (ma_danh_muc_ky_nang) REFERENCES danh_muc_ky_nang(ma_danh_muc_ky_nang);

-- kinh_nghiem
ALTER TABLE kinh_nghiem ADD CONSTRAINT fk_kinh_nghiem_ma_sinh_vien FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;

-- dot_ojt
ALTER TABLE dot_ojt ADD CONSTRAINT fk_dot_ojt_nguoi_tao FOREIGN KEY (nguoi_tao) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE dot_ojt ADD CONSTRAINT fk_dot_ojt_ma_hoc_phan FOREIGN KEY (ma_hoc_phan) REFERENCES hoc_phan(ma_hoc_phan);

-- lich_bao_cao
ALTER TABLE dot_thanh_phan_diem ADD CONSTRAINT fk_dot_thanh_phan_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
ALTER TABLE lich_bao_cao ADD CONSTRAINT fk_lich_bao_cao_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
ALTER TABLE lich_bao_cao ADD CONSTRAINT fk_lich_bao_cao_ma_giang_vien FOREIGN KEY (ma_giang_vien) REFERENCES giang_vien(ma_giang_vien);
ALTER TABLE lich_bao_cao ADD CONSTRAINT fk_lich_bao_cao_ma_bieu_mau FOREIGN KEY (ma_bieu_mau) REFERENCES bieu_mau(ma_bieu_mau);
ALTER TABLE bieu_mau ADD CONSTRAINT fk_bieu_mau_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
ALTER TABLE bieu_mau ADD CONSTRAINT fk_bieu_mau_ma_muc FOREIGN KEY (ma_muc) REFERENCES muc_bieu_mau(ma_muc);
CREATE INDEX idx_bieu_mau_ma_dot ON bieu_mau(ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX idx_bieu_mau_ma_muc ON bieu_mau(ma_muc) WHERE da_xoa = FALSE;
ALTER TABLE yeu_cau_them_slot ADD CONSTRAINT fk_yeu_cau_ma_bai FOREIGN KEY (ma_bai) REFERENCES bai_tuyen_dung(ma_bai) ON DELETE CASCADE;
ALTER TABLE yeu_cau_them_slot ADD CONSTRAINT fk_yeu_cau_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
ALTER TABLE yeu_cau_them_slot ADD CONSTRAINT fk_yeu_cau_ma_nguoi_gui FOREIGN KEY (ma_nguoi_gui) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE yeu_cau_them_slot ADD CONSTRAINT fk_yeu_cau_ma_nguoi_phan_hoi FOREIGN KEY (ma_nguoi_phan_hoi) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE don_sv ADD CONSTRAINT fk_don_sv_ma_sinh_vien FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
ALTER TABLE don_sv ADD CONSTRAINT fk_don_sv_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
ALTER TABLE don_sv ADD CONSTRAINT fk_don_sv_ma_phien_hien_tai FOREIGN KEY (ma_phien_hien_tai) REFERENCES phien_ojt(ma_phien);
ALTER TABLE don_sv ADD CONSTRAINT fk_don_sv_ma_bai_dn_moi FOREIGN KEY (ma_bai_dn_moi) REFERENCES bai_tuyen_dung(ma_bai);
ALTER TABLE don_sv ADD CONSTRAINT fk_don_sv_ma_nguoi_duyet FOREIGN KEY (ma_nguoi_duyet) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE phien_ojt ADD CONSTRAINT fk_phien_ojt_ma_don_sv FOREIGN KEY (ma_don_sv) REFERENCES don_sv(ma_don);
ALTER TABLE lich_bao_cao ADD CONSTRAINT fk_lich_bao_cao_nguoi_tao FOREIGN KEY (nguoi_tao) REFERENCES nguoi_dung(ma_nguoi_dung);

-- bo_rubric
ALTER TABLE bo_rubric ADD CONSTRAINT fk_bo_rubric_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
ALTER TABLE bo_rubric ADD CONSTRAINT fk_bo_rubric_nguoi_tao FOREIGN KEY (nguoi_tao) REFERENCES nguoi_dung(ma_nguoi_dung);

-- tieu_chi_rubric
ALTER TABLE tieu_chi_rubric ADD CONSTRAINT fk_tieu_chi_rubric_ma_bo_rubric FOREIGN KEY (ma_bo_rubric) REFERENCES bo_rubric(ma_bo_rubric) ON DELETE CASCADE;

-- bai_tuyen_dung
ALTER TABLE bai_tuyen_dung ADD CONSTRAINT fk_bai_tuyen_dung_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
ALTER TABLE bai_tuyen_dung ADD CONSTRAINT fk_bai_tuyen_dung_ma_doanh_nghiep FOREIGN KEY (ma_doanh_nghiep) REFERENCES doanh_nghiep(ma_doanh_nghiep) ON DELETE CASCADE;
ALTER TABLE bai_tuyen_dung ADD CONSTRAINT fk_bai_tuyen_dung_nguoi_duyet FOREIGN KEY (nguoi_duyet) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE bai_tuyen_dung ADD CONSTRAINT fk_bai_tuyen_dung_ma_hr_phu_trach FOREIGN KEY (ma_hr_phu_trach) REFERENCES nhan_vien_dn(ma_nhan_vien);
ALTER TABLE bai_tuyen_dung ADD CONSTRAINT fk_bai_nganh FOREIGN KEY (ma_nganh) REFERENCES nganh(ma_nganh) ON DELETE SET NULL;

-- yeu_cau_ky_nang
ALTER TABLE yeu_cau_ky_nang ADD CONSTRAINT fk_yeu_cau_ky_nang_ma_bai FOREIGN KEY (ma_bai) REFERENCES bai_tuyen_dung(ma_bai) ON DELETE CASCADE;
ALTER TABLE yeu_cau_ky_nang ADD CONSTRAINT fk_yeu_cau_ky_nang_ma_danh_muc FOREIGN KEY (ma_danh_muc_ky_nang) REFERENCES danh_muc_ky_nang(ma_danh_muc_ky_nang);

-- yeu_cau_ngoai_ngu
ALTER TABLE yeu_cau_ngoai_ngu ADD CONSTRAINT fk_yeu_cau_ngoai_ngu_ma_bai FOREIGN KEY (ma_bai) REFERENCES bai_tuyen_dung(ma_bai) ON DELETE CASCADE;

-- ho_so_ung_tuyen
ALTER TABLE ho_so_ung_tuyen ADD CONSTRAINT fk_ho_so_ung_tuyen_ma_sinh_vien FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
ALTER TABLE ho_so_ung_tuyen ADD CONSTRAINT fk_ho_so_ung_tuyen_ma_bai FOREIGN KEY (ma_bai) REFERENCES bai_tuyen_dung(ma_bai) ON DELETE CASCADE;
ALTER TABLE ho_so_ung_tuyen ADD CONSTRAINT fk_ho_so_ung_tuyen_nguoi_quyet_dinh FOREIGN KEY (nguoi_quyet_dinh) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE ho_so_ung_tuyen ADD CONSTRAINT fk_ho_so_ung_tuyen_ma_ho_so_ca_nhan FOREIGN KEY (ma_ho_so_ca_nhan) REFERENCES ho_so_ca_nhan(ma_ho_so_ca_nhan);
ALTER TABLE ho_so_ung_tuyen ADD CONSTRAINT fk_ho_so_ung_tuyen_ma_mentor FOREIGN KEY (ma_mentor) REFERENCES nhan_vien_dn(ma_nhan_vien);

-- ho_so_ca_nhan
ALTER TABLE ho_so_ca_nhan ADD CONSTRAINT fk_ho_so_ca_nhan_ma_sinh_vien FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;

-- phien_ojt
ALTER TABLE phien_ojt ADD CONSTRAINT fk_phien_ojt_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
ALTER TABLE phien_ojt ADD CONSTRAINT fk_phien_ojt_ma_sinh_vien FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
ALTER TABLE phien_ojt ADD CONSTRAINT fk_phien_ojt_ma_doanh_nghiep FOREIGN KEY (ma_doanh_nghiep) REFERENCES doanh_nghiep(ma_doanh_nghiep) ON DELETE CASCADE;
ALTER TABLE phien_ojt ADD CONSTRAINT fk_phien_ojt_ma_nhan_vien FOREIGN KEY (ma_nhan_vien) REFERENCES nhan_vien_dn(ma_nhan_vien);
ALTER TABLE phien_ojt ADD CONSTRAINT fk_phien_ojt_ma_giang_vien FOREIGN KEY (ma_giang_vien) REFERENCES giang_vien(ma_giang_vien);
ALTER TABLE phien_ojt ADD CONSTRAINT fk_phien_ojt_ma_ho_so_ung_tuyen FOREIGN KEY (ma_ho_so_ung_tuyen) REFERENCES ho_so_ung_tuyen(ma_ho_so);
ALTER TABLE phien_ojt ADD CONSTRAINT fk_phien_ojt_nguoi_xac_nhan FOREIGN KEY (nguoi_xac_nhan) REFERENCES nguoi_dung(ma_nguoi_dung);

-- nhat_ky_tuan
ALTER TABLE nhat_ky_tuan ADD CONSTRAINT fk_nhat_ky_tuan_ma_phien FOREIGN KEY (ma_phien) REFERENCES phien_ojt(ma_phien) ON DELETE CASCADE;
ALTER TABLE nhat_ky_tuan ADD CONSTRAINT fk_nhat_ky_tuan_nguoi_duyet FOREIGN KEY (nguoi_duyet) REFERENCES nguoi_dung(ma_nguoi_dung);

-- bai_nop
ALTER TABLE bai_nop ADD CONSTRAINT fk_bai_nop_ma_phien FOREIGN KEY (ma_phien) REFERENCES phien_ojt(ma_phien) ON DELETE CASCADE;
ALTER TABLE bai_nop ADD CONSTRAINT fk_bai_nop_ma_lich FOREIGN KEY (ma_lich) REFERENCES lich_bao_cao(ma_lich);
ALTER TABLE bai_nop ADD CONSTRAINT fk_bai_nop_nguoi_duyet FOREIGN KEY (nguoi_duyet) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE bai_nop ADD CONSTRAINT fk_bai_nop_nguoi_cham FOREIGN KEY (nguoi_cham) REFERENCES nguoi_dung(ma_nguoi_dung);

-- tap_bai_nop
ALTER TABLE tap_bai_nop ADD CONSTRAINT fk_tap_bai_nop_ma_bai_nop FOREIGN KEY (ma_bai_nop) REFERENCES bai_nop(ma_bai_nop) ON DELETE CASCADE;

-- nhan_xet_bai_nop
ALTER TABLE nhan_xet_bai_nop ADD CONSTRAINT fk_nhan_xet_bai_nop_ma_bai_nop FOREIGN KEY (ma_bai_nop) REFERENCES bai_nop(ma_bai_nop) ON DELETE CASCADE;
ALTER TABLE nhan_xet_bai_nop ADD CONSTRAINT fk_nhan_xet_bai_nop_nguoi_nhan_xet FOREIGN KEY (nguoi_nhan_xet) REFERENCES nguoi_dung(ma_nguoi_dung);

-- nhap_xuat_bai_nop
ALTER TABLE nhap_xuat_bai_nop ADD CONSTRAINT fk_nhap_xuat_bai_nop_ma_bai_nop FOREIGN KEY (ma_bai_nop) REFERENCES bai_nop(ma_bai_nop) ON DELETE CASCADE;
ALTER TABLE nhap_xuat_bai_nop ADD CONSTRAINT fk_nhap_xuat_bai_nop_nguoi_thuc_hien FOREIGN KEY (nguoi_thuc_hien) REFERENCES nguoi_dung(ma_nguoi_dung);

-- danh_gia_thuc_tap
ALTER TABLE danh_gia_thuc_tap ADD CONSTRAINT fk_danh_gia_thuc_tap_ma_phien FOREIGN KEY (ma_phien) REFERENCES phien_ojt(ma_phien) ON DELETE CASCADE;
ALTER TABLE danh_gia_thuc_tap ADD CONSTRAINT fk_danh_gia_thuc_tap_ma_bo_rubric FOREIGN KEY (ma_bo_rubric) REFERENCES bo_rubric(ma_bo_rubric);
ALTER TABLE danh_gia_thuc_tap ADD CONSTRAINT fk_danh_gia_thuc_tap_ma_nhan_vien_cham FOREIGN KEY (ma_nhan_vien_cham) REFERENCES nhan_vien_dn(ma_nhan_vien);

-- danh_gia_san_pham
ALTER TABLE danh_gia_san_pham ADD CONSTRAINT fk_danh_gia_san_pham_ma_phien FOREIGN KEY (ma_phien) REFERENCES phien_ojt(ma_phien) ON DELETE CASCADE;
ALTER TABLE danh_gia_san_pham ADD CONSTRAINT fk_danh_gia_san_pham_ma_bo_rubric FOREIGN KEY (ma_bo_rubric) REFERENCES bo_rubric(ma_bo_rubric);
ALTER TABLE danh_gia_san_pham ADD CONSTRAINT fk_danh_gia_san_pham_ma_giang_vien_cham FOREIGN KEY (ma_giang_vien_cham) REFERENCES giang_vien(ma_giang_vien);

-- diem_tong_ket
ALTER TABLE diem_tong_ket ADD CONSTRAINT fk_diem_tong_ket_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
ALTER TABLE diem_tong_ket ADD CONSTRAINT fk_diem_tong_ket_ma_sinh_vien FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
ALTER TABLE diem_tong_ket ADD CONSTRAINT fk_diem_tong_ket_nguoi_khoa FOREIGN KEY (nguoi_khoa) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE diem_thanh_phan ADD CONSTRAINT fk_diem_thanh_phan_ma_diem_tong_ket FOREIGN KEY (ma_diem_tong_ket) REFERENCES diem_tong_ket(ma_diem) ON DELETE CASCADE;
ALTER TABLE diem_thanh_phan ADD CONSTRAINT fk_diem_thanh_phan_ma_thanh_phan FOREIGN KEY (ma_thanh_phan) REFERENCES dot_thanh_phan_diem(ma_thanh_phan_diem);
ALTER TABLE diem_thanh_phan ADD CONSTRAINT fk_diem_thanh_phan_ma_nguoi_nhap FOREIGN KEY (ma_nguoi_nhap) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE hoi_dong ADD CONSTRAINT fk_hoi_dong_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
ALTER TABLE hoi_dong_thanh_vien ADD CONSTRAINT fk_hoi_dong_tv_ma_hoi_dong FOREIGN KEY (ma_hoi_dong) REFERENCES hoi_dong(ma_hoi_dong) ON DELETE CASCADE;
ALTER TABLE hoi_dong_thanh_vien ADD CONSTRAINT fk_hoi_dong_tv_ma_giang_vien FOREIGN KEY (ma_giang_vien) REFERENCES giang_vien(ma_giang_vien);
ALTER TABLE hoi_dong_sinh_vien ADD CONSTRAINT fk_hoi_dong_sv_ma_hoi_dong FOREIGN KEY (ma_hoi_dong) REFERENCES hoi_dong(ma_hoi_dong) ON DELETE CASCADE;
ALTER TABLE hoi_dong_sinh_vien ADD CONSTRAINT fk_hoi_dong_sv_ma_sinh_vien FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
ALTER TABLE hoi_dong_sinh_vien ADD CONSTRAINT fk_hoi_dong_sv_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
ALTER TABLE diem_hoi_dong ADD CONSTRAINT fk_diem_hoi_dong_ma_diem_tong_ket FOREIGN KEY (ma_diem_tong_ket) REFERENCES diem_tong_ket(ma_diem) ON DELETE CASCADE;
ALTER TABLE diem_hoi_dong ADD CONSTRAINT fk_diem_hoi_dong_ma_giang_vien FOREIGN KEY (ma_giang_vien) REFERENCES giang_vien(ma_giang_vien);
ALTER TABLE feedback_dn ADD CONSTRAINT fk_feedback_dn_ma_phien FOREIGN KEY (ma_phien) REFERENCES phien_ojt(ma_phien) ON DELETE CASCADE;
ALTER TABLE feedback_dn ADD CONSTRAINT fk_feedback_dn_ma_sinh_vien FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
ALTER TABLE feedback_dn ADD CONSTRAINT fk_feedback_dn_ma_doanh_nghiep FOREIGN KEY (ma_doanh_nghiep) REFERENCES doanh_nghiep(ma_doanh_nghiep) ON DELETE CASCADE;
ALTER TABLE lich_su_thu_dn ADD CONSTRAINT fk_lich_su_thu_dn_ma_doanh_nghiep FOREIGN KEY (ma_doanh_nghiep) REFERENCES doanh_nghiep(ma_doanh_nghiep) ON DELETE CASCADE;
ALTER TABLE lich_su_thu_dn ADD CONSTRAINT fk_lich_su_thu_dn_ma_nguoi_gui FOREIGN KEY (ma_nguoi_gui) REFERENCES nguoi_dung(ma_nguoi_dung);

-- to_trinh_doanh_nghiep_ngoai
ALTER TABLE to_trinh_doanh_nghiep_ngoai ADD CONSTRAINT fk_to_trinh_ma_sinh_vien FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
ALTER TABLE to_trinh_doanh_nghiep_ngoai ADD CONSTRAINT fk_to_trinh_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot) ON DELETE CASCADE;
ALTER TABLE to_trinh_doanh_nghiep_ngoai ADD CONSTRAINT fk_to_trinh_nguoi_duyet FOREIGN KEY (nguoi_duyet) REFERENCES nguoi_dung(ma_nguoi_dung);
ALTER TABLE to_trinh_doanh_nghiep_ngoai ADD CONSTRAINT fk_to_trinh_ma_doanh_nghiep FOREIGN KEY (ma_doanh_nghiep) REFERENCES doanh_nghiep(ma_doanh_nghiep);

-- dang_ky_mon
ALTER TABLE dang_ky_mon ADD CONSTRAINT fk_dang_ky_mon_ma_sinh_vien FOREIGN KEY (ma_sinh_vien) REFERENCES sinh_vien(ma_sinh_vien) ON DELETE CASCADE;
ALTER TABLE dang_ky_mon ADD CONSTRAINT fk_dang_ky_mon_ma_hoc_phan FOREIGN KEY (ma_hoc_phan) REFERENCES hoc_phan(ma_hoc_phan);
ALTER TABLE dang_ky_mon ADD CONSTRAINT fk_dang_ky_mon_ma_dot FOREIGN KEY (ma_dot) REFERENCES dot_ojt(ma_dot);

-- thong_bao
ALTER TABLE thong_bao ADD CONSTRAINT fk_thong_bao_ma_nguoi_dung FOREIGN KEY (ma_nguoi_dung) REFERENCES nguoi_dung(ma_nguoi_dung) ON DELETE CASCADE;

-- nhat_ky_he_thong
ALTER TABLE nhat_ky_he_thong ADD CONSTRAINT fk_nhat_ky_he_thong_ma_nguoi_dung FOREIGN KEY (ma_nguoi_dung) REFERENCES nguoi_dung(ma_nguoi_dung);

-- lan_import
ALTER TABLE lan_import ADD CONSTRAINT fk_lan_import_nguoi_thuc_hien FOREIGN KEY (nguoi_thuc_hien) REFERENCES nguoi_dung(ma_nguoi_dung);

-- ============================================================================
-- BƯỚC 3: THÊM TẤT CẢ UNIQUE TỔ HỢP
-- ============================================================================

ALTER TABLE ky_nang ADD CONSTRAINT uk_ky_nang_sv_danh_muc UNIQUE (ma_sinh_vien, ma_danh_muc_ky_nang);
ALTER TABLE dot_ojt ADD CONSTRAINT uk_dot_ojt_hoc_ky_nam_hoc_ten_dot UNIQUE (hoc_ky, nam_hoc, ten_dot);
CREATE INDEX idx_dot_ojt_ma_hoc_phan ON dot_ojt(ma_hoc_phan) WHERE ma_hoc_phan IS NOT NULL;
-- (Đợt 2A) UNIQUE lich_bao_cao (ma_dot, loai) và phien_ojt (ma_sinh_vien, ma_dot) toàn phần
-- được thay bằng partial unique ở BƯỚC 5 bên dưới.
ALTER TABLE nhat_ky_tuan ADD CONSTRAINT uk_nhat_ky_tuan_phien_tuan UNIQUE (ma_phien, tuan);
ALTER TABLE bai_nop ADD CONSTRAINT uk_bai_nop_phien_lich_ban UNIQUE (ma_phien, ma_lich, phien_ban);
ALTER TABLE ho_so_ung_tuyen ADD CONSTRAINT uk_ho_so_ung_tuyen_sv_bai UNIQUE (ma_sinh_vien, ma_bai);
ALTER TABLE danh_gia_thuc_tap ADD CONSTRAINT uk_danh_gia_thuc_tap_ma_phien UNIQUE (ma_phien);
ALTER TABLE danh_gia_san_pham ADD CONSTRAINT uk_danh_gia_san_pham_ma_phien UNIQUE (ma_phien);
ALTER TABLE diem_tong_ket ADD CONSTRAINT uk_diem_tong_ket_sinh_vien_dot UNIQUE (ma_sinh_vien, ma_dot);
ALTER TABLE diem_thanh_phan ADD CONSTRAINT uk_diem_thanh_phan_diem_thanh_phan UNIQUE (ma_diem_tong_ket, ma_thanh_phan);
ALTER TABLE hoi_dong_thanh_vien ADD CONSTRAINT uk_hoi_dong_thanh_vien UNIQUE (ma_hoi_dong, ma_giang_vien);
ALTER TABLE hoi_dong_sinh_vien ADD CONSTRAINT uk_hoi_dong_sinh_vien_sv_dot UNIQUE (ma_sinh_vien, ma_dot);
ALTER TABLE diem_hoi_dong ADD CONSTRAINT uk_diem_hoi_dong_diem_gv UNIQUE (ma_diem_tong_ket, ma_giang_vien);
ALTER TABLE feedback_dn ADD CONSTRAINT uk_feedback_dn_ma_phien UNIQUE (ma_phien);

-- ============================================================================
-- BƯỚC 4: THÊM CHECK CONSTRAINT (trong số_dot_ojt)
-- ============================================================================

ALTER TABLE dot_ojt ADD CONSTRAINT chk_dot_ojt_trong_so CHECK (trong_so_diem_doanh_nghiep + trong_so_giang_vien = 100);
ALTER TABLE dot_ojt ADD CONSTRAINT chk_dot_ojt_ngay CHECK (ngay_ket_thuc > ngay_bat_dau);

ALTER TABLE bai_tuyen_dung ADD CONSTRAINT chk_so_luong_con_lai CHECK (so_luong_con_lai <= so_luong);

ALTER TABLE diem_tong_ket ADD CONSTRAINT chk_diem_tong_ket_trong_so CHECK (trong_so_doanh_nghiep + trong_so_giang_vien = 100);

-- ============================================================================
-- BƯỚC 5: INDEX CHO CÁC CỘT TRUY VẤN THƯỜNG XUYÊN
-- ============================================================================

-- UNIQUE dạng partial: bản ghi đã xoá mềm không chiếm khoá của bản ghi mới
CREATE UNIQUE INDEX ux_nguoi_dung_email ON nguoi_dung(email) WHERE da_xoa = FALSE;
CREATE UNIQUE INDEX ux_nguoi_dung_cccd ON nguoi_dung(cccd)
    WHERE da_xoa = FALSE AND cccd IS NOT NULL;
CREATE INDEX idx_nguoi_dung_vai_tro ON nguoi_dung(vai_tro) WHERE da_xoa = FALSE;
CREATE INDEX idx_nguoi_dung_trang_thai ON nguoi_dung(trang_thai) WHERE da_xoa = FALSE;

CREATE UNIQUE INDEX ux_sinh_vien_ma_so ON sinh_vien(ma_so_sinh_vien) WHERE da_xoa = FALSE;
CREATE UNIQUE INDEX ux_giang_vien_ma_so ON giang_vien(ma_so_giang_vien) WHERE da_xoa = FALSE;
CREATE UNIQUE INDEX ux_giao_vu_ma_so ON giao_vu(ma_so_can_bo) WHERE da_xoa = FALSE;
CREATE UNIQUE INDEX ux_doanh_nghiep_mst ON doanh_nghiep(ma_so_thue) WHERE da_xoa = FALSE;
CREATE INDEX idx_nhan_vien_dn_dn ON nhan_vien_dn(ma_doanh_nghiep) WHERE da_xoa = FALSE;
CREATE UNIQUE INDEX ux_nhan_vien_dn_nguoi_dung ON nhan_vien_dn(ma_nguoi_dung)
    WHERE da_xoa = FALSE AND ma_nguoi_dung IS NOT NULL;
CREATE UNIQUE INDEX ux_de_xuat_ma_doanh_nghiep ON de_xuat_doanh_nghiep(ma_doanh_nghiep)
    WHERE ma_doanh_nghiep IS NOT NULL AND da_xoa = FALSE;
CREATE INDEX idx_de_xuat_nguoi_de_xuat ON de_xuat_doanh_nghiep(ma_nguoi_de_xuat) WHERE da_xoa = FALSE;
CREATE INDEX idx_de_xuat_trang_thai ON de_xuat_doanh_nghiep(trang_thai) WHERE da_xoa = FALSE;

CREATE INDEX idx_dot_ojt_trang_thai ON dot_ojt(trang_thai) WHERE da_xoa = FALSE;
CREATE INDEX idx_dot_ojt_hoc_ky_nam_hoc ON dot_ojt(hoc_ky, nam_hoc) WHERE da_xoa = FALSE;

CREATE INDEX idx_bai_tuyen_dung_ma_dot ON bai_tuyen_dung(ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX idx_bai_tuyen_dung_ma_dn ON bai_tuyen_dung(ma_doanh_nghiep) WHERE da_xoa = FALSE;
CREATE INDEX idx_bai_tuyen_dung_trang_thai ON bai_tuyen_dung(trang_thai_duyet) WHERE da_xoa = FALSE;

CREATE INDEX idx_ho_so_ung_tuyen_sv ON ho_so_ung_tuyen(ma_sinh_vien) WHERE da_xoa = FALSE;
CREATE INDEX idx_ho_so_ung_tuyen_bai ON ho_so_ung_tuyen(ma_bai) WHERE da_xoa = FALSE;

CREATE UNIQUE INDEX ux_phien_chinh_sv_dot ON phien_ojt(ma_sinh_vien, ma_dot)
    WHERE la_phien_chinh AND da_xoa = FALSE;
CREATE INDEX idx_phien_ojt_sv_dot ON phien_ojt(ma_sinh_vien, ma_dot) WHERE da_xoa = FALSE;
CREATE UNIQUE INDEX ux_lich_chung_dot_loai ON lich_bao_cao(ma_dot, loai)
    WHERE ma_giang_vien IS NULL AND da_xoa = FALSE;
CREATE UNIQUE INDEX ux_lich_rieng_dot_loai_gv ON lich_bao_cao(ma_dot, loai, ma_giang_vien)
    WHERE ma_giang_vien IS NOT NULL AND da_xoa = FALSE;
CREATE UNIQUE INDEX ux_hoi_dong_ten_dot ON hoi_dong(ma_dot, ten_hoi_dong) WHERE da_xoa = FALSE;
CREATE INDEX idx_hoi_dong_dot ON hoi_dong(ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX idx_hoi_dong_sv_hoi_dong ON hoi_dong_sinh_vien(ma_hoi_dong) WHERE da_xoa = FALSE;
CREATE INDEX idx_diem_hoi_dong_diem ON diem_hoi_dong(ma_diem_tong_ket) WHERE da_xoa = FALSE;
CREATE INDEX idx_feedback_dn_dn ON feedback_dn(ma_doanh_nghiep) WHERE da_xoa = FALSE;
CREATE INDEX idx_lich_su_thu_dn_dn ON lich_su_thu_dn(ma_doanh_nghiep) WHERE da_xoa = FALSE;
CREATE UNIQUE INDEX ux_dot_thanh_phan_ten ON dot_thanh_phan_diem(ma_dot, ten_thanh_phan) WHERE da_xoa = FALSE;
CREATE INDEX idx_dot_thanh_phan_dot ON dot_thanh_phan_diem(ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX idx_yeu_cau_them_slot_bai ON yeu_cau_them_slot(ma_bai) WHERE da_xoa = FALSE;
CREATE INDEX idx_yeu_cau_them_slot_dot ON yeu_cau_them_slot(ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX idx_don_sv_sv_dot_loai ON don_sv(ma_sinh_vien, ma_dot, loai_don) WHERE da_xoa = FALSE;
CREATE INDEX idx_don_sv_trang_thai ON don_sv(trang_thai) WHERE da_xoa = FALSE;
CREATE INDEX idx_phien_ojt_dot ON phien_ojt(ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX idx_phien_ojt_sv ON phien_ojt(ma_sinh_vien) WHERE da_xoa = FALSE;
CREATE INDEX idx_phien_ojt_gv ON phien_ojt(ma_giang_vien) WHERE da_xoa = FALSE;
CREATE INDEX idx_phien_ojt_dn ON phien_ojt(ma_doanh_nghiep) WHERE da_xoa = FALSE;

CREATE INDEX idx_nhat_ky_tuan_phien ON nhat_ky_tuan(ma_phien) WHERE da_xoa = FALSE;
CREATE INDEX idx_bai_nop_phien ON bai_nop(ma_phien) WHERE da_xoa = FALSE;

CREATE INDEX idx_diem_tong_ket_dot ON diem_tong_ket(ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX idx_diem_tong_ket_sv ON diem_tong_ket(ma_sinh_vien) WHERE da_xoa = FALSE;

-- Học phần & đăng ký môn theo đợt
CREATE UNIQUE INDEX ux_hoc_phan_ten_loai ON hoc_phan(ten_hoc_phan, loai_mon, hoc_ky, nam_hoc, khoa_ap_dung)
    WHERE da_xoa = FALSE;
CREATE UNIQUE INDEX ux_hoc_phan_ma_qldt ON hoc_phan(ma_qldt)
    WHERE da_xoa = FALSE AND ma_qldt IS NOT NULL;
CREATE UNIQUE INDEX ux_dang_ky_mon_sv_dot ON dang_ky_mon(ma_sinh_vien, ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX idx_dang_ky_mon_dot ON dang_ky_mon(ma_dot) WHERE da_xoa = FALSE;
CREATE INDEX idx_dang_ky_mon_hoc_phan ON dang_ky_mon(ma_hoc_phan) WHERE da_xoa = FALSE;

CREATE INDEX idx_thong_bao_nguoi_dung ON thong_bao(ma_nguoi_dung) WHERE da_xoa = FALSE;
CREATE INDEX idx_nhat_ky_he_thong_ngay ON nhat_ky_he_thong(ngay_tao);

CREATE UNIQUE INDEX ux_nganh_ten ON nganh(ten_nganh) WHERE da_xoa = FALSE;

-- Danh mục ngành đào tạo của trường (nguồn: ute.udn.vn/GioiThieu/7/Tong-quan-cac-chuyen-nganh)
INSERT INTO nganh (ma_nganh, ten_nganh, ten_khoa, thu_tu) VALUES
    ('a17a0000-0000-0000-0000-000000000001', 'Công nghệ Kỹ thuật Cơ khí', 'Khoa Cơ khí', 1),
    ('a17a0000-0000-0000-0000-000000000002', 'Công nghệ Kỹ thuật Ô tô', 'Khoa Cơ khí', 2),
    ('a17a0000-0000-0000-0000-000000000003', 'Công nghệ Kỹ thuật Nhiệt', 'Khoa Cơ khí', 3),
    ('a17a0000-0000-0000-0000-000000000004', 'Công nghệ Kỹ thuật Cơ Điện tử', 'Khoa Cơ khí', 4),
    ('a17a0000-0000-0000-0000-000000000005', 'Công nghệ Kỹ thuật Điện - Điện tử', 'Khoa Điện - Điện tử', 5),
    ('a17a0000-0000-0000-0000-000000000006', 'Công nghệ Kỹ thuật Điện tử - Viễn thông', 'Khoa Điện - Điện tử', 6),
    ('a17a0000-0000-0000-0000-000000000007', 'Công nghệ Kỹ thuật Điều khiển và Tự động hóa', 'Khoa Điện - Điện tử', 7),
    ('a17a0000-0000-0000-0000-000000000008', 'Công nghệ số', 'Khoa Công nghệ số', 8),
    ('a17a0000-0000-0000-0000-000000000009', 'Công nghệ Kỹ thuật Xây dựng', 'Khoa Kỹ thuật Xây dựng', 9),
    ('a17a0000-0000-0000-0000-000000000010', 'Công nghệ Kỹ thuật Giao thông', 'Khoa Kỹ thuật Xây dựng', 10),
    ('a17a0000-0000-0000-0000-000000000011', 'Kỹ thuật Cơ sở Hạ tầng', 'Khoa Kỹ thuật Xây dựng', 11),
    ('a17a0000-0000-0000-0000-000000000012', 'Công nghệ kỹ thuật Kiến trúc', 'Khoa Kỹ thuật Xây dựng', 12),
    ('a17a0000-0000-0000-0000-000000000013', 'Công nghệ Kỹ thuật Môi trường', 'Khoa Công nghệ Hóa học - Môi trường', 13),
    ('a17a0000-0000-0000-0000-000000000014', 'Kỹ thuật Thực phẩm', 'Khoa Công nghệ Hóa học - Môi trường', 14),
    ('a17a0000-0000-0000-0000-000000000015', 'Công nghệ Vật liệu', 'Khoa Công nghệ Hóa học - Môi trường', 15),
    ('a17a0000-0000-0000-0000-000000000016', 'Sinh học ứng dụng', 'Khoa Công nghệ Hóa học - Môi trường', 16),
    ('a17a0000-0000-0000-0000-000000000017', 'Sư phạm Kỹ thuật công nghiệp', 'Khoa Sư phạm Công nghiệp', 17);

-- ============================================================================
-- KẾT THÚC SCHEMA (46 bảng)
-- ============================================================================
