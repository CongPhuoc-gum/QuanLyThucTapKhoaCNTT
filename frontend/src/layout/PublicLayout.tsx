import { ArrowRightOutlined, LoginOutlined, MenuOutlined } from '@ant-design/icons'
import { Button, Drawer } from 'antd'
import { useState, type MouseEvent } from 'react'
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import {
  FACULTY_NAME,
  LOGO_URL,
  SCHOOL_NAME,
  SCHOOL_NAME_FULL,
  SYSTEM_DESCRIPTION,
  SYSTEM_NAME,
} from '../constants/brand'

/** Năm hiện tại dùng cho dòng bản quyền (tính một lần, tránh gọi Date khi render). */
const CURRENT_YEAR = new Date().getFullYear()

interface PublicNavItem {
  label: string
  to: string
  /** Id của khối trên trang chủ để cuộn tới. */
  section?: string
}

const NAV_ITEMS: PublicNavItem[] = [
  { label: 'Trang chủ', to: '/' },
  { label: 'Việc làm thực tập', to: '/#viec-lam', section: 'viec-lam' },
  { label: 'Đợt thực tập', to: '/#dot-thuc-tap', section: 'dot-thuc-tap' },
  { label: 'Quy trình', to: '/#quy-trinh', section: 'quy-trinh' },
]

/** Cuộn tới khối trên trang chủ khi đang ở trang chủ; trang khác để Link điều hướng bình thường. */
function scrollToSection(event: MouseEvent, sectionId?: string) {
  if (!sectionId) return
  const element = document.getElementById(sectionId)
  if (!element) return
  event.preventDefault()
  element.scrollIntoView({ behavior: 'smooth', block: 'start' })
}

export function PublicLayout() {
  const { user } = useAuth()
  const location = useLocation()
  const navigate = useNavigate()
  const [drawerOpen, setDrawerOpen] = useState(false)

  const isHome = location.pathname === '/'
  const activeSection = isHome ? location.hash.replace('#', '') : ''

  const goSystem = user ? '/tong-quan' : '/login'
  const goSystemLabel = user ? 'Vào hệ thống' : 'Đăng nhập'

  return (
    <div className="ojt-public">
      <div className="ojt-topbar">
        <div className="ojt-container ojt-topbar-inner">
          <span>{SCHOOL_NAME_FULL}</span>
          <span>
            {user ? (
              <>Xin chào, {user.hoTen}</>
            ) : (
              <Link to="/login">Cổng thông tin dành cho sinh viên, doanh nghiệp và giảng viên</Link>
            )}
          </span>
        </div>
      </div>

      <header className="ojt-public-header">
        <div className="ojt-container ojt-public-header-inner">
          <Link to="/" aria-label={SCHOOL_NAME} className="ojt-focusable">
            <img className="ojt-public-logo" src={LOGO_URL} alt={SCHOOL_NAME_FULL} />
          </Link>
          <span className="ojt-public-brand-divider" aria-hidden="true" />
          <div className="ojt-public-brand-text">
            <div className="ojt-public-brand-title">{SYSTEM_NAME}</div>
            <div className="ojt-public-brand-sub">{FACULTY_NAME}</div>
          </div>

          <div className="ojt-public-header-actions">
            <Button
              type="primary"
              size="large"
              icon={user ? <ArrowRightOutlined /> : <LoginOutlined />}
              onClick={() => navigate(goSystem)}
            >
              {goSystemLabel}
            </Button>
            <Button
              type="text"
              size="large"
              icon={<MenuOutlined />}
              aria-label="Mở menu"
              onClick={() => setDrawerOpen(true)}
              className="ojt-public-menu-toggle"
              style={{ display: 'none' }}
            />
          </div>
        </div>
      </header>

      <nav className="ojt-public-nav" aria-label="Điều hướng cổng thông tin">
        <div className="ojt-container ojt-public-nav-inner">
          {NAV_ITEMS.map((item) => {
            const isActive = item.section ? activeSection === item.section : isHome && !activeSection
            return (
              <Link
                key={item.to}
                to={item.to}
                className={`ojt-public-nav-link${isActive ? ' is-active' : ''}`}
                onClick={(event) => scrollToSection(event, item.section)}
              >
                {item.label}
              </Link>
            )
          })}
        </div>
      </nav>

      <main style={{ flex: 1 }}>
        <Outlet />
      </main>

      <footer className="ojt-public-footer">
        <div className="ojt-container">
          <div className="ojt-footer-grid">
            <div>
              <img className="ojt-footer-logo" src={LOGO_URL} alt={SCHOOL_NAME_FULL} />
              <p className="ojt-footer-note">{SYSTEM_DESCRIPTION}</p>
            </div>

            <div>
              <h3 className="ojt-footer-title">Liên kết nhanh</h3>
              <ul className="ojt-footer-links">
                <li>
                  <Link to="/">Trang chủ</Link>
                </li>
                <li>
                  <Link to="/#viec-lam">Việc làm thực tập</Link>
                </li>
                <li>
                  <Link to="/#dot-thuc-tap">Đợt thực tập</Link>
                </li>
                <li>
                  <Link to="/#quy-trinh">Quy trình thực tập</Link>
                </li>
              </ul>
            </div>

            <div>
              <h3 className="ojt-footer-title">Dành cho</h3>
              <ul className="ojt-footer-links">
                <li>
                  <Link to="/login">Sinh viên</Link>
                </li>
                <li>
                  <Link to="/login">Doanh nghiệp</Link>
                </li>
                <li>
                  <Link to="/login">Giảng viên hướng dẫn</Link>
                </li>
                <li>
                  <Link to="/login">Giáo vụ / Quản trị</Link>
                </li>
              </ul>
            </div>

            <div>
              <h3 className="ojt-footer-title">Hỗ trợ</h3>
              <p className="ojt-footer-note" style={{ marginTop: 0 }}>
                Tài khoản do nhà trường cấp. Nếu chưa có tài khoản hoặc quên mật khẩu, vui lòng liên hệ giáo vụ
                khoa để được hỗ trợ.
              </p>
              <Link
                to={goSystem}
                style={{ display: 'inline-flex', alignItems: 'center', gap: 6, color: '#fff', fontWeight: 600 }}
              >
                {goSystemLabel} <ArrowRightOutlined />
              </Link>
            </div>
          </div>

          <div className="ojt-footer-bottom">
            <span>© {CURRENT_YEAR} {SCHOOL_NAME_FULL}</span>
            <span>
              {SYSTEM_NAME} · {FACULTY_NAME}
            </span>
          </div>
        </div>
      </footer>

      <Drawer
        open={drawerOpen}
        onClose={() => setDrawerOpen(false)}
        placement="right"
        width={286}
        title={
          <span style={{ fontSize: 15, fontWeight: 700, color: '#102a4c' }}>{SYSTEM_NAME}</span>
        }
      >
        <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
          {NAV_ITEMS.map((item) => (
            <Link
              key={item.to}
              to={item.to}
              onClick={(event) => {
                scrollToSection(event, item.section)
                setDrawerOpen(false)
              }}
              style={{
                padding: '12px 10px',
                borderRadius: 8,
                color: '#243b5a',
                fontWeight: 500,
              }}
            >
              {item.label}
            </Link>
          ))}
          <Button
            type="primary"
            block
            size="large"
            style={{ marginTop: 12 }}
            icon={user ? <ArrowRightOutlined /> : <LoginOutlined />}
            onClick={() => {
              setDrawerOpen(false)
              navigate(goSystem)
            }}
          >
            {goSystemLabel}
          </Button>
        </div>
      </Drawer>
    </div>
  )
}
