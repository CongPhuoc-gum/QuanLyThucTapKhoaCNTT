import { EditOutlined, ImportOutlined, PlusOutlined, ReloadOutlined, SwapOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Col,
  DatePicker,
  Form,
  Input,
  Modal,
  Row,
  Select,
  Space,
  Tag,
} from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { ImportPhienOjtModal } from '../components/ImportPhienOjtModal'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_PHIEN, optionsOf } from '../constants/labels'
import { formatDate, toDateOnly } from '../lib/format'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { useDoanhNghiepOptions, useNguoiDungTheoVaiTro } from '../lib/lookups'
import { R_VAN_HANH, R_TRUONG_BO_MON_ADMIN } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { DotOjt, PhienOjt } from '../types/models'

interface PhienFormValues {
  maDot: string
  maSinhVien: string
  maDoanhNghiep: string
  maNhanVien?: string
  maGiangVien?: string
  viTriThucTap?: string
  thoiGian?: [dayjs.Dayjs, dayjs.Dayjs] | null
  ghiChu?: string
}

/** Phiên thực tập (P3.1): giáo vụ tạo và đổi trạng thái, GV/DN/SV xem theo phạm vi dữ liệu. */
export function PhienOjtPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const canManage = hasRole(...R_VAN_HANH)
  const canPromote = hasRole(...R_TRUONG_BO_MON_ADMIN)

  const [maDot, setMaDot] = useState<string | undefined>(undefined)
  const [trangThai, setTrangThai] = useState<string | undefined>('DangThucTap')
  const [tuKhoa, setTuKhoa] = useState('')

  const [formOpen, setFormOpen] = useState(false)
  const [importOpen, setImportOpen] = useState(false)
  const [editing, setEditing] = useState<PhienOjt | null>(null)
  const [saving, setSaving] = useState(false)
  const [statusTarget, setStatusTarget] = useState<PhienOjt | null>(null)
  const [statusForm] = Form.useForm<{ trangThai: string; lyDoNghi?: string; ngayNghi?: dayjs.Dayjs | null }>()
  const [form] = Form.useForm<PhienFormValues>()

  const dots = useAsync(() => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items), [])
  const sinhViens = useNguoiDungTheoVaiTro('SinhVien', formOpen)
  const giangViens = useNguoiDungTheoVaiTro('GiangVien', formOpen || importOpen || canManage)
  const nhanViens = useNguoiDungTheoVaiTro('NhanVienDN', formOpen || canManage)
  const doanhNghieps = useDoanhNghiepOptions(formOpen || importOpen)

  const list = usePagedList<PhienOjt>(
    (page, pageSize) =>
      http.get<PagedResult<PhienOjt>>('/phien-ojt', {
        page,
        pageSize,
        maDot,
        trangThai,
        tuKhoa: tuKhoa || undefined,
      }),
    [maDot, trangThai, tuKhoa],
  )

  const openCreate = () => {
    setEditing(null)
    form.resetFields()
    setFormOpen(true)
  }

  const openEdit = (record: PhienOjt) => {
    setEditing(record)
    form.setFieldsValue({
      maDot: record.maDot,
      maSinhVien: record.maSinhVien,
      maDoanhNghiep: record.maDoanhNghiep,
      maNhanVien: record.maNhanVien ?? undefined,
      maGiangVien: record.maGiangVien ?? undefined,
      viTriThucTap: record.viTriThucTap ?? undefined,
      thoiGian:
        record.ngayBatDau && record.ngayKetThuc ? [dayjs(record.ngayBatDau), dayjs(record.ngayKetThuc)] : undefined,
      ghiChu: record.ghiChu ?? undefined,
    })
    setFormOpen(true)
  }

  const submit = async (values: PhienFormValues) => {
    setSaving(true)
    try {
      if (editing) {
        await http.put(`/phien-ojt/${editing.maPhien}`, {
          maDoanhNghiep: values.maDoanhNghiep,
          maNhanVien: values.maNhanVien || null,
          maGiangVien: values.maGiangVien || null,
          viTriThucTap: values.viTriThucTap?.trim() || null,
          ngayBatDau: toDateOnly(values.thoiGian?.[0] ?? null),
          ngayKetThuc: toDateOnly(values.thoiGian?.[1] ?? null),
          ghiChu: values.ghiChu?.trim() || null,
        })
        message.success('Đã cập nhật phiên thực tập')
      } else {
        await http.post('/phien-ojt', {
          maDot: values.maDot,
          maSinhVien: values.maSinhVien,
          maDoanhNghiep: values.maDoanhNghiep,
          maNhanVien: values.maNhanVien || null,
          maGiangVien: values.maGiangVien || null,
          viTriThucTap: values.viTriThucTap?.trim() || null,
          ngayBatDau: toDateOnly(values.thoiGian?.[0] ?? null),
          ngayKetThuc: toDateOnly(values.thoiGian?.[1] ?? null),
          ghiChu: values.ghiChu?.trim() || null,
        })
        message.success('Đã tạo phiên thực tập')
      }
      setFormOpen(false)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const submitStatus = async (values: { trangThai: string; lyDoNghi?: string; ngayNghi?: dayjs.Dayjs | null }) => {
    if (!statusTarget) return
    setSaving(true)
    try {
      await http.patch(`/phien-ojt/${statusTarget.maPhien}/trang-thai`, {
        trangThai: values.trangThai,
        lyDoNghi: values.lyDoNghi?.trim() || null,
        ngayNghi: toDateOnly(values.ngayNghi ?? null),
      })
      message.success('Đã đổi trạng thái phiên thực tập')
      setStatusTarget(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const datPhienChinh = async (record: PhienOjt) => {
    setSaving(true)
    try {
      await http.post(`/phien-ojt/${record.maPhien}/dat-phien-chinh`)
      message.success('Đã đặt phiên này làm phiên chính')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const ganNhanh = async (
    record: PhienOjt,
    loai: 'maGiangVien' | 'maNhanVien',
    giaTri: string,
  ) => {
    try {
      await http.put(`/phien-ojt/${record.maPhien}`, {
        maDoanhNghiep: record.maDoanhNghiep,
        maNhanVien: loai === 'maNhanVien' ? giaTri : record.maNhanVien || null,
        maGiangVien: loai === 'maGiangVien' ? giaTri : record.maGiangVien || null,
        viTriThucTap: record.viTriThucTap || null,
        ngayBatDau: record.ngayBatDau,
        ngayKetThuc: record.ngayKetThuc,
        ghiChu: record.ghiChu || null,
      })
      message.success(loai === 'maGiangVien' ? 'Đã gán GVHD cho phiên.' : 'Đã gán mentor cho phiên.')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const columns: TableColumnsType<PhienOjt> = [
    {
      title: 'Sinh viên',
      dataIndex: 'hoTenSinhVien',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTenSinhVien ?? record.maSinhVien}</div>
          <div className="ojt-muted">
            {record.maSoSinhVien ?? '—'} · {record.lop ?? '—'} · {record.tenDot ?? record.maDot}
          </div>
        </div>
      ),
    },
    {
      title: 'Doanh nghiệp',
      key: 'dn',
      render: (_, record) => (
        <div>
          <div>{record.tenDoanhNghiep ?? record.maDoanhNghiep}</div>
          <div className="ojt-muted">
            Mentor: {record.tenNhanVien ?? '—'} · GV: {record.tenGiangVien ?? '—'}
          </div>
          {canManage ? (
            <Space direction="vertical" size={4} style={{ marginTop: 4 }}>
              {!record.tenNhanVien ? (
                <Select
                  size="small"
                  allowClear
                  showSearch
                  optionFilterProp="label"
                  placeholder="Gán mentor ngay…"
                  style={{ width: 200 }}
                  loading={nhanViens.loading}
                  options={(nhanViens.data ?? [])
                    .filter((item) => item.hoSo?.maDoanhNghiep === record.maDoanhNghiep)
                    .map((item) => ({
                      value: item.hoSo?.maNhanVien ?? '',
                      label: `${item.hoTen} — ${item.hoSo?.tenDoanhNghiep ?? item.email}`,
                    }))}
                  onChange={(v) => void ganNhanh(record, 'maNhanVien', v)}
                />
              ) : null}
              {!record.tenGiangVien ? (
                <Select
                  size="small"
                  allowClear
                  showSearch
                  optionFilterProp="label"
                  placeholder="Gán GVHD ngay…"
                  style={{ width: 200 }}
                  loading={giangViens.loading}
                  options={(giangViens.data ?? []).map((item) => ({
                    value: item.hoSo?.maGiangVien ?? '',
                    label: `${item.hoTen} (${item.hoSo?.maSoGiangVien ?? item.email})`,
                  }))}
                  onChange={(v) => void ganNhanh(record, 'maGiangVien', v)}
                />
              ) : null}
            </Space>
          ) : null}
        </div>
      ),
    },
    {
      title: 'Thời gian',
      key: 'thoiGian',
      width: 190,
      render: (_, record) => (
        <span>
          {formatDate(record.ngayBatDau)} → {formatDate(record.ngayKetThuc)}
        </span>
      ),
    },
    {
      title: 'Tiến độ',
      key: 'tienDo',
      width: 120,
      render: (_, record) => (
        <Space direction="vertical" size={0}>
          <Tag color="blue">{record.soNhatKy} nhật ký</Tag>
          <Tag color="cyan">{record.soBaiNop} bài nộp</Tag>
        </Space>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 170,
      render: (value: string, record) => (
        <Space direction="vertical" size={0}>
          <StatusTag map={TRANG_THAI_PHIEN} value={value} />
          {!record.laPhienChinh ? <Tag color="orange">Phụ — không tính điểm</Tag> : null}
        </Space>
      ),
    },
    ...(canManage || canPromote
      ? [
          {
            title: '',
            key: 'actions',
            width: 150,
            fixed: 'right' as const,
            render: (_: unknown, record: PhienOjt) => (
              <Space>
                {canManage ? (
                  <>
                    <Button size="small" title="Sửa" icon={<EditOutlined />} onClick={() => openEdit(record)} />
                    <Button
                      size="small"
                      title="Đổi trạng thái" icon={<SwapOutlined />}
                      onClick={() => {
                        statusForm.setFieldsValue({ trangThai: record.trangThai })
                        setStatusTarget(record)
                      }}
                    />
                  </>
                ) : null}
                {canPromote && !record.laPhienChinh ? (
                  <Button
                    size="small"
                    loading={saving}
                    onClick={() => void datPhienChinh(record)}
                  >
                    Đặt làm phiên chính
                  </Button>
                ) : null}
              </Space>
            ),
          },
        ]
      : []),
  ]

  return (
    <div>
      <PageHeader
        title="Phiên thực tập"
        description="Mỗi sinh viên được tiếp nhận sẽ có một phiên thực tập tại doanh nghiệp, gắn giảng viên hướng dẫn và mentor."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {canManage ? (
              <Space wrap>
                <Button icon={<ImportOutlined />} onClick={() => setImportOpen(true)}>
                  Import Excel
                </Button>
                <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
                  Tạo phiên
                </Button>
              </Space>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={12} md={7}>
            <Input.Search placeholder="Tên sinh viên, MSSV…" allowClear onSearch={setTuKhoa} />
          </Col>
          <Col xs={12} sm={6} md={5}>
            <Select
              allowClear
              placeholder="Đợt thực tập"
              style={{ width: '100%' }}
              value={maDot}
              onChange={setMaDot}
              loading={dots.loading}
              options={(dots.data ?? []).map((item) => ({ value: item.maDot, label: item.tenDot }))}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Select
              allowClear
              placeholder="Trạng thái"
              style={{ width: '100%' }}
              value={trangThai}
              onChange={setTrangThai}
              options={optionsOf(TRANG_THAI_PHIEN)}
            />
          </Col>
          <Col>
            <Tag color="blue">Tổng: {list.total}</Tag>
          </Col>
        </Row>

        <DataTable
          list={list}
          columns={columns}
          rowKey="maPhien"
          scrollX={990}
          emptyText="Chưa có phiên thực tập nào"
          renderMobileCard={(r) => (
            <div>
              <div style={{ fontWeight: 600 }}>{r.hoTenSinhVien ?? r.maSinhVien}</div>
              <div className="ojt-muted">
                {r.maSoSinhVien ?? '—'} · {r.lop ?? '—'} · {r.tenDot ?? r.maDot}
              </div>
              <div>Doanh nghiệp: {r.tenDoanhNghiep ?? r.maDoanhNghiep}</div>
              <div className="ojt-muted">
                Mentor: {r.tenNhanVien ?? 'Chưa gán'} · GV: {r.tenGiangVien ?? 'Chưa gán'}
              </div>
              <div>
                {formatDate(r.ngayBatDau)} → {formatDate(r.ngayKetThuc)} · {r.soNhatKy} nhật ký · {r.soBaiNop} bài nộp
              </div>
              <div style={{ marginTop: 6 }}>
                <StatusTag map={TRANG_THAI_PHIEN} value={r.trangThai} />{' '}
                {!r.laPhienChinh ? <Tag color="orange">Phụ — không tính điểm</Tag> : null}
              </div>
              {canManage || canPromote ? (
                <Space wrap style={{ marginTop: 8 }}>
                  {canManage ? (
                    <>
                      <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(r)}>
                        Sửa
                      </Button>
                      <Button
                        size="small"
                        icon={<SwapOutlined />}
                        onClick={() => {
                          statusForm.setFieldsValue({ trangThai: r.trangThai })
                          setStatusTarget(r)
                        }}
                      >
                        Đổi trạng thái
                      </Button>
                    </>
                  ) : null}
                  {canPromote && !r.laPhienChinh ? (
                    <Button size="small" loading={saving} onClick={() => void datPhienChinh(r)}>
                      Đặt làm phiên chính
                    </Button>
                  ) : null}
                </Space>
              ) : null}
            </div>
          )}
        />
      </Card>

      <Modal
        open={formOpen}
        title={editing ? 'Cập nhật phiên thực tập' : 'Tạo phiên thực tập'}
        okText="Lưu"
        cancelText="Hủy"
        width="min(760px, calc(100vw - 32px))"
        confirmLoading={saving}
        onCancel={() => setFormOpen(false)}
        onOk={() => form.submit()}
        forceRender
      >
        <Form<PhienFormValues> form={form} layout="vertical" onFinish={submit}>
          <Row gutter={12}>
            <Col xs={24} md={12}>
              <Form.Item name="maDot" label="Đợt thực tập" rules={[{ required: true, message: 'Chọn đợt.' }]}>
                <Select
                  disabled={Boolean(editing)}
                  options={(dots.data ?? []).map((item) => ({ value: item.maDot, label: item.tenDot }))}
                />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="maSinhVien" label="Sinh viên" rules={[{ required: true, message: 'Chọn sinh viên.' }]}>
                <Select
                  disabled={Boolean(editing)}
                  showSearch
                  optionFilterProp="label"
                  loading={sinhViens.loading}
                  options={(sinhViens.data ?? []).map((item) => ({
                    value: item.hoSo?.maSinhVien ?? '',
                    label: `${item.hoTen} (${item.hoSo?.maSoSinhVien ?? item.email})`,
                  }))}
                />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={12}>
            <Col xs={24} md={12}>
              <Form.Item name="maDoanhNghiep" label="Doanh nghiệp" rules={[{ required: true, message: 'Chọn doanh nghiệp.' }]}>
                <Select
                  showSearch
                  optionFilterProp="label"
                  loading={doanhNghieps.loading}
                  placeholder="Chọn doanh nghiệp (từ bài tuyển dụng)"
                  options={(doanhNghieps.data ?? []).map((item) => ({
                    value: item.maDoanhNghiep,
                    label: item.tenDoanhNghiep,
                  }))}
                />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="maNhanVien" label="Mentor tại doanh nghiệp">
                <Select
                  allowClear
                  showSearch
                  optionFilterProp="label"
                  loading={nhanViens.loading}
                  options={(nhanViens.data ?? []).map((item) => ({
                    value: item.hoSo?.maNhanVien ?? '',
                    label: `${item.hoTen} — ${item.hoSo?.tenDoanhNghiep ?? item.email}`,
                  }))}
                />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={12}>
            <Col xs={24} md={12}>
              <Form.Item name="maGiangVien" label="Giảng viên hướng dẫn">
                <Select
                  allowClear
                  showSearch
                  optionFilterProp="label"
                  loading={giangViens.loading}
                  options={(giangViens.data ?? []).map((item) => ({
                    value: item.hoSo?.maGiangVien ?? '',
                    label: `${item.hoTen} (${item.hoSo?.maSoGiangVien ?? item.email})`,
                  }))}
                />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="viTriThucTap" label="Vị trí thực tập">
                <Input placeholder="Thực tập sinh Backend" maxLength={100} />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={12}>
            {/* Đợt 0: ẩn ô nhập thời gian thực tập trên form phiên (giữ field/API + giá trị cũ khi sửa phiên). */}
            <Form.Item name="thoiGian" hidden>
              <DatePicker.RangePicker format="DD/MM/YYYY" />
            </Form.Item>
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
        title={`Đổi trạng thái: ${statusTarget?.hoTenSinhVien ?? ''}`}
        okText="Cập nhật"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setStatusTarget(null)}
        onOk={() => statusForm.submit()}
        forceRender
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Đang thực tập → Hoàn thành / Rút / Bảo lưu / Ngừng. Rút hoặc ngừng bắt buộc nhập lý do."
        />
        <Form form={statusForm} layout="vertical" onFinish={submitStatus}>
          <Form.Item name="trangThai" label="Trạng thái mới" rules={[{ required: true, message: 'Chọn trạng thái.' }]}>
            <Select options={optionsOf(TRANG_THAI_PHIEN)} />
          </Form.Item>
          <Form.Item name="lyDoNghi" label="Lý do (bắt buộc khi rút/ngừng)">
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>
          <Form.Item name="ngayNghi" label="Ngày nghỉ">
            <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
          </Form.Item>
        </Form>
      </Modal>

      <ImportPhienOjtModal
        open={importOpen}
        onClose={() => setImportOpen(false)}
        onDone={() => {
          list.reload()
          doanhNghieps.reload()
        }}
        dots={dots.data ?? []}
        giangViens={giangViens.data ?? []}
        doanhNghieps={doanhNghieps.data ?? []}
        maDotMacDinh={maDot}
      />
    </div>
  )
}
