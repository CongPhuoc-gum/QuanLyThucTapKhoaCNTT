import {
  ArrowLeftOutlined,
  CheckCircleFilled,
  LockOutlined,
  MailOutlined,
} from '@ant-design/icons'
import { Alert, Button, Card, Form, Input } from 'antd'
import { useEffect, useState } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { FACULTY_NAME, LOGO_URL, SCHOOL_NAME, SYSTEM_NAME } from '../constants/brand'
import { toApiError } from '../lib/http'

interface LoginFormValues {
  email: string
  matKhau: string
}

const SLIDES = [
  {
    src: '/images/slide-saplab.jpg',
    alt: 'Hội thảo công nghệ bán dẫn cùng doanh nghiệp tại UTE',
    caption: 'Hội thảo công nghệ đóng gói bán dẫn cùng doanh nghiệp',
  },
  {
    src: '/images/slide-workshop-cns.jpg',
    alt: 'Workshop hồ sơ năng lực số E-Portfolio cùng doanh nghiệp',
    caption: 'Workshop hồ sơ năng lực số cùng TINO Group, VNIC',
  },
  {
    src: '/images/slide-hoptac.jpg',
    alt: 'Hợp tác đào tạo giữa Trường Đại học Sư phạm Kỹ thuật và đối tác',
    caption: 'Hợp tác đào tạo giữa Nhà trường và các đối tác',
  },
  {
    src: '/images/slide-ketnoi-dn.jpg',
    alt: 'Kết nối sinh viên UTE với doanh nghiệp',
    caption: 'Kết nối sinh viên với doanh nghiệp qua chương trình đổi mới',
  },
]

const TAI_KHOAN_MAU = [
  { label: 'Quản trị', email: 'admin@ute.udn.vn' },
  { label: 'Giáo vụ', email: 'giaovu01@ute.udn.vn' },
  { label: 'Giảng viên', email: 'gv001@gv.ute.udn.vn' },
  { label: 'Sinh viên', email: 'sv001@sv.ute.udn.vn' },
  { label: 'Doanh nghiệp (HR)', email: 'hr01@gmail.com' },
  { label: 'Mentor doanh nghiệp', email: 'mentor01@gmail.com' },
]

export function LoginPage() {
  const { login, user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [slideIndex, setSlideIndex] = useState(0)

  const rawFrom = (location.state as { from?: string } | null)?.from
  const from = rawFrom && rawFrom !== '/' && rawFrom !== '/login' ? rawFrom : '/tong-quan'

  useEffect(() => {
    document.title = `Đăng nhập – ${SYSTEM_NAME}`
  }, [])

  useEffect(() => {
    const timer = window.setInterval(() => {
      setSlideIndex((prev) => (prev + 1) % SLIDES.length)
    }, 5000)
    return () => window.clearInterval(timer)
  }, [])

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
    <div className="ojt-login">
      <aside className="ojt-login-brand">
        <div className="ojt-login-brand-content">
          <div className="ojt-login-brand-row">
            <div className="ojt-login-logo-chip">
              <img src={LOGO_URL} alt={`${SCHOOL_NAME} – Đại học Đà Nẵng`} />
            </div>
            <div className="ojt-login-brand-text">
              <div className="ojt-login-brand-school">Đại học Đà Nẵng</div>
              <div className="ojt-login-brand-school-sub">{SCHOOL_NAME}</div>
              <div className="ojt-login-brand-khoa">{FACULTY_NAME}</div>
            </div>
          </div>

          <h1 className="ojt-login-brand-title">
            Cổng thông tin
            <br />
            <em>nhà trường – doanh nghiệp</em>
          </h1>
          <p className="ojt-login-brand-sub">
            Một nơi để sinh viên, doanh nghiệp và giảng viên phối hợp xuyên suốt quá trình thực tập.
          </p>

          <ul className="ojt-login-list">
            <li>
              <CheckCircleFilled /> Quản lý đợt thực tập, đăng ký học phần và tuyển dụng tập trung.
            </li>
            <li>
              <CheckCircleFilled /> Nhật ký tuần, lịch nộp báo cáo và tiến độ thực tập rõ ràng.
            </li>
            <li>
              <CheckCircleFilled /> Chấm điểm, tổng kết và thông báo tự động đến từng người dùng.
            </li>
          </ul>
        </div>

        <div className="ojt-login-brand-foot">
          <div className="ojt-login-slider">
            {SLIDES.map((item, idx) => (
              <div
                key={item.src}
                className={`ojt-login-slide ${idx === slideIndex ? 'is-active' : ''}`}
                aria-hidden={idx !== slideIndex}
              >
                <img src={item.src} alt={item.alt} />
                <div className="ojt-login-slide-caption">{item.caption}</div>
              </div>
            ))}
          </div>
          <div className="ojt-login-slider-dots">
            {SLIDES.map((item, idx) => (
              <button
                key={item.src}
                type="button"
                className={idx === slideIndex ? 'is-active' : ''}
                aria-label={`Xem ảnh ${idx + 1}: ${item.caption}`}
                onClick={() => setSlideIndex(idx)}
              />
            ))}
          </div>
        </div>
      </aside>

      <main className="ojt-login-form-side">
        <div className="ojt-login-card">
          <Link to="/" className="ojt-login-back">
            <ArrowLeftOutlined /> Về trang chủ
          </Link>

          <div className="ojt-login-heading">
            <h1>Đăng nhập</h1>
            <p>Dùng tài khoản được nhà trường cấp để tiếp tục.</p>
          </div>

          <Card className="ojt-login-card-inner" variant="borderless">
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
                <Input
                  prefix={<MailOutlined />}
                  placeholder="ten@ute.udn.vn"
                  autoComplete="username"
                  autoFocus
                  allowClear
                />
              </Form.Item>

              <Form.Item
                name="matKhau"
                label="Mật khẩu"
                rules={[{ required: true, message: 'Vui lòng nhập mật khẩu.' }]}
              >
                <Input.Password
                  prefix={<LockOutlined />}
                  placeholder="Mật khẩu"
                  autoComplete="current-password"
                />
              </Form.Item>

              <Button type="primary" htmlType="submit" block loading={loading} style={{ height: 44, fontWeight: 600 }}>
                Đăng nhập
              </Button>
            </Form>
          </Card>

          <p className="ojt-login-help">
            Sai mật khẩu 5 lần sẽ bị khóa tạm thời 15 phút. Nếu quên mật khẩu hoặc chưa có tài khoản, vui lòng liên
            hệ giáo vụ khoa để được hỗ trợ.
          </p>

          {import.meta.env.DEV ? (
            <details className="ojt-demo-box">
              <summary className="ojt-demo-title">Tài khoản dữ liệu mẫu</summary>
              <div className="ojt-demo-list">
                {TAI_KHOAN_MAU.map((item) => (
                  <div key={item.email}>
                    {item.label}: <strong>{item.email}</strong>
                  </div>
                ))}
                <div style={{ marginTop: 4 }}>
                  Mật khẩu chung: <strong>Abc123456@</strong>
                </div>
              </div>
            </details>
          ) : null}
        </div>
      </main>
    </div>
  )
}
