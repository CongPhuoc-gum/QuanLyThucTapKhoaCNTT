import { DownloadOutlined, ReloadOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Button, Card, Col, Progress, Row, Select, Space, Spin, Statistic, Table, Tag, Typography } from 'antd'
import { EmptyState } from '../components/EmptyState'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { XEP_LOAI } from '../constants/labels'
import { formatScore } from '../lib/format'
import { useAsync } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R_QUAN_LY } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { DashboardDiem, DotOjt } from '../types/models'

const { Text } = Typography

/** Dashboard điểm của đợt (P4.6): tiến độ chốt/khóa, điểm trung bình, xếp loại, theo doanh nghiệp. */
export function ThongKeDiemPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const [maDotChon, setMaDotChon] = useState<string | undefined>(undefined)
  const [downloading, setDownloading] = useState(false)

  const dots = useAsync(() => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items), [])

  // Mặc định chọn đợt đầu tiên — suy ra khi render, không cần effect
  const maDot = maDotChon ?? dots.data?.[0]?.maDot

  const dashboard = useAsync(async () => {
    if (!maDot) return null
    return http.get<DashboardDiem>('/diem-tong-ket/dashboard', { maDot })
  }, [maDot])

  const exportCsv = async () => {
    if (!maDot) return
    setDownloading(true)
    try {
      const { blob, fileName } = await http.download('/diem-tong-ket/xuat-csv', { maDot })
      const url = URL.createObjectURL(blob)
      const link = document.createElement('a')
      link.href = url
      link.download = fileName
      link.click()
      URL.revokeObjectURL(url)
      message.success('Đã xuất bảng điểm CSV')
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setDownloading(false)
    }
  }

  const data = dashboard.data
  const daChot = data?.daChot ?? 0
  const tongSinhVien = data?.tongSinhVien ?? 0
  const tyLeChot = tongSinhVien > 0 ? Math.round((daChot / tongSinhVien) * 100) : 0

  return (
    <div>
      <PageHeader
        title="Thống kê điểm"
        description="Tiến độ chốt/công bố điểm, điểm trung bình, tỉ lệ đạt và phân bố xếp loại theo đợt."
        actions={
          <Space wrap>
            <Select
              style={{ width: '100%', maxWidth: 320, minWidth: 220 }}
              placeholder="Chọn đợt thực tập"
              value={maDot}
              onChange={setMaDotChon}
              loading={dots.loading}
              options={(dots.data ?? []).map((item) => ({
                value: item.maDot,
                label: `${item.tenDot} (${item.hocKy} ${item.namHoc})`,
              }))}
            />
            <Button icon={<ReloadOutlined />} onClick={dashboard.reload} disabled={!maDot}>
              Làm mới
            </Button>
            {hasRole(...R_QUAN_LY) ? (
              <Button type="primary" icon={<DownloadOutlined />} loading={downloading} onClick={() => void exportCsv()} disabled={!maDot}>
                Xuất CSV
              </Button>
            ) : null}
          </Space>
        }
      />

      {!dots.loading && !dots.data?.length ? (
        <Card>
          <EmptyState title="Chưa có đợt thực tập nào" />
        </Card>
      ) : dashboard.loading && !data ? (
        <div style={{ padding: 48, textAlign: 'center' }}>
          <Spin />
        </div>
      ) : dashboard.error ? (
        <Alert type="error" showIcon message="Không tải được thống kê" description={dashboard.error} />
      ) : !data ? (
        <Card>
          <EmptyState title="Chọn đợt thực tập để xem thống kê" />
        </Card>
      ) : (
        <Space direction="vertical" size={16} style={{ width: '100%' }}>
          <Row gutter={[16, 16]}>
            <Col xs={12} lg={6}>
              <Card>
                <Statistic title="Tổng sinh viên" value={data.tongSinhVien} />
              </Card>
            </Col>
            <Col xs={12} lg={6}>
              <Card>
                <Statistic title="Đã chốt điểm" value={data.daChot} suffix={`/ ${data.tongSinhVien}`} />
                <Progress percent={tyLeChot} size="small" status={tyLeChot === 100 ? 'success' : 'active'} />
              </Card>
            </Col>
            <Col xs={12} lg={6}>
              <Card>
                <Statistic title="Đã công bố" value={data.daKhoa} />
                <Text type="secondary" style={{ fontSize: 12 }}>
                  {data.chuaKhoa} chưa công bố
                </Text>
              </Card>
            </Col>
            <Col xs={12} lg={6}>
              <Card>
                <Statistic title="Điểm trung bình" value={formatScore(data.diemTrungBinh)} />
                <Text type="secondary" style={{ fontSize: 12 }}>
                  Tỉ lệ đạt: {data.tyLeDat !== null ? `${formatScore(data.tyLeDat)}%` : '—'} ({data.soDat} SV)
                </Text>
              </Card>
            </Col>
          </Row>

          <Row gutter={[16, 16]}>
            <Col xs={24} lg={10}>
              <Card title="Phân bố xếp loại">
                {data.danhSachXepLoai.length === 0 ? (
                  <EmptyState title="Chưa có dữ liệu" />
                ) : (
                  <Space direction="vertical" size={10} style={{ width: '100%' }}>
                    {data.danhSachXepLoai.map((item) => {
                      const percent = data.daChot > 0 ? Math.round((item.soLuong / data.daChot) * 100) : 0
                      return (
                        <div key={item.xepLoai}>
                          <Space style={{ width: '100%', justifyContent: 'space-between' }}>
                            <StatusTag map={XEP_LOAI} value={item.xepLoai} />
                            <Text strong>{item.soLuong} SV</Text>
                          </Space>
                          <Progress percent={percent} size="small" />
                        </div>
                      )
                    })}
                  </Space>
                )}
              </Card>
            </Col>

            <Col xs={24} lg={14}>
              <Card title="Theo doanh nghiệp">
                <Table
                  rowKey="maDoanhNghiep"
                  size="small"
                  pagination={false}
                  scroll={{ x: 520 }}
                  dataSource={data.danhSachDoanhNghiep}
                  locale={{ emptyText: 'Chưa có dữ liệu doanh nghiệp' }}
                  columns={[
                    { title: 'Doanh nghiệp', dataIndex: 'tenDoanhNghiep', render: (v: string | null, r) => v ?? r.maDoanhNghiep },
                    { title: 'Sinh viên', dataIndex: 'soSinhVien', width: 100, align: 'center' },
                    { title: 'Đã chốt', dataIndex: 'soDaChot', width: 100, align: 'center' },
                    {
                      title: 'Điểm TB',
                      dataIndex: 'diemTrungBinh',
                      width: 110,
                      align: 'center',
                      render: (v: number | null) => <Tag color="blue">{formatScore(v)}</Tag>,
                    },
                  ]}
                />
              </Card>
            </Col>
          </Row>

          <Card size="small">
            <Text type="secondary">
              Tổng sinh viên không tính phiên đã rút/ngừng. Điểm trung bình chỉ tính các bản ghi đã đủ điểm.
            </Text>
          </Card>
        </Space>
      )}
    </div>
  )
}
