import {
  BellOutlined,
  DownOutlined,
  KeyOutlined,
  LogoutOutlined,
  MenuFoldOutlined,
  MenuOutlined,
  MenuUnfoldOutlined,
  UserOutlined,
} from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Avatar,
  Badge,
  Breadcrumb,
  Button,
  Drawer,
  Dropdown,
  Grid,
  Input,
  type InputRef,
  Layout,
  Menu,
  Switch,
  Tag,
} from 'antd'
import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { LOGO_URL, SCHOOL_NAME, SCHOOL_NAME_FULL, SYSTEM_NAME, SYSTEM_SHORT_NAME } from '../constants/brand'
import { meta, VAI_TRO, VAI_TRO_NOI_BO } from '../constants/labels'
import { http } from '../lib/http'
import { NAV_GROUPS, R, ROLES_GIAO_VU_HIEN_THI, findNavGroup, findNavItem } from './navigation'

const { Header, Sider, Content } = Layout

const UNREAD_POLL_MS = 60_000
const TONG_QUAN_PATH = '/tong-quan'

/** Năm hiện tại dùng cho dòng bản quyền (tính một lần, tránh gọi Date khi render). */
const CURRENT_YEAR = new Date().getFullYear()

export function AppLayout() {
  const { user, logout, hasRole } = useAuth()
  const { message, modal } = AntdApp.useApp()
  const navigate = useNavigate()
  const location = useLocation()
  const screens = Grid.useBreakpoint()
  const [collapsed, setCollapsed] = useState(false)
  const [drawerOpen, setDrawerOpen] = useState(false)
  const [unread, setUnread] = useState(0)
  const [timKiemMenu, setTimKiemMenu] = useState('')
  const [anVaiTroPhu, setAnVaiTroPhu] = useState(false)
  const oTimKiemRef = useRef<InputRef>(null)

  // Ctrl+K / Cmd+K: nhảy tới ô tìm chức năng trên menu trái.
  useEffect(() => {
    const xuLyPhim = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCollapsed(false)
        oTimKiemRef.current?.focus()
      }
    }
    window.addEventListener('keydown', xuLyPhim)
    return () => window.removeEventListener('keydown', xuLyPhim)
  }, [])

  // `screens.lg === undefined` ở lần render đầu (chưa đo được màn hình) -> coi như desktop
  // để tránh nháy layout; chỉ chuyển sang menu Drawer khi biết chắc màn hình nhỏ.
  const isMobile = screens.lg === false

  const currentNav = findNavItem(location.pathname)
  const currentGroup = findNavGroup(location.pathname)
  const roleMeta = meta(VAI_TRO, user?.vaiTro)
  const noiBoMeta = meta(VAI_TRO_NOI_BO, user?.vaiTroNoiBo)
  const laNhanVienDn = user?.vaiTro === R.NhanVienDN

  useEffect(() => {
    document.title = currentNav ? `${currentNav.label} – ${SYSTEM_NAME}` : SYSTEM_NAME
  }, [currentNav])

  // Một mục menu hiện hay không: theo vai trò đang hiển thị (có thể tắt vai trò phụ trên giao diện)
  // và giới hạn nội bộ HR/Mentor với tài khoản doanh nghiệp.
  const hienThiMuc = (item: (typeof NAV_GROUPS)[number]['items'][number]) => {
    // Giáo vụ chỉ thao tác 2 việc: bổ sung sinh viên vào đợt (/dot-ojt) và cấp lại mật khẩu cho sinh viên (/nguoi-dung)
    if (user?.vaiTro === R.GiaoVu && !ROLES_GIAO_VU_HIEN_THI.includes(item.path)) return false
    if (item.noiBo && laNhanVienDn && !item.noiBo.includes(user?.vaiTroNoiBo ?? '')) return false
    if (anVaiTroPhu && user?.vaiTro) {
      return item.roles.length === 0 || item.roles.includes(user.vaiTro)
    }
    return item.roles.length === 0 || hasRole(...item.roles)
  }

  const cacVaiTroPhu = (user?.vaiTroPhu ?? '')
    .split(',')
    .map((s) => s.trim())
    .filter(Boolean)

  const menuItems = useMemo(
    () =>
      NAV_GROUPS.map((group) => ({
        key: group.key,
        label: group.label,
        children: group.items
          .filter(hienThiMuc)
          .map((item) => ({ key: item.path, icon: item.icon, label: <Link to={item.path}>{item.label}</Link> })),
      })).filter((group) => group.children.length > 0),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [hasRole, laNhanVienDn, user?.vaiTroNoiBo, anVaiTroPhu, user?.vaiTro],
  )

  const ketQuaTimKiem = useMemo(() => {
    const kw = timKiemMenu.trim().toLowerCase()
    if (!kw) return []
    return NAV_GROUPS.flatMap((group) => group.items)
      .filter(hienThiMuc)
      .filter((item) => item.label.toLowerCase().includes(kw))
      .slice(0, 8)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [timKiemMenu, hasRole, laNhanVienDn, user?.vaiTroNoiBo, anVaiTroPhu, user?.vaiTro])

  const selectedKey = useMemo(() => {
    const flat = NAV_GROUPS.flatMap((group) => group.items.map((item) => item.path))
    if (location.pathname === TONG_QUAN_PATH) return TONG_QUAN_PATH
    const match = flat
      .filter((path) => path !== TONG_QUAN_PATH && location.pathname.startsWith(path))
      .sort((a, b) => b.length - a.length)[0]
    return match ?? location.pathname
  }, [location.pathname])

  const breadcrumbItems = useMemo(() => {
    const items: Array<{ title: ReactNode }> = [
      {
        title:
          location.pathname === TONG_QUAN_PATH ? (
            'Tổng quan'
          ) : (
            <Link to={TONG_QUAN_PATH}>Tổng quan</Link>
          ),
      },
    ]
    if (currentGroup && currentGroup.key !== 'tong-quan') {
      items.push({ title: currentGroup.label })
    }
    if (currentNav && currentNav.path !== TONG_QUAN_PATH) {
      items.push({ title: currentNav.label })
    }
    return items
  }, [currentGroup, currentNav, location.pathname])

  // Đếm thông báo chưa đọc (làm mới mỗi phút + khi đổi trang)
  useEffect(() => {
    let active = true
    const load = () => {
      http
        .get<{ soChuaDoc: number }>('/thong-bao/so-chua-doc')
        .then((data) => {
          if (active) setUnread(data.soChuaDoc)
        })
        .catch(() => {
          if (active) setUnread(0)
        })
    }
    load()
    const timer = window.setInterval(load, UNREAD_POLL_MS)
    return () => {
      active = false
      window.clearInterval(timer)
    }
  }, [location.pathname])

  const handleLogout = () => {
    modal.confirm({
      title: 'Đăng xuất',
      content: 'Bạn có chắc muốn đăng xuất khỏi hệ thống?',
      okText: 'Đăng xuất',
      cancelText: 'Ở lại',
      okButtonProps: { danger: true },
      onOk: async () => {
        await logout()
        message.success('Đã đăng xuất')
        navigate('/login', { replace: true })
      },
    })
  }

  const brand = (
    <div className="ojt-sider-brand">
      {collapsed && !isMobile ? (
        <img src={LOGO_URL} alt={SCHOOL_NAME} style={{ width: 38, height: 38, objectFit: 'contain', display: 'block' }} />
      ) : (
        <img className="ojt-sider-logo" src={LOGO_URL} alt={SCHOOL_NAME} />
      )}
    </div>
  )

  const menu = (
    <>
      {!collapsed || isMobile ? (
      <div style={{ padding: '10px 12px 4px' }}>
        <Input
          ref={oTimKiemRef}
          allowClear
          placeholder="Tìm chức năng… (Ctrl+K)"
          value={timKiemMenu}
          onChange={(e) => setTimKiemMenu(e.target.value)}
          onPressEnter={() => {
            const first = ketQuaTimKiem[0]
            if (first) {
              navigate(first.path)
              setTimKiemMenu('')
              setDrawerOpen(false)
            }
          }}
        />
        {timKiemMenu.trim() ? (
          <div style={{ marginTop: 6, display: 'flex', flexDirection: 'column', gap: 2 }}>
            {ketQuaTimKiem.length === 0 ? (
              <span className="ojt-muted" style={{ fontSize: 12 }}>
                Không có chức năng phù hợp với quyền hiện tại.
              </span>
            ) : (
              ketQuaTimKiem.map((item) => (
                <button
                  key={item.path}
                  type="button"
                  onClick={() => {
                    navigate(item.path)
                    setTimKiemMenu('')
                    setDrawerOpen(false)
                  }}
                  style={{
                    textAlign: 'left',
                    border: '1px solid #e6ebf3',
                    background: '#fff',
                    borderRadius: 6,
                    padding: '5px 8px',
                    cursor: 'pointer',
                    fontSize: 13,
                  }}
                >
                  {item.label}
                </button>
              ))
            )}
          </div>
        ) : null}
        <div style={{ marginTop: 10, display: 'flex', flexDirection: 'column', gap: 6 }}>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4, alignItems: 'center' }}>
            <span className="ojt-muted" style={{ fontSize: 12 }}>
              Quyền đang dùng:
            </span>
            <Tag color={roleMeta.color}>{roleMeta.label}</Tag>
            {cacVaiTroPhu.map((vt) => (
              <Tag key={vt} color="geekblue">
                + {meta(VAI_TRO, vt).label}
              </Tag>
            ))}
          </div>
          {cacVaiTroPhu.length > 0 ? (
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 12, cursor: 'pointer' }}>
              <Switch size="small" checked={!anVaiTroPhu} onChange={(v) => setAnVaiTroPhu(!v)} />
              Hiện menu của vai trò phụ
            </label>
          ) : null}
          {anVaiTroPhu ? (
            <span className="ojt-muted" style={{ fontSize: 11 }}>
              Chỉ ẩn menu trên giao diện — quyền xử lý ở backend không thay đổi.
            </span>
          ) : null}
        </div>
      </div>
      ) : null}
      <Menu
        mode="inline"
        selectedKeys={[selectedKey]}
        defaultOpenKeys={NAV_GROUPS.map((g) => g.key)}
        items={menuItems}
        style={{ borderInlineEnd: 'none' }}
        onClick={() => setDrawerOpen(false)}
      />
    </>
  )

  return (
    <Layout style={{ minHeight: '100vh' }}>
      <Layout>
        {isMobile ? (
        <Drawer
          open={drawerOpen}
          onClose={() => setDrawerOpen(false)}
          placement="left"
          width={286}
          closable={false}
          styles={{ body: { padding: 0 }, header: { display: 'none' } }}
        >
          {brand}
          {menu}
        </Drawer>
      ) : (
        <Sider
          className="ojt-sider"
          collapsible
          collapsed={collapsed}
          onCollapse={setCollapsed}
          breakpoint="lg"
          collapsedWidth={64}
          theme="light"
          width={256}
          style={{
            borderRight: '1px solid #e6ebf3',
            position: 'sticky',
            top: 0,
            height: '100vh',
            overflow: 'auto',
          }}
        >
          {brand}
          {menu}
        </Sider>
      )}

      <Layout style={{ minWidth: 0 }}>
        <Header className="ojt-app-header">
          <Button
            type="text"
            aria-label={isMobile ? 'Mở menu' : collapsed ? 'Mở rộng menu' : 'Thu gọn menu'}
            icon={isMobile ? <MenuOutlined /> : collapsed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
            onClick={() => (isMobile ? setDrawerOpen(true) : setCollapsed((value) => !value))}
            style={{ flexShrink: 0 }}
          />

          <span className="ojt-app-header-brand">{SYSTEM_SHORT_NAME}</span>

          <Breadcrumb className="ojt-app-breadcrumb" items={breadcrumbItems} />

          <div style={{ flex: 1 }} />

          <Badge count={unread} size="small" overflowCount={99}>
            <Button
              type="text"
              aria-label={`Thông báo${unread > 0 ? ` (${unread} chưa đọc)` : ''}`}
              icon={<BellOutlined style={{ fontSize: 18 }} />}
              onClick={() => navigate('/thong-bao')}
            />
          </Badge>

          <Dropdown
            menu={{
              items: [
                { key: 'account', icon: <UserOutlined />, label: 'Tài khoản của tôi' },
                { key: 'password', icon: <KeyOutlined />, label: 'Đổi mật khẩu' },
                { type: 'divider' },
                { key: 'logout', icon: <LogoutOutlined />, label: 'Đăng xuất', danger: true },
              ],
              onClick: ({ key }) => {
                if (key === 'account') navigate('/tai-khoan')
                if (key === 'password') navigate('/doi-mat-khau')
                if (key === 'logout') handleLogout()
              },
            }}
            placement="bottomRight"
          >
            <button type="button" className="ojt-user-button" aria-label="Mở menu tài khoản">
              <Avatar icon={<UserOutlined />} style={{ background: '#e8f1fa', color: '#0f5aa8', flexShrink: 0 }} />
              {isMobile ? null : (
                <span className="ojt-user-meta">
                  <span className="ojt-user-name">{user?.hoTen}</span>
                  <span className="ojt-user-role">
                    {laNhanVienDn && user?.vaiTroNoiBo ? (
                      <Tag color={noiBoMeta.color}>{noiBoMeta.label}</Tag>
                    ) : (
                      <Tag color={roleMeta.color}>{roleMeta.label}</Tag>
                    )}
                  </span>
                </span>
              )}
              {isMobile ? null : <DownOutlined style={{ color: '#8b9bb4', fontSize: 10 }} />}
            </button>
          </Dropdown>
        </Header>

        <Content className="ojt-app-content">
          {user?.canhBao ? (
            <Alert
              type={user.quaHanDoiMatKhau ? 'error' : 'warning'}
              showIcon
              closable
              style={{ marginBottom: 16 }}
              message={user.canhBao}
              action={
                <Button size="small" type="primary" onClick={() => navigate('/doi-mat-khau')}>
                  Đổi ngay
                </Button>
              }
            />
          ) : null}

          <div style={{ maxWidth: 1400, margin: '0 auto' }}>
            <Outlet />
          </div>
        </Content>
      </Layout>
      </Layout>

      <footer className="ojt-app-footer">
        <span>© {CURRENT_YEAR} {SCHOOL_NAME_FULL}</span>
        <span>{SYSTEM_NAME}</span>
      </footer>
    </Layout>
  )
}
