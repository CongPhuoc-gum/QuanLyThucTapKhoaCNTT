import { EyeOutlined, ReloadOutlined } from '@ant-design/icons'
import { Alert, Button, Card, Col, DatePicker, Descriptions, Input, Modal, Row, Select, Space, Tag, Typography } from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs from 'dayjs'
import { useMemo, useState } from 'react'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { HANH_DONG, TEN_BANG, optionsOf } from '../constants/labels'
import { formatDateTime } from '../lib/format'
import { usePagedList } from '../lib/hooks'
import { http } from '../lib/http'
import { useTatCaNguoiDung } from '../lib/lookups'
import type { PagedResult } from '../types/api'
import type { NhatKyHeThong } from '../types/models'

const { Text } = Typography

interface BoLoc {
  tenBang?: string
  hanhDong?: string
  maNguoiDung?: string
  tuNgay?: string
  denNgay?: string
  tuKhoa?: string
}

function parseJson(value: string | null): string {
  if (!value) return '—'
  try {
    return JSON.stringify(JSON.parse(value), null, 2)
  } catch {
    return value
  }
}

/** Tra cứu nhật ký hệ thống (P5.2) — chỉ Admin và Giáo vụ. */
export function NhatKyHeThongPage() {
  const [boLoc, setBoLoc] = useState<BoLoc>({})
  const [tuKhoa, setTuKhoa] = useState('')
  const [detail, setDetail] = useState<NhatKyHeThong | null>(null)

  const nguoiDungs = useTatCaNguoiDung()

  const list = usePagedList<NhatKyHeThong>(
    (page, pageSize) =>
      http.get<PagedResult<NhatKyHeThong>>('/nhat-ky-he-thong', {
        page,
        pageSize,
        tenBang: boLoc.tenBang,
        hanhDong: boLoc.hanhDong,
        maNguoiDung: boLoc.maNguoiDung,
        tuNgay: boLoc.tuNgay,
        denNgay: boLoc.denNgay,
        tuKhoa: boLoc.tuKhoa,
      }),
    [boLoc],
  )

  const dangLoc = useMemo(() => Object.values(boLoc).filter(Boolean).length > 0, [boLoc])

  const columns: TableColumnsType<NhatKyHeThong> = [
    {
      title: 'Thời điểm',
      dataIndex: 'ngayTao',
      width: 150,
      render: (value: string) => formatDateTime(value),
    },
    {
      title: 'Người thực hiện',
      key: 'nguoiDung',
      width: 180,
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTenNguoiDung ?? 'Hệ thống'}</div>
          <div className="ojt-muted">{record.emailNguoiDung ?? record.maNguoiDung ?? '—'}</div>
        </div>
      ),
    },
    {
      title: 'Hành động',
      dataIndex: 'hanhDong',
      width: 110,
      render: (value: string) => <StatusTag map={HANH_DONG} value={value} />,
    },
    {
      title: 'Bảng',
      dataIndex: 'tenBang',
      width: 160,
      render: (value: string) => <StatusTag map={TEN_BANG} value={value} />,
    },
    {
      title: 'Mô tả',
      dataIndex: 'moTa',
      render: (value: string | null, record) => (
        <div style={{ minWidth: 0 }}>
          <div className="ojt-muted" style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
            {value ?? '—'}
          </div>
          <div className="ojt-muted" style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
            {record.maBanGhi}
          </div>
        </div>
      ),
    },
    {
      title: 'IP',
      dataIndex: 'diaChiIp',
      width: 110,
      ellipsis: true,
      render: (value: string | null) => value ?? '—',
    },
    {
      title: '',
      key: 'actions',
      width: 80,
      render: (_, record) => (
        <Button size="small" icon={<EyeOutlined />} onClick={() => setDetail(record)}>
          Xem
        </Button>
      ),
    },
  ]

  return (
    <div>
      <PageHeader
        title="Nhật ký hệ thống"
        description="Tra cứu mọi thao tác thêm/sửa/xóa/chấm điểm/khóa điểm kèm giá trị cũ và mới để đối soát."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {dangLoc ? (
              <Button
                onClick={() => {
                  setBoLoc({})
                  setTuKhoa('')
                }}
              >
                Bỏ lọc
              </Button>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={12} md={6}>
            <Input.Search
              placeholder="Mô tả hoặc mã bản ghi…"
              allowClear
              value={tuKhoa}
              onChange={(event) => setTuKhoa(event.target.value)}
              onSearch={(value) => setBoLoc((current) => ({ ...current, tuKhoa: value || undefined }))}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Select
              allowClear
              placeholder="Bảng dữ liệu"
              style={{ width: '100%' }}
              value={boLoc.tenBang}
              onChange={(value) => setBoLoc((current) => ({ ...current, tenBang: value }))}
              options={optionsOf(TEN_BANG)}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Select
              allowClear
              placeholder="Hành động"
              style={{ width: '100%' }}
              value={boLoc.hanhDong}
              onChange={(value) => setBoLoc((current) => ({ ...current, hanhDong: value }))}
              options={optionsOf(HANH_DONG)}
            />
          </Col>
          <Col xs={24} sm={12} md={5}>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Người thực hiện"
              style={{ width: '100%' }}
              value={boLoc.maNguoiDung}
              onChange={(value) => setBoLoc((current) => ({ ...current, maNguoiDung: value }))}
              loading={nguoiDungs.loading}
              options={(nguoiDungs.data ?? []).map((item) => ({
                value: item.maNguoiDung,
                label: `${item.hoTen} (${item.email})`,
              }))}
            />
          </Col>
          <Col xs={24} sm={12} md={5}>
            <DatePicker.RangePicker
              style={{ width: '100%' }}
              format="DD/MM/YYYY"
              value={boLoc.tuNgay && boLoc.denNgay ? [dayjs(boLoc.tuNgay), dayjs(boLoc.denNgay)] : null}
              onChange={(values) =>
                setBoLoc((current) => ({
                  ...current,
                  tuNgay: values?.[0] ? values[0].startOf('day').toISOString() : undefined,
                  denNgay: values?.[1] ? values[1].endOf('day').toISOString() : undefined,
                }))
              }
            />
          </Col>
          <Col>
            <Tag color="blue">Tổng: {list.total}</Tag>
          </Col>
        </Row>

        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Không ghi nhật ký cho bảng thông báo và nhật ký hệ thống; mật khẩu, token và CCCD được che khi ghi log."
        />

        <DataTable list={list} columns={columns} rowKey="maNhatKy" scrollX={990} emptyText="Không có bản ghi phù hợp" />
      </Card>

      <Modal open={Boolean(detail)} title="Chi tiết nhật ký" width="min(960px, 94vw)"
      centered
      styles={{ body: { maxHeight: "72vh", overflowY: "auto", padding: 24 } }} onCancel={() => setDetail(null)}
      footer={null}>
        {detail ? (
          <Space direction="vertical" size={16} style={{ width: '100%' }}>
            <Descriptions column={{ xs: 1, sm: 1, md: 2 }} size="small" bordered>
              <Descriptions.Item label="Thời điểm">{formatDateTime(detail.ngayTao)}</Descriptions.Item>
              <Descriptions.Item label="IP">{detail.diaChiIp ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Người thực hiện">
                {detail.hoTenNguoiDung ?? 'Hệ thống'}
              </Descriptions.Item>
              <Descriptions.Item label="Email">{detail.emailNguoiDung ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Hành động">
                <StatusTag map={HANH_DONG} value={detail.hanhDong} />
              </Descriptions.Item>
              <Descriptions.Item label="Bảng">
                <StatusTag map={TEN_BANG} value={detail.tenBang} />
              </Descriptions.Item>
              <Descriptions.Item label="Mã bản ghi" span={2}>
                <Text copyable>{detail.maBanGhi}</Text>
              </Descriptions.Item>
              <Descriptions.Item label="Mô tả" span={2}>
                {detail.moTa ?? '—'}
              </Descriptions.Item>
            </Descriptions>

            <div>
              <Text strong>Giá trị cũ</Text>
              <pre className="ojt-json-block">{parseJson(detail.giaTriCu)}</pre>
            </div>
            <div>
              <Text strong>Giá trị mới</Text>
              <pre className="ojt-json-block">{parseJson(detail.giaTriMoi)}</pre>
            </div>
          </Space>
        ) : null}
      </Modal>
    </div>
  )
}
