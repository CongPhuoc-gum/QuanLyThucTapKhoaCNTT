import { boDau } from './excelImport'

/**
 * Import mẫu chấm điểm (rubric) từ Excel khi tạo đợt.
 *
 * File mẫu (sinh từ đề cương chi tiết học phần, xem thư mục chamdiem/) có sheet "TieuChi" với cột:
 * Loai (DN/GV) | TenBo | TenTieuChi | MoTa (gắn CLO) | DiemToiDa (tổng mỗi bộ = 10) | ThuTu.
 * Hệ thống quy đổi DiemToiDa x10 thành trọng số % (tổng bộ = 100) để tạo bộ rubric cho đợt;
 * DN/GV sau đó chấm từng tiêu chí ngay trên hệ thống thay vì mở file Excel chấm điểm.
 */

export interface TieuChiMauRubric {
  tenTieuChi: string
  moTa: string | null
  /** Trọng số % suy từ điểm tối đa (điểm x 10), tổng bộ = 100. */
  trongSo: number
  thuTu: number
}

export interface BoRubricMauImport {
  loai: 'DN' | 'GV'
  tenBo: string
  tieuChis: TieuChiMauRubric[]
  /** Tổng điểm tối đa của bộ (đúng 10 khi hợp lệ). */
  tongDiem: number
}

export interface KetQuaDocMauRubric {
  tenFile: string
  cacBo: BoRubricMauImport[]
  loi: string[]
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

const BIET_DANH: Record<string, string[]> = {
  loai: ['loai', 'loaicham', 'nguoicham', 'nguoidanhgia'],
  tenBo: ['tenbo', 'tenborubric', 'bo'],
  tenTieuChi: ['tentieuchi', 'tieuchi', 'ten'],
  moTa: ['mota', 'ghichu', 'clo', 'noidung'],
  diemToiDa: ['diemtoida', 'diem', 'diemtoida10'],
  thuTu: ['thutu', 'stt'],
}

function chuanLoai(raw: string): 'DN' | 'GV' | null {
  const v = chuanHoa(raw).toUpperCase()
  if (v.startsWith('DN') || v.includes('DOANH')) return 'DN'
  if (v.startsWith('GV') || v.includes('GIANG')) return 'GV'
  return null
}

function docSo(raw: string): number {
  const hopLe = raw.trim().replace(/\s/g, '').replace(',', '.')
  const so = Number.parseFloat(hopLe)
  return Number.isFinite(so) ? so : Number.NaN
}

/** Đọc file mẫu chấm điểm .xlsx → các bộ rubric (DN/GV) sẵn sàng tạo cho đợt mới. */
export async function docFileMauRubric(file: File): Promise<KetQuaDocMauRubric> {
  const loi: string[] = []
  const ExcelJS = await napExceljs()
  const workbook = new ExcelJS.Workbook()
  await workbook.xlsx.load(await file.arrayBuffer())

  if (!workbook.worksheets.length) {
    return { tenFile: file.name, cacBo: [], loi: ['File Excel không có sheet dữ liệu nào.'] }
  }

  // Ưu tiên sheet "TieuChi"; không có thì tìm sheet đầu tiên có đủ cột Loai + TenTieuChi.
  let sheet = workbook.worksheets.find((ws) => chuanHoa(ws.name) === 'tieuchi') ?? null
  const timCot = (ws: (typeof workbook.worksheets)[number]) => {
    const headerRow = ws.getRow(1)
    const cot: Record<string, number> = {}
    headerRow.eachCell((cell, colNumber) => {
      const khoa = chuanHoa(giaTriChu(cell.value))
      for (const [field, aliases] of Object.entries(BIET_DANH)) {
        if (aliases.includes(khoa) && cot[field] === undefined) cot[field] = colNumber
      }
    })
    return cot
  }
  if (!sheet) {
    for (const ws of workbook.worksheets) {
      const cot = timCot(ws)
      if (cot.loai !== undefined && cot.tenTieuChi !== undefined) {
        sheet = ws
        break
      }
    }
  }
  if (!sheet) {
    return { tenFile: file.name, cacBo: [], loi: ['Không tìm thấy sheet "TieuChi" (cần các cột Loai, TenTieuChi, DiemToiDa).'] }
  }

  const cot = timCot(sheet)
  if (cot.tenTieuChi === undefined || cot.diemToiDa === undefined) {
    return { tenFile: file.name, cacBo: [], loi: ['Sheet "TieuChi" thiếu cột TenTieuChi hoặc DiemToiDa.'] }
  }

  interface DongTam {
    loai: 'DN' | 'GV'
    tenBo: string
    tenTieuChi: string
    moTa: string | null
    diemToiDa: number
    thuTu: number
  }
  const cacDong: DongTam[] = []
  let loaiTruoc: 'DN' | 'GV' | null = null
  let tenBoTruoc = ''

  sheet.eachRow({ includeEmpty: false }, (row, rowNumber) => {
    if (rowNumber === 1) return
    const doc = (field: string) => (cot[field] !== undefined ? giaTriChu(row.getCell(cot[field]).value) : '')

    const tenTieuChi = doc('tenTieuChi')
    const rawLoai = doc('loai')
    const rawTenBo = doc('tenBo')
    const rawDiem = doc('diemToiDa')
    if (!tenTieuChi && !rawLoai && !rawDiem) return // dòng trống

    const loai = rawLoai ? chuanLoai(rawLoai) : loaiTruoc
    const tenBo = (rawTenBo || tenBoTruoc).trim()
    if (!loai) {
      loi.push(`Dòng ${rowNumber}: cột Loai phải là DN hoặc GV.`)
      return
    }
    if (!tenTieuChi) {
      loi.push(`Dòng ${rowNumber}: thiếu tên tiêu chí.`)
      return
    }
    const diemToiDa = docSo(rawDiem)
    if (!Number.isFinite(diemToiDa) || diemToiDa <= 0) {
      loi.push(`Dòng ${rowNumber} ("${tenTieuChi}"): Điểm tối đa phải là số dương.`)
      return
    }

    loaiTruoc = loai
    tenBoTruoc = tenBo
    const thuTuDoc = doc('thuTu') ? docSo(doc('thuTu')) : Number.NaN
    cacDong.push({
      loai,
      tenBo: tenBo || (loai === 'DN' ? 'Rubric DN' : 'Rubric GV'),
      tenTieuChi: tenTieuChi.slice(0, 150),
      moTa: doc('moTa').slice(0, 500) || null,
      diemToiDa,
      thuTu: Number.isFinite(thuTuDoc) && thuTuDoc >= 1 ? Math.round(thuTuDoc) : 0,
    })
  })

  if (!cacDong.length && !loi.length) {
    loi.push('File mẫu không có dòng tiêu chí nào.')
  }

  // Gom theo bộ (Loai + TenBo), kiểm tra tổng điểm và quy đổi trọng số %.
  const theoBo = new Map<string, DongTam[]>()
  for (const d of cacDong) {
    const key = `${d.loai}|${d.tenBo}`
    const ds = theoBo.get(key) ?? []
    ds.push(d)
    theoBo.set(key, ds)
  }

  const cacBo: BoRubricMauImport[] = []
  for (const [key, ds] of theoBo) {
    const [loai, tenBo] = [key.split('|')[0] as 'DN' | 'GV', key.slice(key.indexOf('|') + 1)]
    const tongDiem = Math.round(ds.reduce((s, d) => s + d.diemToiDa, 0) * 100) / 100
    if (Math.abs(tongDiem - 10) > 0.05) {
      loi.push(`Bộ "${tenBo}" (${loai}) tổng ${tongDiem} điểm — mỗi bộ phải đúng 10 điểm.`)
      continue
    }
    const tenTrung = ds.map((d) => d.tenTieuChi.trim().toLowerCase()).filter((t, i, a) => a.indexOf(t) !== i)
    if (tenTrung.length) {
      loi.push(`Bộ "${tenBo}" (${loai}) có tiêu chí trùng tên: ${[...new Set(tenTrung)].join(', ')}.`)
      continue
    }

    const tieuChis: TieuChiMauRubric[] = ds.map((d, i) => ({
      tenTieuChi: d.tenTieuChi,
      moTa: d.moTa,
      trongSo: Math.round(d.diemToiDa * 10),
      thuTu: d.thuTu > 0 ? d.thuTu : i + 1,
    }))
    // Hiệu chỉnh làm tròn để tổng đúng 100 (cộng/trừ vào tiêu chí điểm cao nhất).
    const lech = 100 - tieuChis.reduce((s, t) => s + t.trongSo, 0)
    if (lech !== 0 && tieuChis.length) {
      const lonNhat = tieuChis.reduce((a, b) => (b.trongSo > a.trongSo ? b : a))
      if (lonNhat.trongSo + lech < 1) {
        loi.push(`Bộ "${tenBo}" (${loai}) có tiêu chí điểm quá nhỏ để quy đổi trọng số.`)
        continue
      }
      lonNhat.trongSo += lech
    }
    cacBo.push({ loai, tenBo, tieuChis, tongDiem })
  }

  return { tenFile: file.name, cacBo, loi }
}

/** Tải file mẫu trống đúng định dạng để TBM điền tiêu chí mới. */
export async function taiFileMauRubricTrang() {
  const ExcelJS = await napExceljs()
  const workbook = new ExcelJS.Workbook()
  const ws = workbook.addWorksheet('TieuChi')
  ws.columns = [
    { header: 'Loai', key: 'loai', width: 10 },
    { header: 'TenBo', key: 'tenBo', width: 42 },
    { header: 'TenTieuChi', key: 'tenTieuChi', width: 44 },
    { header: 'MoTa', key: 'moTa', width: 74 },
    { header: 'DiemToiDa', key: 'diemToiDa', width: 12 },
    { header: 'ThuTu', key: 'thuTu', width: 8 },
  ]
  const head = ws.getRow(1)
  head.font = { bold: true, color: { argb: 'FFFFFFFF' } }
  head.fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FF0F5AA8' } }
  ws.views = [{ state: 'frozen', ySplit: 1 }]
  ws.addRow({
    loai: 'DN',
    tenBo: 'Rubric DN — Tên học phần (mã QLDT)',
    tenTieuChi: 'Tên tiêu chí doanh nghiệp chấm',
    moTa: 'Mô tả tiêu chí, gắn CLO tương ứng',
    diemToiDa: 6,
    thuTu: 1,
  })
  ws.addRow({
    loai: 'DN',
    tenBo: 'Rubric DN — Tên học phần (mã QLDT)',
    tenTieuChi: 'Tiêu chí DN thứ hai',
    moTa: 'Tổng điểm tối đa của mỗi bộ phải đúng 10',
    diemToiDa: 4,
    thuTu: 2,
  })
  ws.addRow({
    loai: 'GV',
    tenBo: 'Rubric GV — Tên học phần (mã QLDT)',
    tenTieuChi: 'Tên tiêu chí giảng viên chấm',
    moTa: 'Mô tả tiêu chí, gắn CLO tương ứng',
    diemToiDa: 10,
    thuTu: 1,
  })

  const buffer = await workbook.xlsx.writeBuffer()
  const blob = new Blob([buffer], {
    type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
  })
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = 'mau_cham_diem_trong.xlsx'
  a.click()
  URL.revokeObjectURL(url)
}
