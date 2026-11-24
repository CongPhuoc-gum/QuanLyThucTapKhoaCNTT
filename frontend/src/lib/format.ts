import dayjs, { type Dayjs } from 'dayjs'

const DMY = 'DD/MM/YYYY'
const DMY_HM = 'DD/MM/YYYY HH:mm'

export function toDayjs(value?: string | null): Dayjs | null {
  if (!value) return null
  const parsed = dayjs(value)
  return parsed.isValid() ? parsed : null
}

/** Ngày nghiệp vụ (yyyy-mm-dd) → dd/mm/yyyy. */
export function formatDate(value?: string | null): string {
  const d = toDayjs(value)
  return d ? d.format(DMY) : '—'
}

/** Ngày giờ đầy đủ → dd/mm/yyyy HH:mm. */
export function formatDateTime(value?: string | null): string {
  const d = toDayjs(value)
  return d ? d.format(DMY_HM) : '—'
}

/** Khoảng thời gian tương đối kiểu bảng tin: "5 phút trước", "2 ngày trước". */
export function formatTimeAgo(value?: string | null): string {
  const d = toDayjs(value)
  if (!d) return '—'
  const minutes = dayjs().diff(d, 'minute')
  if (minutes < 1) return 'Vừa xong'
  if (minutes < 60) return `${minutes} phút trước`
  const hours = dayjs().diff(d, 'hour')
  if (hours < 24) return `${hours} giờ trước`
  const days = dayjs().diff(d, 'day')
  if (days < 7) return `${days} ngày trước`
  if (days < 30) return `${Math.floor(days / 7)} tuần trước`
  return d.format(DMY)
}

/** Chuỗi ngày cho API (DateOnly): yyyy-mm-dd. */
export function toDateOnly(value?: Dayjs | null): string | null {
  return value ? value.format('YYYY-MM-DD') : null
}

/** Chuỗi ngày giờ cho API: ISO 8601. */
export function toIso(value?: Dayjs | null): string | null {
  return value ? value.toISOString() : null
}

export function formatNumber(value?: number | null, digits = 2): string {
  if (value === null || value === undefined || Number.isNaN(value)) return '—'
  return value.toLocaleString('vi-VN', { minimumFractionDigits: digits, maximumFractionDigits: digits })
}

export function formatScore(value?: number | null): string {
  if (value === null || value === undefined) return '—'
  return value.toLocaleString('vi-VN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}

export function isPast(value?: string | null): boolean {
  const d = toDayjs(value)
  return d ? d.isBefore(dayjs()) : false
}

/** Số ngày còn lại tới hạn (âm = đã quá hạn). */
export function daysUntil(value?: string | null): number | null {
  const d = toDayjs(value)
  return d ? d.startOf('day').diff(dayjs().startOf('day'), 'day') : null
}

export function formatBytes(size: number): string {
  if (size < 1024) return `${size} B`
  if (size < 1024 * 1024) return `${(size / 1024).toFixed(1)} KB`
  return `${(size / (1024 * 1024)).toFixed(2)} MB`
}
