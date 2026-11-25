import { LockOutlined, MailOutlined } from '@ant-design/icons'
import { Alert, Button, Card, Divider, Form, Input, Typography } from 'antd'
import { useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { APP_NAME } from '../config'
import { toApiError } from '../lib/http'

const { Title, Text, Paragraph } = Typography

interface LoginFormValues {
  email: string
  matKhau: string
}

export function LoginPage() {
  const { login, user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const from = (location.state as { from?: string } | null)?.from ?? '/'

  if (user) {
    return <Navigate to={from} replace />
  }

  const handleSubmit = async (values: LoginFormValues) => {
    setLoading(true)
    setError(null)
    try {
      const data = await login(values.email.trim(), values.matKhau)
      navigate(data.phaiDoiMatKhau ? '/doi-mat-khau' : from, { replace: true })
    } catch (err) {
      setError(toApiError(err).message)
    } finally {
      setLoading(false)
    }
  }

  return (
    <div
      style={{
        minHeight: '100vh',
        display: 'grid',
        placeItems: 'center',
        padding: 24,
        background: 'linear-gradient(135deg, #eef2ff 0%, #f8fafc 45%, #e0f2fe 100%)',
      }}
    >
      <Card style={{ width: '100%', maxWidth: 420, boxShadow: '0 18px 40px rgba(15, 23, 42, 0.08)' }}>
        <div style={{ textAlign: 'center', marginBottom: 20 }}>
          <Title level={3} style={{ marginBottom: 4 }}>
            Đăng nhập
          </Title>
          <Text type="secondary">{APP_NAME}</Text>
        </div>

        {error ? <Alert type="error" showIcon message={error} style={{ marginBottom: 16 }} /> : null}

        <Form<LoginFormValues> layout="vertical" onFinish={handleSubmit} requiredMark={false} size="large">
          <Form.Item
            name="email"
            label="Email"
            rules={[
              { required: true, message: 'Vui lòng nhập email.' },
              { type: 'email', message: 'Email không đúng định dạng.' },
            ]}
          >
            <Input prefix={<MailOutlined />} placeholder="ten@ute.udn.vn" autoComplete="username" allowClear />
          </Form.Item>

          <Form.Item
            name="matKhau"
            label="Mật khẩu"
            rules={[{ required: true, message: 'Vui lòng nhập mật khẩu.' }]}
          >
            <Input.Password prefix={<LockOutlined />} placeholder="Mật khẩu" autoComplete="current-password" />
          </Form.Item>

          <Button type="primary" htmlType="submit" block loading={loading}>
            Đăng nhập
          </Button>
        </Form>

        <Paragraph type="secondary" style={{ fontSize: 12, marginTop: 16, marginBottom: 0 }}>
          Bạn có thể tự đổi mật khẩu trong mục Tài khoản của tôi sau khi đăng nhập. Sai mật khẩu 5 lần sẽ bị khóa tạm thời 15 phút.
        </Paragraph>

        {import.meta.env.DEV ? (
          <>
            <Divider plain style={{ fontSize: 12 }}>
              Tài khoản dữ liệu mẫu
            </Divider>
            <Text type="secondary" style={{ fontSize: 12, lineHeight: 1.8 }}>
              admin@ute.udn.vn / Admin@2026
              <br />
              giaovu01@ute.udn.vn / GiaoVu@2026
              <br />
              gv001@gv.ute.udn.vn / GiangVien@2026
              <br />
              sv001@sv.ute.udn.vn / SinhVien@2026
              <br />
              mentor01@gmail.com / Mentor@2026
            </Text>
          </>
        ) : null}
      </Card>
    </div>
  )
}
