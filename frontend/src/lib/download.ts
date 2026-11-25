import { http } from './http'

/** Lưu blob thành file trên máy người dùng. */
export function taiBlob(blob: Blob, tenFile: string) {
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = tenFile
  link.click()
  URL.revokeObjectURL(url)
}

/** Tải file từ API (kèm token) rồi lưu về máy. */
export async function taiFileApi(
  url: string,
  params?: Record<string, unknown>,
  tenFileMacDinh = 'tai-ve',
) {
  const { blob, fileName } = await http.download(url, params, tenFileMacDinh)
  taiBlob(blob, fileName)
}
