import { useAsync } from './hooks'
import { http } from './http'
import type { PagedResult } from '../types/api'
import type { BaiTuyenDung, NguoiDung } from '../types/models'

/** Danh sách người dùng theo vai trò (dùng cho ô chọn sinh viên / giảng viên / mentor / giáo vụ). */
export function useNguoiDungTheoVaiTro(vaiTro: string, enabled = true) {
  return useAsync(async () => {
    if (!enabled) return [] as NguoiDung[]
    const result = await http.get<PagedResult<NguoiDung>>('/nguoi-dung', { page: 1, pageSize: 500, vaiTro })
    return result.items
  }, [vaiTro, enabled])
}

/** Toàn bộ người dùng (dùng cho bộ lọc người thực hiện trong nhật ký hệ thống). */
export function useTatCaNguoiDung(enabled = true) {
  return useAsync(async () => {
    if (!enabled) return [] as NguoiDung[]
    const result = await http.get<PagedResult<NguoiDung>>('/nguoi-dung', { page: 1, pageSize: 500 })
    return result.items
  }, [enabled])
}

/**
 * Danh sách doanh nghiệp suy ra từ bài tuyển dụng (backend chưa có API riêng cho doanh nghiệp).
 * Dùng cho ô chọn doanh nghiệp khi tạo phiên thực tập.
 */
export async function taiDoanhNghiepOptions(): Promise<{ maDoanhNghiep: string; tenDoanhNghiep: string }[]> {
  const result = await http.get<PagedResult<BaiTuyenDung>>('/bai-tuyen-dung', { page: 1, pageSize: 300 })
  const map = new Map<string, string>()
  result.items.forEach((item) => {
    if (item.maDoanhNghiep && !map.has(item.maDoanhNghiep)) {
      map.set(item.maDoanhNghiep, item.tenDoanhNghiep ?? item.maDoanhNghiep)
    }
  })
  return Array.from(map, ([maDoanhNghiep, tenDoanhNghiep]) => ({ maDoanhNghiep, tenDoanhNghiep }))
}

export function useDoanhNghiepOptions(enabled = true) {
  return useAsync(async () => {
    if (!enabled) return [] as { maDoanhNghiep: string; tenDoanhNghiep: string }[]
    return taiDoanhNghiepOptions()
  }, [enabled])
}
