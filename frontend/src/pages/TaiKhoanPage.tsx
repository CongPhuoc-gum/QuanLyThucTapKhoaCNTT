import { KeyOutlined, ReloadOutlined } from '@ant-design/icons'
import { Alert, Button, Card, Descriptions, Space, Spin, Tag, Typography } from 'antd'
import dayjs from 'dayjs'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { meta, TRANG_THAI_NGUOI_DUNG, VAI_TRO } from '../constants/labels'
import { useAsync } from '../lib/hooks'
import { http } from '../lib/http'
import { formatDate } from '../lib/format'
import type { ThongTinNguoiDung } from '../types/models'

const { Text } = Typography

/** Thông tin tài khoản đang đăng nhập (GET /auth/me). */
export function TaiKhoanPage() {
  const { refreshProfile } = useAuth()
  const navigate = useNavigate()
  const { data, loading, error, reload } = useAsync(() => http.get<ThongTinNguoiDung>('/auth/me'), [])

  const handleReload = () => {
    reload()
    void refreshProfile()
  }

  if (loading && !data) {
    return (
      <div style={{ display: 'grid', placeItems: 'center', padding: 48 }}>
        <Spin />
      </div>
    )
  }

  const role = meta(VAI_TRO, data?.vaiTro)
  const status = meta(TRANG_THAI_NGUOI_DUNG, data?.trangThai)

  return (
    <div>
      <PageHeader
        title="Tài khoản của tôi"
        description="Thông tin tài khoản đang đăng nhập trong hệ thống."
        actions={
          <Space>
            <Button icon={<ReloadOutlined />} onClick={handleReload}>
              Làm mới
            </Button>
            <Button type="primary" icon={<KeyOutlined />} onClick={() => navigate('/doi-mat-khau')}>
              Đổi mật khẩu
            </Button>
          </Space>
        }
      />

      {error ? <Alert type="error" showIcon message={error} style={{ marginBottom: 16 }} /> : null}

      {data?.canhBao ? <Alert type="warning" showIcon message={data.canhBao} style={{ marginBottom: 16 }} /> : null}

      <Card>
        <Descriptions column={{ xs: 1, md: 2 }} bordered size="middle">
          <Descriptions.Item label="Họ tên">
            <Text strong>{data?.hoTen}</Text>
          </Descriptions.Item>
          <Descriptions.Item label="Email">{data?.email}</Descriptions.Item>
          <Descriptions.Item label="Vai trò">
            <Tag color={role.color}>{role.label}</Tag>
          </Descriptions.Item>
          <Descriptions.Item label="Trạng thái">
            <Tag color={status.color}>{status.label}</Tag>
          </Descriptions.Item>
          <Descriptions.Item label="Số điện thoại">{data?.soDienThoai || '—'}</Descriptions.Item>
          <Descriptions.Item label="Đang dùng mật khẩu lần đầu">
            {data?.phaiDoiMatKhau ? 'Có' : 'Không'}
          </Descriptions.Item>
          <Descriptions.Item label="Hạn đổi mật khẩu">
            {data?.hanDoiMatKhau ? formatDate(data.hanDoiMatKhau) : '—'}
            {data?.soNgayConLaiDoiMatKhau !== null && data?.soNgayConLaiDoiMatKhau !== undefined ? (
              <Text type={data.soNgayConLaiDoiMatKhau < 0 ? 'danger' : 'secondary'} style={{ marginLeft: 8 }}>
                ({data.soNgayConLaiDoiMatKhau < 0
                  ? `quá hạn ${Math.abs(data.soNgayConLaiDoiMatKhau)} ngày`
                  : `còn ${data.soNgayConLaiDoiMatKhau} ngày`}
                )
              </Text>
            ) : null}
          </Descriptions.Item>
          <Descriptions.Item label="Mã sinh viên">{data?.maSinhVien ?? '—'}</Descriptions.Item>
          <Descriptions.Item label="Mã giảng viên">{data?.maGiangVien ?? '—'}</Descriptions.Item>
          <Descriptions.Item label="Mã doanh nghiệp">{data?.maDoanhNghiep ?? '—'}</Descriptions.Item>
          <Descriptions.Item label="Giờ máy chủ">
            {dayjs().format('DD/MM/YYYY HH:mm')}
          </Descriptions.Item>
        </Descriptions>
      </Card>
    </div>
  )
}
