/**
 * Kiểu dữ liệu trả về từ API (khớp DTO backend, JSON camelCase).
 */

// ---------------------------------------------------------------------------
// Auth
// ---------------------------------------------------------------------------
export interface LoginResponse {
  accessToken: string
  refreshToken: string
  accessTokenHetHan: string
  maNguoiDung: string
  email: string
  hoTen: string
  vaiTro: string
  /** Vai trò phụ (kiêm nhiệm), cách nhau bởi dấu phẩy. */
  vaiTroPhu?: string | null
  maSinhVien: string | null
  maGiangVien: string | null
  maDoanhNghiep: string | null
  maNhanVien?: string | null
  /** Vai trò nội bộ doanh nghiệp: HR | Mentor | CaHai */
  vaiTroNoiBo?: string | null
  phaiDoiMatKhau: boolean
  hanDoiMatKhau: string | null
  soNgayConLaiDoiMatKhau: number | null
  quaHanDoiMatKhau: boolean
  sapHetHanDoiMatKhau: boolean
  canhBao: string | null
}

export interface ThongTinNguoiDung {
  maNguoiDung: string
  hoTen: string
  email: string
  vaiTro: string
  /** Vai trò phụ (kiêm nhiệm), cách nhau bởi dấu phẩy. */
  vaiTroPhu?: string | null
  trangThai: string
  phaiDoiMatKhau: boolean
  soDienThoai: string | null
  anhDaiDien: string | null
  maSinhVien: string | null
  maGiangVien: string | null
  maDoanhNghiep: string | null
  maNhanVien?: string | null
  vaiTroNoiBo?: string | null
  hanDoiMatKhau: string | null
  soNgayConLaiDoiMatKhau: number | null
  quaHanDoiMatKhau: boolean
  sapHetHanDoiMatKhau: boolean
  canhBao: string | null
}

// ---------------------------------------------------------------------------
// Người dùng
// ---------------------------------------------------------------------------
export interface HoSoNguoiDung {
  maSinhVien?: string | null
  maGiangVien?: string | null
  maNhanVien?: string | null
  maGiaoVu?: string | null
  maSoSinhVien?: string | null
  lop?: string | null
  khoa?: string | null
  nganhHoc?: string | null
  heDaoTao?: string | null
  diemTichLuy?: number | null
  maSoGiangVien?: string | null
  hocVi?: string | null
  boMon?: string | null
  chuyenMon?: string | null
  soSinhVienToiDa?: number | null
  maSoCanBo?: string | null
  boPhan?: string | null
  chucVu?: string | null
  maDoanhNghiep?: string | null
  tenDoanhNghiep?: string | null
  chucDanh?: string | null
  soSinhVienHuongDanToiDa?: number | null
  /** HR | Mentor | CaHai (nhân viên doanh nghiệp) */
  vaiTroNoiBo?: string | null
}

export interface NguoiDung {
  maNguoiDung: string
  hoTen: string
  email: string
  vaiTro: string
  /** Vai trò phụ (kiêm nhiệm), cách nhau bởi dấu phẩy. */
  vaiTroPhu?: string | null
  trangThai: string
  phaiDoiMatKhau: boolean
  soDienThoai: string | null
  cccd: string | null
  ngaySinh: string | null
  ngayCapTaiKhoan: string | null
  ngayTao: string
  hoSo?: HoSoNguoiDung | null
}

// ---------------------------------------------------------------------------
// Đợt thực tập
// ---------------------------------------------------------------------------
export interface DotOjt {
  maDot: string
  tenDot: string
  hocKy: string
  namHoc: string
  ngayBatDau: string
  ngayKetThuc: string
  hanUngTuyen: string | null
  ngayChotDanhSach: string | null
  ngayBatDauThucTap: string | null
  ngayKetThucThucTap: string | null
  ngayCongBoDiem: string | null
  trangThai: string
  trongSoDiemDoanhNghiep: number
  trongSoGiangVien: number
  ghiChu: string | null
  soBaiTuyenDung: number
  soDangKyHocKyDoanhNghiep: number
  soDangKyThucTapTotNghiep: number
  ngayTao: string
}

// ---------------------------------------------------------------------------
// Học phần & đăng ký môn theo đợt
// ---------------------------------------------------------------------------
export interface HocPhan {
  maHocPhan: string
  tenHocPhan: string
  loaiMon: string
  hocKy: string | null
  namHoc: string | null
  soTinChi: number | null
  moTa: string | null
  soSinhVienDangKy: number
}

export interface DangKyMon {
  maDangKy: string
  maDot: string
  tenDot: string
  maSinhVien: string
  maSoSinhVien: string
  hoTen: string
  email: string | null
  lop: string | null
  khoa: string | null
  nganhHoc: string | null
  heDaoTao: string | null
  maHocPhan: string
  tenHocPhan: string
  loaiMon: string
  trangThai: string
  ngayDangKy: string
}

export interface DangKyCuaToi {
  maDangKy: string
  maDot: string
  tenDot: string
  hocKy: string
  namHoc: string
  maHocPhan: string
  tenHocPhan: string
  loaiMon: string
  soTinChi: number | null
  trangThai: string
  ngayDangKy: string
}

// ---------------------------------------------------------------------------
// Bài tuyển dụng
// ---------------------------------------------------------------------------
export interface YeuCauKyNang {
  maDanhMucKyNang: string
  tenKyNang?: string | null
  mucDoToiThieu?: number | null
  batBuoc: boolean
}

export interface YeuCauNgoaiNgu {
  ngonNgu: string
  diemToiThieu?: number | null
  capDoToiThieu?: string | null
  batBuoc: boolean
}

export interface DanhMucKyNang {
  maDanhMucKyNang: string
  tenKyNang: string
  nhomKyNang: string | null
  moTa: string | null
}

export interface BaiTuyenDung {
  maBai: string
  maDot: string
  tenDot?: string | null
  maDoanhNghiep: string
  tenDoanhNghiep?: string | null
  maHrPhuTrach?: string | null
  tenHrPhuTrach?: string | null
  tenViTri: string
  moTaCongViec: string | null
  yeuCauChung: string | null
  soLuong: number
  soLuongConLai: number
  phienBan: number
  hanNopUngTuyen: string | null
  /** Hạn ứng tuyển chung của đợt (1 tháng kể từ ngày bắt đầu đợt). */
  hanUngTuyenDot?: string | null
  diaDiem: string | null
  loaiHinhLamViec: string | null
  mucHoTro: string | null
  soNamKinhNghiemToiThieu: number | null
  moTaKinhNghiem: string | null
  trangThaiDuyet: string
  nguoiDuyet: string | null
  tenNguoiDuyet?: string | null
  ngayDuyet: string | null
  lyDoTraVe: string | null
  trangThaiTuyen: string
  soHoSoUngTuyen: number
  yeuCauKyNangs: YeuCauKyNang[]
  yeuCauNgoaiNgus: YeuCauNgoaiNgu[]
  ngayTao: string
}

// ---------------------------------------------------------------------------
// Ứng tuyển
// ---------------------------------------------------------------------------
export interface HoSoUngTuyen {
  maHoSo: string
  maBai: string
  tenViTri?: string | null
  tenDoanhNghiep?: string | null
  maDot?: string | null
  maSinhVien: string
  maSoSinhVien?: string | null
  hoTenSinhVien?: string | null
  emailSinhVien?: string | null
  lop?: string | null
  nganhHoc?: string | null
  maHoSoCaNhan?: string | null
  tieuDeHoSo?: string | null
  viTriMongMuon?: string | null
  urlFileCv?: string | null
  coFileCv: boolean
  tenFileCv?: string | null
  maMentor?: string | null
  tenMentor?: string | null
  emailMentor?: string | null
  ngayGanMentor?: string | null
  trangThai: string
  ngayNop: string | null
  ngayPhongVan: string | null
  hinhThucPhongVan: string | null
  ketQuaPhongVan: string | null
  lyDoTuChoi: string | null
  ngayQuyetDinh: string | null
  daGuiEmail: boolean
  ngayTao: string
}

export interface KetQuaTiepNhan {
  maHoSo: string
  trangThai: string
  soLuongConLai: number
  phienBan: number
  daGuiEmail: boolean
}

// ---------------------------------------------------------------------------
// Phiên thực tập
// ---------------------------------------------------------------------------
export interface PhienOjt {
  maPhien: string
  maDot: string
  tenDot?: string | null
  maSinhVien: string
  maSoSinhVien?: string | null
  hoTenSinhVien?: string | null
  emailSinhVien?: string | null
  lop?: string | null
  nganhHoc?: string | null
  maDoanhNghiep: string
  tenDoanhNghiep?: string | null
  maNhanVien?: string | null
  tenNhanVien?: string | null
  maGiangVien?: string | null
  tenGiangVien?: string | null
  maHoSoUngTuyen?: string | null
  viTriThucTap?: string | null
  ngayBatDau: string | null
  ngayKetThuc: string | null
  trangThai: string
  lyDoNghi: string | null
  ngayNghi: string | null
  ghiChu: string | null
  soNhatKy: number
  soBaiNop: number
  ngayTao: string
}

// ---------------------------------------------------------------------------
// Nhật ký tuần
// ---------------------------------------------------------------------------
export interface NhatKyTuan {
  maNhatKy: string
  maPhien: string
  tuan: number
  ngayNop: string | null
  noiDungCongViec: string | null
  thanhTichDuoc: string | null
  vanDeKhoKhan: string | null
  keHoachTuanSau: string | null
  urlFileKy: string | null
  trangThaiDuyet: string
  nguoiDuyet: string | null
  ngayDuyet: string | null
  danhGiaMentor: number | null
  nhanXetMentor: string | null
  danhGiaGiangVien: number | null
  nhanXetGiangVien: string | null
  laDuyetThay: boolean
  lyDoDuyetThay: string | null
  maSinhVien?: string | null
  maSoSinhVien?: string | null
  hoTenSinhVien?: string | null
  ngayTao: string
}

// ---------------------------------------------------------------------------
// Lịch báo cáo / bài nộp
// ---------------------------------------------------------------------------
export interface LichBaoCao {
  maLich: string
  maDot: string
  tenDot?: string | null
  loai: string
  tieuDe: string
  moTa: string | null
  fileMauUrl: string | null
  ngayBatDauNop: string | null
  hanNop: string
  batBuoc: boolean
  daKhoa: boolean
  quaHan: boolean
  soBaiNop: number
  nguoiTao: string | null
  ngayTao: string
}

export interface BaiNop {
  maBaiNop: string
  maPhien: string
  maLich: string
  tenLich?: string | null
  loaiLich?: string | null
  phienBan: number
  laPhienBanHienTai: boolean
  tenGocFile: string | null
  urlFile: string | null
  ngayNop: string
  trangThaiNop: string
  trangThaiDuyet: string
  nguoiDuyet: string | null
  ngayDuyet: string | null
  nhanXet: string | null
  diem: number | null
  nguoiCham: string | null
  ngayCham: string | null
  maSinhVien?: string | null
  maSoSinhVien?: string | null
  hoTenSinhVien?: string | null
  ngayTao: string
}

// ---------------------------------------------------------------------------
// Tờ trình doanh nghiệp ngoài
// ---------------------------------------------------------------------------
export interface ToTrinhDnNgoai {
  maToTrinh: string
  maSinhVien: string
  maSoSinhVien?: string | null
  hoTenSinhVien?: string | null
  maDot: string
  tenDot?: string | null
  tenDoanhNghiep: string
  maSoThue: string | null
  diaChi: string | null
  linhVuc: string | null
  viTriThucTap: string | null
  nguoiHuongDan: string | null
  chucVuNguoiHuongDan: string | null
  emailNguoiHuongDan: string | null
  soDienThoaiNguoiHuongDan: string | null
  lyDoChon: string | null
  trangThaiDuyet: string
  nguoiDuyet: string | null
  ngayDuyet: string | null
  ghiChuKiemTra: string | null
  maDoanhNghiep: string | null
  tenDoanhNghiepDaTao: string | null
  ngayTao: string
}

// ---------------------------------------------------------------------------
// Hồ sơ sinh viên
// ---------------------------------------------------------------------------
export interface ChungChi {
  maChungChi: string
  maSinhVien: string
  maSoSinhVien?: string | null
  hoTenSinhVien?: string | null
  tenChungChi: string | null
  ngonNgu: string | null
  soDiem: number | null
  capDo: string | null
  ngayCap: string | null
  ngayHetHan: string | null
  noiCap: string | null
  urlFileScan: string | null
  trangThaiXacMinh: string
  nguoiXacMinh: string | null
  ghiChu: string | null
  ngayTao: string
}

export interface KyNangSinhVien {
  maKyNang: string
  maSinhVien: string
  maDanhMucKyNang: string
  tenKyNang?: string | null
  nhomKyNang?: string | null
  mucDo: number | null
  soNamKinhNghiem: number | null
  moTa: string | null
  ngayTao: string
}

export interface KinhNghiem {
  maKinhNghiem: string
  maSinhVien: string
  tenCongTy: string | null
  viTriLamViec: string | null
  linhVuc: string | null
  tuNgay: string | null
  denNgay: string | null
  moTaCongViec: string | null
  ngayTao: string
}

// ---------------------------------------------------------------------------
// Hồ sơ cá nhân (CV) — sinh viên tạo nhiều hồ sơ, chọn khi ứng tuyển
// ---------------------------------------------------------------------------
export interface HoSoCaNhan {
  maHoSoCaNhan: string
  maSinhVien: string
  maSoSinhVien?: string | null
  hoTenSinhVien?: string | null
  lop?: string | null
  nganhHoc?: string | null
  emailSinhVien?: string | null
  tieuDe: string
  viTriMongMuon: string | null
  thuGioiThieu: string | null
  urlFileCv: string | null
  coFileCv: boolean
  tenFileCv: string | null
  kichThuocFileCv: number | null
  kyNangs: KyNangSinhVien[]
  kinhNghiems: KinhNghiem[]
  chungChis: ChungChi[]
  ngayTao: string
  ngaySua: string | null
}

export interface LuuHoSoCaNhan {
  tieuDe: string
  viTriMongMuon?: string | null
  thuGioiThieu?: string | null
  urlFileCv?: string | null
  maKyNangs: string[]
  maKinhNghiems: string[]
  maChungChis: string[]
}

/** Sinh viên tìm thấy để thêm vào bài tuyển dụng. */
export interface SinhVienChon {
  maSinhVien: string
  maSoSinhVien: string
  hoTen: string
  email: string
  lop: string | null
  nganhHoc: string | null
  soHoSoCaNhan: number
}

// ---------------------------------------------------------------------------
// Rubric & chấm điểm
// ---------------------------------------------------------------------------
export interface TieuChiRubric {
  maTieuChi: string
  tenTieuChi: string
  moTa: string | null
  trongSo: number
  thuTu: number
}

export interface BoRubric {
  maBoRubric: string
  maDot: string
  tenDot?: string | null
  loai: string
  tenBo: string
  moTa: string | null
  trangThai: string
  nguoiTao: string | null
  tieuChis: TieuChiRubric[]
  tongTrongSo: number
  soTieuChi: number
  daSuDung: boolean
  ngayTao: string
  ngaySua: string | null
}

export interface DiemTieuChi {
  maTieuChi: string
  tenTieuChi: string
  trongSo: number
  diem: number
}

export interface PhieuDanhGia {
  maDanhGia: string
  maPhien: string
  maDot: string
  tenDot?: string | null
  maSinhVien: string
  maSoSinhVien?: string | null
  hoTenSinhVien?: string | null
  tenDoanhNghiep?: string | null
  maBoRubric: string
  tenBoRubric?: string | null
  maNhanVienCham?: string
  tenNhanVienCham?: string | null
  maGiangVienCham?: string
  tenGiangVienCham?: string | null
  diemChiTiet: DiemTieuChi[]
  diemTong: number
  nhanXet: string | null
  trangThai: string
  ngayCham: string | null
  ngayTao: string
  ngaySua: string | null
}

export interface DiemTongKet {
  maDiem: string
  maDot: string
  tenDot?: string | null
  maSinhVien: string
  maSoSinhVien?: string | null
  hoTenSinhVien?: string | null
  lop?: string | null
  nganhHoc?: string | null
  maPhien?: string | null
  maGiangVien?: string | null
  tenGiangVien?: string | null
  tenDoanhNghiep?: string | null
  diemThucTap: number | null
  diemSanPham: number | null
  trongSoDoanhNghiep: number
  trongSoGiangVien: number
  diemTongTuDong: number | null
  diemTongDieuChinh: number | null
  diemCuoiCung: number | null
  xepLoai: string | null
  trangThaiKhoa: string
  nguoiKhoa: string | null
  tenNguoiKhoa: string | null
  ngayKhoa: string | null
  lyDoSuaDiem: string | null
  ngayTao: string
  ngaySua: string | null
}

export interface DashboardDiem {
  maDot: string
  tenDot: string | null
  tongSinhVien: number
  daChot: number
  chuaChot: number
  daKhoa: number
  chuaKhoa: number
  diemTrungBinh: number | null
  soDat: number
  tyLeDat: number | null
  danhSachXepLoai: { xepLoai: string; soLuong: number }[]
  danhSachDoanhNghiep: {
    maDoanhNghiep: string
    tenDoanhNghiep: string | null
    soSinhVien: number
    soDaChot: number
    diemTrungBinh: number | null
  }[]
}

// ---------------------------------------------------------------------------
// Thông báo & nhật ký hệ thống
// ---------------------------------------------------------------------------
export interface ThongBao {
  maThongBao: string
  maNguoiDung: string
  loaiSuKien: string
  tieuDe: string
  noiDung: string
  urlDiDen: string | null
  daDoc: boolean
  daGuiMail: boolean
  ngayDoc: string | null
  ngayTao: string
}

export interface GuiThongBaoKetQua {
  soNguoiNhan: number
  thongBaos: ThongBao[]
}

export interface NhatKyHeThong {
  maNhatKy: string
  maNguoiDung: string | null
  emailNguoiDung: string | null
  hoTenNguoiDung: string | null
  hanhDong: string
  tenBang: string
  maBanGhi: string
  moTa: string | null
  giaTriCu: string | null
  giaTriMoi: string | null
  diaChiIp: string | null
  ngayTao: string
}
