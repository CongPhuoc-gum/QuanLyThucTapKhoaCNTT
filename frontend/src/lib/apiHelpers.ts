import { http } from './http'
import type { PagedResult } from '../types/api'

/** Đếm nhanh số bản ghi của một danh sách (dùng cho thẻ thống kê ở trang chủ). */
export async function countOf(url: string, params: Record<string, unknown> = {}): Promise<number> {
  const result = await http.get<PagedResult<unknown>>(url, { ...params, page: 1, pageSize: 1 })
  return result.totalItems
}
