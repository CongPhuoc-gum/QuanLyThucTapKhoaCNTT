import { DownloadOutlined, ReloadOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Button, Card, Col, Empty, Progress, Row, Select, Space, Spin, Statistic, Table, Tag, Typography } from 'antd'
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

/** Dashboard Ä‘iá»ƒm cá»§a Ä‘á»£t (P4.6): tiáº¿n Ä‘á»™ chá»‘t/khÃ³a, Ä‘iá»ƒm trung bÃ¬nh, xáº¿p loáº¡i, theo doanh nghiá»‡p. */
export function ThongKeDiemPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const [maDotChon, setMaDotChon] = useState<string | undefined>(undefined)
  const [downloading, setDownloading] = useState(false)

  const dots = useAsync(() => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items), [])

  // Máº·c Ä‘á»‹nh chá»n Ä‘á»£t Ä‘áº§u tiÃªn â€” suy ra khi render, khÃ´ng cáº§n effect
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
      message.success('ÄÃ£ xuáº¥t báº£ng Ä‘iá»ƒm CSV')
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
        title="Thá»‘ng kÃª Ä‘iá»ƒm"
        description="Tiáº¿n Ä‘á»™ chá»‘t/cÃ´ng bá»‘ Ä‘iá»ƒm, Ä‘iá»ƒm trung bÃ¬nh, tá»‰ lá»‡ Ä‘áº¡t vÃ  phÃ¢n bá»‘ xáº¿p loáº¡i theo Ä‘á»£t."
        extra={
          <Space wrap>
            <Select
              style={{ minWidth: 280 }}
              placeholder="Chá»n Ä‘á»£t thá»±c táº­p"
              value={maDot}
              onChange={setMaDotChon}
              loading={dots.loading}
              options={(dots.data ?? []).map((item) => ({
                value: item.maDot,
                label: `${item.tenDot} (${item.hocKy} ${item.namHoc})`,
              }))}
            />
            <Button icon={<ReloadOutlined />} onClick={dashboard.reload} disabled={!maDot}>
              LÃ m má»›i
            </Button>
            {hasRole(...R_QUAN_LY) ? (
              <Button type="primary" icon={<DownloadOutlined />} loading={downloading} onClick={() => void exportCsv()} disabled={!maDot}>
                Xuáº¥t CSV
              </Button>
            ) : null}
          </Space>
        }
      />

      {!dots.loading && !dots.data?.length ? (
        <Card>
          <Empty description="ChÆ°a cÃ³ Ä‘á»£t thá»±c táº­p nÃ o" />
        </Card>
      ) : dashboard.loading && !data ? (
        <div style={{ padding: 48, textAlign: 'center' }}>
          <Spin />
        </div>
      ) : dashboard.error ? (
        <Alert type="error" showIcon message="KhÃ´ng táº£i Ä‘Æ°á»£c thá»‘ng kÃª" description={dashboard.error} />
      ) : !data ? (
        <Card>
          <Empty description="Chá»n Ä‘á»£t thá»±c táº­p Ä‘á»ƒ xem thá»‘ng kÃª" />
        </Card>
      ) : (
        <Space direction="vertical" size={16} style={{ width: '100%' }}>
          <Row gutter={[16, 16]}>
            <Col xs={12} lg={6}>
              <Card>
                <Statistic title="Tá»•ng sinh viÃªn" value={data.tongSinhVien} />
              </Card>
            </Col>
            <Col xs={12} lg={6}>
              <Card>
                <Statistic title="ÄÃ£ chá»‘t Ä‘iá»ƒm" value={data.daChot} suffix={`/ ${data.tongSinhVien}`} />
                <Progress percent={tyLeChot} size="small" status={tyLeChot === 100 ? 'success' : 'active'} />
              </Card>
            </Col>
            <Col xs={12} lg={6}>
              <Card>
                <Statistic title="ÄÃ£ cÃ´ng bá»‘" value={data.daKhoa} />
                <Text type="secondary" style={{ fontSize: 12 }}>
                  {data.chuaKhoa} chÆ°a cÃ´ng bá»‘
                </Text>
              </Card>
            </Col>
            <Col xs={12} lg={6}>
              <Card>
                <Statistic title="Äiá»ƒm trung bÃ¬nh" value={formatScore(data.diemTrungBinh)} />
                <Text type="secondary" style={{ fontSize: 12 }}>
                  Tá»‰ lá»‡ Ä‘áº¡t: {data.tyLeDat !== null ? `${formatScore(data.tyLeDat)}%` : 'â€”'} ({data.soDat} SV)
                </Text>
              </Card>
            </Col>
          </Row>

          <Row gutter={[16, 16]}>
            <Col xs={24} lg={10}>
              <Card title="PhÃ¢n bá»‘ xáº¿p loáº¡i">
                {data.danhSachXepLoai.length === 0 ? (
                  <Empty description="ChÆ°a cÃ³ dá»¯ liá»‡u" />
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
              <Card title="Theo doanh nghiá»‡p">
                <Table
                  rowKey="maDoanhNghiep"
                  size="small"
                  pagination={false}
                  dataSource={data.danhSachDoanhNghiep}
                  locale={{ emptyText: 'ChÆ°a cÃ³ dá»¯ liá»‡u doanh nghiá»‡p' }}
                  columns={[
                    { title: 'Doanh nghiá»‡p', dataIndex: 'tenDoanhNghiep', render: (v: string | null, r) => v ?? r.maDoanhNghiep },
                    { title: 'Sinh viÃªn', dataIndex: 'soSinhVien', width: 100, align: 'center' },
                    { title: 'ÄÃ£ chá»‘t', dataIndex: 'soDaChot', width: 100, align: 'center' },
                    {
                      title: 'Äiá»ƒm TB',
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
              Tá»•ng sinh viÃªn khÃ´ng tÃ­nh phiÃªn Ä‘Ã£ rÃºt/ngá»«ng. Äiá»ƒm trung bÃ¬nh chá»‰ tÃ­nh cÃ¡c báº£n ghi Ä‘Ã£ Ä‘á»§ Ä‘iá»ƒm.
            </Text>
          </Card>
        </Space>
      )}
    </div>
  )
}
