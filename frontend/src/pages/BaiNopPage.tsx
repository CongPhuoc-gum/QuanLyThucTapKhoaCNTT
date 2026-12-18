import { PlusOutlined, ReloadOutlined } from '@ant-design/icons'
import {
  App as AntdApp,
  Button,
  Card,
  Col,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Select,
  Space,
  Tag,
} from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_NOP, LOAI_LICH_BAO_CAO, optionsOf } from '../constants/labels'
import { formatDateTime } from '../lib/format'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { BaiNop, LichBaoCao, PhienOjt } from '../types/models'

interface NopFormValues {
  maPhien: string
  maLich: string
  tenGocFile: string
  urlFile: string
}

/** Bài nộp theo lịch (P3.5): mỗi lần nộp là một phiên bản, GV/mentor xem và chấm điểm. */
export function BaiNopPage() {
  const { hasRole, user } = useAuth()
  const { message } = AntdApp.useApp()

  const [maPhien, setMaPhien] = useState<string | undefined>(undefined)
  const [maLich, setMaLich] = useState<string | undefined>(undefined)
  const [trangThaiNop, setTrangThaiNop] = useState<string | undefined>(undefined)

  const [formOpen, setFormOpen] = useState(false)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<NopFormValues>()

  const [chamTarget, setChamTarget] = useState<BaiNop | null>(null)
  const [chamForm] = Form.useForm<{ diem: number; nhanXet?: string }>()

  const phiens = useAsync(() => http.get<PagedResult<PhienOjt>>('/phien-ojt', { page: 1, pageSize: 200 }).then((r) => r.items), [])
  const lichs = useAsync(() => http.get<PagedResult<LichBaoCao>>('/lich-bao-cao', { page: 1, pageSize: 200 }).then((r) => r.items), [])

  const list = usePagedList<BaiNop>(
    (page, pageSize) =>
      http.get<PagedResult<BaiNop>>('/bai-nop', { page, pageSize, maPhien, maLich, trangThaiNop }),
    [maPhien, maLich, trangThaiNop],
  )

  const submit = async (values: NopFormValues) => {
    setSaving(true)
    try {
      await http.post('/bai-nop', {
        maPhien: values.maPhien,
        maLich: values.maLich,
        tenGocFile: values.tenGocFile.trim(),
        urlFile: values.urlFile.trim(),
      })
      message.success('Đã nộp bài. Hệ thống tự ghi nhận đúng hạn / muộn.')
      setFormOpen(false)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const submitCham = async (values: { diem: number; nhanXet?: string }) => {
    if (!chamTarget) return
    setSaving(true)
    try {
      await http.patch(`/bai-nop/${chamTarget.maBaiNop}/cham`, {
        diem: values.diem,
        nhanXet: values.nhanXet?.trim() || null,
      })
      message.success('Đã lưu điểm bài nộp')
      setChamTarget(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const coTheCham =
    hasRole(R.GiangVien) ||
    (hasRole(R.NhanVienDN) &&
      (!user?.vaiTroNoiBo || user.vaiTroNoiBo === 'Mentor' || user.vaiTroNoiBo === 'CaHai'))

  const columns: TableColumnsType<BaiNop> = [
    {
      title: 'Bài nộp',
      dataIndex: 'tenGocFile',
      render: (_, record) => (
        <div>
          {record.urlFile ? (
            <a href={record.urlFile} target="_blank" rel="noreferrer">
              {record.tenGocFile}
            </a>
          ) : (
            record.tenGocFile
          )}
          <div className="ojt-muted">
            {record.tenLich ?? record.maLich}
            {record.loaiLich ? ` · ${LOAI_LICH_BAO_CAO[record.loaiLich]?.label ?? record.loaiLich}` : ''}
          </div>
        </div>
      ),
    },
    ...(hasRole(R.SinhVien)
      ? []
      : [
          {
            title: 'Sinh viên',
            key: 'sv',
            width: 150,
            render: (_: unknown, record: BaiNop) => (
              <div>
                <div>{record.hoTenSinhVien ?? '—'}</div>
                <div className="ojt-muted">{record.maSoSinhVien ?? ''}</div>
              </div>
            ),
          },
        ]),
    {
      title: 'Phiên bản',
      dataIndex: 'phienBan',
      width: 90,
      render: (value: number, record) => (
        <Space direction="vertical" size={0}>
          <Tag color={record.laPhienBanHienTai ? 'blue' : 'default'}>v{value}</Tag>
          {record.laPhienBanHienTai ? <span className="ojt-muted">hiện tại</span> : null}
        </Space>
      ),
    },
    { title: 'Ngày nộp', dataIndex: 'ngayNop', width: 140, render: (value: string) => formatDateTime(value) },
    {
      title: 'Nộp',
      dataIndex: 'trangThaiNop',
      width: 100,
      render: (value: string) => <StatusTag map={TRANG_THAI_NOP} value={value} />,
    },
    {
      title: 'Điểm',
      dataIndex: 'diem',
      width: 80,
      render: (value: number | null) => (value === null || value === undefined ? '—' : <Tag color="green">{value}/10</Tag>),
    },
    {
      title: 'Nhận xét',
      dataIndex: 'nhanXet',
      width: 180,
      render: (value: string | null) =>
        value ? (
          <span
            title={value}
            style={{ display: 'inline-block', maxWidth: 160, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}
          >
            {value}
          </span>
        ) : (
          '—'
        ),
    },
    ...(coTheCham
      ? [
          {
            title: '',
            key: 'actions',
            width: 100,
            fixed: 'right' as const,
            render: (_: unknown, record: BaiNop) => (
              <Button
                size="small"
                onClick={() => {
                  chamForm.setFieldsValue({ diem: record.diem ?? 8, nhanXet: record.nhanXet ?? undefined })
                  setChamTarget(record)
                }}
              >
                {record.diem === null || record.diem === undefined ? 'Chấm điểm' : 'Sửa điểm'}
              </Button>
            ),
          },
        ]
      : []),
  ]

  return (
    <div>
      <PageHeader
        title="Bài nộp"
        description="Sinh viên nộp báo cáo theo lịch; mỗi lần nộp tạo một phiên bản mới. Giảng viên/mentor xem và chấm điểm từng bài."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {hasRole(R.SinhVien) ? (
              <Button
                type="primary"
                icon={<PlusOutlined />}
                disabled={!phiens.data?.length || !lichs.data?.length}
                onClick={() => {
                  form.resetFields()
                  form.setFieldsValue({ maPhien: phiens.data?.[0]?.maPhien, maLich: lichs.data?.[0]?.maLich })
                  setFormOpen(true)
                }}
              >
                Nộp bài
              </Button>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={12} md={7}>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Phiên thực tập"
              style={{ width: '100%' }}
              value={maPhien}
              onChange={setMaPhien}
              loading={phiens.loading}
              options={(phiens.data ?? []).map((item) => ({
                value: item.maPhien,
                label: `${item.hoTenSinhVien ?? item.maSinhVien} — ${item.tenDoanhNghiep ?? ''}`,
              }))}
            />
          </Col>
          <Col xs={24} sm={12} md={7}>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Lịch nộp"
              style={{ width: '100%' }}
              value={maLich}
              onChange={setMaLich}
              loading={lichs.loading}
              options={(lichs.data ?? []).map((item) => ({ value: item.maLich, label: item.tieuDe }))}
            />
          </Col>
          <Col xs={24} sm={12} md={5}>
            <Select
              allowClear
              placeholder="Trạng thái nộp"
              style={{ width: '100%' }}
              value={trangThaiNop}
              onChange={setTrangThaiNop}
              options={optionsOf(TRANG_THAI_NOP)}
            />
          </Col>
        </Row>

        <DataTable list={list} columns={columns} rowKey="maBaiNop" scrollX={1000} emptyText="Chưa có bài nộp nào" />
      </Card>

      <Modal
        open={formOpen}
        title="Nộp bài theo lịch"
        okText="Nộp bài"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setFormOpen(false)}
        onOk={() => form.submit()}
        forceRender
      >
        <Form<NopFormValues> form={form} layout="vertical" onFinish={submit}>
          <Form.Item name="maPhien" label="Phiên thực tập" rules={[{ required: true, message: 'Chọn phiên.' }]}>
            <Select
              showSearch
              optionFilterProp="label"
              options={(phiens.data ?? []).map((item) => ({
                value: item.maPhien,
                label: `${item.hoTenSinhVien ?? item.maSinhVien} — ${item.tenDoanhNghiep ?? ''}`,
              }))}
            />
          </Form.Item>
          <Form.Item name="maLich" label="Lịch nộp" rules={[{ required: true, message: 'Chọn lịch nộp.' }]}>
            <Select
              showSearch
              optionFilterProp="label"
              options={(lichs.data ?? []).map((item) => ({
                value: item.maLich,
                label: `${item.tieuDe} (hạn ${formatDateTime(item.hanNop)})`,
              }))}
            />
          </Form.Item>
          <Form.Item name="tenGocFile" label="Tên file" rules={[{ required: true, message: 'Nhập tên file.' }, { max: 150 }]}>
            <Input placeholder="BaoCaoThucTap_NguyenVanA.pdf" maxLength={150} />
          </Form.Item>
          <Form.Item
            name="urlFile"
            label="Đường dẫn file đã tải lên kho"
            rules={[{ required: true, message: 'Nhập đường dẫn file.' }, { max: 255 }]}
          >
            <Input placeholder="/files/abc123.pdf hoặc https://…" maxLength={255} />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={Boolean(chamTarget)}
        title={`Chấm điểm bài nộp: ${chamTarget?.tenGocFile ?? ''}`}
        okText="Lưu điểm"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setChamTarget(null)}
        onOk={() => chamForm.submit()}
        forceRender
      >
        <Form form={chamForm} layout="vertical" onFinish={submitCham} initialValues={{ diem: 8 }}>
          <Form.Item
            name="diem"
            label="Điểm (0–10)"
            rules={[{ required: true, message: 'Nhập điểm.' }]}
          >
            <InputNumber min={0} max={10} step={0.5} precision={2} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="nhanXet" label="Nhận xét">
            <Input.TextArea rows={3} maxLength={1000} showCount />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
