import axios, { type AxiosRequestConfig } from 'axios'
import { API_BASE_URL } from '../config'
import { ApiError, type ApiResponse } from '../types/api'
import type { LoginResponse } from '../types/models'
import { session } from './storage'

/** Sự kiện phát ra khi phiên đăng nhập hết hạn (AuthContext lắng nghe). */
export const UNAUTHORIZED_EVENT = 'ojt:unauthorized'

// Không đặt Content-Type mặc định: axios tự dùng application/json cho object
// và để trình duyệt tự sinh multipart/boundary khi gửi FormData (upload file CV).
const client = axios.create({
  baseURL: API_BASE_URL,
  timeout: 30_000,
})

interface RetryableConfig extends AxiosRequestConfig {
  _retry?: boolean
}

let refreshing: Promise<string> | null = null

async function refreshAccessToken(): Promise<string> {
  const refreshToken = session.getRefreshToken()
  if (!refreshToken) {
    throw new ApiError(401, 'Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.')
  }

  // Dùng axios gốc để không đi qua interceptor (tránh vòng lặp 401)
  const response = await axios.post<ApiResponse<LoginResponse>>(
    `${API_BASE_URL}/auth/refresh`,
    { refreshToken },
    { headers: { 'Content-Type': 'application/json' } },
  )

  const data = response.data?.data
  if (!data) {
    throw new ApiError(401, 'Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.')
  }

  session.save(data)
  return data.accessToken
}

client.interceptors.request.use((config) => {
  const token = session.getAccessToken()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

client.interceptors.response.use(
  (response) => response,
  async (error) => {
    const status = error.response?.status ?? 0
    const config = error.config as RetryableConfig | undefined
    const isAuthUrl = typeof config?.url === 'string' && config.url.includes('/auth/')

    if (status === 401 && config && !config._retry && !isAuthUrl) {
      config._retry = true
      try {
        refreshing ??= refreshAccessToken().finally(() => {
          refreshing = null
        })
        const token = await refreshing
        config.headers = { ...config.headers, Authorization: `Bearer ${token}` }
        return client(config)
      } catch {
        session.clear()
        window.dispatchEvent(new Event(UNAUTHORIZED_EVENT))
      }
    }

    throw toApiError(error)
  },
)

/** Chuyển lỗi axios thành ApiError có message tiếng Việt để hiển thị. */
export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error

  if (axios.isAxiosError(error)) {
    const status = error.response?.status ?? 0
    const payload = error.response?.data as ApiResponse<unknown> | undefined

    if (payload?.errors) {
      const first = Object.values(payload.errors).flat().find(Boolean)
      if (first) return new ApiError(status, first, payload.errors)
    }
    if (payload?.message) return new ApiError(status, payload.message, payload.errors ?? null)

    if (status === 401) return new ApiError(401, 'Bạn cần đăng nhập để tiếp tục.')
    if (status === 403) return new ApiError(403, 'Bạn không có quyền thực hiện thao tác này.')
    if (status === 404) return new ApiError(404, 'Không tìm thấy dữ liệu.')
    if (status === 423) return new ApiError(423, 'Tài khoản đang bị khóa tạm thời.')
    if (error.code === 'ECONNABORTED') return new ApiError(0, 'Máy chủ phản hồi quá lâu, vui lòng thử lại.')
    if (!error.response) return new ApiError(0, 'Không kết nối được máy chủ. Kiểm tra API đã chạy chưa.')
    return new ApiError(status, error.message)
  }

  if (error instanceof Error) return new ApiError(0, error.message)
  return new ApiError(0, 'Đã xảy ra lỗi không xác định.')
}

function unwrap<T>(payload: ApiResponse<T>): T {
  if (!payload.success) {
    throw new ApiError(0, payload.message ?? 'Yêu cầu không thành công.', payload.errors ?? null)
  }
  return payload.data as T
}

type Params = Record<string, unknown> | undefined

/** Các hàm gọi API trả thẳng `data` đã bóc khỏi envelope. */
export const http = {
  async get<T>(url: string, params?: Params): Promise<T> {
    const response = await client.get<ApiResponse<T>>(url, { params })
    return unwrap(response.data)
  },
  async post<T>(url: string, body?: unknown, config?: AxiosRequestConfig): Promise<T> {
    const response = await client.post<ApiResponse<T>>(url, body, config)
    return unwrap(response.data)
  },
  async put<T>(url: string, body?: unknown): Promise<T> {
    const response = await client.put<ApiResponse<T>>(url, body)
    return unwrap(response.data)
  },
  async patch<T>(url: string, body?: unknown): Promise<T> {
    const response = await client.patch<ApiResponse<T>>(url, body)
    return unwrap(response.data)
  },
  async del<T>(url: string, params?: Params): Promise<T> {
    const response = await client.delete<ApiResponse<T>>(url, { params })
    return unwrap(response.data)
  },
  /** Tải file (CSV, PDF) kèm token. */
  async download(
    url: string,
    params?: Params,
    tenFileMacDinh = 'export.csv',
  ): Promise<{ blob: Blob; fileName: string }> {
    const response = await client.get(url, { params, responseType: 'blob' })
    const disposition = String(response.headers['content-disposition'] ?? '')
    const match = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)
    const fileName = match ? decodeURIComponent(match[1]) : tenFileMacDinh
    return { blob: response.data as Blob, fileName }
  },
}
