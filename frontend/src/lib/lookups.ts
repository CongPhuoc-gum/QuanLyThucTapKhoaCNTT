import { useAsync } from './hooks'
import { http } from './http'
import type { PagedResult } from '../types/api'
import type { HocPhan, NguoiDung } from '../types/models'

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
 * Danh sách doanh nghiệp cho các ô chọn (tạo phiên thực tập, import Excel).
 * Backend trả toàn bộ doanh nghiệp đang hoạt động, gồm cả doanh nghiệp tạo tự động.
 */
export interface DoanhNghiepLookup {
  maDoanhNghiep: string
  tenDoanhNghiep: string
  maSoThue?: string | null
  diaChiTruSo?: string | null
}

export async function taiDoanhNghiepOptions(): Promise<DoanhNghiepLookup[]> {
  return http.get<DoanhNghiepLookup[]>('/doanh-nghiep')
}

export function useDoanhNghiepOptions(enabled = true) {
  return useAsync(async () => {
    if (!enabled) return [] as DoanhNghiepLookup[]
    return taiDoanhNghiepOptions()
  }, [enabled])
}

/** Danh sách học phần (Học kỳ doanh nghiệp / Thực tập tốt nghiệp) cho ô chọn khi import. */
export function useHocPhanOptions(enabled = true) {
  return useAsync(async () => {
    if (!enabled) return [] as HocPhan[]
    return http.get<HocPhan[]>('/hoc-phan')
  }, [enabled])
}
