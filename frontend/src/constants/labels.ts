/**
 * Nhãn hiển thị + màu cho mọi giá trị enum của backend.
 * Component không được hard-code text nghiệp vụ — luôn đọc từ đây.
 */

export interface LabelMeta {
  label: string
  color: string
}

export type LabelMap = Record<string, LabelMeta>

const unknown = (value: string): LabelMeta => ({ label: value, color: 'default' })

export function meta(map: LabelMap, value?: string | null): LabelMeta {
  if (!value) return { label: '—', color: 'default' }
  return map[value] ?? unknown(value)
}

export function labelOf(map: LabelMap, value?: string | null): string {
  return meta(map, value).label
}

export function optionsOf(map: LabelMap): { value: string; label: string; color: string }[] {
  return Object.entries(map).map(([value, m]) => ({ value, label: m.label, color: m.color }))
}

// ---------------------------------------------------------------------------
// Vai trò
// ---------------------------------------------------------------------------
export const VAI_TRO: LabelMap = {
  SinhVien: { label: 'Sinh viên', color: 'blue' },
  GiangVien: { label: 'Giảng viên', color: 'geekblue' },
  GiaoVu: { label: 'Giáo vụ', color: 'purple' },
  NhanVienDN: { label: 'Nhân viên doanh nghiệp', color: 'cyan' },
  Admin: { label: 'Quản trị viên', color: 'red' },
  LanhDaoKhoa: { label: 'Lãnh đạo khoa', color: 'gold' },
  TrungKhoa: { label: 'Trưởng khoa', color: 'orange' },
  TrungBoMon: { label: 'Trưởng bộ môn', color: 'volcano' },
}

export const VAI_TRO_OPTIONS = optionsOf(VAI_TRO)

/** Loại nhân viên trong doanh nghiệp (cột vai_tro_noi_bo). */
export const VAI_TRO_NOI_BO: LabelMap = {
  HR: { label: 'HR (tuyển dụng)', color: 'magenta' },
  Mentor: { label: 'Mentor (hướng dẫn)', color: 'cyan' },
  CaHai: { label: 'Cả hai (HR + Mentor)', color: 'blue' },
}

export const VAI_TRO_NOI_BO_OPTIONS = optionsOf(VAI_TRO_NOI_BO)

// ---------------------------------------------------------------------------
// Tài khoản
// ---------------------------------------------------------------------------
export const TRANG_THAI_NGUOI_DUNG: LabelMap = {
  HoatDong: { label: 'Đang hoạt động', color: 'green' },
  TamKhoa: { label: 'Tạm khóa', color: 'orange' },
  DaKhoa: { label: 'Đã khóa', color: 'red' },
}

// ---------------------------------------------------------------------------
// Đợt thực tập
// ---------------------------------------------------------------------------
export const TRANG_THAI_DOT: LabelMap = {
  ChuanBi: { label: 'Chuẩn bị', color: 'blue' },
  DangDienRa: { label: 'Đang diễn ra', color: 'green' },
  DaKetThuc: { label: 'Đã kết thúc', color: 'default' },
  DaKhoa: { label: 'Đã khóa', color: 'purple' },
}

// ---------------------------------------------------------------------------
// Học phần & đăng ký môn theo đợt
// ---------------------------------------------------------------------------
export const LOAI_HOC_PHAN: LabelMap = {
  HocKyDoanhNghiep: { label: 'Học kỳ doanh nghiệp', color: 'blue' },
  ThucTapTotNghiep: { label: 'Thực tập tốt nghiệp', color: 'purple' },
}

export const TRANG_THAI_DANG_KY: LabelMap = {
  DaDangKy: { label: 'Đã đăng ký', color: 'green' },
  DaHuy: { label: 'Đã hủy', color: 'red' },
}

// ---------------------------------------------------------------------------
// Bài tuyển dụng
// ---------------------------------------------------------------------------
export const TRANG_THAI_DUYET_BAI: LabelMap = {
  ChoDuyet: { label: 'Chờ duyệt', color: 'gold' },
  DaDuyet: { label: 'Đã duyệt', color: 'green' },
  TraVe: { label: 'Bị trả về', color: 'red' },
}

export const TRANG_THAI_TUYEN: LabelMap = {
  DangTuyen: { label: 'Đang tuyển', color: 'green' },
  DaDong: { label: 'Đã đóng', color: 'default' },
  DaKhoa: { label: 'Đã khóa', color: 'purple' },
}

// ---------------------------------------------------------------------------
// Ứng tuyển
// ---------------------------------------------------------------------------
export const TRANG_THAI_UNG_TUYEN: LabelMap = {
  ChoDuyet: { label: 'Chờ xử lý', color: 'gold' },
  MoiPV: { label: 'Mời phỏng vấn', color: 'blue' },
  TiepNhan: { label: 'Tiếp nhận', color: 'green' },
  TuChoi: { label: 'Từ chối', color: 'red' },
}

export const HINH_THUC_PHONG_VAN: LabelMap = {
  ONLINE: { label: 'Trực tuyến', color: 'blue' },
  TRUC_TIEP: { label: 'Trực tiếp', color: 'cyan' },
}

// ---------------------------------------------------------------------------
// Phiên thực tập
// ---------------------------------------------------------------------------
export const TRANG_THAI_PHIEN: LabelMap = {
  DangThucTap: { label: 'Đang thực tập', color: 'green' },
  DaHoanThanh: { label: 'Đã hoàn thành', color: 'blue' },
  Rut: { label: 'Đã rút', color: 'red' },
  BaoLuu: { label: 'Bảo lưu', color: 'orange' },
  Ngung: { label: 'Ngừng', color: 'volcano' },
}

// ---------------------------------------------------------------------------
// Nhật ký tuần
// ---------------------------------------------------------------------------
export const TRANG_THAI_DUYET_NHAT_KY: LabelMap = {
  ChoDuyet: { label: 'Chờ duyệt', color: 'gold' },
  DaDuyet: { label: 'Đã duyệt', color: 'green' },
  KhongDuyet: { label: 'Không duyệt', color: 'red' },
  GhiDe: { label: 'Ghi đè', color: 'purple' },
}

// ---------------------------------------------------------------------------
// Lịch báo cáo & bài nộp
// ---------------------------------------------------------------------------
export const LOAI_LICH_BAO_CAO: LabelMap = {
  DeCuong: { label: 'Đề cương', color: 'blue' },
  NhatKy: { label: 'Nhật ký', color: 'cyan' },
  BieuMauKy: { label: 'Biểu mẫu ký', color: 'purple' },
  BaoCao: { label: 'Báo cáo', color: 'geekblue' },
}

export const TRANG_THAI_NOP: LabelMap = {
  DungHan: { label: 'Đúng hạn', color: 'green' },
  Muon: { label: 'Nộp muộn', color: 'orange' },
  Khoa: { label: 'Đã khóa', color: 'red' },
}

export const TRANG_THAI_DUYET_BAI_NOP: LabelMap = {
  ChoDuyet: { label: 'Chờ duyệt', color: 'gold' },
  DaDuyet: { label: 'Đã duyệt', color: 'green' },
  KhongDuyet: { label: 'Không duyệt', color: 'red' },
}

// ---------------------------------------------------------------------------
// Tờ trình doanh nghiệp ngoài
// ---------------------------------------------------------------------------
export const TRANG_THAI_TO_TRINH: LabelMap = {
  ChoDuyet: { label: 'Chờ duyệt', color: 'gold' },
  DaDuyet: { label: 'Đã duyệt', color: 'green' },
  TuChoi: { label: 'Từ chối', color: 'red' },
}

// ---------------------------------------------------------------------------
// Thành phần điểm đợt & biểu mẫu (Đợt 2A)
// ---------------------------------------------------------------------------
export const LOAI_NGUOI_CHAM: LabelMap = {
  DoanhNghiep: { label: 'Doanh nghiệp chấm', color: 'magenta' },
  GiangVienHD: { label: 'Giảng viên hướng dẫn', color: 'geekblue' },
  HoiDong: { label: 'Hội đồng', color: 'purple' },
  TruongBoMon: { label: 'Trưởng bộ môn', color: 'volcano' },
}

export const LOAI_NGUOI_CHAM_OPTIONS = optionsOf(LOAI_NGUOI_CHAM)

export const LOAI_BIEU_MAU: LabelMap = {
  KeHoach: { label: 'Kế hoạch', color: 'blue' },
  NhatKy: { label: 'Nhật ký', color: 'cyan' },
  BaoCao: { label: 'Báo cáo', color: 'geekblue' },
  DanhGiaDn: { label: 'Phiếu DN chấm', color: 'magenta' },
  GiayGioiThieu: { label: 'Giấy giới thiệu', color: 'gold' },
}

// ---------------------------------------------------------------------------
// Phân công & đơn SV (Đợt 2B)
// ---------------------------------------------------------------------------
export const NHOM_PHAN_CONG: LabelMap = {
  DaCoViec: { label: 'Đã có việc', color: 'green' },
  DangXuLy: { label: 'Đang xử lý', color: 'gold' },
  ChuaCoViec: { label: 'Chưa có việc', color: 'red' },
}

export const TRANG_THAI_YEU_CAU_SLOT: LabelMap = {
  ChoPhanHoi: { label: 'Chờ phản hồi', color: 'gold' },
  DaChapNhan: { label: 'Đã chấp nhận', color: 'green' },
  DaTuChoi: { label: 'Đã từ chối', color: 'red' },
}

export const LOAI_DON_SV: LabelMap = {
  DoiCho: { label: 'Đổi chỗ thực tập', color: 'volcano' },
  LamThemDNThu2: { label: 'Làm thêm DN thứ 2', color: 'cyan' },
}

export const TRANG_THAI_DON_SV: LabelMap = {
  ChoDuyet: { label: 'Chờ duyệt', color: 'gold' },
  DaDuyet: { label: 'Đã duyệt', color: 'green' },
  DaTuChoi: { label: 'Đã từ chối', color: 'red' },
}

export const CANH_BAO_TAI_KHOAN: LabelMap = {
  chuaCoTaiKhoan: { label: 'Chưa có tài khoản đăng nhập', color: 'orange' },
}

export const MAU_THU_DN: LabelMap = {
  CamOnHopTac: { label: 'Cảm ơn hợp tác', color: 'green' },
  CamOnTiepNhanSV: { label: 'Cảm ơn tiếp nhận SV', color: 'cyan' },
  ThongBaoChung: { label: 'Thông báo chung', color: 'blue' },
  TuyChinh: { label: 'Tùy chỉnh', color: 'default' },
}

export const KENH_GUI_THU: LabelMap = {
  HeThong: { label: 'Qua hệ thống', color: 'blue' },
  MailCaNhan: { label: 'Email cá nhân', color: 'purple' },
}

export const TRANG_THAI_GUI_THU: LabelMap = {
  DaGui: { label: 'Đã gửi', color: 'green' },
  DaMoSoanMail: { label: 'Đã mở soạn mail', color: 'purple' },
  ChuaGuiDuocMail: { label: 'Chưa gửi được mail', color: 'volcano' },
}

// ---------------------------------------------------------------------------
// Đề xuất & trạng thái doanh nghiệp (Đợt 1)
// ---------------------------------------------------------------------------
export const TRANG_THAI_DE_XUAT: LabelMap = {
  ChoDuyet: { label: 'Chờ duyệt', color: 'gold' },
  DaDuyet: { label: 'Đã duyệt', color: 'green' },
  DaTuChoi: { label: 'Đã từ chối', color: 'red' },
}

export const TRANG_THAI_DOANH_NGHIEP: LabelMap = {
  ChoPhepTaoTaiKhoan: { label: 'Chờ tạo tài khoản', color: 'gold' },
  DangHopTac: { label: 'Đang hợp tác', color: 'green' },
  DungHopTac: { label: 'Tạm dừng hợp tác', color: 'orange' },
  NgungHopTac: { label: 'Ngừng hợp tác', color: 'red' },
}

// ---------------------------------------------------------------------------
// Hồ sơ sinh viên
// ---------------------------------------------------------------------------
export const TRANG_THAI_XAC_MINH: LabelMap = {
  ChoXacMinh: { label: 'Chờ xác minh', color: 'gold' },
  DaXacMinh: { label: 'Đã xác minh', color: 'green' },
  TuChoi: { label: 'Từ chối', color: 'red' },
}

// ---------------------------------------------------------------------------
// Rubric & chấm điểm
// ---------------------------------------------------------------------------
export const LOAI_RUBRIC: LabelMap = {
  DN: { label: 'Doanh nghiệp chấm quá trình', color: 'cyan' },
  GV: { label: 'Giảng viên chấm sản phẩm', color: 'geekblue' },
}

export const TRANG_THAI_RUBRIC: LabelMap = {
  DangHoatDong: { label: 'Đang hoạt động', color: 'green' },
  NgungHoatDong: { label: 'Ngưng hoạt động', color: 'default' },
}

export const TRANG_THAI_DANH_GIA: LabelMap = {
  ChuaCham: { label: 'Chưa chấm', color: 'default' },
  DaCham: { label: 'Đã chấm', color: 'blue' },
  DaXacNhan: { label: 'Đã xác nhận', color: 'green' },
}

export const TRANG_THAI_KHOA_DIEM: LabelMap = {
  ChuaKhoa: { label: 'Chưa công bố', color: 'gold' },
  DaKhoa: { label: 'Đã công bố', color: 'green' },
}

export const XEP_LOAI: LabelMap = {
  A: { label: 'A — Xuất sắc', color: 'green' },
  B: { label: 'B — Tốt', color: 'blue' },
  C: { label: 'C — Khá', color: 'cyan' },
  D: { label: 'D — Trung bình', color: 'gold' },
  F: { label: 'F — Không đạt', color: 'red' },
  W: { label: 'W — Rút/Ngừng', color: 'default' },
  I: { label: 'I — Chưa đủ điểm', color: 'orange' },
}

// ---------------------------------------------------------------------------
// Thông báo
// ---------------------------------------------------------------------------
export const LOAI_SU_KIEN_THONG_BAO: LabelMap = {
  MoiPhongVan: { label: 'Mời phỏng vấn', color: 'blue' },
  KetQuaPhongVan: { label: 'Kết quả phỏng vấn', color: 'cyan' },
  BaiTuyenDungDuyet: { label: 'Bài tuyển dụng được duyệt', color: 'green' },
  BaiTuyenDungTraVe: { label: 'Bài tuyển dụng bị trả về', color: 'red' },
  NhatKyDuyet: { label: 'Nhật ký được duyệt', color: 'green' },
  NhatKyKhongDuyet: { label: 'Nhật ký không duyệt', color: 'red' },
  NhatKyDuyetThay: { label: 'Nhật ký duyệt thay', color: 'purple' },
  NhacHanNop: { label: 'Nhắc hạn nộp', color: 'gold' },
  CongBoDiem: { label: 'Công bố điểm', color: 'geekblue' },
  LichBaoCao: { label: 'Lịch nộp báo cáo', color: 'volcano' },
  HeThong: { label: 'Hệ thống', color: 'default' },
}

// ---------------------------------------------------------------------------
// Nhật ký hệ thống
// ---------------------------------------------------------------------------
export const HANH_DONG: LabelMap = {
  THEM: { label: 'Thêm', color: 'green' },
  SUA: { label: 'Sửa', color: 'blue' },
  XOA: { label: 'Xóa', color: 'red' },
  GHI_DE: { label: 'Ghi đè', color: 'purple' },
  MO_HAN: { label: 'Mở hạn', color: 'cyan' },
  KHOA_DIEM: { label: 'Khóa điểm', color: 'orange' },
}

export const TEN_BANG: LabelMap = {
  nguoi_dung: { label: 'Người dùng', color: 'default' },
  sinh_vien: { label: 'Sinh viên', color: 'default' },
  giang_vien: { label: 'Giảng viên', color: 'default' },
  giao_vu: { label: 'Giáo vụ', color: 'default' },
  doanh_nghiep: { label: 'Doanh nghiệp', color: 'default' },
  nhan_vien_dn: { label: 'Nhân viên DN', color: 'default' },
  dot_ojt: { label: 'Đợt thực tập', color: 'default' },
  bai_tuyen_dung: { label: 'Bài tuyển dụng', color: 'default' },
  ho_so_ung_tuyen: { label: 'Hồ sơ ứng tuyển', color: 'default' },
  phien_ojt: { label: 'Phiên thực tập', color: 'default' },
  nhat_ky_tuan: { label: 'Nhật ký tuần', color: 'default' },
  lich_bao_cao: { label: 'Lịch báo cáo', color: 'default' },
  bai_nop: { label: 'Bài nộp', color: 'default' },
  to_trinh_doanh_nghiep_ngoai: { label: 'Tờ trình DN ngoài', color: 'default' },
  de_xuat_doanh_nghiep: { label: 'Đề xuất doanh nghiệp', color: 'default' },
  chung_chi_ngoai_ngu: { label: 'Chứng chỉ ngoại ngữ', color: 'default' },
  ky_nang: { label: 'Kỹ năng', color: 'default' },
  kinh_nghiem: { label: 'Kinh nghiệm', color: 'default' },
  bo_rubric: { label: 'Bộ rubric', color: 'default' },
  tieu_chi_rubric: { label: 'Tiêu chí rubric', color: 'default' },
  danh_gia_thuc_tap: { label: 'Phiếu DN chấm', color: 'default' },
  danh_gia_san_pham: { label: 'Phiếu GV chấm', color: 'default' },
  diem_tong_ket: { label: 'Điểm tổng kết', color: 'default' },
  thong_bao: { label: 'Thông báo', color: 'default' },
}
