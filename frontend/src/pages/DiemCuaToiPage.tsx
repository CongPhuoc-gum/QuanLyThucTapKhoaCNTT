import { ReloadOutlined, TrophyOutlined } from '@ant-design/icons'
import { Alert, Button, Card, Col, Descriptions, Row, Space, Spin, Statistic, Tag, Typography } from 'antd'
import { EmptyState } from '../components/EmptyState'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { XEP_LOAI } from '../constants/labels'
import { formatDateTime, formatScore } from '../lib/format'
import { useAsync } from '../lib/hooks'
import { http } from '../lib/http'
import type { PagedResult } from '../types/api'
import type { DiemTongKet } from '../types/models'

const { Text } = Typography

/** Sinh viên xem điểm tổng kết đã được công bố (P4.6). */
export function DiemCuaToiPage() {
  // Danh sách điểm của sinh viên chỉ trả về bản ghi đã công bố (DataScope backend).
  const state = useAsync(async () => {
    const result = await http.get<PagedResult<DiemTongKet>>('/diem-tong-ket', { page: 1, pageSize: 1 })
    return result.items[0] ?? null
  }, [])

  const data = state.data

  return (
    <div>
      <PageHeader
        title="Điểm của tôi"
        description="Điểm tổng kết chỉ hiển thị sau khi Trưởng khoa khóa và công bố."
        actions={
          <Button icon={<ReloadOutlined />} onClick={state.reload}>
            Làm mới
          </Button>
        }
      />

      {state.loading && !data ? (
        <div style={{ padding: 48, textAlign: 'center' }}>
          <Spin />
        </div>
      ) : state.error ? (
        <Alert type="error" showIcon message="Không tải được điểm" description={state.error} />
      ) : !data ? (
        <Card>
          <EmptyState
            icon={<TrophyOutlined style={{ fontSize: 56, color: '#94a3b8' }} />}
            title="Điểm chưa được công bố. Vui lòng quay lại sau khi Trưởng khoa khóa điểm."
          />
        </Card>
      ) : (
        <Space direction="vertical" size={16} style={{ width: '100%' }}>
          <Alert
            type="success"
            showIcon
            message={`Điểm đã được công bố ngày ${formatDateTime(data.ngayKhoa)}.`}
            description="Nếu có thắc mắc, liên hệ giảng viên hướng dẫn hoặc giáo vụ khoa."
          />

          <Row gutter={[16, 16]}>
            <Col xs={24} md={8}>
              <Card>
                <Statistic
                  title="Điểm tổng kết"
                  value={data.diemCuoiCung ?? 0}
                  precision={2}
                  suffix="/ 100"
                  prefix={<TrophyOutlined />}
                />
              </Card>
            </Col>
            <Col xs={12} md={8}>
              <Card>
                <Statistic title="Điểm doanh nghiệp (đề xuất)" value={data.diemThucTap ?? 0} precision={2} />
                <Text type="secondary" style={{ fontSize: 12 }}>
                  Trọng số {data.trongSoDoanhNghiep}%
                </Text>
              </Card>
            </Col>
            <Col xs={12} md={8}>
              <Card>
                <Statistic title="Điểm sản phẩm (giảng viên)" value={data.diemSanPham ?? 0} precision={2} />
                <Text type="secondary" style={{ fontSize: 12 }}>
                  Trọng số {data.trongSoGiangVien}%
                </Text>
              </Card>
            </Col>
          </Row>

          <Card title="Chi tiết">
            <Descriptions column={{ xs: 1, md: 2 }} bordered size="middle">
              <Descriptions.Item label="Sinh viên">
                {data.hoTenSinhVien} ({data.maSoSinhVien ?? '—'})
              </Descriptions.Item>
              <Descriptions.Item label="Lớp">{data.lop ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Đợt">{data.tenDot ?? data.maDot}</Descriptions.Item>
              <Descriptions.Item label="Doanh nghiệp">{data.tenDoanhNghiep ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Giảng viên hướng dẫn">{data.tenGiangVien ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Xếp loại">
                {data.xepLoai ? <StatusTag map={XEP_LOAI} value={data.xepLoai} /> : '—'}
              </Descriptions.Item>
              <Descriptions.Item label="Điểm tự động từ trọng số">
                {formatScore(data.diemTongTuDong)}
              </Descriptions.Item>
              <Descriptions.Item label="Điểm điều chỉnh">
                {data.diemTongDieuChinh !== null ? (
                  <Space>
                    <Tag color="purple">{formatScore(data.diemTongDieuChinh)}</Tag>
                    <Text type="secondary">{data.lyDoSuaDiem ?? ''}</Text>
                  </Space>
                ) : (
                  '—'
                )}
              </Descriptions.Item>
              <Descriptions.Item label="Ngày công bố">{formatDateTime(data.ngayKhoa)}</Descriptions.Item>
              <Descriptions.Item label="Người công bố">{data.tenNguoiKhoa ?? '—'}</Descriptions.Item>
            </Descriptions>
          </Card>
        </Space>
      )}
    </div>
  )
}
