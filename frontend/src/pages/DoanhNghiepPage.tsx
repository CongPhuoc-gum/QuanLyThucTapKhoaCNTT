import { MailOutlined, PlusOutlined, ReloadOutlined, StopOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Button, Card, Col, Form, Input, Modal, Popconfirm, Row, Select, Space, Table, Tag } from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { Link } from 'react-router-dom'
import { CANH_BAO_TAI_KHOAN, KENH_GUI_THU, MAU_THU_DN, TRANG_THAI_DOANH_NGHIEP, TRANG_THAI_GUI_THU, VAI_TRO_NOI_BO_OPTIONS, meta } from '../constants/labels'
import { useAsync } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_DUYET_TO_TRINH, R_GUI_THU } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type {
  DoanhNghiepLookup,
  DotOjt,
  GuiThuKetQua,
  LichSuThuDn,
  MauThuTheoDoanhNghiep,
  ThongKeDnTheoDotItem,
} from '../types/models'
import { formatDateTime } from '../lib/format'

interface ThemNhanVienFormValues {
  hoTen: string
  email: string
  dienThoai?: string
  vaiTroNoiBo: string
}

/** Danh sách doanh nghiệp trong hệ thống (Đợt 1 — tối thiểu: xem trạng thái + ngừng hợp tác). */
export function DoanhNghiepPage() {
  const { user, hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const canNgungHopTac = hasRole(...R_DUYET_TO_TRINH)
  const canGuiThu = hasRole(...R_GUI_THU)
  const laHrCuaDn =
    hasRole(R.NhanVienDN) && (user?.vaiTroNoiBo === 'HR' || user?.vaiTroNoiBo === 'CaHai')

  const [tuKhoa, setTuKhoa] = useState('')
  const [saving, setSaving] = useState(false)
  const canXemThongKe = hasRole(R.GiaoVu, R.Admin, R.TrungBoMon, R.TrungKhoa, R.LanhDaoKhoa)
  const [maDotThongKe, setMaDotThongKe] = useState<string | undefined>(undefined)
  const dotsThongKe = useAsync(async () => {
    if (!canXemThongKe) return [] as DotOjt[]
    const trang = await http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 })
    return trang.items
  }, [canXemThongKe])
  const thongKeDot = useAsync(async () => {
    if (!canXemThongKe || !maDotThongKe) return null
    return http.get<{ tenDot: string; tongSoBaiTuyenDung: number; tongSoPhienThucTap: number; doanhNghieps: ThongKeDnTheoDotItem[] }>(
      '/doanh-nghiep/thong-ke',
      { maDot: maDotThongKe },
    )
  }, [canXemThongKe, maDotThongKe])
  const [themNvTarget, setThemNvTarget] = useState<DoanhNghiepLookup | null>(null)
  const [form] = Form.useForm<ThemNhanVienFormValues>()
  const [ketQuaThem, setKetQuaThem] = useState<string | null>(null)

  // Gửi thư cho doanh nghiệp (2 kênh): mẫu lấy từ API, lịch sử ở cuối modal.
  const [thuTarget, setThuTarget] = useState<DoanhNghiepLookup | null>(null)
  const [mauThuData, setMauThuData] = useState<MauThuTheoDoanhNghiep | null>(null)
  const [maMauDangChon, setMaMauDangChon] = useState<string>('')
  const [lichSuThu, setLichSuThu] = useState<LichSuThuDn[]>([])
  const [formThu] = Form.useForm<{ emailDich?: string; tieuDe: string; noiDung: string }>()

  const taiLichSuThu = async (maDoanhNghiep: string) => {
    try {
      setLichSuThu(await http.get<LichSuThuDn[]>('/thu-doanh-nghiep', { maDoanhNghiep }))
    } catch {
      setLichSuThu([])
    }
  }

  const moModalThu = async (record: DoanhNghiepLookup) => {
    setThuTarget(record)
    setMauThuData(null)
    setMaMauDangChon('')
    formThu.resetFields()
    void taiLichSuThu(record.maDoanhNghiep)
    try {
      const kq = await http.get<MauThuTheoDoanhNghiep>('/thu-doanh-nghiep/mau', {
        maDoanhNghiep: record.maDoanhNghiep,
      })
      setMauThuData(kq)
      const mauDau = kq.danhSachMau[0]
      if (mauDau) {
        setMaMauDangChon(mauDau.maMau)
        formThu.setFieldsValue({
          emailDich: kq.emailDich ?? undefined,
          tieuDe: mauDau.tieuDe,
          noiDung: mauDau.noiDung,
        })
      }
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const chonMauThu = (maMau: string) => {
    setMaMauDangChon(maMau)
    const mau = mauThuData?.danhSachMau.find((m) => m.maMau === maMau)
    if (mau) {
      formThu.setFieldsValue({ tieuDe: mau.tieuDe, noiDung: mau.noiDung })
    }
  }

  const guiThuHeThong = async () => {
    if (!thuTarget) return
    let values: { emailDich?: string; tieuDe: string; noiDung: string }
    try {
      values = await formThu.validateFields()
    } catch {
      return
    }
    setSaving(true)
    try {
      const kq = await http.post<GuiThuKetQua>('/thu-doanh-nghiep/gui', {
        maDoanhNghiep: thuTarget.maDoanhNghiep,
        mauThu: maMauDangChon || 'TuyChinh',
        tieuDe: values.tieuDe?.trim(),
        noiDung: values.noiDung?.trim(),
        emailDich: values.emailDich?.trim() || null,
        kenh: 'HeThong',
      })
      if (kq.trangThai === 'DaGui') {
        message.success('Đã gửi thư qua hệ thống')
      } else {
        message.warning('Chưa gửi được mail (SMTP đang tắt/lỗi) — hệ thống đã ghi lịch sử')
      }
      await taiLichSuThu(thuTarget.maDoanhNghiep)
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const soanBangEmailCaNhan = async () => {
    if (!thuTarget) return
    let values: { emailDich?: string; tieuDe: string; noiDung: string }
    try {
      values = await formThu.validateFields()
    } catch {
      return
    }
    setSaving(true)
    try {
      // Ghi lịch sử TRƯỚC (DaMoSoanMail), rồi mới mở mailto: — thứ tự này tạo vết đối chiếu.
      const kq = await http.post<GuiThuKetQua>('/thu-doanh-nghiep/gui', {
        maDoanhNghiep: thuTarget.maDoanhNghiep,
        mauThu: maMauDangChon || 'TuyChinh',
        tieuDe: values.tieuDe?.trim(),
        noiDung: values.noiDung?.trim(),
        emailDich: values.emailDich?.trim() || null,
        kenh: 'MailCaNhan',
      })
      const subject = encodeURIComponent(values.tieuDe?.trim() ?? '')
      const body = encodeURIComponent(values.noiDung?.trim() ?? '')
      window.location.href = `mailto:${kq.emailDich}?subject=${subject}&body=${body}`
      message.info('Đã mở trình soạn mail — vui lòng bấm Gửi trong hộp thư của bạn')
      await taiLichSuThu(thuTarget.maDoanhNghiep)
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const list = useAsync(
    () => http.get<DoanhNghiepLookup[]>('/doanh-nghiep', { tuKhoa: tuKhoa || undefined }),
    [tuKhoa],
  )

  const ngungHopTac = async (record: DoanhNghiepLookup) => {
    setSaving(true)
    try {
      await http.post(`/doanh-nghiep/${record.maDoanhNghiep}/ngung-hop-tac`)
      message.success('Đã ngừng hợp tác và khóa tài khoản nhân viên doanh nghiệp')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const themNhanVien = async (values: ThemNhanVienFormValues) => {
    if (!themNvTarget) return
    setSaving(true)
    try {
      const kq = await http.post<{ email: string; matKhauBanDau: string | null; daGuiMail: boolean }>(
        `/doanh-nghiep/${themNvTarget.maDoanhNghiep}/nhan-vien`,
        {
          hoTen: values.hoTen.trim(),
          email: values.email.trim(),
          dienThoai: values.dienThoai?.trim() || null,
          vaiTroNoiBo: values.vaiTroNoiBo,
        },
      )
      setThemNvTarget(null)
      form.resetFields()
      setKetQuaThem(
        `Đã tạo tài khoản ${kq.email} cho nhân viên mới. Mật khẩu mặc định (chỉ hiển thị 1 lần): ${kq.matKhauBanDau ?? '—'}`
        + (kq.daGuiMail ? '. Hệ thống đã gửi mail tài khoản.' : '. Chưa gửi được mail — vui lòng chuyển mật khẩu này cho nhân viên.'),
      )
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const columns: TableColumnsType<DoanhNghiepLookup> = [
    {
      title: 'Doanh nghiệp',
      key: 'dn',
      width: 225,
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenDoanhNghiep}</div>
          <div className="ojt-muted">MST: {record.maSoThue ?? '—'}</div>
        </div>
      ),
    },
    {
      title: 'Địa chỉ',
      dataIndex: 'diaChiTruSo',
      width: 190,
      responsive: ['lg'],
      render: (value: string | null) => value ?? '—',
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 140,
      render: (value: string | null) => <StatusTag map={TRANG_THAI_DOANH_NGHIEP} value={value} />,
    },
    {
      title: 'Uy tín DN',
      key: 'uyTin',
      width: 140,
      render: (_, record) =>
        record.diemUyTin !== null && record.diemUyTin !== undefined ? (
          <Tag color="gold">{record.diemUyTin}/5 ({record.soFeedback} lượt)</Tag>
        ) : (
          <span className="ojt-muted">Chưa có đánh giá</span>
        ),
    },
    {
      title: 'Hoạt động',
      key: 'hoatDong',
      width: 190,
      render: (_, record) => (
        <div>
          <div>
            {record.soPhienDaNhan ?? 0} phiên · {record.soBaiTuyenDung ?? 0} tin tuyển
          </div>
          <div className="ojt-muted">
            Kỳ gần nhất: {record.kyHoatDongGanNhat ?? '—'}
          </div>
        </div>
      ),
    },
    {
      title: 'Tài khoản đăng nhập',
      key: 'taiKhoan',
      width: 160,
      render: (_, record) =>
        (record.soTaiKhoanDangNhap ?? 0) === 0 ? (
          <Link to="/de-xuat-doanh-nghiep">
            <Tag color={meta(CANH_BAO_TAI_KHOAN, 'chuaCoTaiKhoan').color}>
              {meta(CANH_BAO_TAI_KHOAN, 'chuaCoTaiKhoan').label}
            </Tag>
          </Link>
        ) : (
          <span>{record.soTaiKhoanDangNhap} tài khoản</span>
        ),
    },
    {
      title: '',
      key: 'actions',
      width: 215,
      fixed: 'right',
      render: (_, record) => (
        <Space wrap>
          {hasRole(R.GiangVien, R.TrungBoMon, R.TrungKhoa, R.LanhDaoKhoa, R.Admin) ? (
            <Link to={`/tien-do?maDoanhNghiep=${record.maDoanhNghiep}`}>
              <Button size="small">SV thực tập</Button>
            </Link>
          ) : null}
          {laHrCuaDn && user?.maDoanhNghiep === record.maDoanhNghiep ? (
            <Button
              size="small"
              icon={<PlusOutlined />}
              onClick={() => {
                form.resetFields()
                form.setFieldsValue({ vaiTroNoiBo: 'CaHai' })
                setThemNvTarget(record)
              }}
            >
              Thêm nhân viên
            </Button>
          ) : null}
          {canGuiThu ? (
            <Button
              size="small"
              icon={<MailOutlined />}
              onClick={() => void moModalThu(record)}
            >
              Gửi thư
            </Button>
          ) : null}
          {canNgungHopTac && record.trangThai !== 'NgungHopTac' ? (
            <Popconfirm
              title="Ngừng hợp tác với doanh nghiệp này?"
              description="Hệ thống sẽ chặn nếu doanh nghiệp còn phiên đang thực tập, đồng thời khóa tài khoản nhân viên DN."
              okText="Ngừng hợp tác"
              cancelText="Hủy"
              onConfirm={() => void ngungHopTac(record)}
            >
              <Button danger size="small" icon={<StopOutlined />} loading={saving}>
                Ngừng hợp tác
              </Button>
            </Popconfirm>
          ) : null}
        </Space>
      ),
    },
  ]

  return (
    <div>
      <PageHeader
        title="Doanh nghiệp"
        description="Danh sách đối tác doanh nghiệp trong hệ thống. Trưởng bộ môn/Trưởng khoa/Admin có thể ngừng hợp tác (bị chặn khi còn phiên đang thực tập)."
        actions={
          <Button icon={<ReloadOutlined />} onClick={list.reload}>
            Làm mới
          </Button>
        }
      />

      {ketQuaThem ? (
        <Alert
          type="warning"
          showIcon
          closable
          onClose={() => setKetQuaThem(null)}
          message={ketQuaThem}
          style={{ marginBottom: 16 }}
        />
      ) : null}

      <Card>
        <Row gutter={12} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={8} md={6}>
            <Input.Search placeholder="Tên doanh nghiệp, MST…" allowClear onSearch={setTuKhoa} />
          </Col>
        </Row>

        <Space direction="vertical" style={{ width: '100%' }}>
          <Table<DoanhNghiepLookup>
            rowKey="maDoanhNghiep"
            columns={columns}
            dataSource={list.data ?? []}
            loading={list.loading}
            pagination={{ pageSize: 20, showSizeChanger: true }}
            scroll={{ x: 'max-content' }}
            locale={{ emptyText: 'Chưa có doanh nghiệp nào' }}
          />
        </Space>
      </Card>

      {canXemThongKe ? (
        <Card title="Thống kê doanh nghiệp theo đợt" style={{ marginTop: 16 }}>
          <Row gutter={12} style={{ marginBottom: 12 }}>
            <Col xs={24} sm={12} md={10}>
              <Select
                allowClear
                showSearch
                optionFilterProp="label"
                placeholder="Chọn đợt để xem thống kê"
                style={{ width: '100%' }}
                value={maDotThongKe}
                onChange={setMaDotThongKe}
                loading={dotsThongKe.loading}
                options={(dotsThongKe.data ?? []).map((d) => ({ value: d.maDot, label: d.tenDot }))}
              />
            </Col>
            {thongKeDot.data ? (
              <Col xs={24} sm={12} md={14}>
                <span className="ojt-muted">
                  {thongKeDot.data.tenDot}: {thongKeDot.data.tongSoBaiTuyenDung} bài tuyển dụng ·{' '}
                  {thongKeDot.data.tongSoPhienThucTap} phiên thực tập
                </span>
              </Col>
            ) : null}
          </Row>
          {thongKeDot.error ? (
            <Alert type="error" showIcon message={thongKeDot.error} />
          ) : (
            <Table<ThongKeDnTheoDotItem>
              rowKey="maDoanhNghiep"
              size="small"
              pagination={{ pageSize: 20, showSizeChanger: true }}
              scroll={{ x: 'max-content' }}
              loading={thongKeDot.loading}
              dataSource={thongKeDot.data?.doanhNghieps ?? []}
              locale={{ emptyText: maDotThongKe ? 'Đợt này chưa có hoạt động doanh nghiệp nào' : 'Chọn một đợt để xem thống kê' }}
              columns={[
                { title: 'Doanh nghiệp', dataIndex: 'tenDoanhNghiep' },
                { title: 'Bài tuyển dụng', dataIndex: 'soBaiTuyenDung', width: 140 },
                { title: 'Hồ sơ ứng tuyển', dataIndex: 'soHoSoUngTuyen', width: 150 },
                { title: 'Phiên thực tập', dataIndex: 'soPhienThucTap', width: 130 },
                {
                  title: 'Điểm DN trung bình (100)',
                  dataIndex: 'diemTrungBinhDn',
                  width: 200,
                  render: (v: number | null) => (v === null || v === undefined ? '—' : <Tag color="green">{v}</Tag>),
                },
                { title: 'Phiếu DN đã chấm', dataIndex: 'soPhieuDnDaCham', width: 160 },
              ]}
            />
          )}
        </Card>
      ) : null}

      <Modal
        title={`Thêm nhân viên — ${themNvTarget?.tenDoanhNghiep ?? ''}`}
        open={Boolean(themNvTarget)}
        okText="Tạo tài khoản"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setThemNvTarget(null)}
        onOk={() => form.submit()}
        destroyOnHidden
      >
        <Form<ThemNhanVienFormValues> form={form} layout="vertical" onFinish={themNhanVien}>
          <Form.Item name="hoTen" label="Họ tên" rules={[{ required: true, message: 'Nhập họ tên.' }]}>
            <Input maxLength={100} />
          </Form.Item>
          <Form.Item
            name="email"
            label="Email đăng nhập"
            rules={[
              { required: true, message: 'Nhập email.' },
              { type: 'email', message: 'Email không hợp lệ.' },
            ]}
          >
            <Input maxLength={150} />
          </Form.Item>
          <Form.Item name="dienThoai" label="Số điện thoại">
            <Input maxLength={15} />
          </Form.Item>
          <Form.Item name="vaiTroNoiBo" label="Vai trò nội bộ" rules={[{ required: true, message: 'Chọn vai trò.' }]}>
            <Select options={VAI_TRO_NOI_BO_OPTIONS} />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title={`Gửi thư — ${thuTarget?.tenDoanhNghiep ?? ''}`}
        open={Boolean(thuTarget)}
        width={"min(760px, calc(100vw - 32px))"}
        confirmLoading={saving}
        onCancel={() => setThuTarget(null)}
        destroyOnHidden
        footer={
          <Space wrap>
            <Button onClick={() => setThuTarget(null)}>Đóng</Button>
            <Button icon={<MailOutlined />} loading={saving} onClick={() => void soanBangEmailCaNhan()}>
              Soạn bằng email của tôi
            </Button>
            <Button type="primary" icon={<MailOutlined />} loading={saving} onClick={() => void guiThuHeThong()}>
              Gửi qua hệ thống
            </Button>
          </Space>
        }
      >
        {mauThuData?.canhBao ? (
          <Alert type="warning" showIcon message={mauThuData.canhBao} style={{ marginBottom: 12 }} />
        ) : null}
        <Form form={formThu} layout="vertical">
          <Form.Item label="Mẫu thư">
            <Select
              value={maMauDangChon || undefined}
              placeholder="Chọn mẫu thư"
              options={(mauThuData?.danhSachMau ?? []).map((m) => ({
                value: m.maMau,
                label: meta(MAU_THU_DN, m.maMau).label,
              }))}
              onChange={chonMauThu}
            />
          </Form.Item>
          <Form.Item
            name="emailDich"
            label="Email đích"
            rules={[{ type: 'email', message: 'Email đích không hợp lệ.' }, { max: 150 }]}
          >
            <Input placeholder="lienhe@doanhnghiep.vn" maxLength={150} />
          </Form.Item>
          <Form.Item
            name="tieuDe"
            label="Tiêu đề"
            rules={[{ required: true, message: 'Nhập tiêu đề.' }, { max: 255 }]}
          >
            <Input maxLength={255} />
          </Form.Item>
          <Form.Item
            name="noiDung"
            label="Nội dung"
            rules={[{ required: true, message: 'Nhập nội dung thư.' }, { max: 4000 }]}
          >
            <Input.TextArea rows={10} maxLength={4000} showCount />
          </Form.Item>
        </Form>

        <div style={{ fontWeight: 600, marginBottom: 8 }}>Thư đã gửi cho doanh nghiệp này</div>
        <Table<LichSuThuDn>
          size="small"
          rowKey="maThu"
          pagination={false}
          dataSource={lichSuThu}
          locale={{ emptyText: 'Chưa có thư nào' }}
          scroll={{ x: 'max-content' }}
          columns={[
            {
              title: 'Thời gian',
              dataIndex: 'ngayGui',
              width: 150,
              render: (v: string) => formatDateTime(v),
            },
            { title: 'Người gửi', dataIndex: 'tenNguoiGui', width: 150 },
            {
              title: 'Kênh',
              dataIndex: 'kenh',
              width: 130,
              render: (v: string) => <StatusTag map={KENH_GUI_THU} value={v} />,
            },
            {
              title: 'Trạng thái',
              dataIndex: 'trangThai',
              width: 160,
              render: (v: string) => <StatusTag map={TRANG_THAI_GUI_THU} value={v} />,
            },
            { title: 'Tiêu đề', dataIndex: 'tieuDe', ellipsis: true },
          ]}
        />
      </Modal>
    </div>
  )
}
