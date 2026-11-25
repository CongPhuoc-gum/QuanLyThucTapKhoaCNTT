import { EditOutlined, LockOutlined, PlusOutlined, ReloadOutlined, UnlockOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Col,
  Descriptions,
  Drawer,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Select,
  Space,
  Tag,
  Tooltip,
} from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_KHOA_DIEM, XEP_LOAI, optionsOf } from '../constants/labels'
import { formatDateTime, formatScore } from '../lib/format'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_QUAN_LY } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { DiemTongKet, DotOjt, PhienOjt } from '../types/models'

/** Điểm tổng kết P4.4–P4.6: giảng viên chốt/ghi đè, giáo vụ khóa (công bố) và mở khóa. */
export function DiemTongKetPage() {
  const { user, hasRole } = useAuth()
  const { message } = AntdApp.useApp()

  const canChot = hasRole(R.GiangVien, R.Admin)
  const canKhoa = hasRole(...R_QUAN_LY)

  // Chỉ giảng viên phụ trách phiên (hoặc Admin) được ghi đè điểm của dòng đó
  const coTheChot = (record: DiemTongKet) =>
    hasRole(R.Admin) ||
    (hasRole(R.GiangVien) && Boolean(record.maGiangVien) && record.maGiangVien === user?.maGiangVien)

  const [maDot, setMaDot] = useState<string | undefined>(undefined)
  const [xepLoai, setXepLoai] = useState<string | undefined>(undefined)
  const [trangThaiKhoa, setTrangThaiKhoa] = useState<string | undefined>(undefined)
  const [saving, setSaving] = useState(false)

  const [detail, setDetail] = useState<DiemTongKet | null>(null)

  const [chotOpen, setChotOpen] = useState(false)
  const [chotForm] = Form.useForm<{ maPhien: string }>()

  const [adjustTarget, setAdjustTarget] = useState<DiemTongKet | null>(null)
  const [adjustForm] = Form.useForm<{ diemTongDieuChinh?: number | null; lyDoSuaDiem?: string }>()

  const [lockTarget, setLockTarget] = useState<DiemTongKet | null>(null)
  const [lockForm] = Form.useForm<{ ghiChu?: string }>()

  const dots = useAsync(() => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items), [])
  const phiens = useAsync(async () => {
    if (!chotOpen) return [] as PhienOjt[]
    return http
      .get<PagedResult<PhienOjt>>('/phien-ojt', { page: 1, pageSize: 300, maDot })
      .then((r) => r.items)
  }, [chotOpen, maDot])

  const list = usePagedList<DiemTongKet>(
    (page, pageSize) =>
      http.get<PagedResult<DiemTongKet>>('/diem-tong-ket', { page, pageSize, maDot, xepLoai, trangThaiKhoa }),
    [maDot, xepLoai, trangThaiKhoa],
  )

  const submitChot = async (values: { maPhien: string }) => {
    setSaving(true)
    try {
      await http.post('/diem-tong-ket/chot', { maPhien: values.maPhien })
      message.success('Đã chốt điểm tổng kết')
      setChotOpen(false)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const submitAdjust = async (values: { diemTongDieuChinh?: number | null; lyDoSuaDiem?: string }) => {
    if (!adjustTarget) return
    setSaving(true)
    try {
      await http.patch(`/diem-tong-ket/${adjustTarget.maDiem}/dieu-chinh`, {
        diemTongDieuChinh: values.diemTongDieuChinh ?? null,
        lyDoSuaDiem: values.lyDoSuaDiem?.trim() || null,
      })
      message.success('Đã cập nhật điều chỉnh điểm')
      setAdjustTarget(null)
      setDetail(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const submitLock = async (values: { ghiChu?: string }) => {
    if (!lockTarget) return
    setSaving(true)
    try {
      const url =
        lockTarget.trangThaiKhoa === 'DaKhoa'
          ? `/diem-tong-ket/${lockTarget.maDiem}/mo-khoa`
          : `/diem-tong-ket/${lockTarget.maDiem}/khoa`
      await http.patch(url, { ghiChu: values.ghiChu?.trim() || null })
      message.success(lockTarget.trangThaiKhoa === 'DaKhoa' ? 'Đã mở khóa điểm' : 'Đã khóa và công bố điểm')
      setLockTarget(null)
      setDetail(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const columns: TableColumnsType<DiemTongKet> = [
    {
      title: 'Sinh viên',
      key: 'sv',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTenSinhVien ?? record.maSinhVien}</div>
          <div className="ojt-muted">
            {record.maSoSinhVien ?? '—'} · {record.lop ?? '—'} · {record.tenDot ?? record.maDot}
          </div>
        </div>
      ),
    },
    { title: 'Giảng viên', dataIndex: 'tenGiangVien', width: 160, render: (v: string | null) => v ?? '—' },
    {
      title: 'Điểm thành phần',
      key: 'thanhPhan',
      width: 190,
      render: (_, record) => (
        <div style={{ fontSize: 12 }}>
          <div>
            DN ({record.trongSoDoanhNghiep}%): {formatScore(record.diemThucTap)}
          </div>
          <div>
            GV ({record.trongSoGiangVien}%): {formatScore(record.diemSanPham)}
          </div>
        </div>
      ),
    },
    {
      title: 'Tổng',
      key: 'tong',
      width: 170,
      render: (_, record) => (
        <div>
          <Tag color="blue">Tự động: {formatScore(record.diemTongTuDong)}</Tag>
          {record.diemTongDieuChinh !== null ? (
            <div style={{ marginTop: 4 }}>
              <Tag color="purple">Điều chỉnh: {formatScore(record.diemTongDieuChinh)}</Tag>
            </div>
          ) : null}
          <div style={{ marginTop: 4, fontWeight: 700 }}>Cuối: {formatScore(record.diemCuoiCung)}</div>
        </div>
      ),
    },
    {
      title: 'Xếp loại',
      dataIndex: 'xepLoai',
      width: 130,
      render: (value: string | null) => (value ? <StatusTag map={XEP_LOAI} value={value} /> : '—'),
    },
    {
      title: 'Công bố',
      dataIndex: 'trangThaiKhoa',
      width: 130,
      render: (value: string) => <StatusTag map={TRANG_THAI_KHOA_DIEM} value={value} />,
    },
    {
      title: '',
      key: 'actions',
      width: 230,
      render: (_, record) => (
        <Space wrap>
          <Button size="small" onClick={() => setDetail(record)}>
            Chi tiết
          </Button>
          {coTheChot(record) && record.trangThaiKhoa !== 'DaKhoa' ? (
            <Tooltip title="Ghi đè điểm tổng kết (kèm lý do)">
              <Button
                size="small"
                icon={<EditOutlined />}
                onClick={() => {
                  adjustForm.setFieldsValue({
                    diemTongDieuChinh: record.diemTongDieuChinh ?? record.diemTongTuDong ?? undefined,
                    lyDoSuaDiem: record.lyDoSuaDiem ?? undefined,
                  })
                  setDetail(null)
                  setAdjustTarget(record)
                }}
              />
            </Tooltip>
          ) : null}
          {canKhoa ? (
            <Tooltip title={record.trangThaiKhoa === 'DaKhoa' ? 'Mở khóa để sửa/chốt lại điểm' : 'Khóa điểm và công bố cho sinh viên'}>
              <Button
                size="small"
                type={record.trangThaiKhoa === 'DaKhoa' ? 'default' : 'primary'}
                icon={record.trangThaiKhoa === 'DaKhoa' ? <UnlockOutlined /> : <LockOutlined />}
                onClick={() => {
                  lockForm.setFieldsValue({ ghiChu: undefined })
                  setDetail(null)
                  setLockTarget(record)
                }}
              />
            </Tooltip>
          ) : null}
        </Space>
      ),
    },
  ]

  return (
    <div>
      <PageHeader
        title="Điểm tổng kết"
        description="Giảng viên chốt điểm sau khi đủ 2 phiếu chấm; giáo vụ khóa để công bố cho sinh viên xem."
        extra={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {canChot ? (
              <Button
                type="primary"
                icon={<PlusOutlined />}
                onClick={() => {
                  chotForm.resetFields()
                  setChotOpen(true)
                }}
              >
                Chốt điểm
              </Button>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={8} md={6}>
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
          <Col xs={12} sm={8} md={4}>
            <Select
              allowClear
              placeholder="Xếp loại"
              style={{ width: '100%' }}
              value={xepLoai}
              onChange={setXepLoai}
              options={optionsOf(XEP_LOAI)}
            />
          </Col>
          <Col xs={12} sm={8} md={4}>
            <Select
              allowClear
              placeholder="Trạng thái công bố"
              style={{ width: '100%' }}
              value={trangThaiKhoa}
              onChange={setTrangThaiKhoa}
              options={optionsOf(TRANG_THAI_KHOA_DIEM)}
            />
          </Col>
          <Col>
            <Tag color="blue">Tổng: {list.total}</Tag>
          </Col>
        </Row>

        <DataTable list={list} columns={columns} rowKey="maDiem" scrollX={1250} emptyText="Chưa có bảng điểm" />
      </Card>

      <Drawer open={Boolean(detail)} title="Chi tiết điểm tổng kết" width={680} onClose={() => setDetail(null)}>
        {detail ? (
          <Descriptions column={{ xs: 1, sm: 1, md: 2 }} size="small" bordered>
            <Descriptions.Item label="Sinh viên">
              {detail.hoTenSinhVien} ({detail.maSoSinhVien ?? '—'})
            </Descriptions.Item>
            <Descriptions.Item label="Lớp">{detail.lop ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Đợt">{detail.tenDot ?? detail.maDot}</Descriptions.Item>
            <Descriptions.Item label="Doanh nghiệp">{detail.tenDoanhNghiep ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Giảng viên">{detail.tenGiangVien ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Trọng số">
              DN {detail.trongSoDoanhNghiep}% / GV {detail.trongSoGiangVien}%
            </Descriptions.Item>
            <Descriptions.Item label="Điểm doanh nghiệp">{formatScore(detail.diemThucTap)}</Descriptions.Item>
            <Descriptions.Item label="Điểm sản phẩm">{formatScore(detail.diemSanPham)}</Descriptions.Item>
            <Descriptions.Item label="Điểm tự động">{formatScore(detail.diemTongTuDong)}</Descriptions.Item>
            <Descriptions.Item label="Điểm điều chỉnh">{formatScore(detail.diemTongDieuChinh)}</Descriptions.Item>
            <Descriptions.Item label="Điểm cuối cùng">
              <b>{formatScore(detail.diemCuoiCung)}</b>
            </Descriptions.Item>
            <Descriptions.Item label="Xếp loại">
              {detail.xepLoai ? <StatusTag map={XEP_LOAI} value={detail.xepLoai} /> : '—'}
            </Descriptions.Item>
            <Descriptions.Item label="Trạng thái">
              <StatusTag map={TRANG_THAI_KHOA_DIEM} value={detail.trangThaiKhoa} />
            </Descriptions.Item>
            <Descriptions.Item label="Ngày khóa">{formatDateTime(detail.ngayKhoa)}</Descriptions.Item>
            <Descriptions.Item label="Người khóa">{detail.tenNguoiKhoa ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Lý do sửa điểm" span={2}>
              {detail.lyDoSuaDiem ?? '—'}
            </Descriptions.Item>
          </Descriptions>
        ) : null}
      </Drawer>

      <Modal
        open={chotOpen}
        title="Chốt điểm tổng kết"
        okText="Chốt điểm"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setChotOpen(false)}
        onOk={() => chotForm.submit()}
        forceRender
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Chỉ chốt được khi phiên đã có đủ phiếu doanh nghiệp và phiếu giảng viên."
        />
        <Form form={chotForm} layout="vertical" onFinish={submitChot}>
          <Form.Item
            name="maPhien"
            label="Phiên thực tập"
            rules={[{ required: true, message: 'Chọn phiên.' }]}
          >
            <Select
              showSearch
              optionFilterProp="label"
              loading={phiens.loading}
              placeholder="Tìm sinh viên / phiên thực tập"
              options={(phiens.data ?? []).map((item) => ({
                value: item.maPhien,
                label: `${item.hoTenSinhVien ?? item.maSinhVien} (${item.maSoSinhVien ?? '—'}) — ${item.tenDot ?? ''}`,
              }))}
            />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={Boolean(adjustTarget)}
        title={`Điều chỉnh điểm: ${adjustTarget?.hoTenSinhVien ?? ''}`}
        okText="Lưu"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setAdjustTarget(null)}
        onOk={() => adjustForm.submit()}
        forceRender
      >
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 16 }}
          message="Ghi đè điểm tổng kết bắt buộc nhập lý do; thao tác được ghi vào nhật ký hệ thống."
        />
        <Form form={adjustForm} layout="vertical" onFinish={submitAdjust}>
          <Form.Item name="diemTongDieuChinh" label="Điểm điều chỉnh (0–100; để trống = bỏ điều chỉnh)">
            <InputNumber min={0} max={100} step={0.25} style={{ width: '100%' }} placeholder="Điểm tự động" />
          </Form.Item>
          <Form.Item
            name="lyDoSuaDiem"
            label="Lý do sửa điểm"
            rules={[{ required: true, message: 'Nhập lý do sửa điểm.' }, { max: 500 }]}
          >
            <Input.TextArea rows={3} maxLength={500} showCount />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={Boolean(lockTarget)}
        title={lockTarget?.trangThaiKhoa === 'DaKhoa' ? 'Mở khóa điểm' : 'Khóa & công bố điểm'}
        okText="Xác nhận"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setLockTarget(null)}
        onOk={() => lockForm.submit()}
        forceRender
      >
        <Alert
          type={lockTarget?.trangThaiKhoa === 'DaKhoa' ? 'warning' : 'info'}
          showIcon
          style={{ marginBottom: 16 }}
          message={
            lockTarget?.trangThaiKhoa === 'DaKhoa'
              ? 'Mở khóa để giảng viên sửa/chốt lại điểm; sinh viên sẽ không xem được cho tới khi khóa lại.'
              : 'Khóa điểm sẽ công bố cho sinh viên xem và gửi thông báo.'
          }
        />
        <Form form={lockForm} layout="vertical" onFinish={submitLock}>
          <Form.Item name="ghiChu" label="Ghi chú" rules={[{ max: 500 }]}>
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
