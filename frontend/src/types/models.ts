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
  ngayCongBoDiem: string | null
  hanNopDiem: string | null
  trangThai: string
  trongSoDiemDoanhNghiep: number
  trongSoGiangVien: number
  ghiChu: string | null
  soBaiTuyenDung: number
  soDangKyHocKyDoanhNghiep: number
  soDangKyThucTapTotNghiep: number
  /** Học phần QLDT gắn cố định với đợt (hiển thị đúng từ Danh mục học phần QLDT). */
  maHocPhan?: string | null
  maQldt?: string | null
  tenHocPhan?: string | null
  loaiMon?: string | null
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
  maQldt: string | null
  maCtdt: string | null
  khoaApDung: string | null
  soTinChi: number | null
  moTa: string | null
  /** Ngày hiệu lực lớp học phần trên QLDT (Phòng Đào tạo công bố), dạng yyyy-MM-dd. */
  ngayHieuLuc: string | null
  soSinhVienDangKy: number
}

/** Một dòng danh mục lớp học phần xuất từ QLDT (import cập nhật ngày hiệu lực). */
export interface DongImportQldt {
  dong: number
  maQldt: string
  tenHocPhan?: string | null
  soTinChi?: number | null
  ngayHieuLuc?: string | null
  hocKy?: string | null
  namHoc?: string | null
  loaiMon?: string | null
}

export interface DongXemTruocQldt {
  maQldt: string
  maQldtQLDT: string
  tenHocPhanQLDT: string | null
  soTinChiQLDT: number | null
  ngayHieuLucQLDT: string | null
  tenHocPhanHienTai: string | null
  ngayHieuLucHienTai: string | null
  soTinChiHienTai: number | null
  seThayDoi: boolean
  taoMoi: boolean
  cacThayDoi: string[]
}

export interface DongBoQldtPreview {
  tongDongQLDT: number
  soDongKhopDanhMuc: number
  soDongTaoMoi: number
  danhSach: DongXemTruocQldt[]
}

export interface ImportQldtKetQua {
  tongSoDong: number
  daCapNhat: number
  daTaoMoi: number
  boQua: number
  thatBai: number
  loi: string[]
  daBoQua: string[]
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
  maQldt?: string | null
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
  maQldt?: string | null
  tenHocPhan: string
  loaiMon: string
  soTinChi: number | null
  trangThai: string
  ngayDangKy: string
}

// ---------------------------------------------------------------------------
// Đề xuất doanh nghiệp (Đợt 1)
// ---------------------------------------------------------------------------
export interface DeXuatDoanhNghiep {
  maDeXuat: string
  maNguoiDeXuat: string
  hoTenNguoiDeXuat: string | null
  tenDoanhNghiep: string
  maSoThue: string
  diaChi: string | null
  emailLienHe: string | null
  dienThoaiLienHe: string | null
  nguoiLienHe: string | null
  website: string | null
  hoTenHr: string
  emailHr: string
  dienThoaiHr: string | null
  hoTenMentor: string | null
  emailMentor: string | null
  dienThoaiMentor: string | null
  soSvDuKien: number | null
  ghiChu: string | null
  trangThai: string
  maNguoiDuyet: string | null
  hoTenNguoiDuyet: string | null
  ngayDuyet: string | null
  lyDoTuChoi: string | null
  maDoanhNghiep: string | null
  tenDoanhNghiepDaTao: string | null
  ngayTao: string
}

export interface TaoDoanhNghiepTuDeXuat {
  maDeXuat: string
  maDoanhNghiep: string
  tenDoanhNghiep: string
  reused: boolean
}

export interface TaiKhoanNhanVienDnDaCap {
  maNguoiDung: string
  email: string
  hoTen: string
  vaiTroNoiBo: string
  daGuiMail: boolean
}

export interface CapTaiKhoanDeXuat {
  maDeXuat: string
  maDoanhNghiep: string
  matKhauBanDau: string | null
  canhBao: string | null
  taiKhoanDaTao: TaiKhoanNhanVienDnDaCap[]
}

export interface DoanhNghiepLookup {
  maDoanhNghiep: string
  tenDoanhNghiep: string
  maSoThue: string | null
  diaChiTruSo: string | null
  loaiDoanhNghiep: string | null
  trangThai: string | null
  diemUyTin: number | null
  soFeedback: number
  soPhienDaNhan: number
  soBaiTuyenDung: number
  kyHoatDongGanNhat: string | null
  soTaiKhoanDangNhap: number
}

export interface ThongKeDnTheoDotItem {
  maDoanhNghiep: string
  tenDoanhNghiep: string
  soBaiTuyenDung: number
  soHoSoUngTuyen: number
  soPhienThucTap: number
  diemTrungBinhDn: number | null
  soPhieuDnDaCham: number
}

export interface ThongKeDnTheoDot {
  maDot: string
  tenDot: string
  tongSoBaiTuyenDung: number
  tongSoPhienThucTap: number
  doanhNghieps: ThongKeDnTheoDotItem[]
}

export interface GiangVienChonItem {
  maGiangVien: string
  maNguoiDung: string
  hoTen: string
  email: string
}

export interface MauThuItem {
  maMau: string
  tieuDe: string
  noiDung: string
}

export interface MauThuTheoDoanhNghiep {
  maDoanhNghiep: string
  emailDich: string | null
  canhBao: string | null
  danhSachMau: MauThuItem[]
}

export interface GuiThuKetQua {
  maThu: string
  trangThai: string
  kenh: string
  emailDich: string
  daGuiMail: boolean
}

export interface LichSuThuDn {
  maThu: string
  maDoanhNghiep: string
  tenDoanhNghiep: string | null
  maNguoiGui: string
  tenNguoiGui: string
  chucVuNguoiGui: string | null
  emailDich: string
  tieuDe: string
  noiDung: string
  kenh: string
  mauThu: string
  trangThai: string
  ngayGui: string
}

export interface HoiDongThanhVien {
  maGiangVien: string
  maSoGiangVien: string | null
  hoTen: string | null
}

export interface HoiDongSinhVien {
  maSinhVien: string
  maDiem: string | null
  maSoSinhVien: string | null
  hoTen: string | null
  daNhapCuaToi: boolean | null
  diemTrungBinh100: number | null
}

export interface HoiDong {
  maHoiDong: string
  maDot: string
  tenHoiDong: string
  phong: string | null
  ghiChu: string | null
  danhSachThanhVien: HoiDongThanhVien[]
  danhSachSinhVien: HoiDongSinhVien[]
  tongThanhVien: number
  tongSinhVien: number
  ngayTao: string
}

export interface ThongKeDiem {
  maDot: string
  tongSoBanGhi: number
  daKhoa: number
  chuaKhoa: number
  chuaDuDiem: number
  diemTrungBinhCuaDaKhoa: number | null
  diemThapNhat: number | null
  diemCaoNhat: number | null
  phanBoXepLoai: Record<string, number>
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

/** Ngành đào tạo của trường (danh mục nganh). */
export interface Nganh {
  maNganh: string
  tenNganh: string
  tenKhoa: string | null
}

/** Thông tin cơ bản của sinh viên đang đăng nhập (gồm ngành). */
export interface ThongTinSinhVien {
  maSinhVien: string
  maSoSinhVien: string
  hoTen: string | null
  lop: string | null
  khoa: string | null
  nganhHoc: string | null
  maNganh: string | null
  tenNganh: string | null
  heDaoTao: string | null
}

export interface BaiTuyenDung {
  maBai: string
  maDot: string
  tenDot?: string | null
  maDoanhNghiep: string
  tenDoanhNghiep?: string | null
  maHrPhuTrach?: string | null
  tenHrPhuTrach?: string | null
  /** Ngành tuyển dụng (null = mọi ngành). */
  maNganh?: string | null
  tenNganh?: string | null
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
  canPhongVan: boolean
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
  urlHoSoNangLucSo?: string | null
  coFileCv: boolean
  tenFileCv?: string | null
  maMentor?: string | null
  tenMentor?: string | null
  emailMentor?: string | null
  ngayGanMentor?: string | null
  trangThai: string
  nguonTiepNhan?: string | null
  ngayNop: string | null
  ngayPhongVan: string | null
  hinhThucPhongVan: string | null
  ketQuaPhongVan: string | null
  lyDoTuChoi: string | null
  ngayQuyetDinh: string | null
  daGuiEmail: boolean
  ngayTao: string
}

export interface PhanCongSinhVienItem {
  maSinhVien: string
  maSoSinhVien: string
  hoTen: string
  lop: string | null
  email: string | null
  nhom: string
}

export interface PhanCongSinhVien {
  daCoViec: PhanCongSinhVienItem[]
  dangXuLy: PhanCongSinhVienItem[]
  chuaCoViec: PhanCongSinhVienItem[]
}

export interface TinRandom {
  maBai: string
  tenViTri: string
  tenDoanhNghiep: string
  maDoanhNghiep: string
  soLuongConLai: number
  canPhongVan: boolean
  tenDot?: string | null
}

export interface TinRandomList {
  duDieuKien: TinRandom[]
  daHetSlotKhongPV: TinRandom[]
}

export interface RandomAssignment {
  maSinhVien: string
  maSoSinhVien?: string | null
  hoTen: string
  maBai: string
  tenViTri: string
  tenDn: string
}

export interface RandomChuaPhanDuoc {
  maSinhVien: string
  hoTen: string
}

export interface RandomBoQua {
  maBai: string
  lyDo: string
}

export interface RandomPreview {
  assignments: RandomAssignment[]
  chuaPhanDuoc: RandomChuaPhanDuoc[]
  boQua: RandomBoQua[]
}

export interface RandomThatBai {
  maSinhVien: string
  maBai: string
  lyDo: string
}

export interface RandomConfirmKetQua {
  daTao: number
  thatBai: RandomThatBai[]
}

export interface YeuCauThemSlot {
  maYeuCau: string
  maBai: string
  tenViTri: string | null
  tenDoanhNghiep: string | null
  maDot: string
  soLuongCanThem: number
  ghiChu: string | null
  trangThai: string
  soLuongThemThucTe: number | null
  lyDoTuChoi: string | null
  maNguoiGui: string | null
  maNguoiPhanHoi: string | null
  ngayPhanHoi: string | null
  ngayTao: string
}

export interface GanGvhdItem {
  maPhien: string
  maSinhVien: string
  hoTenSv: string
  maGiangVien: string
  tenGiangVien: string
}

export interface GvhdChuaPhanDuoc {
  maPhien: string
  maSinhVien: string
  hoTenSv: string
}

export interface GvhdPreview {
  assignments: GanGvhdItem[]
  chuaPhanDuoc: GvhdChuaPhanDuoc[]
}

export interface GvhdThatBai {
  maPhien: string
  lyDo: string
}

export interface GvhdConfirmKetQua {
  daGan: number
  thatBai: GvhdThatBai[]
}

export interface DonSv {
  maDon: string
  maSinhVien: string
  maSoSinhVien: string | null
  hoTenSinhVien: string | null
  maDot: string
  tenDot: string | null
  loaiDon: string
  maPhienHienTai: string | null
  maBaiDnMoi: string | null
  tenViTriDnMoi: string | null
  tenDnMoi: string | null
  lyDo: string
  trangThai: string
  maNguoiDuyet: string | null
  hoTenNguoiDuyet: string | null
  ngayDuyet: string | null
  lyDoTuChoi: string | null
  thongBaoKetQua?: string | null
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
  laPhienChinh: boolean
  lyDoNghi: string | null
  ngayNghi: string | null
  ghiChu: string | null
  soNhatKy: number
  soBaiNop: number
  soNhatKyDaDuyet: number
  soNhatKyChoDuyet: number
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
  coFileDinhKem?: boolean
  tenFileDinhKem?: string | null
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
export interface ThanhPhanDiem {
  maThanhPhanDiem: string
  tenThanhPhan: string
  loaiNguoiCham: string
  trongSo: number
  thuTu: number
}

export interface MucBieuMau {
  maMuc: string
  tenMuc: string
  /** Loại học phần tương ứng (HocKyDoanhNghiep / ThucTapTotNghiep / TTCM…); null = không gắn. */
  loaiMon: string | null
  moTa: string | null
  thuTu: number
  ngayTao: string
}

export interface BieuMau {
  maBieuMau: string
  tenBieuMau: string
  loai: string
  fileUrl: string | null
  ghiChu: string | null
  thuTu: number
  /** Đợt sở hữu; null = mẫu chuẩn dùng chung. */
  maDot: string | null
  /** Mục biểu mẫu (HKDN/TTTN/TTCM…); null = dùng cho mọi mục. */
  maMuc: string | null
  tenMuc: string | null
  tenFile: string | null
  contentType: string | null
  kichThuoc: number | null
  /** Có file tải lên trong hệ thống (tải qua API thay vì mở link ngoài). */
  coFile: boolean
  ngayTao: string
}

export interface LichBaoCao {
  maLich: string
  maDot: string
  tenDot?: string | null
  maGiangVien?: string | null
  tenGiangVien?: string | null
  maBieuMau?: string | null
  tenBieuMau?: string | null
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
  /** Có file tải lên trong hệ thống (tải qua endpoint file của bài nộp). */
  coFile: boolean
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
  coFileScan?: boolean
  tenFileScan?: string | null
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
  urlHoSoNangLucSo: string | null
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
  urlHoSoNangLucSo?: string | null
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
  /** Null = mẫu chuẩn TBM tạo sẵn, chọn gắn vào đợt lúc Tạo đợt. */
  maDot: string | null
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

export interface DiemThanhPhanItem {
  maThanhPhan: string
  tenThanhPhan: string
  loaiNguoiCham: string
  trongSo: number
  diem: number | null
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
  diemThanhPhan: DiemThanhPhanItem[]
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
  maNguoiGui: string | null
  hoTenNguoiGui: string | null
  ngayMoMail: string | null
  ngayClickMail: string | null
  daDoc: boolean
  daGuiMail: boolean
  ngayDoc: string | null
  ngayTao: string
}

export interface MauMail {
  maMau: string
  tenMau: string
  nhomNguoiNhan: string
  tieuDeMau: string
  noiDungMau: string
  urlMacDinh: string | null
  bienDung: string[]
}

export interface GuiThongBaoKetQua {
  soNguoiNhan: number
  thongBaos: ThongBao[]
}

export interface DoanhNghiepDeGuiMail {
  maDoanhNghiep: string
  tenDoanhNghiep: string
  maSoThue?: string | null
  trangThai?: string | null
  emailLienHe?: string | null
  coDeXuatHrMentor: boolean
  soTaiKhoanDangNhap: number
  soPhienDaNhan: number
}

export interface KetQuaThuHangLoatItem {
  maDoanhNghiep: string
  tenDoanhNghiep: string
  emailDich?: string | null
  thanhCong: boolean
  daGuiMail: boolean
  trangThai?: string | null
  loi?: string | null
}

export interface GuiHangLoatThuKetQua {
  tongSo: number
  soThanhCong: number
  soDaGuiMail: number
  soLoi: number
  ketQua: KetQuaThuHangLoatItem[]
}

export interface KetQuaCapTaiKhoanHangLoatItem {
  maDoanhNghiep: string
  tenDoanhNghiep: string
  thanhCong: boolean
  trangThai: string
  loi?: string | null
  canhBao?: string | null
  taiKhoanDaTao: TaiKhoanNhanVienDnDaCap[]
}

export interface CapTaiKhoanHangLoatKetQua {
  tongSo: number
  soDaCap: number
  soBoQua: number
  soLoi: number
  matKhauBanDau?: string | null
  ketQua: KetQuaCapTaiKhoanHangLoatItem[]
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
