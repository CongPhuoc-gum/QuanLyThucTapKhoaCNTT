import { EditOutlined, EyeOutlined, PlusOutlined, ReloadOutlined, UploadOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Col,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Row,
  Select,
  Space,
  Switch,
  Tag,
  Upload,
} from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_DUYET_NHAT_KY, optionsOf } from '../constants/labels'
import { formatDateTime } from '../lib/format'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_QUAN_LY } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { NhatKyTuan, PhienOjt } from '../types/models'

interface NhatKyFormValues {
  maPhien: string
  tuan: number
  noiDungCongViec: string
  thanhTichDuoc?: string
  vanDeKhoKhan?: string
  keHoachTuanSau?: string
  urlFileKy?: string
}

interface DuyetValues {
  duyet?: boolean
  danhGia?: number
  nhanXet?: string
  lyDo?: string
}

type ActionMode = 'mentor' | 'thay' | 'giang-vien'

/** Mentor có 7 ngày để duyệt; quá hạn giảng viên mới được duyệt thay (khớp backend). */
const SO_NGAY_CHO_MENTOR = 7

function duocDuyetThay(record: NhatKyTuan): boolean {
  const moc = record.ngayNop ?? record.ngayTao
  if (!moc) return false
  return dayjs().diff(dayjs(moc), 'day') >= SO_NGAY_CHO_MENTOR
}

/** Nhật ký tuần (P3.2–P3.3): sinh viên nộp, mentor duyệt, giảng viên duyệt thay và đánh giá. */
export function NhatKyTuanPage() {
  const { hasRole, user } = useAuth()
  const { message } = AntdApp.useApp()

  // Mentor (hoặc CaHai) mới được duyệt nhật ký; HR thuần chỉ theo dõi.
  const laMentorNoiBo =
    hasRole(R.NhanVienDN) &&
    (!user?.vaiTroNoiBo || user.vaiTroNoiBo === 'Mentor' || user.vaiTroNoiBo === 'CaHai')

  const [maPhien, setMaPhien] = useState<string | undefined>(undefined)
  const [trangThaiDuyet, setTrangThaiDuyet] = useState<string | undefined>(undefined)

  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<NhatKyTuan | null>(null)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<NhatKyFormValues>()

  const [detail, setDetail] = useState<NhatKyTuan | null>(null)
  const [action, setAction] = useState<{ mode: ActionMode; record: NhatKyTuan } | null>(null)
  const [actionForm] = Form.useForm<DuyetValues>()

  const phiens = useAsync(() => http.get<PagedResult<PhienOjt>>('/phien-ojt', { page: 1, pageSize: 200 }).then((r) => r.items), [])

  const list = usePagedList<NhatKyTuan>(
    (page, pageSize) =>
      http.get<PagedResult<NhatKyTuan>>('/nhat-ky-tuan', { page, pageSize, maPhien, trangThaiDuyet }),
    [maPhien, trangThaiDuyet],
  )

  const phienCuaToiNhatKy = hasRole(R.SinhVien)
    ? ((phiens.data ?? []).find((p) => p.laPhienChinh) ?? (phiens.data ?? [])[0] ?? null)
    : null
  const nhatKysCuaToi = useAsync(async () => {
    if (!phienCuaToiNhatKy) return [] as NhatKyTuan[]
    const trang = await http.get<PagedResult<NhatKyTuan>>('/nhat-ky-tuan', {
      page: 1,
      pageSize: 200,
      maPhien: phienCuaToiNhatKy.maPhien,
    })
    return trang.items
  }, [phienCuaToiNhatKy?.maPhien])
  const banDoTheoTuan = new Map((nhatKysCuaToi.data ?? []).map((r) => [r.tuan, r]))
  const soTuanHienTai = (() => {
    const tuNgayBatDau = phienCuaToiNhatKy?.ngayBatDau
      ? Math.max(1, dayjs().diff(dayjs(phienCuaToiNhatKy.ngayBatDau), 'week') + 1)
      : 1
    const tuanLonNhatDaNop = (nhatKysCuaToi.data ?? []).reduce((m, r) => Math.max(m, r.tuan), 0)
    return Math.min(52, Math.max(tuNgayBatDau, tuanLonNhatDaNop))
  })()
  // Tuần hiện tại tính từ ngày bắt đầu phiên (có thể <= 0 nếu phiên chưa bắt đầu) — để phân biệt tuần sắp tới với tuần đã thiếu.
  const tuanHienTaiTheoPhien = phienCuaToiNhatKy?.ngayBatDau
    ? dayjs().diff(dayjs(phienCuaToiNhatKy.ngayBatDau), 'week') + 1
    : 1

  const moNopTuan = (tuan: number) => {
    if (!phienCuaToiNhatKy) return
    setEditing(null)
    form.resetFields()
    form.setFieldsValue({ tuan, maPhien: phienCuaToiNhatKy.maPhien })
    setFormOpen(true)
  }

  const openCreate = () => {
    setEditing(null)
    form.resetFields()
    form.setFieldsValue({ tuan: 1, maPhien: phiens.data?.[0]?.maPhien })
    setFormOpen(true)
  }

  const openEdit = (record: NhatKyTuan) => {
    setEditing(record)
    form.setFieldsValue({
      maPhien: record.maPhien,
      tuan: record.tuan,
      noiDungCongViec: record.noiDungCongViec ?? '',
      thanhTichDuoc: record.thanhTichDuoc ?? undefined,
      vanDeKhoKhan: record.vanDeKhoKhan ?? undefined,
      keHoachTuanSau: record.keHoachTuanSau ?? undefined,
      urlFileKy: record.urlFileKy ?? undefined,
    })
    setFormOpen(true)
  }

  const submit = async (values: NhatKyFormValues) => {
    setSaving(true)
    try {
      if (editing) {
        await http.put(`/nhat-ky-tuan/${editing.maNhatKy}`, {
          noiDungCongViec: values.noiDungCongViec.trim(),
          thanhTichDuoc: values.thanhTichDuoc?.trim() || null,
          vanDeKhoKhan: values.vanDeKhoKhan?.trim() || null,
          keHoachTuanSau: values.keHoachTuanSau?.trim() || null,
          urlFileKy: values.urlFileKy?.trim() || null,
        })
        message.success('Đã cập nhật nhật ký tuần')
      } else {
        await http.post('/nhat-ky-tuan', {
          maPhien: values.maPhien,
          tuan: values.tuan,
          noiDungCongViec: values.noiDungCongViec.trim(),
          thanhTichDuoc: values.thanhTichDuoc?.trim() || null,
          vanDeKhoKhan: values.vanDeKhoKhan?.trim() || null,
          keHoachTuanSau: values.keHoachTuanSau?.trim() || null,
          urlFileKy: values.urlFileKy?.trim() || null,
        })
        message.success('Đã nộp nhật ký tuần')
      }
      setFormOpen(false)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const remove = async (record: NhatKyTuan) => {
    try {
      await http.del(`/nhat-ky-tuan/${record.maNhatKy}`)
      message.success('Đã xóa nhật ký')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const submitAction = async (values: DuyetValues) => {
    if (!action) return
    setSaving(true)
    try {
      if (action.mode === 'mentor') {
        await http.patch(`/nhat-ky-tuan/${action.record.maNhatKy}/duyet`, {
          duyet: Boolean(values.duyet),
          danhGia: values.danhGia ?? null,
          nhanXet: values.nhanXet?.trim() || null,
        })
        message.success(values.duyet ? 'Đã duyệt nhật ký' : 'Đã từ chối nhật ký')
      } else if (action.mode === 'thay') {
        await http.patch(`/nhat-ky-tuan/${action.record.maNhatKy}/duyet-thay`, {
          danhGia: values.danhGia,
          lyDo: values.lyDo?.trim(),
        })
        message.success('Đã duyệt thay nhật ký')
      } else {
        await http.patch(`/nhat-ky-tuan/${action.record.maNhatKy}/danh-gia`, {
          danhGia: values.danhGia,
          nhanXet: values.nhanXet?.trim() || null,
        })
        message.success('Đã lưu đánh giá của giảng viên')
      }
      setAction(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const xemFileDinhKem = async (record: NhatKyTuan) => {
    try {
      const { blob } = await http.download(`/nhat-ky-tuan/${record.maNhatKy}/file`)
      window.open(URL.createObjectURL(blob), '_blank')
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const taiLenFileDinhKem = async (record: NhatKyTuan, file: File) => {
    const fd = new FormData()
    fd.append('file', file)
    try {
      await http.post(`/nhat-ky-tuan/${record.maNhatKy}/file`, fd)
      message.success('Đã tải lên file đính kèm nhật ký')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const columns: TableColumnsType<NhatKyTuan> = [
    {
      title: 'Tuần',
      dataIndex: 'tuan',
      width: 80,
      render: (value: number) => <Tag color="blue">Tuần {value}</Tag>,
    },
    {
      title: 'Sinh viên',
      dataIndex: 'hoTenSinhVien',
      render: (_, record) =>
        hasRole(R.SinhVien) ? (
          <span className="ojt-muted">{formatDateTime(record.ngayNop)}</span>
        ) : (
          <div>
            <div style={{ fontWeight: 600 }}>{record.hoTenSinhVien ?? '—'}</div>
            <div className="ojt-muted">{record.maSoSinhVien ?? ''}</div>
          </div>
        ),
    },
    {
      title: 'Nội dung công việc',
      dataIndex: 'noiDungCongViec',
      ellipsis: true,
    },
    {
      title: 'Duyệt',
      dataIndex: 'trangThaiDuyet',
      width: 130,
      render: (value: string) => <StatusTag map={TRANG_THAI_DUYET_NHAT_KY} value={value} />,
    },
    {
      title: 'Điểm',
      key: 'diem',
      width: 130,
      render: (_, record) => (
        <div style={{ fontSize: 12 }}>
          <div>Mentor: {record.danhGiaMentor ?? '—'}</div>
          <div>GV: {record.danhGiaGiangVien ?? '—'}</div>
        </div>
      ),
    },
    {
      title: '',
      key: 'actions',
      width: 300,
      fixed: 'right' as const,
      render: (_, record) => (
        <Space wrap>
          <Button size="small" onClick={() => setDetail(record)}>
            Xem
          </Button>
          {record.coFileDinhKem ? (
            <Button size="small" icon={<EyeOutlined />} onClick={() => void xemFileDinhKem(record)}>
              File
            </Button>
          ) : null}
          {hasRole(R.SinhVien) && record.trangThaiDuyet === 'ChoDuyet' ? (
            <Upload
              showUploadList={false}
              accept=".pdf,.png,.jpg,.jpeg"
              beforeUpload={(file) => {
                void taiLenFileDinhKem(record, file as File)
                return false
              }}
            >
              <Button size="small" icon={<UploadOutlined />}>
                Đính kèm
              </Button>
            </Upload>
          ) : null}
          {hasRole(R.SinhVien) && ['ChoDuyet', 'KhongDuyet'].includes(record.trangThaiDuyet) ? (
            <>
              <Button size="small" title="Sửa" icon={<EditOutlined />} onClick={() => openEdit(record)} />
              <Popconfirm title="Xóa nhật ký?" okText="Xóa" cancelText="Hủy" onConfirm={() => void remove(record)}>
                <Button size="small" danger>
                  Xóa
                </Button>
              </Popconfirm>
            </>
          ) : null}
          {record.trangThaiDuyet === 'ChoDuyet' && laMentorNoiBo ? (
            <Button
              size="small"
              type="primary"
              onClick={() => {
                actionForm.setFieldsValue({ duyet: true, danhGia: 8 })
                setAction({ mode: 'mentor', record })
              }}
            >
              Duyệt
            </Button>
          ) : null}
          {record.trangThaiDuyet === 'ChoDuyet' && hasRole(R.GiangVien) && duocDuyetThay(record) ? (
            <Button
              size="small"
              onClick={() => {
                actionForm.setFieldsValue({ danhGia: 8, lyDo: 'Mentor chưa duyệt quá 7 ngày' })
                setAction({ mode: 'thay', record })
              }}
            >
              Duyệt thay
            </Button>
          ) : null}
          {hasRole(R.GiangVien) && record.trangThaiDuyet === 'DaDuyet' ? (
            <Button
              size="small"
              onClick={() => {
                actionForm.setFieldsValue({
                  danhGia: record.danhGiaGiangVien ?? 8,
                  nhanXet: record.nhanXetGiangVien ?? undefined,
                })
                setAction({ mode: 'giang-vien', record })
              }}
            >
              Đánh giá
            </Button>
          ) : null}
        </Space>
      ),
    },
  ]

  return (
    <div>
      <PageHeader
        title="Nhật ký tuần"
        description="Sinh viên nộp nhật ký từng tuần; mentor doanh nghiệp duyệt trong 7 ngày, quá hạn giảng viên duyệt thay."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {hasRole(R.SinhVien) ? (
              <Button type="primary" icon={<PlusOutlined />} onClick={openCreate} disabled={!phiens.data?.length}>
                Nộp nhật ký
              </Button>
            ) : null}
          </Space>
        }
      />

      <Card>
        {hasRole(R.SinhVien) && phienCuaToiNhatKy ? (
          <div style={{ marginBottom: 16 }}>
            <div style={{ fontWeight: 600, marginBottom: 8 }}>
              Tiến độ nhật ký theo tuần — {phienCuaToiNhatKy.tenDot ?? ''}
            </div>
            <Space wrap>
              {Array.from({ length: soTuanHienTai }, (_, i) => i + 1).map((tuan) => {
                const banGhi = banDoTheoTuan.get(tuan)
                const mau =
                  !banGhi
                    ? undefined
                    : banGhi.trangThaiDuyet === 'DaDuyet'
                      ? 'green'
                      : banGhi.trangThaiDuyet === 'ChoDuyet'
                        ? 'blue'
                        : 'red'
                return (
                  <Tag
                    key={tuan}
                    color={mau}
                    style={{ cursor: 'pointer' }}
                    onClick={() => (banGhi ? openEdit(banGhi) : moNopTuan(tuan))}
                  >
                    Tuần {tuan}
                    {!banGhi ? (tuan > tuanHienTaiTheoPhien ? ' · sắp tới' : ' · chưa nộp') : ''}
                  </Tag>
                )
              })}
            </Space>
            <div className="ojt-muted" style={{ marginTop: 6, fontSize: 12 }}>
              Bấm vào tuần chưa nộp để nộp ngay; bấm tuần đã nộp để xem/sửa.
            </div>
          </div>
        ) : null}
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={12} md={8}>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Lọc theo phiên thực tập"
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
          <Col xs={24} sm={12} md={5}>
            <Select
              allowClear
              placeholder="Trạng thái duyệt"
              style={{ width: '100%' }}
              value={trangThaiDuyet}
              onChange={setTrangThaiDuyet}
              options={optionsOf(TRANG_THAI_DUYET_NHAT_KY)}
            />
          </Col>
          {hasRole(R.SinhVien) && !phiens.data?.length ? (
            <Col xs={24}>
              <Alert type="warning" showIcon message="Bạn chưa có phiên thực tập nên chưa thể nộp nhật ký." />
            </Col>
          ) : null}
        </Row>

        <DataTable
          list={list}
          columns={columns}
          rowKey="maNhatKy"
          scrollX={1000}
          emptyText="Chưa có nhật ký nào"
          renderMobileCard={(r) => (
            <div>
              <div style={{ fontWeight: 600 }}>
                Tuần {r.tuan} — {r.hoTenSinhVien ?? r.maSinhVien ?? '—'}
              </div>
              <div className="ojt-muted">
                {r.maSoSinhVien ?? ''} · Nộp {formatDateTime(r.ngayNop ?? r.ngayTao)}
              </div>
              {r.noiDungCongViec ? <div style={{ marginTop: 4 }}>{r.noiDungCongViec}</div> : null}
              <Space wrap style={{ marginTop: 6 }}>
                <StatusTag map={TRANG_THAI_DUYET_NHAT_KY} value={r.trangThaiDuyet} />
                <Tag>Mentor: {r.danhGiaMentor ?? '—'}</Tag>
                <Tag>GV: {r.danhGiaGiangVien ?? '—'}</Tag>
              </Space>
              <Space wrap style={{ marginTop: 8 }}>
                <Button size="small" onClick={() => setDetail(r)}>
                  Xem
                </Button>
                {hasRole(R.SinhVien) && ['ChoDuyet', 'KhongDuyet'].includes(r.trangThaiDuyet) ? (
                  <>
                    <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(r)}>
                      Sửa
                    </Button>
                    <Popconfirm title="Xóa nhật ký?" okText="Xóa" cancelText="Hủy" onConfirm={() => void remove(r)}>
                      <Button size="small" danger>
                        Xóa
                      </Button>
                    </Popconfirm>
                  </>
                ) : null}
                {r.trangThaiDuyet === 'ChoDuyet' && laMentorNoiBo ? (
                  <Button
                    size="small"
                    type="primary"
                    onClick={() => {
                      actionForm.setFieldsValue({ duyet: true, danhGia: 8 })
                      setAction({ mode: 'mentor', record: r })
                    }}
                  >
                    Duyệt
                  </Button>
                ) : null}
                {r.trangThaiDuyet === 'ChoDuyet' && hasRole(R.GiangVien) && duocDuyetThay(r) ? (
                  <Button
                    size="small"
                    onClick={() => {
                      actionForm.setFieldsValue({ danhGia: 8, lyDo: 'Mentor chưa duyệt quá 7 ngày' })
                      setAction({ mode: 'thay', record: r })
                    }}
                  >
                    Duyệt thay
                  </Button>
                ) : null}
              </Space>
            </div>
          )}
        />
      </Card>

      <Modal
        open={formOpen}
        title={editing ? `Sửa nhật ký tuần ${editing.tuan}` : 'Nộp nhật ký tuần'}
        okText="Lưu"
        cancelText="Hủy"
        width="min(720px, calc(100vw - 32px))"
        confirmLoading={saving}
        onCancel={() => setFormOpen(false)}
        onOk={() => form.submit()}
        forceRender
      >
        <Form<NhatKyFormValues> form={form} layout="vertical" onFinish={submit}>
          <Row gutter={12}>
            <Col xs={24} md={16}>
              <Form.Item name="maPhien" label="Phiên thực tập" rules={[{ required: true, message: 'Chọn phiên.' }]}>
                <Select
                  disabled={Boolean(editing)}
                  showSearch
                  optionFilterProp="label"
                  loading={phiens.loading}
                  options={(phiens.data ?? []).map((item) => ({
                    value: item.maPhien,
                    label: `${item.hoTenSinhVien ?? item.maSinhVien} — ${item.tenDoanhNghiep ?? ''}`,
                  }))}
                />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item
                name="tuan"
                label="Tuần thực tập (1–20)"
                rules={[{ required: true, message: 'Nhập tuần.' }]}
              >
                <InputNumber
                  min={1}
                  max={20}
                  step={1}
                  precision={0}
                  style={{ width: '100%' }}
                  disabled={Boolean(editing)}
                />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item
            name="noiDungCongViec"
            label="Nội dung công việc"
            rules={[{ required: true, message: 'Nhập nội dung công việc.' }, { max: 2000 }]}
          >
            <Input.TextArea rows={4} maxLength={2000} showCount />
          </Form.Item>
          <Form.Item name="thanhTichDuoc" label="Thành tích đạt được">
            <Input.TextArea rows={2} maxLength={1000} showCount />
          </Form.Item>
          <Form.Item name="vanDeKhoKhan" label="Vấn đề khó khăn">
            <Input.TextArea rows={2} maxLength={1000} showCount />
          </Form.Item>
          <Form.Item name="keHoachTuanSau" label="Kế hoạch tuần sau">
            <Input.TextArea rows={2} maxLength={1000} showCount />
          </Form.Item>
          <Form.Item name="urlFileKy" label="Đường dẫn file ký (tùy chọn)">
            <Input placeholder="https://…" maxLength={255} />
          </Form.Item>
        </Form>
      </Modal>

      <Modal open={Boolean(detail)} title={`Nhật ký tuần ${detail?.tuan ?? ''}`} onCancel={() => setDetail(null)} footer={<Button onClick={() => setDetail(null)}>Đóng</Button>} width={680}>
        {detail ? (
          <div>
            <Space wrap style={{ marginBottom: 12 }}>
              <StatusTag map={TRANG_THAI_DUYET_NHAT_KY} value={detail.trangThaiDuyet} />
              {detail.laDuyetThay ? <Tag color="purple">Duyệt thay</Tag> : null}
              <span className="ojt-muted">Nộp: {formatDateTime(detail.ngayNop)}</span>
            </Space>
            <p className="ojt-pre-wrap"><b>Nội dung:</b> {detail.noiDungCongViec}</p>
            <p className="ojt-pre-wrap"><b>Thành tích:</b> {detail.thanhTichDuoc || '—'}</p>
            <p className="ojt-pre-wrap"><b>Khó khăn:</b> {detail.vanDeKhoKhan || '—'}</p>
            <p className="ojt-pre-wrap"><b>Kế hoạch tuần sau:</b> {detail.keHoachTuanSau || '—'}</p>
            <p>
              <b>Mentor:</b> {detail.danhGiaMentor ?? '—'} {detail.nhanXetMentor ? `— ${detail.nhanXetMentor}` : ''}
            </p>
            <p>
              <b>Giảng viên:</b> {detail.danhGiaGiangVien ?? '—'} {detail.nhanXetGiangVien ? `— ${detail.nhanXetGiangVien}` : ''}
            </p>
            {detail.lyDoDuyetThay ? <p><b>Lý do duyệt thay:</b> {detail.lyDoDuyetThay}</p> : null}
          </div>
        ) : null}
      </Modal>

      <Modal
        open={Boolean(action)}
        title={
          action?.mode === 'mentor'
            ? 'Duyệt nhật ký (mentor)'
            : action?.mode === 'thay'
              ? 'Duyệt thay (giảng viên)'
              : 'Đánh giá của giảng viên'
        }
        okText="Lưu"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setAction(null)}
        onOk={() => actionForm.submit()}
        forceRender
      >
        <Form<DuyetValues> form={actionForm} layout="vertical" onFinish={submitAction}>
          {action?.mode === 'mentor' ? (
            <Form.Item name="duyet" label="Quyết định" valuePropName="checked">
              <Switch checkedChildren="Duyệt" unCheckedChildren="Không duyệt" />
            </Form.Item>
          ) : null}

          <Form.Item
            name="danhGia"
            label="Điểm đánh giá (1–10)"
            rules={[{ required: true, message: 'Nhập điểm đánh giá.' }]}
          >
            <InputNumber
              min={1}
              max={10}
              step={1}
              precision={0}
              style={{ width: '100%' }}
              placeholder="Điểm nguyên từ 1 đến 10"
            />
          </Form.Item>

          {action?.mode === 'thay' ? (
            <>
              <Form.Item label="Lý do nhanh">
                <Select
                  allowClear
                  placeholder="Chọn lý do có sẵn (hoặc nhập tay bên dưới)"
                  options={[
                    { value: 'Mentor chưa duyệt quá 7 ngày', label: 'Mentor chưa duyệt quá 7 ngày' },
                    { value: 'Mentor cần GV xác nhận thay', label: 'Mentor cần GV xác nhận thay' },
                    { value: 'Sinh viên sắp hết hạn nộp báo cáo', label: 'Sinh viên sắp hết hạn nộp báo cáo' },
                  ]}
                  onChange={(v) => v && actionForm.setFieldValue('lyDo', v)}
                />
              </Form.Item>
              {action.record ? (
                <Alert
                  type="info"
                  showIcon
                  style={{ marginBottom: 12 }}
                  message={`Nhật ký nộp ${formatDateTime(action.record.ngayNop ?? action.record.ngayTao)} — đã chờ ${dayjs().diff(dayjs(action.record.ngayNop ?? action.record.ngayTao), 'day')} ngày (quá mốc mentor 7 ngày).`}
                />
              ) : null}
              <Form.Item name="lyDo" label="Lý do duyệt thay" rules={[{ required: true, message: 'Nhập lý do.' }]}>
                <Input.TextArea rows={2} maxLength={500} showCount />
              </Form.Item>
            </>
          ) : (
            <Form.Item name="nhanXet" label="Nhận xét">
              <Input.TextArea rows={3} maxLength={500} showCount />
            </Form.Item>
          )}

          {!hasRole(...R_QUAN_LY) && action?.mode === 'mentor' ? (
            <Alert type="info" showIcon message="Điểm của mentor chỉ là đề xuất; giảng viên quyết định điểm tổng kết." />
          ) : null}
        </Form>
      </Modal>
    </div>
  )
}
