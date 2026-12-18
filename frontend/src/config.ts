/**
 * Cấu hình chung của frontend.
 * Không hard-code URL rải rác trong component — chỉ đọc từ đây.
 */

/** Tiền tố API (dev: Vite proxy → http://localhost:5080; production: nginx proxy). */
export const API_BASE_URL = '/api/v1'

/** Khoá lưu token trong localStorage. */
export const STORAGE_KEYS = {
  accessToken: 'ojt.accessToken',
  refreshToken: 'ojt.refreshToken',
  currentUser: 'ojt.currentUser',
} as const

/** Số dòng mặc định của bảng phân trang (chuẩn U1). */
export const DEFAULT_PAGE_SIZE = 20

/** Các lựa chọn số dòng mỗi trang. */
export const PAGE_SIZE_OPTIONS = ['10', '20', '50', '100']

export const APP_NAME = 'Quản lý thực tập tốt nghiệp'
export const APP_SHORT_NAME = 'OJT'
