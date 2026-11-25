import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { http, UNAUTHORIZED_EVENT } from '../lib/http'
import { session } from '../lib/storage'
import type { LoginResponse, ThongTinNguoiDung } from '../types/models'

interface AuthContextValue {
  user: LoginResponse | null
  loading: boolean
  isAuthenticated: boolean
  login: (email: string, matKhau: string) => Promise<LoginResponse>
  logout: () => Promise<void>
  refreshProfile: () => Promise<void>
  hasRole: (...roles: string[]) => boolean
  /** Bắt buộc đổi mật khẩu lần đầu (chặn toàn bộ trang khác). */
  mustChangePassword: boolean
}

const AuthContext = createContext<AuthContextValue | null>(null)

function mergeProfile(current: LoginResponse, profile: ThongTinNguoiDung): LoginResponse {
  return {
    ...current,
    maNguoiDung: profile.maNguoiDung,
    email: profile.email,
    hoTen: profile.hoTen,
    vaiTro: profile.vaiTro,
    vaiTroPhu: profile.vaiTroPhu,
    maSinhVien: profile.maSinhVien,
    maGiangVien: profile.maGiangVien,
    maDoanhNghiep: profile.maDoanhNghiep,
    maNhanVien: profile.maNhanVien,
    vaiTroNoiBo: profile.vaiTroNoiBo,
    phaiDoiMatKhau: profile.phaiDoiMatKhau,
    hanDoiMatKhau: profile.hanDoiMatKhau,
    soNgayConLaiDoiMatKhau: profile.soNgayConLaiDoiMatKhau,
    quaHanDoiMatKhau: profile.quaHanDoiMatKhau,
    sapHetHanDoiMatKhau: profile.sapHetHanDoiMatKhau,
    canhBao: profile.canhBao,
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<LoginResponse | null>(() => session.getUser())
  const [loading, setLoading] = useState(() => Boolean(session.getAccessToken()))

  const login = useCallback(async (email: string, matKhau: string) => {
    const data = await http.post<LoginResponse>('/auth/login', { email, matKhau })
    session.save(data)
    setUser(data)
    return data
  }, [])

  const logout = useCallback(async () => {
    try {
      if (session.getAccessToken()) await http.post('/auth/dang-xuat')
    } catch {
      // Đăng xuất phía client vẫn phải thành công dù API lỗi
    } finally {
      session.clear()
      setUser(null)
    }
  }, [])

  const refreshProfile = useCallback(async () => {
    if (!session.getAccessToken()) return
    const profile = await http.get<ThongTinNguoiDung>('/auth/me')
    const current = session.getUser()
    if (!current) return
    const merged = mergeProfile(current, profile)
    session.setUser(merged)
    setUser(merged)
  }, [])

  // Xác thực lại token khi mở ứng dụng
  useEffect(() => {
    let active = true
    if (!session.getAccessToken()) {
      // Không có token → kết thúc trạng thái đang tải ngay khi mount
      // oxlint-disable-next-line react/set-state-in-effect
      setLoading(false)
      return
    }
    refreshProfile()
      .catch(() => {
        session.clear()
        if (active) setUser(null)
      })
      .finally(() => {
        if (active) setLoading(false)
      })
    return () => {
      active = false
    }
  }, [refreshProfile])

  // Phiên hết hạn ở bất kỳ request nào → đăng xuất
  useEffect(() => {
    const handler = () => {
      session.clear()
      setUser(null)
    }
    window.addEventListener(UNAUTHORIZED_EVENT, handler)
    return () => window.removeEventListener(UNAUTHORIZED_EVENT, handler)
  }, [])

  const hasRole = useCallback(
    (...roles: string[]) => {
      if (!user) return false
      if (roles.length === 0) return true

      // Vai trò chính + vai trò phụ (kiêm nhiệm). Vai trò phụ chỉ mở thêm
      // quyền đọc của lãnh đạo; quyền ghi vẫn do backend kiểm tra theo vai trò chính.
      const cacVaiTro = [user.vaiTro, ...(user.vaiTroPhu ?? '').split(',')]
        .map((vaiTro) => vaiTro.trim())
        .filter(Boolean)

      return roles.some((role) => cacVaiTro.includes(role))
    },
    [user],
  )

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      loading,
      isAuthenticated: Boolean(user),
      login,
      logout,
      refreshProfile,
      hasRole,
      mustChangePassword: Boolean(user?.phaiDoiMatKhau),
    }),
    [user, loading, login, logout, refreshProfile, hasRole],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// Hook dùng chung cho mọi trang — tách khỏi component để Fast Refresh không cảnh báo
// oxlint-disable-next-line react/only-export-components
export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth phải dùng bên trong AuthProvider')
  return context
}
