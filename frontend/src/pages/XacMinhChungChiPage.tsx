import { CheckOutlined, CloseOutlined, ReloadOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Col,
  Form,
  Input,
  Modal,
  Row,
  Select,
  Space,
  Spin,
  Table,
  Tag,
} from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { PageHeader } from '../components/PageHeader'
import { EmptyState } from '../components/EmptyState'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_XAC_MINH, optionsOf } from '../constants/labels'
import { formatDate } from '../lib/format'
import { useAsync } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { useAuth } from '../auth/AuthContext'
import { R } from '../layout/navigation'
import { useNguoiDungTheoVaiTro } from '../lib/lookups'
import type { ChungChi } from '../types/models'

/** Trưởng bộ môn/Admin xác minh / từ chối chứng chỉ ngoại ngữ do sinh viên khai (P3.7a). */
export function XacMinhChungChiPage() {
  const { message } = AntdApp.useApp()
  const { hasRole } = useAuth()
  const canXacMinh = hasRole(R.TrungBoMon, R.Admin)

  const [trangThai, setTrangThai] = useState<string | undefined>('ChoXacMinh')
  const [maSinhVien, setMaSinhVien] = useState<string | undefined>(undefined)
  const [saving, setSaving] = useState(false)
  const [target, setTarget] = useState<ChungChi | null>(null)
  const [duyet, setDuyet] = useState(true)
  const [form] = Form.useForm<{ ghiChu?: string }>()

  const sinhViens = useNguoiDungTheoVaiTro('SinhVien')
  const list = useAsync(
    () => http.get<ChungChi[]>('/ho-so-sinh-vien/chung-chi', { trangThaiXacMinh: trangThai, maSinhVien }),
    [trangThai, maSinhVien],
  )

  const submit = async (values: { ghiChu?: string }) => {
    if (!target) return
    setSaving(true)
    try {
      await http.patch(`/ho-so-sinh-vien/chung-chi/${target.maChungChi}/xac-minh`, {
        duyet,
        ghiChu: values.ghiChu?.trim() || null,
      })
      message.success(duyet ? 'Đã xác minh chứng chỉ' : 'Đã từ chối chứng chỉ')
      setTarget(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const xemFileScan = async (record: ChungChi) => {
    try {
      const { blob } = await http.download(`/ho-so-sinh-vien/chung-chi/${record.maChungChi}/file`)
      window.open(URL.createObjectURL(blob), '_blank')
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const columns: TableColumnsType<ChungChi> = [
    {
      title: 'Sinh viên',
      key: 'sv',
      width: 200,
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTenSinhVien ?? '—'}</div>
          <div className="ojt-muted">{record.maSoSinhVien ?? record.maSinhVien}</div>
        </div>
      ),
    },
    {
      title: 'Chứng chỉ',
      dataIndex: 'tenChungChi',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenChungChi}</div>
          <div className="ojt-muted">
            {record.ngonNgu ?? '—'} · {record.capDo ?? '—'}
            {record.soDiem !== null ? ` · ${record.soDiem} điểm` : ''}
          </div>
        </div>
      ),
    },
    { title: 'Nơi cấp', dataIndex: 'noiCap', width: 180, ellipsis: true },
    {
      title: 'Ngày cấp / hết hạn',
      key: 'ngay',
      width: 180,
      render: (_, record) => (
        <span>
          {formatDate(record.ngayCap)} → {formatDate(record.ngayHetHan)}
        </span>
      ),
    },
    {
      title: 'File scan',
      dataIndex: 'urlFileScan',
      width: 130,
      render: (value: string | null, record) =>
        record.coFileScan ? (
          <Button type="link" size="small" onClick={() => void xemFileScan(record)}>
            Xem file scan{record.tenFileScan ? ` (${record.tenFileScan})` : ''}
          </Button>
        ) : value ? (
          <a href={value} target="_blank" rel="noreferrer">
            Xem file
          </a>
        ) : (
          '—'
        ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThaiXacMinh',
      width: 140,
      render: (value: string) => <StatusTag map={TRANG_THAI_XAC_MINH} value={value} />,
    },
    {
      title: 'Ghi chú',
      dataIndex: 'ghiChu',
      width: 160,
      ellipsis: true,
      render: (value: string | null) => value ?? '—',
    },
    {
      title: '',
      key: 'actions',
      width: 160,
      render: (_, record) =>
        record.trangThaiXacMinh === 'ChoXacMinh' && canXacMinh ? (
          <Space>
            <Button
              size="small"
              type="primary"
              icon={<CheckOutlined />}
              onClick={() => {
                setDuyet(true)
                form.resetFields()
                setTarget(record)
              }}
            >
              Xác minh
            </Button>
            <Button
              size="small"
              danger
              icon={<CloseOutlined />}
              onClick={() => {
                setDuyet(false)
                form.resetFields()
                setTarget(record)
              }}
            />
          </Space>
        ) : (
          <span className="ojt-muted">{record.trangThaiXacMinh === 'ChoXacMinh' ? 'Chờ xác minh' : 'Đã xử lý'}</span>
        ),
    },
  ]

  return (
    <div>
      <PageHeader
        title="Xác minh chứng chỉ ngoại ngữ"
        description="Kiểm tra file scan và xác minh chứng chỉ do sinh viên khai; chứng chỉ đã xác minh thì sinh viên không sửa được."
        actions={
          <Button icon={<ReloadOutlined />} onClick={list.reload}>
            Làm mới
          </Button>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={10} md={6}>
            <Select
              allowClear
              placeholder="Trạng thái xác minh"
              style={{ width: '100%' }}
              value={trangThai}
              onChange={setTrangThai}
              options={optionsOf(TRANG_THAI_XAC_MINH)}
            />
          </Col>
          <Col xs={24} sm={10} md={7}>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Lọc theo sinh viên"
              style={{ width: '100%' }}
              value={maSinhVien}
              onChange={setMaSinhVien}
              loading={sinhViens.loading}
              options={(sinhViens.data ?? []).map((item) => ({
                value: item.hoSo?.maSinhVien ?? '',
                label: `${item.hoTen} (${item.hoSo?.maSoSinhVien ?? item.email})`,
              }))}
            />
          </Col>
          <Col>
            <Tag color="blue">Tổng: {list.data?.length ?? 0}</Tag>
          </Col>
          {trangThai === 'ChoXacMinh' ? (
            <Col xs={24}>
              <Alert type="info" showIcon message="Đang hiển thị các chứng chỉ chờ xác minh." />
            </Col>
          ) : null}
        </Row>

        {list.loading && !list.data ? (
          <div style={{ padding: 32, textAlign: 'center' }}>
            <Spin />
          </div>
        ) : list.error ? (
          <Alert type="error" showIcon message={list.error} />
        ) : !list.data?.length ? (
          <EmptyState title="Không có chứng chỉ nào" />
        ) : (
          <Table<ChungChi>
            rowKey="maChungChi"
            columns={columns}
            dataSource={list.data}
            pagination={{ pageSize: 15, showSizeChanger: true }}
            scroll={{ x: 1360 }}
          />
        )}
      </Card>

      <Modal
        open={Boolean(target)}
        title={duyet ? 'Xác minh chứng chỉ' : 'Từ chối chứng chỉ'}
        okText={duyet ? 'Xác minh' : 'Từ chối'}
        cancelText="Hủy"
        okButtonProps={{ danger: !duyet }}
        confirmLoading={saving}
        onCancel={() => setTarget(null)}
        onOk={() => form.submit()}
        forceRender
      >
        {target ? (
          <Alert
            type={duyet ? 'info' : 'warning'}
            showIcon
            style={{ marginBottom: 16 }}
            message={`${target.hoTenSinhVien ?? ''} — ${target.tenChungChi ?? ''}`}
            description={
              duyet
                ? 'Chứng chỉ sẽ được đánh dấu đã xác minh và không sửa/xóa được nữa.'
                : 'Sinh viên có thể sửa lại và gửi xác minh lần nữa.'
            }
          />
        ) : null}
        <Form form={form} layout="vertical" onFinish={submit}>
          <Form.Item name="ghiChu" label="Ghi chú" rules={[{ max: 500 }]}>
            <Input.TextArea rows={3} maxLength={500} showCount placeholder="Lý do từ chối hoặc ghi chú xác minh" />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
