/** Response envelope chuẩn của mọi API (AGENTS.md mục 8). */
export interface ApiResponse<T> {
  success: boolean
  data: T | null
  message: string | null
  errors: Record<string, string[]> | null
  traceId: string | null
}

/** Kết quả phân trang. */
export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

/** Tham số phân trang cơ bản. */
export interface PagingQuery {
  page?: number
  pageSize?: number
}

/** Kết quả import hàng loạt tài khoản (P1.7). */
export interface ImportKetQua {
  maLanImport: string
  tongSoDong: number
  thanhCong: number
  thatBai: number
  boQua: number
  loi: string[]
  daBoQua: string[]
}

/** Lỗi API đã chuẩn hoá để hiển thị cho người dùng. */
export class ApiError extends Error {
  status: number
  errors: Record<string, string[]> | null

  constructor(status: number, message: string, errors: Record<string, string[]> | null = null) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.errors = errors
  }
}
