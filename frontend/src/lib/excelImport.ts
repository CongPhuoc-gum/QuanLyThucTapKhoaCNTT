import dayjs from 'dayjs'
import customParseFormat from 'dayjs/plugin/customParseFormat'
import type { ImportKetQua } from '../types/api'

dayjs.extend(customParseFormat)

/**
 * Nhập tài khoản hàng loạt từ Excel (P1.7).
 *
 * Cột trong file mẫu được khai báo một lần ở đây; màn hình Tài khoản người dùng
 * dùng lại danh sách này để tải file mẫu, đọc file và hiển thị bảng xem trước.
 */

export interface CotImportNguoiDung {
  key: string
  header: string
  width: number
  batBuoc?: boolean
  goiY?: string
  /** Tên cột khác dùng trong file thực tế của Khoa (so khớp sau khi bỏ dấu). */
  bietDanh?: string[]
}

export const COT_IMPORT_NGUOI_DUNG: CotImportNguoiDung[] = [
  { key: 'hoTen', header: 'Họ tên (*)', width: 26, batBuoc: true, bietDanh: ['Họ và tên'] },
  {
    key: 'email',
    header: 'Email (*)',
    width: 30,
    batBuoc: true,
    goiY: 'SV: @sv.ute.udn.vn · GV: @gv.ute.udn.vn hoặc email gốc @ute.udn.vn',
    bietDanh: ['Email Khoa công bố (@ute.udn.vn)', 'Email gốc (@ute.udn.vn)', 'Email cần dùng khi import (@gv.ute.udn.vn)'],
  },
  { key: 'vaiTro', header: 'Vai trò (*)', width: 18, batBuoc: true, goiY: 'Sinh viên / Giảng viên / Giáo vụ / Nhân viên DN / Quản trị' },
  {
    key: 'vaiTroPhu',
    header: 'Vai trò phụ (kiêm nhiệm)',
    width: 24,
    goiY: 'Bỏ trống, hoặc: Lãnh đạo khoa / Trưởng khoa / Trưởng bộ môn (dùng cho GV kiêm nhiệm)',
  },
  { key: 'soDienThoai', header: 'Số điện thoại', width: 15 },
  { key: 'gioiTinh', header: 'Giới tính', width: 12, goiY: 'Nam / Nữ / Khác' },
  { key: 'ngaySinh', header: 'Ngày sinh (dd/mm/yyyy)', width: 20 },
  { key: 'cccd', header: 'CCCD', width: 16 },
  { key: 'diaChiThuongTru', header: 'Địa chỉ thường trú', width: 34 },
  { key: 'maSoSinhVien', header: 'Mã số sinh viên', width: 17, goiY: 'Bắt buộc với vai trò Sinh viên' },
  { key: 'lop', header: 'Lớp', width: 12 },
  { key: 'khoa', header: 'Khoa', width: 22 },
  { key: 'nganhHoc', header: 'Ngành học', width: 24 },
  { key: 'heDaoTao', header: 'Hệ đào tạo', width: 14 },
  { key: 'diemTichLuy', header: 'Điểm tích lũy', width: 13 },
  {
    key: 'maSoGiangVien',
    header: 'Mã số giảng viên',
    width: 18,
    goiY: 'Bắt buộc với vai trò Giảng viên; bỏ trống khi import thì hệ thống sinh tạm từ email',
    bietDanh: ['Mã số GV/CB (cần bổ sung)', 'Mã số GV/CB', 'Mã số giảng viên/CB'],
  },
  { key: 'hocVi', header: 'Học vị', width: 12 },
  { key: 'boMon', header: 'Bộ môn', width: 22 },
  { key: 'chuyenMon', header: 'Chuyên môn', width: 22 },
  { key: 'soSinhVienToiDa', header: 'Số SV tối đa', width: 13 },
  {
    key: 'maSoCanBo',
    header: 'Mã số cán bộ',
    width: 16,
    goiY: 'Bắt buộc với vai trò Giáo vụ; bỏ trống khi import thì hệ thống sinh tạm từ email',
    bietDanh: ['Mã số GV/CB (cần bổ sung)', 'Mã số GV/CB', 'Mã số giảng viên/CB'],
  },
  { key: 'boPhan', header: 'Bộ phận', width: 20 },
  { key: 'chucVu', header: 'Chức vụ', width: 18 },
  { key: 'tenDoanhNghiep', header: 'Doanh nghiệp (tên hoặc mã)', width: 30, goiY: 'Bắt buộc với vai trò Nhân viên DN' },
  {
    key: 'vaiTroNoiBo',
    header: 'Loại nhân viên (HR/Mentor)',
    width: 22,
    goiY: 'HR / Mentor / Cả hai — bỏ trống = Cả hai',
  },
  { key: 'chucDanh', header: 'Chức danh', width: 18 },
  { key: 'soSinhVienHuongDanToiDa', header: 'SV hướng dẫn tối đa', width: 16 },
]

export const SO_DONG_IMPORT_TOI_DA = 500

/** Vai trò nhập ở dạng chữ thường, bỏ dấu — khớp cả nhãn tiếng Việt lẫn mã C#. */
const VAI_TRO_THEO_TEN: Record<string, string> = {
  sinhvien: 'SinhVien',
  sv: 'SinhVien',
  giangvien: 'GiangVien',
  gv: 'GiangVien',
  giaovu: 'GiaoVu',
  giaovienvu: 'GiaoVu',
  nhanviendn: 'NhanVienDN',
  nhanviendoanhnghiep: 'NhanVienDN',
  mentor: 'NhanVienDN',
  doanhnghiep: 'NhanVienDN',
  admin: 'Admin',
  quantri: 'Admin',
  quantrivien: 'Admin',
  lanhdaokhoa: 'LanhDaoKhoa',
  trungkhoa: 'TrungKhoa',
  trungbomon: 'TrungBoMon',
}

export const NHAN_VAI_TRO_IMPORT: Record<string, string> = {
  SinhVien: 'Sinh viên',
  GiangVien: 'Giảng viên',
  GiaoVu: 'Giáo vụ',
  NhanVienDN: 'Nhân viên DN',
  Admin: 'Quản trị viên',
  LanhDaoKhoa: 'Lãnh đạo khoa',
  TrungKhoa: 'Trưởng khoa',
  TrungBoMon: 'Trưởng bộ môn',
}

export interface HoSoImport {
  maSoSinhVien: string | null
  lop: string | null
  khoa: string | null
  nganhHoc: string | null
  heDaoTao: string | null
  diemTichLuy: number | null
  maSoGiangVien: string | null
  hocVi: string | null
  boMon: string | null
  chuyenMon: string | null
  soSinhVienToiDa: number | null
  maSoCanBo: string | null
  boPhan: string | null
  chucVu: string | null
  maDoanhNghiep: string | null
  chucDanh: string | null
  soSinhVienHuongDanToiDa: number | null
  vaiTroNoiBo: string | null
}

export interface DongNguoiDungImport {
  /** Số dòng thật trong file Excel (để báo lỗi cho người dùng). */
  dong: number
  /** Tên sheet chứa dòng này (file có thể có nhiều sheet danh sách). */
  sheet: string
  hoTen: string
  email: string
  vaiTro: string
  vaiTroNhap: string
  /** Vai trò phụ đã chuẩn hoá (LanhDaoKhoa | TrungKhoa | TrungBoMon) hoặc null. */
  vaiTroPhu: string | null
  /** Tên doanh nghiệp đã khớp (chỉ dùng để xem trước). */
  tenDoanhNghiep: string | null
  soDienThoai: string | null
  gioiTinh: string | null
  ngaySinh: string | null
  cccd: string | null
  diaChiThuongTru: string | null
  hoSo: HoSoImport
  loi: string[]
}

export interface KetQuaDocExcel {
  /** Tên các sheet có dữ liệu, nối bằng dấu phẩy. */
  tenSheet: string | null
  dong: DongNguoiDungImport[]
  loiFile: string[]
}

/** Bỏ dấu tiếng Việt để so khớp tên cột / vai trò người dùng nhập. */
export function boDau(value: string): string {
  return value
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd')
    .replace(/Đ/g, 'D')
}

function chuanHoa(value: string): string {
  return boDau(value).toLowerCase().replace(/[^a-z0-9]/g, '')
}

const COT_THEO_HEADER = new Map<string, string[]>()
function themTieuDe(tieuDe: string, key: string) {
  const khoa = chuanHoa(tieuDe)
  const danhSach = COT_THEO_HEADER.get(khoa)
  if (danhSach) {
    if (!danhSach.includes(key)) danhSach.push(key)
  } else {
    COT_THEO_HEADER.set(khoa, [key])
  }
}
COT_IMPORT_NGUOI_DUNG.forEach((cot) => {
  themTieuDe(cot.header, cot.key)
  themTieuDe(cot.header.replace(/\s*\(\*\)\s*$/, ''), cot.key)
  themTieuDe(cot.key, cot.key)
  cot.bietDanh?.forEach((tieuDe) => themTieuDe(tieuDe, cot.key))
})

type ExcelJsApi = typeof import('exceljs')

/** exceljs là module CJS; Vite có thể trả về namespace hoặc default tuỳ cấu hình. */
async function napExceljs(): Promise<ExcelJsApi> {
  const mod = (await import('exceljs')) as unknown as ExcelJsApi & { default?: ExcelJsApi }
  return mod.Workbook ? mod : (mod.default ?? mod)
}

function giaTriChu(giaTri: unknown): string {
  if (giaTri == null) return ''
  if (giaTri instanceof Date) return dayjs(giaTri).format('YYYY-MM-DD')
  if (typeof giaTri === 'string') return giaTri.trim()
  if (typeof giaTri === 'number' || typeof giaTri === 'boolean') return String(giaTri)

  const obj = giaTri as Record<string, unknown>
  if (typeof obj.text === 'string') return obj.text.trim()
  if (Array.isArray(obj.richText)) {
    return obj.richText
      .map((run) => (typeof (run as { text?: unknown }).text === 'string' ? (run as { text: string }).text : ''))
      .join('')
      .trim()
  }
  if ('result' in obj) return giaTriChu(obj.result)
  return ''
}

function soNguyen(value: string): number | null {
  if (!value) return null
  const so = Number(value.replace(/[.\s]/g, '').replace(',', '.'))
  return Number.isFinite(so) ? Math.trunc(so) : null
}

function soThuc(value: string): number | null {
  if (!value) return null
  const so = Number(value.replace(/\s/g, '').replace(',', '.'))
  return Number.isFinite(so) ? so : null
}

function ngayIso(value: string): string | null {
  if (!value) return null
  for (const dinhDang of ['DD/MM/YYYY', 'D/M/YYYY', 'YYYY-MM-DD', 'DD-MM-YYYY', 'D-M-YYYY']) {
    const ngay = dayjs(value, dinhDang, true)
    if (ngay.isValid()) return ngay.format('YYYY-MM-DD')
  }
  return null
}

function chuanHoaGioiTinh(value: string): string | null {
  const chuan = chuanHoa(value)
  if (!chuan) return null
  if (chuan === 'nam') return 'Nam'
  if (chuan === 'nu') return 'Nu'
  if (chuan === 'khac') return 'Khac'
  return null
}

/** Loại nhân viên doanh nghiệp: HR / Mentor / CaHai (bỏ trống = CaHai). */
function chuanHoaVaiTroNoiBo(value: string): string | null {
  const chuan = chuanHoa(value)
  if (!chuan) return null
  if (chuan === 'hr' || chuan === 'tuyendung' || chuan === 'nhansu') return 'HR'
  if (chuan === 'mentor' || chuan === 'huongdan') return 'Mentor'
  if (chuan === 'cahai' || chuan === 'both' || chuan === 'hrmentor' || chuan === 'mentorhr') return 'CaHai'
  return null
}

function dongTrong(giaTri: string[]): boolean {
  return giaTri.every((item) => !item)
}

/**
 * Đọc file .xlsx do người dùng tải lên, ánh xạ cột theo tên tiêu đề và kiểm tra
 * dữ liệu ngay trên trình duyệt (backend vẫn kiểm tra lại toàn bộ).
 *
 * File thực tế của Khoa có thể tách danh sách sinh viên và giảng viên ở nhiều sheet,
 * nên hàm đọc mọi sheet có đủ cột Họ tên + Email + Vai trò rồi gộp lại.
 */
export async function docFileNguoiDung(
  file: File,
  doanhNghieps: { maDoanhNghiep: string; tenDoanhNghiep: string }[] = [],
): Promise<KetQuaDocExcel> {
  const loiFile: string[] = []
  const ExcelJS = await napExceljs()

  const workbook = new ExcelJS.Workbook()
  await workbook.xlsx.load(await file.arrayBuffer())

  if (!workbook.worksheets.length) {
    return { tenSheet: null, dong: [], loiFile: ['File Excel không có sheet dữ liệu nào.'] }
  }

  const doanhNghiepTheoMa = new Map(doanhNghieps.map((item) => [item.maDoanhNghiep.toLowerCase(), item]))
  const doanhNghiepTheoTen = new Map(doanhNghieps.map((item) => [chuanHoa(item.tenDoanhNghiep), item]))

  const ketQua: DongNguoiDungImport[] = []
  const tenSheetDaDoc: string[] = []

  for (const sheet of workbook.worksheets) {
    // Tìm dòng tiêu đề trong 20 dòng đầu (chấp nhận file có dòng tiêu đề phụ).
    let dongTieuDe = 0
    let cotTheoKey = new Map<string, number>()
    for (let r = 1; r <= Math.min(20, sheet.rowCount); r += 1) {
      const anhXa = new Map<string, number>()
      sheet.getRow(r).eachCell({ includeEmpty: false }, (cell, col) => {
        const cacKey = COT_THEO_HEADER.get(chuanHoa(giaTriChu(cell.value)))
        cacKey?.forEach((key) => {
          if (!anhXa.has(key)) anhXa.set(key, col)
        })
      })
      if (anhXa.has('hoTen') && anhXa.has('email') && anhXa.has('vaiTro')) {
        dongTieuDe = r
        cotTheoKey = anhXa
        break
      }
    }

    if (!dongTieuDe) continue

    const docCot = (row: { getCell: (col: number) => { value: unknown } }, key: string): string => {
      const col = cotTheoKey.get(key)
      return col ? giaTriChu(row.getCell(col).value) : ''
    }

    for (let r = dongTieuDe + 1; r <= sheet.rowCount; r += 1) {
      const row = sheet.getRow(r)
      const giaTri = COT_IMPORT_NGUOI_DUNG.map((cot) => docCot(row, cot.key))
      if (dongTrong(giaTri)) continue

      const loi: string[] = []
      const hoTen = docCot(row, 'hoTen')
      const email = docCot(row, 'email').toLowerCase()
      const vaiTroNhap = docCot(row, 'vaiTro')
      const vaiTro = VAI_TRO_THEO_TEN[chuanHoa(vaiTroNhap)] ?? ''

      if (!hoTen) loi.push('Thiếu họ tên.')
      if (hoTen.length > 100) loi.push('Họ tên tối đa 100 ký tự.')

      if (!email) {
        loi.push('Thiếu email.')
      } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
        loi.push('Email không đúng định dạng.')
      } else if (email.length > 150) {
        loi.push('Email tối đa 150 ký tự.')
      }

      if (!vaiTroNhap) {
        loi.push('Thiếu vai trò.')
      } else if (!vaiTro) {
        loi.push(`Vai trò "${vaiTroNhap}" không hợp lệ.`)
      }

      if (vaiTro === 'SinhVien' && email && !email.endsWith('@sv.ute.udn.vn')) {
        loi.push('Email sinh viên phải có đuôi @sv.ute.udn.vn.')
      }
      if (
        vaiTro === 'GiangVien' &&
        email &&
        !email.endsWith('@gv.ute.udn.vn') &&
        !email.endsWith('@ute.udn.vn')
      ) {
        loi.push('Email giảng viên phải có đuôi @gv.ute.udn.vn hoặc @ute.udn.vn.')
      }

      const vaiTroPhuNhap = docCot(row, 'vaiTroPhu')
      const vaiTroPhu = vaiTroPhuNhap ? (VAI_TRO_THEO_TEN[chuanHoa(vaiTroPhuNhap)] ?? null) : null
      if (vaiTroPhuNhap) {
        if (!vaiTroPhu) {
          loi.push(`Vai trò phụ "${vaiTroPhuNhap}" không hợp lệ.`)
        } else if (!['LanhDaoKhoa', 'TrungKhoa', 'TrungBoMon'].includes(vaiTroPhu)) {
          loi.push('Vai trò phụ chỉ hỗ trợ Lãnh đạo khoa, Trưởng khoa hoặc Trưởng bộ môn.')
        } else if (vaiTroPhu === vaiTro) {
          loi.push('Vai trò phụ phải khác vai trò chính.')
        }
      }

      const soDienThoai = docCot(row, 'soDienThoai')
      if (soDienThoai && !/^[0-9]{10,11}$/.test(soDienThoai)) {
        loi.push('Số điện thoại phải gồm 10-11 chữ số.')
      }

      const cccd = docCot(row, 'cccd')
      if (cccd && !/^[0-9]{12}$/.test(cccd)) {
        loi.push('CCCD phải gồm 12 chữ số.')
      }

      const gioiTinhNhap = docCot(row, 'gioiTinh')
      const gioiTinh = chuanHoaGioiTinh(gioiTinhNhap)
      if (gioiTinhNhap && !gioiTinh) {
        loi.push('Giới tính phải là Nam, Nữ hoặc Khác.')
      }

      const ngaySinhNhap = docCot(row, 'ngaySinh')
      const ngaySinh = ngayIso(ngaySinhNhap)
      if (ngaySinhNhap && !ngaySinh) {
        loi.push('Ngày sinh không đúng định dạng (dd/mm/yyyy).')
      } else if (ngaySinh && dayjs(ngaySinh).isAfter(dayjs(), 'day')) {
        loi.push('Ngày sinh không được ở tương lai.')
      }

      const diemTichLuyNhap = docCot(row, 'diemTichLuy')
      const diemTichLuy = soThuc(diemTichLuyNhap)
      if (diemTichLuyNhap && (diemTichLuy == null || diemTichLuy < 0 || diemTichLuy > 100)) {
        loi.push('Điểm tích lũy phải trong khoảng 0-100.')
      }

      const soSinhVienToiDaNhap = docCot(row, 'soSinhVienToiDa')
      const soSinhVienToiDa = soNguyen(soSinhVienToiDaNhap)
      if (soSinhVienToiDaNhap && (soSinhVienToiDa == null || soSinhVienToiDa < 0 || soSinhVienToiDa > 100)) {
        loi.push('Số SV tối đa phải là số nguyên 0-100.')
      }

      const soSinhVienHuongDanNhap = docCot(row, 'soSinhVienHuongDanToiDa')
      const soSinhVienHuongDanToiDa = soNguyen(soSinhVienHuongDanNhap)
      if (
        soSinhVienHuongDanNhap &&
        (soSinhVienHuongDanToiDa == null || soSinhVienHuongDanToiDa < 0 || soSinhVienHuongDanToiDa > 100)
      ) {
        loi.push('SV hướng dẫn tối đa phải là số nguyên 0-100.')
      }

      const maSoSinhVien = docCot(row, 'maSoSinhVien')
      const maSoGiangVien = docCot(row, 'maSoGiangVien')
      const maSoCanBo = docCot(row, 'maSoCanBo')
      if (vaiTro === 'SinhVien' && !maSoSinhVien) loi.push('Sinh viên phải có mã số sinh viên.')
      // Giảng viên/giáo vụ được phép bỏ trống mã số: backend sinh mã tạm từ email
      // (file gốc của Khoa chưa có mã số chính thức).

      const doanhNghiepNhap = docCot(row, 'tenDoanhNghiep')
      let maDoanhNghiep: string | null = null
      let tenDoanhNghiep: string | null = null
      if (doanhNghiepNhap) {
        const theoMa = doanhNghiepTheoMa.get(doanhNghiepNhap.toLowerCase())
        const theoTen = doanhNghiepTheoTen.get(chuanHoa(doanhNghiepNhap))
        maDoanhNghiep = theoMa?.maDoanhNghiep ?? theoTen?.maDoanhNghiep ?? null
        tenDoanhNghiep = theoMa?.tenDoanhNghiep ?? theoTen?.tenDoanhNghiep ?? doanhNghiepNhap
      }
      if (vaiTro === 'NhanVienDN') {
        if (!doanhNghiepNhap) {
          loi.push('Nhân viên doanh nghiệp phải có doanh nghiệp.')
        } else if (!maDoanhNghiep) {
          loi.push(`Không tìm thấy doanh nghiệp "${doanhNghiepNhap}".`)
        }
      }

      const vaiTroNoiBoNhap = docCot(row, 'vaiTroNoiBo')
      const vaiTroNoiBo = chuanHoaVaiTroNoiBo(vaiTroNoiBoNhap)
      if (vaiTroNoiBoNhap && !vaiTroNoiBo) {
        loi.push('Loại nhân viên phải là HR, Mentor hoặc Cả hai.')
      }

      ketQua.push({
        dong: r,
        sheet: sheet.name,
        hoTen,
        email,
        vaiTro,
        vaiTroNhap,
        vaiTroPhu,
        tenDoanhNghiep,
        soDienThoai: soDienThoai || null,
        gioiTinh,
        ngaySinh,
        cccd: cccd || null,
        diaChiThuongTru: docCot(row, 'diaChiThuongTru') || null,
        hoSo: {
          maSoSinhVien: maSoSinhVien || null,
          lop: docCot(row, 'lop') || null,
          khoa: docCot(row, 'khoa') || null,
          nganhHoc: docCot(row, 'nganhHoc') || null,
          heDaoTao: docCot(row, 'heDaoTao') || null,
          diemTichLuy,
          maSoGiangVien: maSoGiangVien || null,
          hocVi: docCot(row, 'hocVi') || null,
          boMon: docCot(row, 'boMon') || null,
          chuyenMon: docCot(row, 'chuyenMon') || null,
          soSinhVienToiDa,
          maSoCanBo: maSoCanBo || null,
          boPhan: docCot(row, 'boPhan') || null,
          chucVu: docCot(row, 'chucVu') || null,
          maDoanhNghiep,
          chucDanh: docCot(row, 'chucDanh') || null,
          soSinhVienHuongDanToiDa,
          vaiTroNoiBo,
        },
        loi,
      })
    }

    tenSheetDaDoc.push(sheet.name)
  }

  if (!tenSheetDaDoc.length) {
    return {
      tenSheet: null,
      dong: [],
      loiFile: ['Không tìm thấy dòng tiêu đề. Hãy dùng file mẫu và giữ nguyên tên các cột (Họ tên, Email, Vai trò…).'],
    }
  }

  const nhieuSheet = tenSheetDaDoc.length > 1
  const viTri = (dong: DongNguoiDungImport) =>
    nhieuSheet ? `dòng ${dong.dong} (sheet ${dong.sheet})` : `dòng ${dong.dong}`

  // Trùng khoá ngay trong file: báo ở dòng sau để người dùng sửa trước khi gửi lên.
  const theoEmail = new Map<string, DongNguoiDungImport>()
  const theoCccd = new Map<string, DongNguoiDungImport>()
  const theoMaSo = new Map<string, DongNguoiDungImport>()

  ketQua.forEach((dong) => {
    if (dong.loi.length) return

    const trungEmail = theoEmail.get(dong.email)
    if (trungEmail) dong.loi.push(`Email trùng với ${viTri(trungEmail)} trong file.`)
    else theoEmail.set(dong.email, dong)

    if (dong.cccd) {
      const trungCccd = theoCccd.get(dong.cccd)
      if (trungCccd) dong.loi.push(`CCCD trùng với ${viTri(trungCccd)} trong file.`)
      else theoCccd.set(dong.cccd, dong)
    }

    const maSo = dong.hoSo.maSoSinhVien ?? dong.hoSo.maSoGiangVien ?? dong.hoSo.maSoCanBo
    if (maSo) {
      const khoa = `${dong.vaiTro}:${maSo}`
      const trungMaSo = theoMaSo.get(khoa)
      if (trungMaSo) dong.loi.push(`Mã số trùng với ${viTri(trungMaSo)} trong file.`)
      else theoMaSo.set(khoa, dong)
    }
  })

  if (!ketQua.length) {
    loiFile.push('File không có dòng dữ liệu nào (ngoài dòng tiêu đề).')
  }
  if (ketQua.length > SO_DONG_IMPORT_TOI_DA) {
    loiFile.push(`Mỗi lần chỉ import tối đa ${SO_DONG_IMPORT_TOI_DA} dòng; file hiện có ${ketQua.length} dòng.`)
  }

  return { tenSheet: tenSheetDaDoc.join(', '), dong: ketQua, loiFile }
}

/** Chuyển một dòng đã đọc thành payload đúng DTO `TaoNguoiDungRequest` của backend. */
export function taoPayloadNguoiDung(dong: DongNguoiDungImport) {
  return {
    hoTen: dong.hoTen,
    email: dong.email,
    vaiTro: dong.vaiTro,
    vaiTroPhu: dong.vaiTroPhu,
    soDienThoai: dong.soDienThoai,
    gioiTinh: dong.gioiTinh,
    ngaySinh: dong.ngaySinh,
    cccd: dong.cccd,
    diaChiThuongTru: dong.diaChiThuongTru,
    hoSo: dong.hoSo,
  }
}

function taiBlob(blob: Blob, tenFile: string) {
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = tenFile
  link.click()
  URL.revokeObjectURL(url)
}

/** ExcelJS có API dataValidations nhưng bản typings chưa khai báo — bọc lại cho gọn. */
function themDanhSachChon(
  sheet: import('exceljs').Worksheet,
  vung: string,
  danhSach: string,
  tieuDeLoi: string,
  noiDungLoi: string,
) {
  const hopLe = sheet as unknown as {
    dataValidations: { add: (range: string, validation: Record<string, unknown>) => void }
  }
  hopLe.dataValidations.add(vung, {
    type: 'list',
    allowBlank: true,
    formulae: [`"${danhSach}"`],
    showErrorMessage: true,
    errorTitle: tieuDeLoi,
    error: noiDungLoi,
  })
}

function dinhDangTieuDe(sheet: import('exceljs').Worksheet) {
  const row = sheet.getRow(1)
  row.height = 32
  row.eachCell({ includeEmpty: true }, (cell) => {
    cell.font = { bold: true, color: { argb: 'FFFFFFFF' }, size: 11 }
    cell.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FF1D4ED8' } }
    cell.alignment = { vertical: 'middle', horizontal: 'center', wrapText: true }
    cell.border = {
      top: { style: 'thin', color: { argb: 'FFBFDBFE' } },
      left: { style: 'thin', color: { argb: 'FFBFDBFE' } },
      bottom: { style: 'thin', color: { argb: 'FFBFDBFE' } },
      right: { style: 'thin', color: { argb: 'FFBFDBFE' } },
    }
  })
}

/** Tải file Excel mẫu (sheet dữ liệu trống + sheet hướng dẫn). */
export async function taiFileMauNguoiDung() {
  const ExcelJS = await napExceljs()
  const workbook = new ExcelJS.Workbook()
  workbook.creator = 'Hệ thống OJT'
  workbook.created = new Date()

  const sheet = workbook.addWorksheet('Tai khoan')
  sheet.columns = COT_IMPORT_NGUOI_DUNG.map((cot) => ({ header: cot.header, key: cot.key, width: cot.width }))
  dinhDangTieuDe(sheet)
  sheet.views = [{ state: 'frozen', ySplit: 1 }]
  sheet.autoFilter = { from: { row: 1, column: 1 }, to: { row: 1, column: COT_IMPORT_NGUOI_DUNG.length } }

  const nhanVaiTro = Object.values(NHAN_VAI_TRO_IMPORT).join(',')
  themDanhSachChon(sheet, `C2:C${SO_DONG_IMPORT_TOI_DA + 1}`, nhanVaiTro, 'Vai trò không hợp lệ', 'Chọn một vai trò trong danh sách.')
  themDanhSachChon(sheet, `E2:E${SO_DONG_IMPORT_TOI_DA + 1}`, 'Nam,Nữ,Khác', 'Giới tính không hợp lệ', 'Chọn Nam, Nữ hoặc Khác.')

  const huongDan = workbook.addWorksheet('Huong dan')
  huongDan.columns = [
    { width: 10 },
    { width: 30 },
    { width: 14 },
    { width: 70 },
  ]
  huongDan.getCell('A1').value = 'HƯỚNG DẪN IMPORT TÀI KHOẢN'
  huongDan.getCell('A1').font = { bold: true, size: 15, color: { argb: 'FF1D4ED8' } }
  huongDan.mergeCells('A1:D1')

  const ghiChu = [
    'Mỗi dòng trong sheet "Tai khoan" là một tài khoản. Không sửa tên cột và không chèn thêm dòng tiêu đề.',
    'Cột có dấu (*) là bắt buộc. Các cột hồ sơ chỉ cần điền đúng theo vai trò.',
    'Vai trò nhập bằng tiếng Việt (Sinh viên, Giảng viên, Giáo vụ, Nhân viên DN, Quản trị, Lãnh đạo khoa, Trưởng khoa, Trưởng bộ môn) hoặc mã (SinhVien, GiangVien, GiaoVu, NhanVienDN, Admin…).',
    'Sinh viên: email @sv.ute.udn.vn và bắt buộc có Mã số sinh viên. Giảng viên: dùng email @gv.ute.udn.vn hoặc email gốc @ute.udn.vn; nếu chưa có mã số, hệ thống sinh mã tạm từ phần trước @ của email.',
    'Giáo vụ: bắt buộc có Mã số cán bộ (có thể bỏ trống khi import để hệ thống sinh mã tạm từ email). Nhân viên doanh nghiệp: bắt buộc có Doanh nghiệp (ghi đúng tên doanh nghiệp đã có trong hệ thống, hoặc mã doanh nghiệp).',
    'File có nhiều sheet danh sách (ví dụ sheet sinh viên và sheet giảng viên) đều được đọc nếu có đủ cột Họ tên, Email, Vai trò. Cột “Email Khoa công bố (@ute.udn.vn)” được ưu tiên hơn cột email chuyển đổi.',
    'Tài khoản đã tồn tại (trùng email) được giữ nguyên nếu chọn “Bỏ qua tài khoản đã tồn tại”; chỉ tài khoản mới được tạo.',
    'Mật khẩu ban đầu dùng chung theo cấu hình hệ thống (mặc định Abc123456@); người dùng đăng nhập được ngay và tự đổi mật khẩu trong mục Tài khoản của tôi.',
    `Tối đa ${SO_DONG_IMPORT_TOI_DA} dòng mỗi lần import. Dòng lỗi được báo lại chi tiết, các dòng hợp lệ vẫn được tạo.`,
  ]
  ghiChu.forEach((noiDung, index) => {
    const cell = huongDan.getCell(index + 3, 1)
    cell.value = `• ${noiDung}`
    cell.alignment = { wrapText: true, vertical: 'top' }
    huongDan.mergeCells(index + 3, 1, index + 3, 4)
    huongDan.getRow(index + 3).height = 30
  })

  const dongBatDau = 3 + ghiChu.length + 1
  const tieuDeCot = ['STT', 'Tên cột', 'Bắt buộc', 'Ghi chú']
  tieuDeCot.forEach((tieuDe, index) => {
    const cell = huongDan.getCell(dongBatDau, index + 1)
    cell.value = tieuDe
    cell.font = { bold: true, color: { argb: 'FFFFFFFF' } }
    cell.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FF1D4ED8' } }
    cell.alignment = { horizontal: 'center' }
  })

  COT_IMPORT_NGUOI_DUNG.forEach((cot, index) => {
    const row = dongBatDau + index + 1
    huongDan.getCell(row, 1).value = index + 1
    huongDan.getCell(row, 2).value = cot.header
    huongDan.getCell(row, 3).value = cot.batBuoc ? 'Có' : ''
    huongDan.getCell(row, 4).value = cot.goiY ?? ''
  })

  const buffer = await workbook.xlsx.writeBuffer()
  taiBlob(
    new Blob([buffer], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }),
    'mau-import-tai-khoan.xlsx',
  )
}

/** Xuất kết quả import ra Excel để giáo vụ lưu lại / gửi lại người phụ trách. */
export async function xuatKetQuaImport(
  tenFileNguon: string,
  tatCaDong: DongNguoiDungImport[],
  dongDaGui: DongNguoiDungImport[],
  ketQua: ImportKetQua,
) {
  const ExcelJS = await napExceljs()
  const workbook = new ExcelJS.Workbook()
  const sheet = workbook.addWorksheet('Ket qua import')

  sheet.columns = [
    { header: 'STT', key: 'stt', width: 8 },
    { header: 'Sheet', key: 'sheet', width: 24 },
    { header: 'Dòng Excel', key: 'dong', width: 12 },
    { header: 'Họ tên', key: 'hoTen', width: 28 },
    { header: 'Email', key: 'email', width: 32 },
    { header: 'Vai trò', key: 'vaiTro', width: 20 },
    { header: 'Kết quả', key: 'ketQua', width: 14 },
    { header: 'Lỗi', key: 'loi', width: 70 },
  ]
  dinhDangTieuDe(sheet)
  sheet.views = [{ state: 'frozen', ySplit: 1 }]

  // Lỗi backend được đánh số theo danh sách đã gửi (1..n) → quy về đúng dòng Excel.
  const chiSoGuiTheoDong = new Map(dongDaGui.map((dong, index) => [`${dong.sheet}::${dong.dong}`, index]))
  const chiSoGuiTheoViTri = new Map(dongDaGui.map((dong, index) => [dong, index]))
  const loiTheoChiSoGui = new Map<number, string>()
  ketQua.loi.forEach((thongBao) => {
    const khop = /^Dòng (\d+):\s*(.*)$/.exec(thongBao)
    if (khop) loiTheoChiSoGui.set(Number(khop[1]), khop[2])
  })

  const boQuaTheoChiSoGui = new Map<number, string>()
  ;(ketQua.daBoQua ?? []).forEach((thongBao) => {
    const khop = /^Dòng (\d+):\s*(.*)$/.exec(thongBao)
    if (khop) boQuaTheoChiSoGui.set(Number(khop[1]), khop[2])
  })

  tatCaDong.forEach((dong, index) => {
    const laDongGui = chiSoGuiTheoDong.get(`${dong.sheet}::${dong.dong}`) ?? chiSoGuiTheoViTri.get(dong)
    const loiBackend = laDongGui === undefined ? undefined : loiTheoChiSoGui.get(laDongGui + 1)
    const boQuaBackend = laDongGui === undefined ? undefined : boQuaTheoChiSoGui.get(laDongGui + 1)
    const loi = dong.loi.length ? dong.loi.join(' ') : (loiBackend ?? boQuaBackend)
    const trangThai = dong.loi.length
      ? 'Lỗi (không gửi)'
      : loiBackend
        ? 'Lỗi'
        : boQuaBackend
          ? 'Bỏ qua'
          : 'Thành công'

    sheet.addRow({
      stt: index + 1,
      sheet: dong.sheet,
      dong: dong.dong,
      hoTen: dong.hoTen,
      email: dong.email,
      vaiTro: NHAN_VAI_TRO_IMPORT[dong.vaiTro] ?? dong.vaiTroNhap,
      ketQua: trangThai,
      loi: loi ?? '',
    })
  })

  sheet.getColumn('ketQua').eachCell({ includeEmpty: false }, (cell, rowNumber) => {
    if (rowNumber === 1) return
    const giaTri = String(cell.value)
    const mau = giaTri.startsWith('Lỗi') ? 'FFB91C1C' : giaTri === 'Bỏ qua' ? 'FFB45309' : 'FF15803D'
    cell.font = { color: { argb: mau }, bold: true }
  })

  const buffer = await workbook.xlsx.writeBuffer()
  taiBlob(
    new Blob([buffer], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }),
    `ket-qua-import-${tenFileNguon.replace(/\.(xlsx|xlsm)$/i, '')}.xlsx`,
  )
}
