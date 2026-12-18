import { boDau } from './excelImport'

/**
 * Đọc file Excel danh mục lớp học phần xuất từ QLDT để import vào hệ thống:
 * cập nhật ngày hiệu lực theo mã QLDT (cột "Ngày hiệu lực" của QLDT).
 * File QLDT tải về/preview thường có header: STT | Mã HP | Tên LHP | Tên Học Phần |
 * Số TC | Giảng Viên | Thứ | Từ Tiết | Đến Tiết | Phòng | SLDK | Đã ĐK | Cấp | Ngày hiệu lực | Ghi chú.
 */

export interface DongQldtDoc {
  /** Số dòng thật trong Excel (để báo lỗi đúng vị trí). */
  dong: number
  maQldt: string
  tenHocPhan: string
  soTinChi: number | null
  /** Ngày hiệu lực dạng yyyy-MM-dd (đã chuẩn hóa từ ngày Excel hoặc chuỗi dd/MM/yyyy). */
  ngayHieuLuc: string | null
  loi: string[]
}

export interface KetQuaDocQldt {
  dong: DongQldtDoc[]
  loiFile: string[]
}

type ExcelJsApi = typeof import('exceljs')

async function napExceljs(): Promise<ExcelJsApi> {
  const mod = (await import('exceljs')) as unknown as ExcelJsApi & { default?: ExcelJsApi }
  return mod.Workbook ? mod : (mod.default ?? mod)
}

function chuanHoaHeader(value: unknown): string {
  const s = giaTriChu(value)
  return boDau(s).toLowerCase().replace(/[^a-z0-9]/g, '')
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

/** Chuẩn hóa ô ngày thành yyyy-MM-dd: chấp nhận Date, số serial Excel, chuỗi dd/MM/yyyy hoặc yyyy-MM-dd. */
function chuanHoaNgay(giaTri: unknown): string | null {
  if (giaTri instanceof Date && !Number.isNaN(giaTri.getTime())) {
    return giaTri.toISOString().slice(0, 10)
  }
  if (typeof giaTri === 'number' && giaTri > 20000 && giaTri < 80000) {
    const d = new Date(Date.UTC(1899, 11, 30) + Math.floor(giaTri) * 86400000)
    return d.toISOString().slice(0, 10)
  }
  const s = giaTriChu(giaTri)
  if (!s) return null
  const ddmm = /^(\d{1,2})[/-](\d{1,2})[/-](\d{4})$/.exec(s)
  if (ddmm) {
    const [, d, m, y] = ddmm
    return `${y}-${m.padStart(2, '0')}-${d.padStart(2, '0')}`
  }
  if (/^\d{4}-\d{2}-\d{2}$/.test(s)) return s
  const parsed = new Date(s)
  return Number.isNaN(parsed.getTime()) ? null : parsed.toISOString().slice(0, 10)
}

/** Đọc file Excel danh mục QLDT (mọi sheet có cột Mã HP + Ngày hiệu lực/tên học phần). */
export async function docFileDanhMucQldt(file: File): Promise<KetQuaDocQldt> {
  const ExcelJs = await napExceljs()
  const workbook = new ExcelJs.Workbook()
  await workbook.xlsx.load(await file.arrayBuffer())

  const dong: DongQldtDoc[] = []
  const loiFile: string[] = []
  let timThayCot = false

  workbook.worksheets.forEach((sheet) => {
    const tenSheet = sheet.name
    const soDong = sheet.rowCount
    let hangTieuDe = -1
    const cotTheoKey: Record<string, number> = {}

    for (let r = 1; r <= Math.min(5, soDong); r++) {
      const row = sheet.getRow(r)
      const keys: Record<string, number> = {}
      row.eachCell({ includeEmpty: false }, (cell, colNumber) => {
        const khoa = chuanHoaHeader(cell.value)
        if (khoa === 'mahp' || khoa === 'maqldt' || khoa === 'mahocphan') keys.maQldt = colNumber
        else if (khoa === 'tenhocphan') keys.tenHocPhan = colNumber
        else if (khoa === 'sotc' || khoa === 'sotinchi') keys.soTinChi = colNumber
        else if (khoa === 'ngayhieuluc') keys.ngayHieuLuc = colNumber
      })
      if (keys.maQldt) {
        hangTieuDe = r
        Object.assign(cotTheoKey, keys)
        break
      }
    }

    if (hangTieuDe < 0) return
    timThayCot = true

    for (let r = hangTieuDe + 1; r <= soDong; r++) {
      const row = sheet.getRow(r)
      const maQldt = cotTheoKey.maQldt ? giaTriChu(row.getCell(cotTheoKey.maQldt).value) : ''
      const tenHocPhan = cotTheoKey.tenHocPhan ? giaTriChu(row.getCell(cotTheoKey.tenHocPhan).value) : ''
      if (!maQldt && !tenHocPhan) continue

      const loi: string[] = []
      if (!maQldt) loi.push('thiếu mã HP (QLDT)')

      let soTinChi: number | null = null
      if (cotTheoKey.soTinChi) {
        const raw = row.getCell(cotTheoKey.soTinChi).value
        const n = typeof raw === 'number' ? raw : Number.parseFloat(giaTriChu(raw).replace(',', '.'))
        if (!Number.isNaN(n)) soTinChi = Math.round(n)
      }

      const ngayRaw = cotTheoKey.ngayHieuLuc ? row.getCell(cotTheoKey.ngayHieuLuc).value : null
      const ngayHieuLuc = chuanHoaNgay(ngayRaw)
      if (ngayRaw != null && String(giaTriChu(ngayRaw)).trim() && !ngayHieuLuc) {
        loi.push('ngày hiệu lực không đọc được')
      }

      dong.push({ dong: r, maQldt, tenHocPhan, soTinChi, ngayHieuLuc, loi })
    }
    void tenSheet
  })

  if (!timThayCot) loiFile.push('Không tìm thấy cột "Mã HP" trong file — hãy tải file từ trang Danh mục lớp học phần của QLDT.')
  return { dong, loiFile }
}

/** Mẫu Excel tối thiểu để giáo vụ điền tay khi không xuất được từ QLDT (mã QLDT + ngày hiệu lực). */
export const COT_MAU_QLDT = ['Mã HP', 'Tên Học Phần', 'Số TC', 'Ngày hiệu lực (dd/MM/yyyy)']
