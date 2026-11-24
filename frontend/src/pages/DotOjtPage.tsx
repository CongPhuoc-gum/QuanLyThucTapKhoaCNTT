import { DeleteOutlined, EditOutlined, PlusOutlined, ReloadOutlined, SwapOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Col,
  DatePicker,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Row,
  Select,
  Space,
  Tooltip,
} from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_DOT, optionsOf } from '../constants/labels'
import { toDateOnly } from '../lib/format'
import { usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R_QUAN_LY } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { DotOjt } from '../types/models'

interface DotFormValues {
  tenDot: string
  hocKy: string
  namHoc: string
  thoiGian: [dayjs.Dayjs, dayjs.Dayjs]
  hanUngTuyen?: dayjs.Dayjs | null
  ngayChotDanhSach?: dayjs.Dayjs | null
  thoiGianThucTap?: [dayjs.Dayjs, dayjs.Dayjs] | null
  ngayCongBoDiem?: dayjs.Dayjs | null
  trongSoDiemDoanhNghiep: number
  trongSoGiangVien: number
  ghiChu?: string
}

/** Quản lý đợt thực tập (P2.1): mọi vai trò xem, giáo vụ/admin tạo – sửa – đổi trạng thái. */
export function DotOjtPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const canManage = hasRole(...R_QUAN_LY)

  const [trangThai, setTrangThai] = useState<string | undefined>(undefined)
  const [namHoc, setNamHoc] = useState('')
  const [tuKhoa, setTuKhoa] = useState('')

  const list = usePagedList<DotOjt>(
    (page, pageSize) =>
      http.get<PagedResult<DotOjt>>('/dot-ojt', {
        page,
        pageSize,
        trangThai,
        namHoc: namHoc || undefined,
        tuKhoa: tuKhoa || undefined,
      }),
    [trangThai, namHoc, tuKhoa],
  )

  const [editing, setEditing] = useState<DotOjt | null>(null)
  const [openForm, setOpenForm] = useState(false)
  const [saving, setSaving] = useState(false)
  const [statusTarget, setStatusTarget] = useState<DotOjt | null>(null)
  const [statusValue, setStatusValue] = useState<string | undefined>(undefined)
  const [form] = Form.useForm<DotFormValues>()

  const openCreate = () => {
    setEditing(null)
    form.resetFields()
    form.setFieldsValue({ trongSoDiemDoanhNghiep: 30, trongSoGiangVien: 70, thoiGian: [dayjs(), dayjs().add(4, 'month')] })
    setOpenForm(true)
  }

  const openEdit = (record: DotOjt) => {
    setEditing(record)
    form.setFieldsValue({
      tenDot: record.tenDot,
      hocKy: record.hocKy,
      namHoc: record.namHoc,
      thoiGian: [dayjs(record.ngayBatDau), dayjs(record.ngayKetThuc)],
      hanUngTuyen: record.hanUngTuyen ? dayjs(record.hanUngTuyen) : null,
      ngayChotDanhSach: record.ngayChotDanhSach ? dayjs(record.ngayChotDanhSach) : null,
      thoiGianThucTap:
        record.ngayBatDauThucTap && record.ngayKetThucThucTap
          ? [dayjs(record.ngayBatDauThucTap), dayjs(record.ngayKetThucThucTap)]
          : undefined,
      ngayCongBoDiem: record.ngayCongBoDiem ? dayjs(record.ngayCongBoDiem) : null,
      trongSoDiemDoanhNghiep: record.trongSoDiemDoanhNghiep,
      trongSoGiangVien: record.trongSoGiangVien,
      ghiChu: record.ghiChu ?? undefined,
    })
    setOpenForm(true)
  }

  const submit = async (values: DotFormValues) => {
    const payload = {
      tenDot: values.tenDot.trim(),
      hocKy: values.hocKy.trim(),
      namHoc: values.namHoc.trim(),
      ngayBatDau: toDateOnly(values.thoiGian[0]),
      ngayKetThuc: toDateOnly(values.thoiGian[1]),
      hanUngTuyen: toDateOnly(values.hanUngTuyen ?? null),
      ngayChotDanhSach: toDateOnly(values.ngayChotDanhSach ?? null),
      ngayBatDauThucTap: toDateOnly(values.thoiGianThucTap?.[0] ?? null),
      ngayKetThucThucTap: toDateOnly(values.thoiGianThucTap?.[1] ?? null),
      ngayCongBoDiem: toDateOnly(values.ngayCongBoDiem ?? null),
      trongSoDiemDoanhNghiep: values.trongSoDiemDoanhNghiep,
      trongSoGiangVien: values.trongSoGiangVien,
      ghiChu: values.ghiChu?.trim() || null,
    }

    setSaving(true)
    try {
      if (editing) {
        await http.put(`/dot-ojt/${editing.maDot}`, payload)
        message.success('Đã cập nhật đợt thực tập')
      } else {
        await http.post('/dot-ojt', payload)
        message.success('Đã tạo đợt thực tập')
      }
      setOpenForm(false)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const changeStatus = async () => {
    if (!statusTarget || !statusValue) return
    try {
      await http.patch(`/dot-ojt/${statusTarget.maDot}/trang-thai`, { trangThai: statusValue })
      message.success('Đã đổi trạng thái đợt thực tập')
      setStatusTarget(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const remove = async (record: DotOjt) => {
    try {
      await http.del(`/dot-ojt/${record.maDot}`)
      message.success('Đã xóa đợt thực tập')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const columns: TableColumnsType<DotOjt> = [
    {
      title: 'Tên đợt',
      dataIndex: 'tenDot',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenDot}</div>
          <div className="ojt-muted">
            {record.hocKy} · {record.namHoc}
          </div>
        </div>
      ),
    },
    {
      title: 'Thời gian đợt',
      key: 'thoiGian',
      width: 180,
      render: (_, record) => (
        <span>
          {dayjs(record.ngayBatDau).format('DD/MM/YYYY')} → {dayjs(record.ngayKetThuc).format('DD/MM/YYYY')}
        </span>
      ),
    },
    { title: 'Hạn ứng tuyển', dataIndex: 'hanUngTuyen', width: 130, render: (v: string | null) => (v ? dayjs(v).format('DD/MM/YYYY') : '—') },
    {
      title: 'Trọng số DN/GV',
      key: 'trongSo',
      width: 130,
      render: (_, record) => `${record.trongSoDiemDoanhNghiep}% / ${record.trongSoGiangVien}%`,
    },
    { title: 'Bài tuyển dụng', dataIndex: 'soBaiTuyenDung', width: 130, align: 'center' },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 130,
      render: (value: string) => <StatusTag map={TRANG_THAI_DOT} value={value} />,
    },
    ...(canManage
      ? [
          {
            title: '',
            key: 'actions',
            width: 140,
            render: (_: unknown, record: DotOjt) => (
              <Space>
                <Tooltip title="Sửa">
                  <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(record)} />
                </Tooltip>
                <Tooltip title="Đổi trạng thái">
                  <Button
                    size="small"
                    icon={<SwapOutlined />}
                    onClick={() => {
                      setStatusTarget(record)
                      setStatusValue(undefined)
                    }}
                  />
                </Tooltip>
                <Popconfirm
                  title="Xóa đợt thực tập?"
                  description="Chỉ xóa được khi đợt đang Chuẩn bị và chưa có bài tuyển dụng."
                  okText="Xóa"
                  cancelText="Hủy"
                  onConfirm={() => void remove(record)}
                >
                  <Button size="small" danger icon={<DeleteOutlined />} />
                </Popconfirm>
              </Space>
            ),
          },
        ]
      : []),
  ]

  return (
    <div>
      <PageHeader
        title="Đợt thực tập"
        description="Quản lý các đợt thực tập tốt nghiệp, thời gian đăng ký và trọng số điểm."
        extra={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {canManage ? (
              <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
                Tạo đợt
              </Button>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={8} md={6}>
            <Input.Search placeholder="Tên đợt, ghi chú…" allowClear onSearch={setTuKhoa} />
          </Col>
          <Col xs={12} sm={8} md={4}>
            <Input placeholder="Năm học (2025-2026)" allowClear onChange={(e) => setNamHoc(e.target.value)} />
          </Col>
          <Col xs={12} sm={8} md={4}>
            <Select
              allowClear
              placeholder="Trạng thái"
              style={{ width: '100%' }}
              value={trangThai}
              onChange={setTrangThai}
              options={optionsOf(TRANG_THAI_DOT)}
            />
          </Col>
        </Row>

        <DataTable list={list} columns={columns} rowKey="maDot" scrollX={1000} emptyText="Chưa có đợt thực tập nào" />
      </Card>

      <Modal
        open={openForm}
        title={editing ? 'Cập nhật đợt thực tập' : 'Tạo đợt thực tập'}
        okText="Lưu"
        cancelText="Hủy"
        width={720}
        confirmLoading={saving}
        onCancel={() => setOpenForm(false)}
        onOk={() => form.submit()}
        forceRender
      >
        <Form<DotFormValues> form={form} layout="vertical" onFinish={submit}>
          <Row gutter={12}>
            <Col xs={24} md={16}>
              <Form.Item name="tenDot" label="Tên đợt" rules={[{ required: true, message: 'Nhập tên đợt.' }]}>
                <Input placeholder="Thực tập tốt nghiệp HK1 2025-2026" />
              </Form.Item>
            </Col>
            <Col xs={12} md={4}>
              <Form.Item name="hocKy" label="Học kỳ" rules={[{ required: true, message: 'Nhập học kỳ.' }]}>
                <Input placeholder="HK1" />
              </Form.Item>
            </Col>
            <Col xs={12} md={4}>
              <Form.Item name="namHoc" label="Năm học" rules={[{ required: true, message: 'Nhập năm học.' }]}>
                <Input placeholder="2025-2026" />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={12}>
            <Col xs={24} md={12}>
              <Form.Item name="thoiGian" label="Thời gian đợt" rules={[{ required: true, message: 'Chọn thời gian đợt.' }]}>
                <DatePicker.RangePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="thoiGianThucTap" label="Thời gian thực tập tại doanh nghiệp">
                <DatePicker.RangePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={12}>
            <Col xs={24} md={8}>
              <Form.Item name="hanUngTuyen" label="Hạn ứng tuyển">
                <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="ngayChotDanhSach" label="Ngày chốt danh sách">
                <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="ngayCongBoDiem" label="Ngày công bố điểm">
                <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={12}>
            <Col xs={12} md={6}>
              <Form.Item
                name="trongSoDiemDoanhNghiep"
                label="Trọng số DN (%)"
                rules={[{ required: true, message: 'Nhập trọng số.' }]}
              >
                <InputNumber min={0} max={100} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col xs={12} md={6}>
              <Form.Item
                name="trongSoGiangVien"
                label="Trọng số GV (%)"
                dependencies={['trongSoDiemDoanhNghiep']}
                rules={[
                  { required: true, message: 'Nhập trọng số.' },
                  ({ getFieldValue }) => ({
                    validator(_, value) {
                      const dn = Number(getFieldValue('trongSoDiemDoanhNghiep') ?? 0)
                      if (Number(value) + dn === 100) return Promise.resolve()
                      return Promise.reject(new Error('Tổng trọng số DN + GV phải bằng 100.'))
                    },
                  }),
                ]}
              >
                <InputNumber min={0} max={100} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="ghiChu" label="Ghi chú">
                <Input placeholder="Ghi chú (tùy chọn)" maxLength={500} />
              </Form.Item>
            </Col>
          </Row>
        </Form>
      </Modal>

      <Modal
        open={Boolean(statusTarget)}
        title={`Đổi trạng thái: ${statusTarget?.tenDot ?? ''}`}
        okText="Cập nhật"
        cancelText="Hủy"
        onCancel={() => setStatusTarget(null)}
        onOk={() => void changeStatus()}
        okButtonProps={{ disabled: !statusValue }}
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Luồng trạng thái: Chuẩn bị → Đang diễn ra → Đã kết thúc → Đã khóa."
        />
        <Select
          style={{ width: '100%' }}
          placeholder="Chọn trạng thái mới"
          value={statusValue}
          onChange={setStatusValue}
          options={optionsOf(TRANG_THAI_DOT).filter((option) => option.value !== statusTarget?.trangThai)}
        />
      </Modal>
    </div>
  )
}
