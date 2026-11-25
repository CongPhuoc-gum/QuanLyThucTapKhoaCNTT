import { Spin } from 'antd'
import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useAuth } from './AuthContext'

const CHANGE_PASSWORD_PATH = '/doi-mat-khau'

function FullPageSpin() {
  return (
    <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center' }}>
      <Spin size="large" tip="Đang kiểm tra phiên đăng nhập…">
        <div style={{ padding: 32 }} />
      </Spin>
    </div>
  )
}

/** Chặn truy cập khi chưa đăng nhập; ép đổi mật khẩu ở lần đăng nhập đầu. */
export function RequireAuth({ children }: { children: ReactNode }) {
  const { user, loading, mustChangePassword } = useAuth()
  const location = useLocation()

  if (loading) return <FullPageSpin />
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname }} />

  if (mustChangePassword && location.pathname !== CHANGE_PASSWORD_PATH) {
    return <Navigate to={CHANGE_PASSWORD_PATH} replace />
  }

  return <>{children}</>
}

/** Chặn truy cập theo vai trò (kiểm tra thêm ở backend là chính). */
export function RequireRole({
  roles,
  noiBo,
  children,
}: {
  roles: string[]
  /** Giới hạn thêm theo loại nhân viên DN (HR / Mentor / CaHai); bỏ qua với vai trò khác. */
  noiBo?: string[]
  children: ReactNode
}) {
  const { user, hasRole } = useAuth()
  if (!hasRole(...roles)) return <Navigate to="/403" replace />

  if (noiBo && user?.vaiTro === 'NhanVienDN' && !noiBo.includes(user.vaiTroNoiBo ?? 'CaHai')) {
    return <Navigate to="/403" replace />
  }

  return <>{children}</>
}
