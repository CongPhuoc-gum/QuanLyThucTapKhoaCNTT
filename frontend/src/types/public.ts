/**
 * Dữ liệu công khai trả về từ `/cong-khai/*` (không cần đăng nhập).
 * Khớp DTO backend `Ojt.Application.Public`.
 */

export interface TongQuanCongKhai {
  soSinhVien: number
  soDoanhNghiep: number
  soDotDangMo: number
  soBaiDangTuyen: number
}

export interface DotOjtCongKhai {
  maDot: string
  tenDot: string
  hocKy: string
  namHoc: string
  ngayBatDau: string
  ngayKetThuc: string
  hanUngTuyen: string | null
  ngayBatDauThucTap: string | null
  ngayKetThucThucTap: string | null
  trangThai: string
  soBaiTuyenDung: number
}

export interface BaiTuyenDungCongKhai {
  maBai: string
  tenViTri: string
  tenDoanhNghiep: string
  linhVuc: string | null
  diaDiem: string | null
  loaiHinhLamViec: string | null
  mucHoTro: string | null
  soLuong: number
  soLuongConLai: number
  hanNopUngTuyen: string | null
  tenDot: string
  ngayTao: string
  anhLogo: string | null
}
