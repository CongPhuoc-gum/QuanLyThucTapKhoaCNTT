import { Button, Result } from 'antd'
import { useNavigate } from 'react-router-dom'

export function ForbiddenPage() {
  const navigate = useNavigate()
  return (
    <Result
      status="403"
      title="403 — Không có quyền truy cập"
      subTitle="Vai trò của bạn không được phép dùng chức năng này."
      extra={
        <Button type="primary" onClick={() => navigate('/tong-quan')}>
          Về trang tổng quan
        </Button>
      }
    />
  )
}

export function NotFoundPage() {
  const navigate = useNavigate()
  return (
    <Result
      status="404"
      title="404 — Không tìm thấy trang"
      subTitle="Đường dẫn không tồn tại hoặc bạn không có quyền xem dữ liệu này."
      extra={
        <Button type="primary" onClick={() => navigate('/')}>
          Về trang chủ
        </Button>
      }
    />
  )
}
