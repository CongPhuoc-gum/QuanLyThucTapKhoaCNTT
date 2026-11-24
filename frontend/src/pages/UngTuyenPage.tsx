import { CalendarOutlined, CheckCircleOutlined, CloseCircleOutlined, ReloadOutlined } from '@ant-design/icons'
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
  Switch,
} from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { HINH_THUC_PHONG_VAN, TRANG_THAI_UNG_TUYEN, optionsOf } from '../constants/labels'
import { formatDateTime, toIso } from '../lib/format'
import { usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_QUAN_LY } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { HoSoUngTuyen } from '../types/models'

interface MoiPvValues {
  ngayPhongVan: dayjs.Dayjs
  hinhThuc: string
  ghiChu?: string
}

interface KetQuaValues {
  tiepNhan: boolean
  lyDoTuChoi?: string
  ketQuaPhongVan?: string
}

/** Hồ sơ ứng tuyển: doanh nghiệp mời phỏng vấn / nhập kết quả, sinh viên theo dõi. */
export function UngTuyenPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const [searchParams] = useSearchParams()

  const [trangThai, setTrangThai] = useState<string | undefined>(undefined)
  const [maBai] = useState<string | undefined>(searchParams.get('maBai') ?? undefined)
  const [tuKhoa, setTuKhoa] = useState('')

  const [detail, setDetail] = useState<HoSoUngTuyen | null>(null)
  const [pvTarget, setPvTarget] = useState<HoSoUngTuyen | null>(null)
  const [resultTarget, setResultTarget] = useState<HoSoUngTuyen | null>(null)
  const [saving, setSaving] = useState(false)
  const [pvForm] = Form.useForm<MoiPvValues>()
  const [resultForm] = Form.useForm<KetQuaValues>()

  const canDecide = hasRole(R.NhanVienDN)

  const list = usePagedList<HoSoUngTuyen>(
    (page, pageSize) =>
      http.get<PagedResult<HoSoUngTuyen>>('/ung-tuyen', {
        page,
        pageSize,
        maBai,
        trangThai,
        tuKhoa: tuKhoa || undefined,
      }),
    [maBai, trangThai, tuKhoa],
  )

  const submitMoiPv = async (values: MoiPvValues) => {
    if (!pvTarget) return
    setSaving(true)
    try {
      await http.patch(`/ung-tuyen/${pvTarget.maHoSo}/moi-phong-van`, {
        ngayPhongVan: toIso(values.ngayPhongVan),
        hinhThuc: values.hinhThuc,
        ghiChu: values.ghiChu?.trim() || null,
      })
      message.success('Đã gửi lời mời phỏng vấn cho sinh viên')
      setPvTarget(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const submitKetQua = async (values: KetQuaValues) => {
    if (!resultTarget) return
    setSaving(true)
    try {
      const data = await http.patch<{ soLuongConLai: number; daGuiEmail: boolean }>(
        `/ung-tuyen/${resultTarget.maHoSo}/ket-qua`,
        {
          tiepNhan: values.tiepNhan,
          lyDoTuChoi: values.tiepNhan ? null : values.lyDoTuChoi?.trim() || null,
          ketQuaPhongVan: values.ketQuaPhongVan?.trim() || null,
        },
      )
      message.success(
        values.tiepNhan
          ? `Đã tiếp nhận sinh viên. Số lượng còn lại của bài tuyển dụng: ${data.soLuongConLai}`
          : 'Đã ghi nhận từ chối ứng viên',
      )
      setResultTarget(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const columns: TableColumnsType<HoSoUngTuyen> = [
    {
      title: 'Sinh viên',
      dataIndex: 'hoTenSinhVien',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTenSinhVien ?? record.maSinhVien}</div>
          <div className="ojt-muted">
            {record.maSoSinhVien ?? '—'} · {record.lop ?? '—'} · {record.emailSinhVien ?? ''}
          </div>
        </div>
      ),
    },
    {
      title: 'Vị trí / doanh nghiệp',
      key: 'viTri',
      render: (_, record) => (
        <div>
          <div>{record.tenViTri ?? '—'}</div>
          <div className="ojt-muted">{record.tenDoanhNghiep ?? '—'}</div>
        </div>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 130,
      render: (value: string) => <StatusTag map={TRANG_THAI_UNG_TUYEN} value={value} />,
    },
    { title: 'Ngày nộp', dataIndex: 'ngayNop', width: 150, render: (value: string | null) => formatDateTime(value) },
    {
      title: 'Phỏng vấn',
      key: 'pv',
      width: 170,
      render: (_, record) =>
        record.ngayPhongVan ? (
          <div>
            <div>{formatDateTime(record.ngayPhongVan)}</div>
            <div className="ojt-muted">{record.hinhThucPhongVan ?? ''}</div>
          </div>
        ) : (
          '—'
        ),
    },
    {
      title: '',
      key: 'actions',
      width: 210,
      render: (_, record) => (
        <Space wrap>
          <Button size="small" onClick={() => setDetail(record)}>
            Chi tiết
          </Button>
          {canDecide && record.trangThai === 'ChoDuyet' ? (
            <Button
              size="small"
              type="primary"
              icon={<CalendarOutlined />}
              onClick={() => {
                pvForm.setFieldsValue({ ngayPhongVan: dayjs().add(3, 'day').hour(9).minute(0), hinhThuc: 'ONLINE' })
                setPvTarget(record)
              }}
            >
              Mời PV
            </Button>
          ) : null}
          {canDecide && record.trangThai === 'MoiPV' ? (
            <Button
              size="small"
              type="primary"
              onClick={() => {
                resultForm.setFieldsValue({ tiepNhan: true })
                setResultTarget(record)
              }}
            >
              Kết quả
            </Button>
          ) : null}
        </Space>
      ),
    },
  ]

  return (
    <div>
      <PageHeader
        title="Hồ sơ ứng tuyển"
        description={
          hasRole(R.SinhVien)
            ? 'Các hồ sơ bạn đã nộp và kết quả xử lý từ doanh nghiệp.'
            : 'Danh sách sinh viên ứng tuyển vào bài tuyển dụng của doanh nghiệp.'
        }
        extra={
          <Button icon={<ReloadOutlined />} onClick={list.reload}>
            Làm mới
          </Button>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={12} md={8}>
            <Input.Search placeholder="Tên sinh viên, MSSV, email…" allowClear onSearch={setTuKhoa} />
          </Col>
          <Col xs={24} sm={12} md={5}>
            <Select
              allowClear
              placeholder="Trạng thái"
              style={{ width: '100%' }}
              value={trangThai}
              onChange={setTrangThai}
              options={optionsOf(TRANG_THAI_UNG_TUYEN)}
            />
          </Col>
          <Col xs={24} sm={12} md={5}>
            <Button
              disabled={!maBai}
              onClick={() => {
                window.location.href = '/ung-tuyen'
              }}
            >
              Bỏ lọc theo bài tuyển dụng
            </Button>
          </Col>
          {hasRole(...R_QUAN_LY) ? (
            <Col xs={24} sm={12} md={6}>
              <Alert type="info" showIcon message={`Tổng ${list.total} hồ sơ`} />
            </Col>
          ) : null}
        </Row>

        <DataTable list={list} columns={columns} rowKey="maHoSo" scrollX={1050} emptyText="Chưa có hồ sơ ứng tuyển" />
      </Card>

      <Modal open={Boolean(detail)} title="Chi tiết hồ sơ ứng tuyển" onCancel={() => setDetail(null)} footer={<Button onClick={() => setDetail(null)}>Đóng</Button>}>
        {detail ? (
          <Space direction="vertical" size={6} style={{ width: '100%' }}>
            <div>
              <b>{detail.hoTenSinhVien}</b> — {detail.maSoSinhVien} ({detail.lop})
            </div>
            <div>Vị trí: {detail.tenViTri}</div>
            <div>Doanh nghiệp: {detail.tenDoanhNghiep}</div>
            <div>
              Hồ sơ (CV): {detail.tieuDeHoSo ?? '—'}
              {detail.viTriMongMuon ? ` · ${detail.viTriMongMuon}` : ''}
              {detail.urlFileCv ? (
                <>
                  {' · '}
                  <a href={detail.urlFileCv} target="_blank" rel="noreferrer">
                    Xem file CV
                  </a>
                </>
              ) : null}
            </div>
            <div>
              Trạng thái: <StatusTag map={TRANG_THAI_UNG_TUYEN} value={detail.trangThai} />
            </div>
            <div>Ngày nộp: {formatDateTime(detail.ngayNop)}</div>
            <div>Phỏng vấn: {detail.ngayPhongVan ? formatDateTime(detail.ngayPhongVan) : '—'}</div>
            <div>Kết quả phỏng vấn: {detail.ketQuaPhongVan || '—'}</div>
            <div>Lý do từ chối: {detail.lyDoTuChoi || '—'}</div>
            <div>Ngày quyết định: {formatDateTime(detail.ngayQuyetDinh)}</div>
          </Space>
        ) : null}
      </Modal>

      <Modal
        open={Boolean(pvTarget)}
        title={`Mời phỏng vấn: ${pvTarget?.hoTenSinhVien ?? ''}`}
        okText="Gửi lời mời"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setPvTarget(null)}
        onOk={() => pvForm.submit()}
        forceRender
      >
        <Alert type="info" showIcon style={{ marginBottom: 16 }} message="Hệ thống gửi thông báo + email cho sinh viên." />
        <Form<MoiPvValues> form={pvForm} layout="vertical" onFinish={submitMoiPv} initialValues={{ hinhThuc: 'ONLINE' }}>
          <Form.Item name="ngayPhongVan" label="Thời gian phỏng vấn" rules={[{ required: true, message: 'Chọn thời gian.' }]}>
            <DatePicker showTime format="DD/MM/YYYY HH:mm" style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="hinhThuc" label="Hình thức" rules={[{ required: true }]}>
            <Select options={optionsOf(HINH_THUC_PHONG_VAN)} />
          </Form.Item>
          <Form.Item name="ghiChu" label="Ghi chú">
            <Input.TextArea rows={2} maxLength={500} showCount placeholder="Link phỏng vấn, địa điểm…" />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={Boolean(resultTarget)}
        title={`Kết quả phỏng vấn: ${resultTarget?.hoTenSinhVien ?? ''}`}
        okText="Lưu kết quả"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setResultTarget(null)}
        onOk={() => resultForm.submit()}
        forceRender
      >
        <Form<KetQuaValues> form={resultForm} layout="vertical" onFinish={submitKetQua} initialValues={{ tiepNhan: true }}>
          <Form.Item name="tiepNhan" label="Quyết định" valuePropName="checked">
            <Switch checkedChildren={<CheckCircleOutlined />} unCheckedChildren={<CloseCircleOutlined />} />
          </Form.Item>
          <Form.Item noStyle shouldUpdate={(prev, next) => prev.tiepNhan !== next.tiepNhan}>
            {({ getFieldValue }) =>
              getFieldValue('tiepNhan') ? (
                <Alert
                  type="success"
                  showIcon
                  style={{ marginBottom: 16 }}
                  message="Tiếp nhận sinh viên sẽ trừ 1 slot tuyển dụng của bài đăng."
                />
              ) : (
                <Form.Item name="lyDoTuChoi" label="Lý do từ chối" rules={[{ required: true, message: 'Nhập lý do từ chối.' }]}>
                  <Input.TextArea rows={2} maxLength={500} showCount />
                </Form.Item>
              )
            }
          </Form.Item>
          <Form.Item name="ketQuaPhongVan" label="Nhận xét / kết quả phỏng vấn">
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
