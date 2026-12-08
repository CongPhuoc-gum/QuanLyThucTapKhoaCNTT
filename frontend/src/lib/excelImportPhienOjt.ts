import dayjs from 'dayjs'
import customParseFormat from 'dayjs/plugin/customParseFormat'
import { boDau } from './excelImport'

dayjs.extend(customParseFormat)

/**
 * Import phiên thực tập từ file quyết định phân công (mẫu QĐ HKDN).
 *
 * Cột bám đúng mẫu giấy: STT, Họ và tên sinh viên, Mã sinh viên, Đơn vị thực tập,
 * Địa chỉ, Thời gian thực tập (13/10/2025-12/01/2026), Giảng viên hướng dẫn.
 */

export interface CotImportPhienOjt {
  key: string
  header: string
  width: number
  batBuoc?: boolean
  goiY?: string
  bietDanh?: string[]
}

export const COT_IMPORT_PHIEN_OJT: CotImportPhienOjt[] = [
  { key: 'stt', header: 'STT', width: 6 },
  {
    key: 'hoTen',
    header: 'Họ và tên sinh viên (*)',
    width: 28,
    batBuoc: true,
    bietDanh: ['Họ và tên', 'Họ tên sinh viên', 'Họ tên'],
  },
  {
    key: 'maSoSinhVien',
    header: 'Mã sinh viên (*)',
    width: 16,
    batBuoc: true,
    bietDanh: ['MSSV', 'Mã SV', 'Mã số sinh viên'],
  },
  { key: 'lop', header: 'Lớp', width: 14, bietDanh: ['Lớp sinh hoạt'] },
  { key: 'tenDot', header: 'Đợt thực tập', width: 34, bietDanh: ['Đợt', 'Tên đợt'] },
  {
    key: 'tenDonVi',
    header: 'Đơn vị thực tập',
    width: 36,
    goiY: 'Tên công ty/doanh nghiệp; bỏ trống nếu chọn doanh nghiệp mặc định',
    bietDanh: ['Công ty thực tập', 'Doanh nghiệp', 'Tên doanh nghiệp', 'Đơn vị thực tập (công ty)'],
  },
  { key: 'diaChi', header: 'Địa chỉ', width: 40, bietDanh: ['Địa chỉ công ty', 'Địa chỉ doanh nghiệp'] },
  {
    key: 'thoiGianThucTap',
    header: 'Thời gian thực tập',
    width: 27,
    goiY: 'Ví dụ: 13/10/2025-12/01/2026; bỏ trống = lấy theo đợt',
    bietDanh: ['Thời gian thực tập (từ ngày - đến ngày)', 'Thời gian thực tập (dd/MM/yyyy-dd/MM/yyyy)'],
  },
  {
    key: 'tenNhanVien',
    header: 'Mentor hướng dẫn',
    width: 24,
    goiY: 'Họ tên người hướng dẫn tại doanh nghiệp',
    bietDanh: ['Người hướng dẫn', 'Mentor', 'Nhân viên hướng dẫn'],
  },
  {
    key: 'emailNhanVien',
    header: 'Email mentor',
    width: 28,
    goiY: 'Dùng để khớp mentor đã có trong doanh nghiệp',
    bietDanh: ['Email người hướng dẫn', 'Email mentor hướng dẫn'],
  },
  {
    key: 'soDienThoaiNhanVien',
    header: 'SĐT mentor',
    width: 16,
    bietDanh: ['Số điện thoại mentor', 'SĐT người hướng dẫn', 'Số điện thoại người hướng dẫn'],
  },
  {
    key: 'giangVien',
    header: 'Giảng viên hướng dẫn',
    width: 24,
    goiY: 'Mã GV, email hoặc họ tên; bỏ trống = dùng GV mặc định',
    bietDanh: ['GVHD', 'Giảng viên', 'GV hướng dẫn'],
  },
]

export const SO_DONG_IMPORT_PHIEN_OJT_TOI_DA = 500

export interface DongPhienOjtImport {
  sheet: string
  /** Số dòng thật trong Excel (để báo lỗi đúng vị trí). */
  dong: number
  stt: string
  hoTen: string
  maSoSinhVien: string
  lop: string
  tenDot: string
  tenDonVi: string
  diaChi: string
  thoiGianThucTap: string
  ngayBatDau: string | null
  ngayKetThuc: string | null
  tenNhanVien: string
  emailNhanVien: string
  soDienThoaiNhanVien: string
  giangVien: string
  loi: string[]
}

export interface KetQuaDocPhienOjtExcel {
  tenSheet: string | null
  dong: DongPhienOjtImport[]
  loiFile: string[]
}

export interface ImportPhienOjtKetQua {
  maLanImport: string
  tongSoDong: number
  thanhCong: number
  thatBai: number
  boQua: number
  taiKhoanMoi: number
  doanhNghiepMoi: number
  nhanVienMoi: number
  loi: string[]
  daBoQua: string[]
}

function chuanHoa(value: string): string {
  return boDau(value).toLowerCase().replace(/[^a-z0-9]/g, '')
}

type ExcelJsApi = typeof import('exceljs')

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
COT_IMPORT_PHIEN_OJT.forEach((cot) => {
  themTieuDe(cot.header, cot.key)
  themTieuDe(cot.header.replace(/\s*\(\*\)\s*$/, ''), cot.key)
  themTieuDe(cot.key, cot.key)
  cot.bietDanh?.forEach((tieuDe) => themTieuDe(tieuDe, cot.key))
})

function ngayTuChuoi(ngay: string, thang: string, nam: string): string | null {
  const d = Number(ngay)
  const m = Number(thang)
  const y = Number(nam)
  const value = dayjs(`${y}-${String(m).padStart(2, '0')}-${String(d).padStart(2, '0')}`, 'YYYY-MM-DD', true)
  return value.isValid() ? value.format('YYYY-MM-DD') : null
}

/** Đọc "13/10/2025-12/01/2026" thành hai ngày ISO; trả lỗi nếu sai định dạng. */
function docThoiGian(value: string): { batDau: string | null; ketThuc: string | null; loi: string | null } {
  const text = value.trim()
  if (!text) return { batDau: null, ketThuc: null, loi: null }

  let match = /^(\d{1,2})[/-](\d{1,2})[/-](\d{4})\s*(?:-|–|—|→|đến|den|to|tới)\s*(\d{1,2})[/-](\d{1,2})[/-](\d{4})$/i.exec(
    text,
  )
  if (!match) {
    match = /^(\d{1,2})[/-](\d{1,2})[/-](\d{4})\s+(\d{1,2})[/-](\d{1,2})[/-](\d{4})$/.exec(text)
  }
  if (!match) {
    return { batDau: null, ketThuc: null, loi: `Thời gian thực tập "${text}" không đúng định dạng dd/MM/yyyy-dd/MM/yyyy.` }
  }

  const batDau = ngayTuChuoi(match[1], match[2], match[3])
  const ketThuc = ngayTuChuoi(match[4], match[5], match[6])
  if (!batDau || !ketThuc) {
    return { batDau: null, ketThuc: null, loi: `Thời gian thực tập "${text}" có ngày không hợp lệ.` }
  }
  if (dayjs(batDau).isAfter(dayjs(ketThuc))) {
    return { batDau, ketThuc, loi: 'Ngày bắt đầu thực tập phải trước ngày kết thúc.' }
  }
  return { batDau, ketThuc, loi: null }
}

/**
 * Đọc file .xlsx theo mẫu QĐ HKDN. Chấp nhận file có dòng tiêu đề phụ trong 20 dòng đầu,
 * đọc mọi sheet có đủ cột Họ tên + Mã sinh viên.
 */
export async function docFilePhienOjt(
  file: File,
  coDoanhNghiepMacDinh = false,
): Promise<KetQuaDocPhienOjtExcel> {
  const loiFile: string[] = []
  const ExcelJS = await napExceljs()

  const workbook = new ExcelJS.Workbook()
  await workbook.xlsx.load(await file.arrayBuffer())

  if (!workbook.worksheets.length) {
    return { tenSheet: null, dong: [], loiFile: ['File Excel không có sheet dữ liệu nào.'] }
  }

  const ketQua: DongPhienOjtImport[] = []
  const tenSheetDaDoc: string[] = []

  for (const sheet of workbook.worksheets) {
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
      if (anhXa.has('hoTen') && anhXa.has('maSoSinhVien')) {
        dongTieuDe = r
        cotTheoKey = anhXa
        break
      }
    }

    if (!dongTieuDe) continue;

    const docCot = (row: { getCell: (col: number) => { value: unknown } }, key: string): string => {
      const col = cotTheoKey.get(key)
      return col ? giaTriChu(row.getCell(col).value) : ''
    }

    tenSheetDaDoc.push(sheet.name)

    for (let r = dongTieuDe + 1; r <= sheet.rowCount; r += 1) {
      const row = sheet.getRow(r)
      const giaTri = COT_IMPORT_PHIEN_OJT.map((cot) => docCot(row, cot.key))
      if (giaTri.every((item) => !item)) continue

      const hoTen = docCot(row, 'hoTen')
      const maSoSinhVien = docCot(row, 'maSoSinhVien')
      const lop = docCot(row, 'lop')
      const tenDot = docCot(row, 'tenDot')
      const tenDonVi = docCot(row, 'tenDonVi')
      const diaChi = docCot(row, 'diaChi')
      const thoiGianThucTap = docCot(row, 'thoiGianThucTap')
      const tenNhanVien = docCot(row, 'tenNhanVien')
      const emailNhanVien = docCot(row, 'emailNhanVien')
      const soDienThoaiNhanVien = docCot(row, 'soDienThoaiNhanVien')
      const giangVien = docCot(row, 'giangVien')
      const loi: string[] = []

      if (!hoTen) loi.push('Thiếu họ tên sinh viên.')
      if (hoTen.length > 100) loi.push('Họ tên tối đa 100 ký tự.')
      if (!maSoSinhVien) loi.push('Thiếu mã sinh viên.')
      if (maSoSinhVien.length > 15) loi.push('Mã sinh viên tối đa 15 ký tự.')
      if (!tenDonVi && !coDoanhNghiepMacDinh) loi.push('Thiếu đơn vị thực tập (hoặc chọn doanh nghiệp mặc định).')
      if (tenDonVi.length > 150) loi.push('Tên đơn vị tối đa 150 ký tự.')
      if (diaChi.length > 255) loi.push('Địa chỉ tối đa 255 ký tự.')
      if (tenNhanVien.length > 100) loi.push('Tên mentor tối đa 100 ký tự.')
      if (emailNhanVien.length > 150) loi.push('Email mentor tối đa 150 ký tự.')
      if (emailNhanVien && !/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(emailNhanVien))
        loi.push(`Email mentor "${emailNhanVien}" không đúng định dạng.`)
      if (soDienThoaiNhanVien.length > 15) loi.push('Số điện thoại mentor tối đa 15 ký tự.')
      if (giangVien.length > 100) loi.push('Tên giảng viên tối đa 100 ký tự.')

      const thoiGian = docThoiGian(thoiGianThucTap)
      if (thoiGian.loi) loi.push(thoiGian.loi)

      ketQua.push({
        sheet: sheet.name,
        dong: r,
        stt: docCot(row, 'stt'),
        hoTen,
        maSoSinhVien,
        lop,
        tenDot,
        tenDonVi,
        diaChi,
        thoiGianThucTap,
        ngayBatDau: thoiGian.batDau,
        ngayKetThuc: thoiGian.ketThuc,
        tenNhanVien,
        emailNhanVien,
        soDienThoaiNhanVien,
        giangVien,
        loi,
      })
    }
  }

  if (!tenSheetDaDoc.length) {
    loiFile.push('Không tìm thấy sheet có đủ cột "Họ và tên sinh viên" và "Mã sinh viên".')
  }
  if (!ketQua.length) {
    loiFile.push('File không có dòng dữ liệu nào (ngoài dòng tiêu đề).')
  }
  if (ketQua.length > SO_DONG_IMPORT_PHIEN_OJT_TOI_DA) {
    loiFile.push(
      `Mỗi lần chỉ import tối đa ${SO_DONG_IMPORT_PHIEN_OJT_TOI_DA} dòng; file hiện có ${ketQua.length} dòng.`,
    )
  }

  return { tenSheet: tenSheetDaDoc.join(', '), dong: ketQua, loiFile }
}

function taiBlob(blob: Blob, tenFile: string) {
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = tenFile
  link.click()
  URL.revokeObjectURL(url)
}

function dinhDangTieuDe(sheet: import('exceljs').Worksheet) {
  const row = sheet.getRow(1)
  row.height = 34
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

/** Tải file Excel mẫu theo đúng form QĐ HKDN. */
export async function taiFileMauPhienOjt() {
  const ExcelJS = await napExceljs()
  const workbook = new ExcelJS.Workbook()
  workbook.creator = 'Hệ thống OJT'
  workbook.created = new Date()

  const sheet = workbook.addWorksheet('Phan cong OJT')
  sheet.columns = COT_IMPORT_PHIEN_OJT.map((cot) => ({ header: cot.header, key: cot.key, width: cot.width }))
  dinhDangTieuDe(sheet)
  sheet.views = [{ state: 'frozen', ySplit: 1 }]
  sheet.autoFilter = { from: { row: 1, column: 1 }, to: { row: 1, column: COT_IMPORT_PHIEN_OJT.length } }
  sheet.getColumn('maSoSinhVien').numFmt = '@'
  sheet.getColumn('thoiGianThucTap').numFmt = '@'

  const huongDan = workbook.addWorksheet('Huong dan')
  huongDan.columns = [{ width: 10 }, { width: 30 }, { width: 14 }, { width: 80 }]
  huongDan.getCell('A1').value = 'HƯỚNG DẪN IMPORT PHIÊN THỰC TẬP (MẪU QĐ HKDN)'
  huongDan.getCell('A1').font = { bold: true, size: 15, color: { argb: 'FF1D4ED8' } }
  huongDan.mergeCells('A1:D1')

  const ghiChu = [
    'Mỗi dòng trong sheet "Phan cong OJT" là một sinh viên được phân công thực tập. Không sửa tên cột.',
    'Cột có dấu (*) là bắt buộc: Họ và tên sinh viên, Mã sinh viên.',
    'Đơn vị thực tập: ghi đúng tên doanh nghiệp. Nếu bỏ trống, chọn "Doanh nghiệp mặc định" khi import để gán cho các dòng trống.',
    'Mentor hướng dẫn: họ tên người hướng dẫn tại doanh nghiệp. Email/SĐT mentor giúp khớp đúng mentor đã có; mentor chưa có sẽ được tạo hồ sơ tự động (không cấp tài khoản đăng nhập).',
    'Doanh nghiệp chưa có trong hệ thống sẽ được tạo tự động với mã số thuế tạm (bắt đầu bằng TAM) — cần cập nhật MST thật; doanh nghiệp ngoài vẫn phải có tờ trình được duyệt theo quy định.',
    'Sinh viên chưa có tài khoản sẽ được tạo tự động: email = MSSV@sv.ute.udn.vn, mật khẩu mặc định của hệ thống.',
    'Thời gian thực tập ghi dạng 13/10/2025-12/01/2026. Bỏ trống thì lấy theo thời gian thực tập của đợt.',
    'Giảng viên hướng dẫn: ghi mã GV, email hoặc họ tên. Bỏ trống thì dùng "Giảng viên mặc định" khi import.',
    `Tối đa ${SO_DONG_IMPORT_PHIEN_OJT_TOI_DA} dòng mỗi lần import. Dòng lỗi được báo lại chi tiết, các dòng hợp lệ vẫn được tạo.`,
  ]
  ghiChu.forEach((noiDung, index) => {
    const cell = huongDan.getCell(index + 3, 1)
    cell.value = `• ${noiDung}`
    cell.alignment = { wrapText: true, vertical: 'top' }
    huongDan.mergeCells(index + 3, 1, index + 3, 4)
    huongDan.getRow(index + 3).height = 30
  })

  const dongBatDau = 3 + ghiChu.length + 1
  ;['STT', 'Tên cột', 'Bắt buộc', 'Ghi chú'].forEach((tieuDe, index) => {
    const cell = huongDan.getCell(dongBatDau, index + 1)
    cell.value = tieuDe
    cell.font = { bold: true, color: { argb: 'FFFFFFFF' } }
    cell.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FF1D4ED8' } }
    cell.alignment = { horizontal: 'center' }
  })

  COT_IMPORT_PHIEN_OJT.forEach((cot, index) => {
    const row = dongBatDau + index + 1
    huongDan.getCell(row, 1).value = index + 1
    huongDan.getCell(row, 2).value = cot.header
    huongDan.getCell(row, 3).value = cot.batBuoc ? 'Có' : ''
    huongDan.getCell(row, 4).value = cot.goiY ?? ''
  })

  const buffer = await workbook.xlsx.writeBuffer()
  taiBlob(
    new Blob([buffer], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }),
    'mau-import-phien-ojt.xlsx',
  )
}

export interface DongXuatPhanCong {
  hoTen: string
  maSoSinhVien: string
  lop?: string | null
  email?: string | null
}

export interface DotXuatPhanCong {
  tenDot: string
  hocKy: string
  namHoc: string
  ngayBatDauThucTap?: string | null
  ngayKetThucThucTap?: string | null
}

/**
 * Xuất file Excel phân công thực tập từ danh sách sinh viên đã đăng ký trong đợt.
 *
 * Thông tin sinh viên + đợt được điền sẵn; sinh viên điền doanh nghiệp/địa chỉ/
 * thời gian/mentor, giáo vụ điền giảng viên hướng dẫn. File xuất ra dùng lại đúng
 * mẫu import phiên thực tập nên có thể import thẳng sau khi điền.
 */
export async function xuatFilePhanCongThucTap(dot: DotXuatPhanCong, danhSach: DongXuatPhanCong[]) {
  const ExcelJS = await napExceljs()
  const workbook = new ExcelJS.Workbook()
  workbook.creator = 'Hệ thống OJT'
  workbook.created = new Date()

  const cotXuat = [
    { header: 'STT', key: 'stt', width: 6 },
    { header: 'Họ và tên sinh viên (*)', key: 'hoTen', width: 28 },
    { header: 'Mã sinh viên (*)', key: 'maSoSinhVien', width: 16 },
    { header: 'Lớp', key: 'lop', width: 14 },
    { header: 'Email sinh viên', key: 'email', width: 28 },
    { header: 'Đợt thực tập', key: 'tenDot', width: 34 },
    { header: 'Đơn vị thực tập', key: 'tenDonVi', width: 36 },
    { header: 'Địa chỉ', key: 'diaChi', width: 40 },
    { header: 'Thời gian thực tập', key: 'thoiGianThucTap', width: 27 },
    { header: 'Mentor hướng dẫn', key: 'tenNhanVien', width: 24 },
    { header: 'Email mentor', key: 'emailNhanVien', width: 28 },
    { header: 'SĐT mentor', key: 'soDienThoaiNhanVien', width: 16 },
    { header: 'Giảng viên hướng dẫn', key: 'giangVien', width: 24 },
  ]

  const sheet = workbook.addWorksheet('Phan cong OJT')
  sheet.columns = cotXuat
  dinhDangTieuDe(sheet)
  sheet.views = [{ state: 'frozen', ySplit: 1 }]
  sheet.autoFilter = { from: { row: 1, column: 1 }, to: { row: 1, column: cotXuat.length } }
  sheet.getColumn('maSoSinhVien').numFmt = '@'
  sheet.getColumn('thoiGianThucTap').numFmt = '@'
  sheet.getColumn('soDienThoaiNhanVien').numFmt = '@'

  const thoiGian =
    dot.ngayBatDauThucTap && dot.ngayKetThucThucTap
      ? `${dayjs(dot.ngayBatDauThucTap).format('DD/MM/YYYY')}-${dayjs(dot.ngayKetThucThucTap).format('DD/MM/YYYY')}`
      : ''

  danhSach.forEach((sinhVien, index) => {
    const row = sheet.addRow({
      stt: index + 1,
      hoTen: sinhVien.hoTen,
      maSoSinhVien: sinhVien.maSoSinhVien,
      lop: sinhVien.lop ?? '',
      email: sinhVien.email ?? '',
      tenDot: dot.tenDot,
      tenDonVi: '',
      diaChi: '',
      thoiGianThucTap: thoiGian,
      tenNhanVien: '',
      emailNhanVien: '',
      soDienThoaiNhanVien: '',
      giangVien: '',
    })

    // Tô vàng các ô cần điền để sinh viên/giáo vụ dễ nhận biết.
    for (let col = 7; col <= cotXuat.length; col += 1) {
      const cell = row.getCell(col)
      cell.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FFFFF7CC' } }
      cell.border = {
        top: { style: 'thin', color: { argb: 'FFE5E7EB' } },
        left: { style: 'thin', color: { argb: 'FFE5E7EB' } },
        bottom: { style: 'thin', color: { argb: 'FFE5E7EB' } },
        right: { style: 'thin', color: { argb: 'FFE5E7EB' } },
      }
    }
  })

  const huongDan = workbook.addWorksheet('Huong dan')
  huongDan.columns = [{ width: 10 }, { width: 30 }, { width: 14 }, { width: 90 }]
  huongDan.getCell('A1').value = `HƯỚNG DẪN ĐIỀN FILE PHÂN CÔNG THỰC TẬP — ${dot.tenDot}`
  huongDan.getCell('A1').font = { bold: true, size: 15, color: { argb: 'FF1D4ED8' } }
  huongDan.mergeCells('A1:D1')

  const ghiChu = [
    `Đợt: ${dot.tenDot} — ${dot.hocKy} · ${dot.namHoc}. Danh sách gồm ${danhSach.length} sinh viên đã đăng ký học phần.`,
    'SINH VIÊN điền các cột tô vàng: Đơn vị thực tập, Địa chỉ, Thời gian thực tập, Mentor hướng dẫn, Email mentor, SĐT mentor.',
    'GIÁO VỤ điền cột Giảng viên hướng dẫn (mã GV, email hoặc họ tên) sau khi phân công.',
    'Không sửa các cột thông tin sinh viên (STT, Họ tên, MSSV, Lớp, Email) và cột Đợt thực tập.',
    'Thời gian thực tập ghi dạng 13/10/2025-12/01/2026; bỏ trống thì lấy theo thời gian thực tập của đợt.',
    'Sau khi điền xong: Giáo vụ vào màn hình Phiên thực tập → Import Excel, chọn đợt và tick "Chỉ nhận sinh viên đã đăng ký trong đợt".',
    'Mentor chưa có trong doanh nghiệp sẽ được tạo hồ sơ tự động (không cấp tài khoản đăng nhập).',
    `Tối đa ${SO_DONG_IMPORT_PHIEN_OJT_TOI_DA} dòng mỗi lần import.`,
  ]
  ghiChu.forEach((noiDung, index) => {
    const cell = huongDan.getCell(index + 3, 1)
    cell.value = `• ${noiDung}`
    cell.alignment = { wrapText: true, vertical: 'top' }
    huongDan.mergeCells(index + 3, 1, index + 3, 4)
    huongDan.getRow(index + 3).height = 30
  })

  const dongBatDau = 3 + ghiChu.length + 1
  ;['STT', 'Tên cột', 'Bắt buộc', 'Ghi chú'].forEach((tieuDe, index) => {
    const cell = huongDan.getCell(dongBatDau, index + 1)
    cell.value = tieuDe
    cell.font = { bold: true, color: { argb: 'FFFFFFFF' } }
    cell.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FF1D4ED8' } }
    cell.alignment = { horizontal: 'center' }
  })

  cotXuat.forEach((cot, index) => {
    const row = dongBatDau + index + 1
    huongDan.getCell(row, 1).value = index + 1
    huongDan.getCell(row, 2).value = cot.header
    huongDan.getCell(row, 3).value = cot.header.includes('(*)') ? 'Có' : ''
    huongDan.getCell(row, 4).value =
      index >= 6 ? 'Sinh viên/giáo vụ điền (ô vàng trong sheet dữ liệu)' : 'Hệ thống điền sẵn — không sửa'
  })

  const buffer = await workbook.xlsx.writeBuffer()
  const tenFile = `phan-cong-thuc-tap-${dot.tenDot.replace(/\s+/g, '-').toLowerCase()}.xlsx`
  taiBlob(
    new Blob([buffer], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }),
    tenFile,
  )
}

/** Xuất kết quả import ra Excel để giáo vụ lưu lại / gửi lại người phụ trách. */
export async function xuatKetQuaImportPhienOjt(
  tenFileNguon: string,
  tatCaDong: DongPhienOjtImport[],
  dongDaGui: DongPhienOjtImport[],
  ketQua: ImportPhienOjtKetQua,
) {
  const ExcelJS = await napExceljs()
  const workbook = new ExcelJS.Workbook()
  const sheet = workbook.addWorksheet('Ket qua import')

  sheet.columns = [
    { header: 'STT', key: 'stt', width: 8 },
    { header: 'Dòng Excel', key: 'dong', width: 12 },
    { header: 'Họ tên', key: 'hoTen', width: 28 },
    { header: 'Mã sinh viên', key: 'maSoSinhVien', width: 16 },
    { header: 'Đơn vị thực tập', key: 'tenDonVi', width: 34 },
    { header: 'Mentor hướng dẫn', key: 'tenNhanVien', width: 24 },
    { header: 'Giảng viên hướng dẫn', key: 'giangVien', width: 24 },
    { header: 'Kết quả', key: 'ketQua', width: 14 },
    { header: 'Lỗi', key: 'loi', width: 70 },
  ]
  dinhDangTieuDe(sheet)
  sheet.views = [{ state: 'frozen', ySplit: 1 }]

  const daGui = new Set(dongDaGui.map((dong) => `${dong.sheet}::${dong.dong}`))

  function docThongBaoDong(thongBao: string): { khoa: string; noiDung: string } | null {
    const khop = /^Dòng (\d+)(?: \(sheet (.+?)\))?:\s*(.*)$/.exec(thongBao)
    if (!khop) return null
    return {
      khoa: khop[2] ? `${khop[2]}::${khop[1]}` : khop[1],
      noiDung: khop[3],
    }
  }

  const loiTheoDong = new Map<string, string>()
  ketQua.loi.forEach((thongBao) => {
    const daDoc = docThongBaoDong(thongBao)
    if (daDoc) loiTheoDong.set(daDoc.khoa, daDoc.noiDung)
  })

  const boQuaTheoDong = new Map<string, string>()
  ;(ketQua.daBoQua ?? []).forEach((thongBao) => {
    const daDoc = docThongBaoDong(thongBao)
    if (daDoc) boQuaTheoDong.set(daDoc.khoa, daDoc.noiDung)
  })

  tatCaDong.forEach((dong, index) => {
    const khoa = `${dong.sheet}::${dong.dong}`
    const laDongGui = daGui.has(khoa)
    const loiBackend = laDongGui ? (loiTheoDong.get(khoa) ?? loiTheoDong.get(String(dong.dong))) : undefined
    const boQuaBackend = laDongGui
      ? (boQuaTheoDong.get(khoa) ?? boQuaTheoDong.get(String(dong.dong)))
      : undefined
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
      dong: dong.dong,
      hoTen: dong.hoTen,
      maSoSinhVien: dong.maSoSinhVien,
      tenDonVi: dong.tenDonVi,
      tenNhanVien: dong.tenNhanVien,
      giangVien: dong.giangVien,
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
    `ket-qua-import-phien-ojt-${tenFileNguon.replace(/\.(xlsx|xlsm)$/i, '')}.xlsx`,
  )
}
