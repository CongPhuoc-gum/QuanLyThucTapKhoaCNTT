import { CheckOutlined, CloseOutlined, PlusOutlined, ReloadOutlined } from '@ant-design/icons'
import {
  App as AntdApp,
  Button,
  Card,
  Col,
  Form,
  Input,
  Modal,
  Popconfirm,
  Row,
  Select,
  Space,
} from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { LOAI_DON_SV, TRANG_THAI_DON_SV, optionsOf } from '../constants/labels'
import { formatDateTime } from '../lib/format'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_DUYET_TO_TRINH } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { BaiTuyenDung, DonSv, DotOjt } from '../types/models'

interface DonFormValues {
  maDot: string
  loaiDon: string
  maBaiDnMoi?: string
  tenDnMoi?: string
  lyDo: string
}

/** Đơn SV (Đợt 2B): đổi chỗ thực tập / làm thêm DN thứ 2. */
export function DonSvPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const laSinhVien = hasRole(R.SinhVien)
  const canDuyet = hasRole(...R_DUYET_TO_TRINH)

  const [maDotLoc, setMaDotLoc] = useState<string | undefined>(undefined)
  const [loaiLoc, setLoaiLoc] = useState<string | undefined>(undefined)
  const [trangThaiLoc, setTrangThaiLoc] = useState<string | undefined>(undefined)
  const [saving, setSaving] = useState(false)

  const [formOpen, setFormOpen] = useState(false)
  const [form] = Form.useForm<DonFormValues>()
  const [loaiDonDuKien, setLoaiDonDuKien] = useState<string>('DoiCho')

  const [tuChoiTarget, setTuChoiTarget] = useState<DonSv | null>(null)
  const [formTuChoi] = Form.useForm<{ lyDo: string }>()

  const dots = useAsync(
    () => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items),
    [],
  )

  const list = usePagedList<DonSv>(
    (page, pageSize) =>
      http.get<PagedResult<DonSv>>('/don-sv', {
        page,
        pageSize,
        maDot: maDotLoc,
        loaiDon: loaiLoc,
        trangThai: trangThaiLoc,
      }),
    [maDotLoc, loaiLoc, trangThaiLoc],
  )

  const maDotTrongForm = Form.useWatch('maDot', form) as string | undefined
  const tinCuaDot = useAsync(async () => {
    if (!maDotTrongForm) return []
    const trang = await http.get<PagedResult<BaiTuyenDung>>('/bai-tuyen-dung', {
      page: 1,
      pageSize: 100,
      maDot: maDotTrongForm,
      trangThaiTuyen: 'DangTuyen',
      trangThaiDuyet: 'DaDuyet',
    })
    return trang.items
  }, [maDotTrongForm])

  const openCreate = () => {
    form.resetFields()
    form.setFieldsValue({ loaiDon: 'DoiCho', maDot: dots.data?.[0]?.maDot })
    setLoaiDonDuKien('DoiCho')
    setFormOpen(true)
  }

  const submitCreate = async (values: DonFormValues) => {
    setSaving(true)
    try {
      await http.post('/don-sv', {
        maDot: values.maDot,
        loaiDon: values.loaiDon,
        maBaiDnMoi: values.maBaiDnMoi || null,
        tenDnMoi: values.loaiDon === 'LamThemDNThu2' ? values.tenDnMoi?.trim() || null : null,
        lyDo: values.lyDo.trim(),
      })
      message.success('Đã gửi đơn, chờ Trưởng bộ môn/Trưởng khoa duyệt')
      setFormOpen(false)
      form.resetFields()
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const duyet = async (record: DonSv) => {
    setSaving(true)
    try {
      const kq = await http.post<DonSv>(`/don-sv/${record.maDon}/duyet`)
      message.success(kq.thongBaoKetQua ?? 'Đã duyệt đơn SV')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const tuChoi = async (values: { lyDo: string }) => {
    if (!tuChoiTarget) return
    setSaving(true)
    try {
      await http.post(`/don-sv/${tuChoiTarget.maDon}/tu-choi`, { lyDo: values.lyDo.trim() })
      message.success('Đã từ chối đơn SV')
      setTuChoiTarget(null)
      formTuChoi.resetFields()
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const columns: TableColumnsType<DonSv> = [
    {
      title: 'Sinh viên',
      key: 'sv',
      width: 190,
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTenSinhVien ?? '—'}</div>
          <div className="ojt-muted">{record.maSoSinhVien ?? record.maSinhVien}</div>
        </div>
      ),
    },
    {
      title: 'Loại đơn',
      dataIndex: 'loaiDon',
      width: 160,
      render: (value: string) => <StatusTag map={LOAI_DON_SV} value={value} />,
    },
    {
      title: 'Đích đến',
      key: 'dich',
      width: 220,
      render: (_, record) =>
        record.tenViTriDnMoi ?? record.tenDnMoi ?? record.maBaiDnMoi ?? '—',
    },
    {
      title: 'Lý do',
      dataIndex: 'lyDo',
      ellipsis: true,
      render: (value: string) => <span title={value}>{value}</span>,
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 130,
      render: (value: string) => <StatusTag map={TRANG_THAI_DON_SV} value={value} />,
    },
    {
      title: 'Ngày gửi',
      dataIndex: 'ngayTao',
      width: 150,
      render: (value: string) => formatDateTime(value),
    },
    ...(canDuyet
      ? [
          {
            title: '',
            key: 'actions',
            width: 170,
            render: (_: unknown, record: DonSv) =>
              record.trangThai === 'ChoDuyet' ? (
                <Space>
                  <Popconfirm
                    title="Duyệt đơn này?"
                    description="Hệ thống sẽ tạo hồ sơ/phiên ở doanh nghiệp đích và trừ slot tin đích."
                    okText="Duyệt"
                    cancelText="Hủy"
                    onConfirm={() => void duyet(record)}
                  >
                    <Button size="small" type="primary" icon={<CheckOutlined />} loading={saving}>
                      Duyệt
                    </Button>
                  </Popconfirm>
                  <Button
                    size="small"
                    danger
                    icon={<CloseOutlined />}
                    onClick={() => setTuChoiTarget(record)}
                  >
                    Từ chối
                  </Button>
                </Space>
              ) : null,
          },
        ]
      : []),
  ]

  return (
    <div>
      <PageHeader
        title="Đơn của sinh viên"
        description="Sinh viên nộp đơn đổi chỗ thực tập hoặc làm thêm doanh nghiệp thứ 2; Trưởng bộ môn/Trưởng khoa duyệt."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {laSinhVien ? (
              <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
                Tạo đơn
              </Button>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={12} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={8} md={6}>
            <Select
              allowClear
              placeholder="Đợt thực tập"
              style={{ width: '100%' }}
              value={maDotLoc}
              onChange={setMaDotLoc}
              loading={dots.loading}
              options={(dots.data ?? []).map((item) => ({ value: item.maDot, label: item.tenDot }))}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Select
              allowClear
              placeholder="Loại đơn"
              style={{ width: '100%' }}
              value={loaiLoc}
              onChange={setLoaiLoc}
              options={optionsOf(LOAI_DON_SV)}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Select
              allowClear
              placeholder="Trạng thái"
              style={{ width: '100%' }}
              value={trangThaiLoc}
              onChange={setTrangThaiLoc}
              options={optionsOf(TRANG_THAI_DON_SV)}
            />
          </Col>
        </Row>

        <DataTable
          list={list}
          columns={columns}
          rowKey="maDon"
          scrollX={1080}
          emptyText="Chưa có đơn SV nào"
          renderMobileCard={(r) => (
            <div>
              <div style={{ fontWeight: 600 }}>{r.hoTenSinhVien ?? '—'}</div>
              <div className="ojt-muted">{r.maSoSinhVien ?? r.maSinhVien}</div>
              <div>Đích đến: {r.tenViTriDnMoi ?? r.tenDnMoi ?? r.maBaiDnMoi ?? '—'}</div>
              <div className="ojt-muted">Lý do: {r.lyDo}</div>
              <Space wrap style={{ marginTop: 6 }}>
                <StatusTag map={LOAI_DON_SV} value={r.loaiDon} />
                <StatusTag map={TRANG_THAI_DON_SV} value={r.trangThai} />
              </Space>
              <div className="ojt-muted" style={{ marginTop: 4 }}>
                Gửi {formatDateTime(r.ngayTao)}
              </div>
              {canDuyet && r.trangThai === 'ChoDuyet' ? (
                <Space wrap style={{ marginTop: 8 }}>
                  <Popconfirm
                    title="Duyệt đơn này?"
                    description="Hệ thống sẽ tạo hồ sơ/phiên ở doanh nghiệp đích và trừ slot tin đích."
                    okText="Duyệt"
                    cancelText="Hủy"
                    onConfirm={() => void duyet(r)}
                  >
                    <Button size="small" type="primary" icon={<CheckOutlined />} loading={saving}>
                      Duyệt
                    </Button>
                  </Popconfirm>
                  <Button size="small" danger icon={<CloseOutlined />} onClick={() => setTuChoiTarget(r)}>
                    Từ chối
                  </Button>
                </Space>
              ) : null}
            </div>
          )}
        />
      </Card>

      <Modal
        title="Tạo đơn SV"
        open={formOpen}
        okText="Gửi đơn"
        cancelText="Hủy"
        width={680}
        confirmLoading={saving}
        onCancel={() => setFormOpen(false)}
        onOk={() => form.submit()}
        destroyOnHidden
      >
        <Form<DonFormValues>
          form={form}
          layout="vertical"
          onFinish={submitCreate}
          onValuesChange={(changed) => {
            if (changed.loaiDon) setLoaiDonDuKien(changed.loaiDon as string)
          }}
        >
          <Row gutter={12}>
            <Col xs={24} md={12}>
              <Form.Item name="maDot" label="Đợt thực tập" rules={[{ required: true, message: 'Chọn đợt.' }]}>
                <Select
                  placeholder="Chọn đợt"
                  options={(dots.data ?? []).map((item) => ({ value: item.maDot, label: item.tenDot }))}
                />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="loaiDon" label="Loại đơn" rules={[{ required: true, message: 'Chọn loại đơn.' }]}>
                <Select options={optionsOf(LOAI_DON_SV)} />
              </Form.Item>
            </Col>
          </Row>

          <Form.Item
            name="maBaiDnMoi"
            label="Tin tuyển dụng đích"
            extra={
              loaiDonDuKien === 'DoiCho'
                ? 'Đổi chỗ bắt buộc chọn tin đích để trừ chỉ tiêu.'
                : 'Làm thêm DN thứ 2: chọn tin đích hoặc khai tên doanh nghiệp bên dưới.'
            }
            rules={[
              {
                validator: (_, value: string | undefined) => {
                  const loai = form.getFieldValue('loaiDon') as string | undefined
                  if (loai === 'DoiCho' && !value) {
                    return Promise.reject(new Error('Đổi chỗ bắt buộc chọn tin đích.'))
                  }
                  return Promise.resolve()
                },
              },
            ]}
          >
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn tin đang tuyển của đợt"
              loading={tinCuaDot.loading}
              options={(tinCuaDot.data ?? []).map((b) => ({
                value: b.maBai,
                label: `${b.tenViTri} — ${b.tenDoanhNghiep ?? ''} (còn ${b.soLuongConLai} slot)`,
              }))}
            />
          </Form.Item>

          {loaiDonDuKien === 'LamThemDNThu2' ? (
            <Form.Item name="tenDnMoi" label="Tên doanh nghiệp mới (nếu chưa có tin)">
              <Input placeholder="Công ty …" maxLength={150} />
            </Form.Item>
          ) : null}

          <Form.Item name="lyDo" label="Lý do" rules={[{ required: true, message: 'Nhập lý do.' }]}>
            <Input.TextArea rows={3} maxLength={1000} showCount />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title="Từ chối đơn SV"
        open={Boolean(tuChoiTarget)}
        okText="Từ chối"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setTuChoiTarget(null)}
        onOk={() => formTuChoi.submit()}
        destroyOnHidden
      >
        <Form form={formTuChoi} layout="vertical" onFinish={tuChoi}>
          <Form.Item name="lyDo" label="Lý do từ chối" rules={[{ required: true, message: 'Nhập lý do từ chối.' }]}>
            <Input.TextArea rows={3} maxLength={500} showCount />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
