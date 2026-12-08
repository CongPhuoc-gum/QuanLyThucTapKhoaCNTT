import { Alert, App as AntdApp, Button, Card, Form, Input, Space, Typography } from 'antd'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { http, toApiError } from '../lib/http'

const { Title, Text } = Typography

interface ChangePasswordValues {
  matKhauCu: string
  matKhauMoi: string
  xacNhanMatKhau: string
}

/** Đổi mật khẩu (tự nguyện; nếu tài khoản bị đánh dấu bắt buộc thì P1.9 chỉ cảnh báo khi quá hạn). */
export function DoiMatKhauPage() {
  const { user, mustChangePassword, logout } = useAuth()
  const { message } = AntdApp.useApp()
  const navigate = useNavigate()
  const [form] = Form.useForm<ChangePasswordValues>()
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const handleSubmit = async (values: ChangePasswordValues) => {
    setLoading(true)
    setError(null)
    try {
      await http.post('/auth/doi-mat-khau', {
        matKhauCu: values.matKhauCu,
        matKhauMoi: values.matKhauMoi,
      })
      message.success('Đổi mật khẩu thành công. Vui lòng đăng nhập lại.')
      await logout()
      navigate('/login', { replace: true })
    } catch (err) {
      setError(toApiError(err).message)
    } finally {
      setLoading(false)
    }
  }

  return (
    <div style={{ minHeight: mustChangePassword ? '100vh' : 'auto', display: 'grid', placeItems: 'center', padding: 24 }}>
      <Card style={{ width: '100%', maxWidth: 460 }}>
        <Title level={4} style={{ marginTop: 0 }}>
          Đổi mật khẩu
        </Title>

        {mustChangePassword ? (
          <Alert
            type="warning"
            showIcon
            style={{ marginBottom: 16 }}
            message="Bạn đang dùng mật khẩu cấp lần đầu"
            description={
              user?.hanDoiMatKhau
                ? `Hạn đổi mật khẩu: ${user.hanDoiMatKhau}${
                    user.soNgayConLaiDoiMatKhau !== null && user.soNgayConLaiDoiMatKhau !== undefined
                      ? ` (còn ${user.soNgayConLaiDoiMatKhau} ngày)`
                      : ''
                  }. Sau khi đổi, bạn cần đăng nhập lại.`
                : 'Vì lý do an toàn, bạn cần đổi mật khẩu trước khi tiếp tục sử dụng hệ thống.'
            }
          />
        ) : (
          <Text type="secondary" style={{ display: 'block', marginBottom: 16 }}>
            Sau khi đổi mật khẩu, bạn cần đăng nhập lại bằng mật khẩu mới.
          </Text>
        )}

        {error ? <Alert type="error" showIcon message={error} style={{ marginBottom: 16 }} /> : null}

        <Form<ChangePasswordValues> form={form} layout="vertical" onFinish={handleSubmit} requiredMark={false}>
          <Form.Item
            name="matKhauCu"
            label="Mật khẩu hiện tại"
            rules={[{ required: true, message: 'Vui lòng nhập mật khẩu hiện tại.' }]}
          >
            <Input.Password placeholder="Mật khẩu hiện tại" autoComplete="current-password" />
          </Form.Item>

          <Form.Item
            name="matKhauMoi"
            label="Mật khẩu mới"
            rules={[
              { required: true, message: 'Vui lòng nhập mật khẩu mới.' },
              { min: 8, message: 'Mật khẩu mới phải có ít nhất 8 ký tự.' },
              { max: 72, message: 'Mật khẩu mới tối đa 72 ký tự.' },
            ]}
            hasFeedback
          >
            <Input.Password placeholder="Ít nhất 8 ký tự" autoComplete="new-password" />
          </Form.Item>

          <Form.Item
            name="xacNhanMatKhau"
            label="Xác nhận mật khẩu mới"
            dependencies={['matKhauMoi']}
            hasFeedback
            rules={[
              { required: true, message: 'Vui lòng xác nhận mật khẩu mới.' },
              ({ getFieldValue }) => ({
                validator(_, value) {
                  if (!value || getFieldValue('matKhauMoi') === value) return Promise.resolve()
                  return Promise.reject(new Error('Mật khẩu xác nhận không khớp.'))
                },
              }),
            ]}
          >
            <Input.Password placeholder="Nhập lại mật khẩu mới" autoComplete="new-password" />
          </Form.Item>

          <Space>
            <Button type="primary" htmlType="submit" loading={loading}>
              Xác nhận đổi mật khẩu
            </Button>
            {mustChangePassword ? null : (
              <Button onClick={() => navigate('/tong-quan')} disabled={loading}>
                Quay lại
              </Button>
            )}
          </Space>
        </Form>
      </Card>
    </div>
  )
}
