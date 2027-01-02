import { boDau } from './excelImport'

/**
 * Import danh sách sinh viên đăng ký một học phần trong đợt (HKDN / TTTN).
 *
 * Mỗi đợt có thể có hai danh sách riêng: sinh viên đăng ký Học kỳ doanh nghiệp
 * và sinh viên đăng ký Thực tập tốt nghiệp. Giáo vụ chọn học phần rồi tải file
 * tương ứng; mỗi sinh viên chỉ đăng ký một học phần trong một đợt.
 */

export interface CotImportDangKyMon {
  key: string
  header: string
  width: number
  batBuoc?: boolean
  goiY?: string
  bietDanh?: string[]
}

export const COT_IMPORT_DANG_KY_MON: CotImportDangKyMon[] = [
  { key: 'stt', header: 'STT', width: 6 },
  {
    key: 'maMonQldt',
    header: 'Mã môn (Mã QLDT) (*)',
    width: 22,
    batBuoc: true,
    goiY: 'Phải đúng mã QLDT của học phần đợt đang import (vd. 5505333).',
    bietDanh: ['Mã môn', 'Mã môn (QLDT)', 'Mã học phần', 'Mã HP', 'Mã QLDT', 'MaMon', 'MaQldt'],
  },
  {
    key: 'maSoSinhVien',
    header: 'Mã số sinh viên (*)',
    width: 18,
    batBuoc: true,
    bietDanh: ['MSSV', 'Mã SV', 'Mã sinh viên'],
  },
  {
    key: 'hoTen',
    header: 'Họ và tên sinh viên (*)',
    width: 28,
    batBuoc: true,
    bietDanh: ['Họ và tên', 'Họ tên sinh viên', 'Họ tên'],
  },
  { key: 'lop', header: 'Lớp', width: 14, bietDanh: ['Lớp sinh hoạt'] },
  { key: 'khoa', header: 'Khoa', width: 24 },
  { key: 'nganhHoc', header: 'Ngành học', width: 26, bietDanh: ['Ngành'] },
  { key: 'heDaoTao', header: 'Hệ đào tạo', width: 16, bietDanh: ['Hệ'] },
]

export const SO_DONG_IMPORT_DANG_KY_TOI_DA = 500

export interface DongDangKyMonImport {
  sheet: string
  /** Số dòng thật trong Excel (để báo lỗi đúng vị trí). */
  dong: number
  stt: string
  maMonQldt: string
  maSoSinhVien: string
  hoTen: string
  lop: string
  khoa: string
  nganhHoc: string
  heDaoTao: string
  loi: string[]
}

export interface KetQuaDocDangKyMonExcel {
  tenSheet: string | null
  dong: DongDangKyMonImport[]
  loiFile: string[]
}

export interface ImportDangKyMonKetQua {
  maLanImport: string
  maHocPhan: string
  tenHocPhan: string
  loaiMon: string
  tongSoDong: number
  thanhCong: number
  thatBai: number
  boQua: number
  taiKhoanMoi: number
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
  if (giaTri instanceof Date) return giaTri.toISOString().slice(0, 10)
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
COT_IMPORT_DANG_KY_MON.forEach((cot) => {
  themTieuDe(cot.header, cot.key)
  themTieuDe(cot.header.replace(/\s*\(\*\)\s*$/, ''), cot.key)
  themTieuDe(cot.key, cot.key)
  cot.bietDanh?.forEach((tieuDe) => themTieuDe(tieuDe, cot.key))
})

/**
 * Đọc file .xlsx danh sách sinh viên đăng ký học phần. Chấp nhận dòng tiêu đề phụ
 * trong 20 dòng đầu, đọc mọi sheet có đủ cột Mã sinh viên + Họ tên.
 */
export async function docFileDangKyMon(file: File): Promise<KetQuaDocDangKyMonExcel> {
  const loiFile: string[] = []
  const ExcelJS = await napExceljs()

  const workbook = new ExcelJS.Workbook()
  await workbook.xlsx.load(await file.arrayBuffer())

  if (!workbook.worksheets.length) {
    return { tenSheet: null, dong: [], loiFile: ['File Excel không có sheet dữ liệu nào.'] }
  }

  const ketQua: DongDangKyMonImport[] = []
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
      if (anhXa.has('maSoSinhVien') && anhXa.has('hoTen')) {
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

    tenSheetDaDoc.push(sheet.name)

    for (let r = dongTieuDe + 1; r <= sheet.rowCount; r += 1) {
      const row = sheet.getRow(r)
      const giaTri = COT_IMPORT_DANG_KY_MON.map((cot) => docCot(row, cot.key))
      if (giaTri.every((item) => !item)) continue

      const maMonQldt = docCot(row, 'maMonQldt')
      const maSoSinhVien = docCot(row, 'maSoSinhVien')
      const hoTen = docCot(row, 'hoTen')
      const lop = docCot(row, 'lop')
      const khoa = docCot(row, 'khoa')
      const nganhHoc = docCot(row, 'nganhHoc')
      const heDaoTao = docCot(row, 'heDaoTao')
      const loi: string[] = []

      if (!maMonQldt) loi.push('Thiếu Mã môn (Mã QLDT).')
      if (maMonQldt.length > 30) loi.push('Mã môn tối đa 30 ký tự.')
      if (!maSoSinhVien) loi.push('Thiếu mã số sinh viên.')
      if (maSoSinhVien.length > 15) loi.push('Mã số sinh viên tối đa 15 ký tự.')
      if (!hoTen) loi.push('Thiếu họ tên sinh viên.')
      if (hoTen.length > 100) loi.push('Họ tên tối đa 100 ký tự.')
      if (lop.length > 15) loi.push('Lớp tối đa 15 ký tự.')
      if (khoa.length > 100) loi.push('Khoa tối đa 100 ký tự.')
      if (nganhHoc.length > 100) loi.push('Ngành học tối đa 100 ký tự.')
      if (heDaoTao.length > 15) loi.push('Hệ đào tạo tối đa 15 ký tự.')

      ketQua.push({
        sheet: sheet.name,
        dong: r,
        stt: docCot(row, 'stt'),
        maMonQldt,
        maSoSinhVien,
        hoTen,
        lop,
        khoa,
        nganhHoc,
        heDaoTao,
        loi,
      })
    }
  }

  if (!tenSheetDaDoc.length) {
    loiFile.push('Không tìm thấy sheet có đủ cột "Mã số sinh viên" và "Họ và tên sinh viên".')
  }
  if (!ketQua.length) {
    loiFile.push('File không có dòng dữ liệu nào (ngoài dòng tiêu đề).')
  }
  if (ketQua.length > SO_DONG_IMPORT_DANG_KY_TOI_DA) {
    loiFile.push(
      `Mỗi lần chỉ import tối đa ${SO_DONG_IMPORT_DANG_KY_TOI_DA} dòng; file hiện có ${ketQua.length} dòng.`,
    )
  }

  // Trùng MSSV ngay trong file: báo ở dòng sau để giáo vụ sửa trước khi gửi.
  const theoMssv = new Map<string, DongDangKyMonImport>()
  ketQua.forEach((dong) => {
    if (dong.loi.length) return
    const trung = theoMssv.get(dong.maSoSinhVien.toLowerCase())
    if (trung) {
      dong.loi.push(`Mã sinh viên trùng với dòng ${trung.dong} trong file.`)
      return
    }
    theoMssv.set(dong.maSoSinhVien.toLowerCase(), dong)
  })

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

/** Tải file Excel mẫu đăng ký học phần (sheet dữ liệu trống + sheet hướng dẫn). */
export async function taiFileMauDangKyMon() {
  const ExcelJS = await napExceljs()
  const workbook = new ExcelJS.Workbook()
  workbook.creator = 'Hệ thống OJT'
  workbook.created = new Date()

  const sheet = workbook.addWorksheet('Dang ky mon')
  sheet.columns = COT_IMPORT_DANG_KY_MON.map((cot) => ({ header: cot.header, key: cot.key, width: cot.width }))
  dinhDangTieuDe(sheet)
  sheet.views = [{ state: 'frozen', ySplit: 1 }]
  sheet.autoFilter = { from: { row: 1, column: 1 }, to: { row: 1, column: COT_IMPORT_DANG_KY_MON.length } }
  sheet.getColumn('maSoSinhVien').numFmt = '@'

  const huongDan = workbook.addWorksheet('Huong dan')
  huongDan.columns = [{ width: 10 }, { width: 30 }, { width: 14 }, { width: 80 }]
  huongDan.getCell('A1').value = 'HƯỚNG DẪN IMPORT DANH SÁCH ĐĂNG KÝ HỌC PHẦN'
  huongDan.getCell('A1').font = { bold: true, size: 15, color: { argb: 'FF1D4ED8' } }
  huongDan.mergeCells('A1:D1')

  const ghiChu = [
    'Mỗi dòng trong sheet "Dang ky mon" là một sinh viên đăng ký học phần đang chọn khi import. Không sửa tên cột.',
    'Cột có dấu (*) là bắt buộc: Mã môn (Mã QLDT), Mã số sinh viên, Họ và tên sinh viên.',
    'Mã môn (Mã QLDT) phải đúng với học phần đã chọn khi import (lấy trong Danh mục học phần QLDT kỳ này). Thiếu hoặc sai mã → dòng đó báo lỗi, không được import.',
    'Import riêng từng học phần: chọn "Học kỳ doanh nghiệp" và tải danh sách HKDN, sau đó chọn "Thực tập tốt nghiệp" và tải danh sách TTTN.',
    'Mỗi sinh viên chỉ đăng ký một học phần trong một đợt. Sinh viên đã đăng ký học phần khác phải được xoá đăng ký cũ trước khi import lại.',
    'Sinh viên đã có tài khoản được dùng lại; sinh viên chưa có tài khoản sẽ được tạo tự động với email = MSSV@sv.ute.udn.vn và mật khẩu mặc định của hệ thống.',
    'Các cột Lớp, Khoa, Ngành học, Hệ đào tạo chỉ dùng khi tạo tài khoản mới; sinh viên đã có hồ sơ thì giữ nguyên thông tin cũ.',
    `Tối đa ${SO_DONG_IMPORT_DANG_KY_TOI_DA} dòng mỗi lần import. Dòng lỗi được báo lại chi tiết, các dòng hợp lệ vẫn được ghi.`,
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

  COT_IMPORT_DANG_KY_MON.forEach((cot, index) => {
    const row = dongBatDau + index + 1
    huongDan.getCell(row, 1).value = index + 1
    huongDan.getCell(row, 2).value = cot.header
    huongDan.getCell(row, 3).value = cot.batBuoc ? 'Có' : ''
    huongDan.getCell(row, 4).value = cot.goiY ?? ''
  })

  const buffer = await workbook.xlsx.writeBuffer()
  taiBlob(
    new Blob([buffer], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' }),
    'mau-import-dang-ky-hoc-phan.xlsx',
  )
}

/** Xuất kết quả import ra Excel để giáo vụ lưu lại / gửi lại người phụ trách. */
export async function xuatKetQuaImportDangKyMon(
  tenFileNguon: string,
  tatCaDong: DongDangKyMonImport[],
  dongDaGui: DongDangKyMonImport[],
  ketQua: ImportDangKyMonKetQua,
) {
  const ExcelJS = await napExceljs()
  const workbook = new ExcelJS.Workbook()
  const sheet = workbook.addWorksheet('Ket qua import')

  sheet.columns = [
    { header: 'STT', key: 'stt', width: 8 },
    { header: 'Dòng Excel', key: 'dong', width: 12 },
    { header: 'Mã môn (QLDT)', key: 'maMonQldt', width: 18 },
    { header: 'Mã sinh viên', key: 'maSoSinhVien', width: 16 },
    { header: 'Họ tên', key: 'hoTen', width: 28 },
    { header: 'Lớp', key: 'lop', width: 14 },
    { header: 'Khoa', key: 'khoa', width: 24 },
    { header: 'Ngành học', key: 'nganhHoc', width: 26 },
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
      maMonQldt: dong.maMonQldt,
      maSoSinhVien: dong.maSoSinhVien,
      hoTen: dong.hoTen,
      lop: dong.lop,
      khoa: dong.khoa,
      nganhHoc: dong.nganhHoc,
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
    `ket-qua-import-dang-ky-hoc-phan-${tenFileNguon.replace(/\.(xlsx|xlsm)$/i, '')}.xlsx`,
  )
}
