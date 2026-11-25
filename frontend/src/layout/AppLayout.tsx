import {
  BellOutlined,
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
  Button,
  Drawer,
  Dropdown,
  Grid,
  Layout,
  Menu,
  Space,
  Tag,
  Typography,
} from 'antd'
import { useEffect, useMemo, useState } from 'react'
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { APP_NAME } from '../config'
import { meta, VAI_TRO, VAI_TRO_NOI_BO } from '../constants/labels'
import { http } from '../lib/http'
import { NAV_GROUPS, R, findNavItem } from './navigation'

const { Header, Sider, Content } = Layout
const { Text } = Typography

const UNREAD_POLL_MS = 60_000

export function AppLayout() {
  const { user, logout, hasRole } = useAuth()
  const { message, modal } = AntdApp.useApp()
  const navigate = useNavigate()
  const location = useLocation()
  const screens = Grid.useBreakpoint()
  const [collapsed, setCollapsed] = useState(false)
  const [drawerOpen, setDrawerOpen] = useState(false)
  const [unread, setUnread] = useState(0)

  // `screens.lg === undefined` ở lần render đầu (chưa đo được màn hình) -> coi như desktop
  // để tránh nháy layout; chỉ chuyển sang menu Drawer khi biết chắc màn hình nhỏ.
  const isMobile = screens.lg === false

  const currentNav = findNavItem(location.pathname)
  const roleMeta = meta(VAI_TRO, user?.vaiTro)
  const noiBoMeta = meta(VAI_TRO_NOI_BO, user?.vaiTroNoiBo)
  const laNhanVienDn = user?.vaiTro === R.NhanVienDN

  const menuItems = useMemo(
    () =>
      NAV_GROUPS.map((group) => ({
        key: group.key,
        type: 'group' as const,
        label: group.label,
        children: group.items
          .filter((item) => item.roles.length === 0 || hasRole(...item.roles))
          .filter((item) => {
            if (!item.noiBo || !laNhanVienDn) return true
            return item.noiBo.includes(user?.vaiTroNoiBo ?? '')
          })
          .map((item) => ({ key: item.path, icon: item.icon, label: <Link to={item.path}>{item.label}</Link> })),
      })).filter((group) => group.children.length > 0),
    [hasRole, laNhanVienDn, user?.vaiTroNoiBo],
  )

  const selectedKey = useMemo(() => {
    const flat = NAV_GROUPS.flatMap((group) => group.items.map((item) => item.path))
    if (location.pathname === '/') return '/'
    const match = flat
      .filter((path) => path !== '/' && location.pathname.startsWith(path))
      .sort((a, b) => b.length - a.length)[0]
    return match ?? location.pathname
  }, [location.pathname])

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
    <div
      style={{
        display: 'flex',
        alignItems: 'center',
        gap: 10,
        padding: collapsed && !isMobile ? '18px 16px' : '18px 20px',
        fontWeight: 700,
        color: '#1d4ed8',
        whiteSpace: 'nowrap',
        overflow: 'hidden',
      }}
    >
      <Avatar shape="square" style={{ background: '#1d4ed8', flexShrink: 0 }}>
        OJT
      </Avatar>
      {collapsed && !isMobile ? null : <span style={{ fontSize: 13, lineHeight: 1.3 }}>{APP_NAME}</span>}
    </div>
  )

  const menu = (
    <Menu
      mode="inline"
      selectedKeys={[selectedKey]}
      items={menuItems}
      style={{ borderInlineEnd: 'none' }}
      onClick={() => setDrawerOpen(false)}
    />
  )

  return (
    <Layout style={{ minHeight: '100vh' }}>
      {isMobile ? (
        <Drawer
          open={drawerOpen}
          onClose={() => setDrawerOpen(false)}
          placement="left"
          width={280}
          closable={false}
          styles={{ body: { padding: 0 }, header: { display: 'none' } }}
        >
          {brand}
          {menu}
        </Drawer>
      ) : (
        <Sider
          collapsible
          collapsed={collapsed}
          onCollapse={setCollapsed}
          breakpoint="lg"
          collapsedWidth={64}
          theme="light"
          width={248}
          style={{ borderRight: '1px solid #e6e9ef', position: 'sticky', top: 0, height: '100vh', overflow: 'auto' }}
        >
          {brand}
          {menu}
        </Sider>
      )}

      <Layout style={{ minWidth: 0 }}>
        <Header
          style={{
            background: '#fff',
            borderBottom: '1px solid #e6e9ef',
            padding: isMobile ? '0 8px' : '0 20px',
            display: 'flex',
            alignItems: 'center',
            gap: isMobile ? 4 : 12,
            position: 'sticky',
            top: 0,
            zIndex: 10,
            height: 60,
            lineHeight: '60px',
          }}
        >
          {isMobile ? (
            <Button
              type="text"
              aria-label="Mở menu"
              icon={<MenuOutlined />}
              onClick={() => setDrawerOpen(true)}
              style={{ flexShrink: 0 }}
            />
          ) : (
            <Button
              type="text"
              aria-label="Thu gọn menu"
              icon={collapsed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
              onClick={() => setCollapsed((value) => !value)}
              style={{ flexShrink: 0 }}
            />
          )}

          <Text strong style={{ fontSize: 15 }} ellipsis={{ tooltip: currentNav?.label }}>
            {currentNav?.label ?? 'Trang chủ'}
          </Text>

          <div style={{ flex: 1 }} />

          <Space size={isMobile ? 4 : 16}>
            <Badge count={unread} size="small" overflowCount={99}>
              <Button
                type="text"
                aria-label="Thông báo"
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
              <Space style={{ cursor: 'pointer' }} size={8}>
                <Avatar icon={<UserOutlined />} style={{ background: '#e0e7ff', color: '#1d4ed8' }} />
                {isMobile ? null : (
                  <span style={{ lineHeight: 1.2 }}>
                    <Text strong style={{ display: 'block', fontSize: 13 }}>
                      {user?.hoTen}
                    </Text>
                    <Tag color={roleMeta.color} style={{ marginInlineEnd: 0, fontSize: 11, lineHeight: '16px' }}>
                      {roleMeta.label}
                    </Tag>
                    {laNhanVienDn && user?.vaiTroNoiBo ? (
                      <Tag color={noiBoMeta.color} style={{ marginInlineStart: 4, fontSize: 11, lineHeight: '16px' }}>
                        {noiBoMeta.label}
                      </Tag>
                    ) : null}
                  </span>
                )}
              </Space>
            </Dropdown>
          </Space>
        </Header>

        <Content style={{ padding: isMobile ? 12 : 20, background: '#f5f7fa' }}>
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

          <div style={{ textAlign: 'center', color: '#94a3b8', fontSize: 12, padding: '24px 0 8px' }}>
            {APP_NAME}
          </div>
        </Content>
      </Layout>
    </Layout>
  )
}
