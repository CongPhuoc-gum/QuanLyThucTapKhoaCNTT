import { DownloadOutlined, EditOutlined, LockOutlined, PlusOutlined, ReloadOutlined, UnlockOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Button, Card, Col, Descriptions, Form, Input, InputNumber, Modal, Row, Select, Space, Statistic, Switch, Tag, Tooltip } from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_KHOA_DIEM, XEP_LOAI, optionsOf } from '../constants/labels'
import { formatDateTime, formatScore } from '../lib/format'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_KHOA_DIEM, R_XEM_TOAN_BO } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { DiemTongKet, DotOjt, PhienOjt, ThanhPhanDiem, ThongKeDiem } from '../types/models'

/** Điểm tổng kết P4.4–P4.6: giảng viên chốt/ghi đè, Trưởng khoa khóa (công bố) và mở khóa. */
export function DiemTongKetPage() {
  const { user, hasRole } = useAuth()
  const { message } = AntdApp.useApp()

  const canChot = hasRole(R.GiangVien, R.Admin)
  const canKhoa = hasRole(...R_KHOA_DIEM)

  // Chỉ giảng viên phụ trách phiên (hoặc Admin) được ghi đè điểm của dòng đó
  const coTheChot = (record: DiemTongKet) =>
    hasRole(R.Admin) ||
    (hasRole(R.GiangVien) && Boolean(record.maGiangVien) && record.maGiangVien === user?.maGiangVien)

  const [searchParams] = useSearchParams()
  const [maDot, setMaDot] = useState<string | undefined>(() => searchParams.get('maDot') ?? undefined)
  const [xepLoai, setXepLoai] = useState<string | undefined>(undefined)
  const [anNhomW, setAnNhomW] = useState(true)
  const [trangThaiKhoa, setTrangThaiKhoa] = useState<string | undefined>(undefined)
  const [saving, setSaving] = useState(false)

  const [detail, setDetail] = useState<DiemTongKet | null>(null)

  const [chotOpen, setChotOpen] = useState(false)
  const [chotForm] = Form.useForm<{ maPhien: string }>()

  const [adjustTarget, setAdjustTarget] = useState<DiemTongKet | null>(null)
  const [adjustForm] = Form.useForm<{ diemTongDieuChinh?: number | null; lyDoSuaDiem?: string }>()

  const [lockTarget, setLockTarget] = useState<DiemTongKet | null>(null)
  const [lockForm] = Form.useForm<{ ghiChu?: string }>()

  const [nhapTarget, setNhapTarget] = useState<{ record: DiemTongKet; thanhPhan: ThanhPhanDiem } | null>(null)
  const [nhapForm] = Form.useForm<{ diem: number; ghiChu?: string }>()

  const thanhPhanCuaDot = useAsync(async () => {
    if (!maDot) return [] as ThanhPhanDiem[]
    return http.get<ThanhPhanDiem[]>(`/dot/${maDot}/thanh-phan-diem`)
  }, [maDot])
  const cacThanhPhan = thanhPhanCuaDot.data ?? []

  // Ma trận nhập điểm thành phần ở UI (backend vẫn kiểm): lõi đầu + hội đồng không nhập tại đây.
  const coTheNhapThanhPhan = (tp: ThanhPhanDiem, record: DiemTongKet) => {
    if (record.trangThaiKhoa === 'DaKhoa') return false
    const dauDn = cacThanhPhan.find((t) => t.loaiNguoiCham === 'DoanhNghiep')
    const dauGv = cacThanhPhan.find((t) => t.loaiNguoiCham === 'GiangVienHD')
    if (tp.maThanhPhanDiem === dauDn?.maThanhPhanDiem || tp.maThanhPhanDiem === dauGv?.maThanhPhanDiem) return false
    if (tp.loaiNguoiCham === 'HoiDong') return false
    if (tp.loaiNguoiCham === 'TruongBoMon') return hasRole(R.TrungBoMon, R.Admin)
    if (tp.loaiNguoiCham === 'GiangVienHD') return hasRole(R.GiangVien) || hasRole(R.Admin)
    if (tp.loaiNguoiCham === 'DoanhNghiep') {
      return hasRole(R.NhanVienDN) && (user?.vaiTroNoiBo === 'Mentor' || user?.vaiTroNoiBo === 'CaHai')
    }
    return false
  }

  const submitNhapThanhPhan = async (values: { diem: number; ghiChu?: string }) => {
    if (!nhapTarget) return
    setSaving(true)
    try {
      await http.put(
        `/diem-tong-ket/${nhapTarget.record.maDiem}/thanh-phan/${nhapTarget.thanhPhan.maThanhPhanDiem}`,
        { diem: values.diem, ghiChu: values.ghiChu?.trim() || null },
      )
      message.success('Đã lưu điểm thành phần')
      setNhapTarget(null)
      nhapForm.resetFields()
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const dots = useAsync(() => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items), [])
  const phiens = useAsync(async () => {
    if (!chotOpen) return [] as PhienOjt[]
    return http
      .get<PagedResult<PhienOjt>>('/phien-ojt', { page: 1, pageSize: 300, maDot })
      .then((r) => r.items)
  }, [chotOpen, maDot])

  const thongKe = useAsync(async () => {
    if (!maDot) return null
    return http.get<ThongKeDiem>('/diem-tong-ket/thong-ke', { maDot })
  }, [maDot])

  const [dangXuatExcel, setDangXuatExcel] = useState(false)
  const xuatExcel = async () => {
    if (!maDot) return
    setDangXuatExcel(true)
    try {
      const { blob, fileName } = await http.download('/diem-tong-ket/xuat-excel', { maDot })
      const url = URL.createObjectURL(blob)
      const link = document.createElement('a')
      link.href = url
      link.download = fileName
      link.click()
      URL.revokeObjectURL(url)
      message.success('Đã xuất bảng điểm Excel')
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setDangXuatExcel(false)
    }
  }
  const canXuatExcel = hasRole(...R_XEM_TOAN_BO)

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
      width: 220,
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTenSinhVien ?? record.maSinhVien}</div>
          <div className="ojt-muted">
            {record.maSoSinhVien ?? '—'} · {record.lop ?? '—'} · {record.tenDot ?? record.maDot}
          </div>
        </div>
      ),
    },
    { title: 'Giảng viên', dataIndex: 'tenGiangVien', width: 125, render: (v: string | null) => v ?? '—' },
    ...(cacThanhPhan.length > 0
      ? cacThanhPhan.map((tp) => ({
          title: `${tp.tenThanhPhan} (${tp.trongSo}%)`,
          key: `tp-${tp.maThanhPhanDiem}`,
          width: 135,
          render: (_: unknown, record: DiemTongKet) => {
            const diem = record.diemThanhPhan?.find((t) => t.maThanhPhan === tp.maThanhPhanDiem)?.diem ?? null
            return (
              <Space direction="vertical" size={2}>
                <span>{formatScore(diem)}</span>
                {coTheNhapThanhPhan(tp, record) ? (
                  <Button
                    size="small"
                    onClick={() => {
                      nhapForm.setFieldsValue({ diem: diem ?? undefined, ghiChu: undefined })
                      setNhapTarget({ record, thanhPhan: tp })
                    }}
                  >
                    Nhập điểm
                  </Button>
                ) : null}
              </Space>
            )
          },
        }))
      : [
          {
            title: 'Điểm thành phần',
            key: 'thanhPhan',
            width: 140,
            render: (_: unknown, record: DiemTongKet) => (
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
        ]),
    {
      title: 'Tổng',
      key: 'tong',
      width: 140,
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
      width: 115,
      render: (value: string | null) => (value ? <StatusTag map={XEP_LOAI} value={value} /> : '—'),
    },
    {
      title: 'Công bố',
      dataIndex: 'trangThaiKhoa',
      width: 115,
      render: (value: string) => <StatusTag map={TRANG_THAI_KHOA_DIEM} value={value} />,
    },
    {
      title: '',
      key: 'actions',
      width: 165,
      fixed: 'right',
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
        description="Giảng viên chốt điểm sau khi đủ 2 phiếu chấm; Trưởng khoa khóa để công bố cho sinh viên xem."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {canXuatExcel ? (
              <Button icon={<DownloadOutlined />} loading={dangXuatExcel} onClick={() => void xuatExcel()} disabled={!maDot}>
                Xuất Excel tổng hợp
              </Button>
            ) : null}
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
          <Col>
            <label style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
              <Switch size="small" checked={anNhomW} onChange={setAnNhomW} />
              Ẩn SV rút/ngừng (W)
            </label>
          </Col>
        </Row>

        {thongKe.data ? (
          <div style={{ marginBottom: 16 }}>
            <Row gutter={12}>
              <Col xs={12} sm={6} md={4}>
                <Statistic title="Tổng bản ghi" value={thongKe.data.tongSoBanGhi} />
              </Col>
              <Col xs={12} sm={6} md={4}>
                <Statistic title="Đã công bố" value={thongKe.data.daKhoa} />
              </Col>
              <Col xs={12} sm={6} md={4}>
                <Statistic title="Chưa đủ điểm" value={thongKe.data.chuaDuDiem} />
              </Col>
              <Col xs={12} sm={6} md={4}>
                <Statistic title="TB đã công bố" value={thongKe.data.diemTrungBinhCuaDaKhoa ?? '—'} />
              </Col>
              <Col xs={12} sm={6} md={4}>
                <Statistic title="Thấp nhất (đã công bố)" value={thongKe.data.diemThapNhat ?? '—'} />
              </Col>
              <Col xs={12} sm={6} md={4}>
                <Statistic title="Cao nhất (đã công bố)" value={thongKe.data.diemCaoNhat ?? '—'} />
              </Col>
            </Row>
            <Space wrap style={{ marginTop: 8 }}>
              {Object.entries(thongKe.data.phanBoXepLoai).map(([k, v]) => (
                <Tag key={k} color={v > 0 ? 'blue' : 'default'}>
                  {XEP_LOAI[k]?.label ?? k}: {v}
                </Tag>
              ))}
            </Space>
          </div>
        ) : null}

        <DataTable
          list={anNhomW && xepLoai !== 'W' ? { ...list, items: list.items.filter((d) => d.xepLoai !== 'W') } : list}
          columns={columns}
          rowKey="maDiem"
          emptyText="Chưa có bảng điểm"
          renderMobileCard={(r) => (
            <div>
              <div style={{ fontWeight: 600 }}>{r.hoTenSinhVien ?? r.maSinhVien}</div>
              <div className="ojt-muted">
                {r.maSoSinhVien ?? '—'} · {r.tenDot ?? r.maDot} · GV: {r.tenGiangVien ?? '—'}
              </div>
              <div>
                DN ({r.trongSoDoanhNghiep}%): {formatScore(r.diemThucTap)} · GV ({r.trongSoGiangVien}%):{' '}
                {formatScore(r.diemSanPham)}
              </div>
              <div>
                Tự động: {formatScore(r.diemTongTuDong)} · Cuối: <b>{formatScore(r.diemCuoiCung)}</b>
              </div>
              <Space wrap style={{ marginTop: 6 }}>
                {r.xepLoai ? <StatusTag map={XEP_LOAI} value={r.xepLoai} /> : null}
                <Tag color={r.trangThaiKhoa === 'DaKhoa' ? 'green' : 'gold'}>
                  {r.trangThaiKhoa === 'DaKhoa' ? 'Đã công bố' : 'Chưa công bố'}
                </Tag>
                <Button size="small" onClick={() => setDetail(r)}>
                  Chi tiết
                </Button>
              </Space>
            </div>
          )}
        />
      </Card>

      <Modal open={Boolean(detail)} title="Chi tiết điểm tổng kết" width="min(960px, 94vw)"
      centered
      styles={{ body: { maxHeight: "72vh", overflowY: "auto", padding: 24 } }} onCancel={() => setDetail(null)}
      footer={null}>
        {detail ? (
          <Descriptions column={1} size="small" bordered>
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
            {(detail.diemThanhPhan ?? []).map((tp) => (
              <Descriptions.Item key={tp.maThanhPhan} label={`${tp.tenThanhPhan} (${tp.trongSo}%)`}>
                {tp.diem !== null && tp.diem !== undefined ? formatScore(tp.diem) : '—'}
              </Descriptions.Item>
            ))}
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
      </Modal>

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

      <Modal
        open={Boolean(nhapTarget)}
        title={`Nhập điểm thành phần: ${nhapTarget?.thanhPhan.tenThanhPhan ?? ''}`}
        okText="Lưu điểm"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setNhapTarget(null)}
        onOk={() => nhapForm.submit()}
        destroyOnHidden
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Điểm thành phần nhập tại đây sẽ được tính lại vào điểm tổng theo trọng số của đợt."
        />
        <Form form={nhapForm} layout="vertical" onFinish={submitNhapThanhPhan}>
          <Form.Item
            name="diem"
            label="Điểm thành phần (0–100)"
            rules={[
              { required: true, message: 'Nhập điểm thành phần.' },
              { type: 'number', min: 0, max: 100, message: 'Điểm phải từ 0 đến 100.' },
            ]}
          >
            <InputNumber min={0} max={100} step={0.25} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="ghiChu" label="Ghi chú" rules={[{ max: 500 }]}>
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
