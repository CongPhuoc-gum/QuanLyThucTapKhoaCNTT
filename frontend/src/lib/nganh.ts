import { useAsync } from './hooks'
import { http } from './http'
import type { Nganh } from '../types/models'

/** Danh mục ngành đào tạo của trường (GET /nganh) — dùng chung cho form đăng bài, bảng tin, hồ sơ SV. */
export function useNganhs(enabled = true) {
  return useAsync(async () => {
    if (!enabled) return [] as Nganh[]
    return http.get<Nganh[]>('/nganh')
  }, [enabled])
}

/** Options cho Ant Design Select từ danh mục ngành. */
export function nganhOptions(nganhs: Nganh[] | null | undefined) {
  return (nganhs ?? []).map((n) => ({
    value: n.maNganh,
    label: n.tenKhoa ? `${n.tenNganh} — ${n.tenKhoa}` : n.tenNganh,
  }))
}
