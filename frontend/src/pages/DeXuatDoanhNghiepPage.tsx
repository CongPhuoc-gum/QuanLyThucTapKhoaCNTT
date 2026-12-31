import { CheckOutlined, CloseOutlined, EditOutlined, EyeOutlined, MailOutlined, PlusOutlined, ReloadOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Button, Card, Col, Descriptions, Form, Input, InputNumber, Modal, Popconfirm, Row, Select, Space, Steps, Tag, Typography } from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_DE_XUAT, VAI_TRO_NOI_BO, optionsOf } from '../constants/labels'
import { formatDateTime } from '../lib/format'
import { usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_DUYET_TO_TRINH, R_VAN_HANH } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { CapTaiKhoanDeXuat, DeXuatDoanhNghiep, TaoDoanhNghiepTuDeXuat } from '../types/models'

const { Title } = Typography

interface DeXuatFormValues {
  tenDoanhNghiep: string
  maSoThue: string
  diaChi?: string
  emailLienHe?: string
  dienThoaiLienHe?: string
  nguoiLienHe?: string
  website?: string
  hoTenHr?: string
  emailHr?: string
  dienThoaiHr?: string
  hoTenMentor?: string
  emailMentor?: string
  dienThoaiMentor?: string
  soSvDuKien?: number | null
  ghiChu?: string
}

/**
 * Đề xuất doanh nghiệp mới (Đợt 1): GV/giáo vụ/Admin đề xuất, Trưởng bộ môn/Trưởng khoa/Admin duyệt,
 * Trưởng bộ môn/Admin tạo doanh nghiệp và cấp tài khoản HR/Mentor.
 */
export function DeXuatDoanhNghiepPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const navigate = useNavigate()

  const canCreate = hasRole(R.GiangVien, R.LanhDaoKhoa, ...R_VAN_HANH)
  const canDuyet = hasRole(...R_DUYET_TO_TRINH)
  const canQuanLy = hasRole(...R_VAN_HANH)
  const canGuiMail = hasRole(R.GiaoVu, R.TrungBoMon, R.Admin)

  /** Mở trang Gửi mail với mẫu thư cảm ơn DN đã duyệt điền sẵn (email HR đầu mối). */
  const moGuiMailCamOn = (record: DeXuatDoanhNghiep) => {
    const params = new URLSearchParams({
      maMau: 'ThuCamOnDn',
      bien_TenDoanhNghiep: record.tenDoanhNghiep,
    })
    const email = record.emailLienHe || record.emailHr
    if (email) params.set('emailNhan', email)
    if (record.hoTenHr) params.set('tenNguoiNhan', record.hoTenHr)
    navigate(`/gui-mail?${params.toString()}`)
  }

  const [trangThai, setTrangThai] = useState<string | undefined>(undefined)
  const [tuKhoa, setTuKhoa] = useState('')
  const [saving, setSaving] = useState(false)

  const [formOpen, setFormOpen] = useState(false)
  const [form] = Form.useForm<DeXuatFormValues>()

  const [detail, setDetail] = useState<DeXuatDoanhNghiep | null>(null)
  const [rejectOpen, setRejectOpen] = useState(false)
  const [rejectForm] = Form.useForm<{ lyDo: string }>()
  const [capKetQua, setCapKetQua] = useState<CapTaiKhoanDeXuat | null>(null)
  const [daCapTrongPhien, setDaCapTrongPhien] = useState(false)
  const [hrMentorOpen, setHrMentorOpen] = useState(false)
  const [hrMentorForm] = Form.useForm<DeXuatFormValues>()

  const list = usePagedList<DeXuatDoanhNghiep>(
    (page, pageSize) =>
      http.get<PagedResult<DeXuatDoanhNghiep>>('/de-xuat-doanh-nghiep', {
        page,
        pageSize,
        trangThai,
        tuKhoa: tuKhoa || undefined,
      }),
    [trangThai, tuKhoa],
  )

  const openDetail = async (record: DeXuatDoanhNghiep) => {
    setCapKetQua(null)
    setDaCapTrongPhien(false)
    setDetail(record)
    try {
      const fresh = await http.get<DeXuatDoanhNghiep>(`/de-xuat-doanh-nghiep/${record.maDeXuat}`)
      setDetail(fresh)
    } catch {
      // Hiển thị dữ liệu từ danh sách nếu tải chi tiết lỗi.
    }
  }

  const refreshDetail = async () => {
    list.reload()
    if (detail) {
      try {
        setDetail(await http.get<DeXuatDoanhNghiep>(`/de-xuat-doanh-nghiep/${detail.maDeXuat}`))
      } catch {
        // Giữ nguyên chi tiết hiện tại.
      }
    }
  }

  const submitCreate = async (values: DeXuatFormValues) => {
    setSaving(true)
    try {
      await http.post('/de-xuat-doanh-nghiep', {
        tenDoanhNghiep: values.tenDoanhNghiep.trim(),
        maSoThue: values.maSoThue.trim(),
        diaChi: values.diaChi?.trim() || null,
        emailLienHe: values.emailLienHe?.trim() || null,
        dienThoaiLienHe: values.dienThoaiLienHe?.trim() || null,
        nguoiLienHe: values.nguoiLienHe?.trim() || null,
        website: values.website?.trim() || null,
        hoTenHr: values.hoTenHr?.trim() || null,
        emailHr: values.emailHr?.trim() || null,
        dienThoaiHr: values.dienThoaiHr?.trim() || null,
        hoTenMentor: values.hoTenMentor?.trim() || null,
        emailMentor: values.emailMentor?.trim() || null,
        dienThoaiMentor: values.dienThoaiMentor?.trim() || null,
        soSvDuKien: values.soSvDuKien ?? null,
        ghiChu: values.ghiChu?.trim() || null,
      })
      message.success('Đã gửi đề xuất doanh nghiệp, chờ duyệt')
      setFormOpen(false)
      form.resetFields()
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const actDuyet = async () => {
    if (!detail) return
    setSaving(true)
    try {
      await http.post(`/de-xuat-doanh-nghiep/${detail.maDeXuat}/duyet`)
      message.success('Đã duyệt đề xuất doanh nghiệp')
      await refreshDetail()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const actTuChoi = async (values: { lyDo: string }) => {
    if (!detail) return
    setSaving(true)
    try {
      await http.post(`/de-xuat-doanh-nghiep/${detail.maDeXuat}/tu-choi`, { lyDo: values.lyDo.trim() })
      message.success('Đã từ chối đề xuất doanh nghiệp')
      setRejectOpen(false)
      rejectForm.resetFields()
      await refreshDetail()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const actTaoDoanhNghiep = async () => {
    if (!detail) return
    setSaving(true)
    try {
      const kq = await http.post<TaoDoanhNghiepTuDeXuat>(`/de-xuat-doanh-nghiep/${detail.maDeXuat}/tao-doanh-nghiep`)
      if (kq.reused) {
        message.warning('Đã có doanh nghiệp cùng mã số thuế trong hệ thống — đã gắn đề xuất với doanh nghiệp sẵn có.')
      } else {
        message.success('Đã tạo doanh nghiệp mới ở trạng thái đang hợp tác')
      }
      await refreshDetail()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const actCapTaiKhoan = async () => {
    if (!detail) return
    setSaving(true)
    try {
      const kq = await http.post<CapTaiKhoanDeXuat>(`/de-xuat-doanh-nghiep/${detail.maDeXuat}/cap-tai-khoan`)
      setCapKetQua(kq)
      if (kq.canhBao) {
        // Chưa có email HR/Mentor: chưa cấp được tài khoản nào — giữ nút để nhập thông tin rồi cấp lại.
        message.warning(kq.canhBao)
      } else {
        setDaCapTrongPhien(true)
        message.success('Đã cấp tài khoản nhân viên doanh nghiệp')
      }
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  /** Mở form nhập/bổ sung thông tin HR/Mentor (dùng khi đề xuất ban đầu chưa có mail liên hệ). */
  const moNhapHrMentor = () => {
    if (!detail) return
    hrMentorForm.setFieldsValue({
      hoTenHr: detail.hoTenHr || undefined,
      emailHr: detail.emailHr || undefined,
      dienThoaiHr: detail.dienThoaiHr || undefined,
      hoTenMentor: detail.hoTenMentor || undefined,
      emailMentor: detail.emailMentor || undefined,
      dienThoaiMentor: detail.dienThoaiMentor || undefined,
    })
    setHrMentorOpen(true)
  }

  const submitHrMentor = async (values: DeXuatFormValues) => {
    if (!detail) return
    setSaving(true)
    try {
      await http.patch(`/de-xuat-doanh-nghiep/${detail.maDeXuat}/thong-tin-hr-mentor`, {
        hoTenHr: values.hoTenHr?.trim() || null,
        emailHr: values.emailHr?.trim() || null,
        dienThoaiHr: values.dienThoaiHr?.trim() || null,
        hoTenMentor: values.hoTenMentor?.trim() || null,
        emailMentor: values.emailMentor?.trim() || null,
        dienThoaiMentor: values.dienThoaiMentor?.trim() || null,
      })
      message.success('Đã lưu thông tin HR/Mentor — bấm Cấp tài khoản để tạo tài khoản đăng nhập')
      setHrMentorOpen(false)
      setCapKetQua(null)
      setDaCapTrongPhien(false)
      await refreshDetail()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const columns: TableColumnsType<DeXuatDoanhNghiep> = [
    {
      title: 'Doanh nghiệp',
      key: 'dn',
      width: 235,
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenDoanhNghiep}</div>
          <div className="ojt-muted">
            MST: {record.maSoThue}
            {record.soSvDuKien !== null ? ` · Dự kiến ${record.soSvDuKien} SV` : ''}
          </div>
        </div>
      ),
    },
    {
      title: 'HR / Mentor',
      key: 'hr',
      width: 215,
      render: (_, record) => (
        <div>
          <div>HR: {record.hoTenHr || 'Chưa cung cấp'} ({record.emailHr || 'chưa có email'})</div>
          <div className="ojt-muted">
            Mentor: {record.emailMentor ?? 'Chưa cung cấp'}
          </div>
        </div>
      ),
    },
    {
      title: 'Người đề xuất',
      dataIndex: 'hoTenNguoiDeXuat',
      width: 135,
      render: (value: string | null) => value ?? '—',
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 115,
      render: (value: string) => <StatusTag map={TRANG_THAI_DE_XUAT} value={value} />,
    },
    {
      title: 'Tiến độ xử lý',
      key: 'tienDo',
      width: 230,
      render: (_, record) => {
        if (record.trangThai === 'TuChoi') return <Tag color="red">Đã từ chối</Tag>
        const buocHienTai = record.maDoanhNghiep ? 3 : record.trangThai === 'DaDuyet' ? 2 : 1
        return (
          <div>
            <Steps
              size="small"
              current={buocHienTai}
              items={[
                { title: 'Đã gửi đề xuất' },
                { title: 'Đã duyệt' },
                { title: record.maDoanhNghiep ? 'Đã tạo DN' : 'Tạo DN' },
              ]}
            />
            {record.tenDoanhNghiepDaTao ? (
              <div className="ojt-muted">{record.tenDoanhNghiepDaTao}</div>
            ) : null}
          </div>
        )
      },
    },
    {
      title: 'Ngày gửi',
      dataIndex: 'ngayTao',
      width: 135,
      render: (value: string) => formatDateTime(value),
    },
    {
      title: '',
      key: 'actions',
      width: 170,
      fixed: 'right',
      render: (_, record) => (
        <Space wrap>
          <Button size="small" icon={<EyeOutlined />} onClick={() => void openDetail(record)}>
            Xem
          </Button>
          {record.trangThai === 'ChoDuyet' && canDuyet ? (
            <Button size="small" type="primary" onClick={() => void openDetail(record)}>
              Duyệt ngay
            </Button>
          ) : null}
          {record.trangThai === 'DaDuyet' && !record.maDoanhNghiep && canQuanLy ? (
            <Button size="small" type="primary" onClick={() => void openDetail(record)}>
              Tạo DN
            </Button>
          ) : null}
          {record.trangThai === 'DaDuyet' && record.maDoanhNghiep && canQuanLy ? (
            <Button size="small" type="primary" onClick={() => void openDetail(record)}>
              Cấp tài khoản
            </Button>
          ) : null}
          {record.trangThai === 'DaDuyet' && canGuiMail ? (
            <Button size="small" icon={<MailOutlined />} onClick={() => moGuiMailCamOn(record)}>
              Gửi thư cảm ơn
            </Button>
          ) : null}
        </Space>
      ),
    },
  ]

  return (
    <div>
      <PageHeader
        title="Đề xuất doanh nghiệp"
        description="Đề xuất đối tác doanh nghiệp mới; Trưởng bộ môn/Trưởng khoa duyệt, Trưởng bộ môn/Admin tạo hồ sơ doanh nghiệp và cấp tài khoản đăng nhập cho HR/Mentor theo thông tin đã nhập."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            {canCreate ? (
              <Button
                type="primary"
                icon={<PlusOutlined />}
                onClick={() => {
                  form.resetFields()
                  setFormOpen(true)
                }}
              >
                Tạo đề xuất
              </Button>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={12} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={8} md={6}>
            <Input.Search
              placeholder="Tên doanh nghiệp, MST…"
              allowClear
              onSearch={setTuKhoa}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Select
              allowClear
              placeholder="Trạng thái"
              style={{ width: '100%' }}
              options={optionsOf(TRANG_THAI_DE_XUAT)}
              onChange={setTrangThai}
            />
          </Col>
        </Row>

        <DataTable
          list={list}
          columns={columns}
          rowKey="maDeXuat"
          scrollX={1120}
          emptyText="Chưa có đề xuất doanh nghiệp nào"
          renderMobileCard={(r) => (
            <div>
              <div style={{ fontWeight: 600 }}>{r.tenDoanhNghiep}</div>
              <div className="ojt-muted">
                MST: {r.maSoThue}
                {r.soSvDuKien !== null ? ` · Dự kiến ${r.soSvDuKien} SV` : ''} · Người đề xuất:{' '}
                {r.hoTenNguoiDeXuat ?? '—'}
              </div>
              <div>HR: {r.hoTenHr || 'Chưa cung cấp'} ({r.emailHr || 'chưa có email'})</div>
              <div className="ojt-muted">Mentor: {r.emailMentor ?? 'Chưa cung cấp'}</div>
              <div style={{ marginTop: 6 }}>
                <StatusTag map={TRANG_THAI_DE_XUAT} value={r.trangThai} />{' '}
                {r.tenDoanhNghiepDaTao ? <Tag>{r.tenDoanhNghiepDaTao}</Tag> : null}
              </div>
              <Space wrap style={{ marginTop: 8 }}>
                <Button size="small" icon={<EyeOutlined />} onClick={() => void openDetail(r)}>
                  Xem
                </Button>
                {r.trangThai === 'ChoDuyet' && canDuyet ? (
                  <Button size="small" type="primary" onClick={() => void openDetail(r)}>
                    Duyệt ngay
                  </Button>
                ) : null}
                {r.trangThai === 'DaDuyet' && !r.maDoanhNghiep && canQuanLy ? (
                  <Button size="small" type="primary" onClick={() => void openDetail(r)}>
                    Tạo DN
                  </Button>
                ) : null}
                {r.trangThai === 'DaDuyet' && r.maDoanhNghiep && canQuanLy ? (
                  <Button size="small" type="primary" onClick={() => void openDetail(r)}>
                    Cấp tài khoản
                  </Button>
                ) : null}
                {r.trangThai === 'DaDuyet' && canGuiMail ? (
                  <Button size="small" icon={<MailOutlined />} onClick={() => moGuiMailCamOn(r)}>
                    Gửi thư cảm ơn
                  </Button>
                ) : null}
              </Space>
            </div>
          )}
        />
      </Card>

      <Modal
        title="Tạo đề xuất doanh nghiệp"
        open={formOpen}
        onCancel={() => setFormOpen(false)}
        onOk={() => form.submit()}
        confirmLoading={saving}
        width={"min(760px, calc(100vw - 32px))"}
        destroyOnHidden
      >
        <Form form={form} layout="vertical" onFinish={submitCreate}>
          <Title level={5}>Thông tin doanh nghiệp</Title>
          <Row gutter={12}>
            <Col xs={24} md={12}>
              <Form.Item name="tenDoanhNghiep" label="Tên doanh nghiệp" rules={[{ required: true, message: 'Nhập tên doanh nghiệp.' }]}>
                <Input placeholder="Công ty …" maxLength={150} />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="maSoThue" label="Mã số thuế" rules={[{ required: true, message: 'Nhập mã số thuế.' }]}>
                <Input placeholder="0312345678" maxLength={20} />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="diaChi" label="Địa chỉ">
                <Input maxLength={255} />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="website" label="Website">
                <Input placeholder="https://…" maxLength={200} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="nguoiLienHe" label="Người liên hệ">
                <Input maxLength={150} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="emailLienHe" label="Email liên hệ" rules={[{ type: 'email', message: 'Email liên hệ không hợp lệ.' }]}>
                <Input maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="dienThoaiLienHe" label="Điện thoại liên hệ">
                <Input maxLength={15} />
              </Form.Item>
            </Col>
          </Row>

          <Title level={5}>Thông tin HR / Mentor (để cấp tài khoản đăng nhập)</Title>
          <Row gutter={12}>
            <Col xs={24} md={8}>
              <Form.Item name="hoTenHr" label="Họ tên HR">
                <Input placeholder="Người phụ trách tuyển dụng" maxLength={150} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="emailHr" label="Email HR" rules={[{ type: 'email', message: 'Email HR không hợp lệ.' }]}>
                <Input placeholder="hr@congty.vn" maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="dienThoaiHr" label="SĐT HR">
                <Input maxLength={15} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="hoTenMentor" label="Họ tên Mentor">
                <Input placeholder="Người hướng dẫn thực tập" maxLength={150} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="emailMentor" label="Email Mentor" rules={[{ type: 'email', message: 'Email Mentor không hợp lệ.' }]}>
                <Input placeholder="mentor@congty.vn" maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="dienThoaiMentor" label="SĐT Mentor">
                <Input maxLength={15} />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={12}>
            <Col xs={24} md={8}>
              <Form.Item name="soSvDuKien" label="Số SV dự kiến nhận">
                <InputNumber min={0} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col xs={24}>
              <Form.Item name="ghiChu" label="Ghi chú">
                <Input.TextArea rows={2} maxLength={500} />
              </Form.Item>
            </Col>
          </Row>
        </Form>
      </Modal>

      <Modal
        title="Thông tin HR/Mentor để cấp tài khoản"
        open={hrMentorOpen}
        onCancel={() => setHrMentorOpen(false)}
        onOk={() => hrMentorForm.submit()}
        confirmLoading={saving}
        width={"min(680px, calc(100vw - 32px))"}
        destroyOnHidden
      >
        <div className="ojt-muted" style={{ marginBottom: 12 }}>
          Nhập email HR/Mentor của doanh nghiệp — hệ thống dùng các email này để cấp tài khoản đăng nhập
          (mật khẩu mặc định được gửi qua mail). Bỏ trống loại nào thì chưa cấp tài khoản loại đó.
        </div>
        <Form form={hrMentorForm} layout="vertical" onFinish={submitHrMentor}>
          <Row gutter={12}>
            <Col xs={24} md={8}>
              <Form.Item name="hoTenHr" label="Họ tên HR">
                <Input placeholder="Người phụ trách tuyển dụng" maxLength={150} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="emailHr" label="Email HR" rules={[{ type: 'email', message: 'Email HR không hợp lệ.' }]}>
                <Input placeholder="hr@congty.vn" maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="dienThoaiHr" label="SĐT HR">
                <Input maxLength={15} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="hoTenMentor" label="Họ tên Mentor">
                <Input placeholder="Người hướng dẫn thực tập" maxLength={150} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="emailMentor" label="Email Mentor" rules={[{ type: 'email', message: 'Email Mentor không hợp lệ.' }]}>
                <Input placeholder="mentor@congty.vn" maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="dienThoaiMentor" label="SĐT Mentor">
                <Input maxLength={15} />
              </Form.Item>
            </Col>
          </Row>
        </Form>
      </Modal>

      <Modal
        title={detail ? `Đề xuất — ${detail.tenDoanhNghiep}` : ''}
        open={Boolean(detail)}
        onCancel={() => setDetail(null)}
        width="min(960px, 94vw)"
      centered
      styles={{ body: { maxHeight: "72vh", overflowY: "auto", padding: 24 } }}
      
      footer={null}>
        {detail ? (
          <>
            <Space wrap style={{ marginBottom: 12 }}>
              <StatusTag map={TRANG_THAI_DE_XUAT} value={detail.trangThai} />
              {canDuyet && detail.trangThai === 'ChoDuyet' ? (
                <>
                  <Button type="primary" icon={<CheckOutlined />} loading={saving} onClick={() => void actDuyet()}>
                    Duyệt
                  </Button>
                  <Button danger icon={<CloseOutlined />} loading={saving} onClick={() => setRejectOpen(true)}>
                    Từ chối
                  </Button>
                </>
              ) : null}
              {canQuanLy && detail.trangThai === 'DaDuyet' && !detail.maDoanhNghiep ? (
                <Popconfirm
                  title="Tạo doanh nghiệp từ đề xuất này?"
                  description="Doanh nghiệp sẽ ở trạng thái đang hợp tác (trùng MST sẽ gắn với bản ghi sẵn có)."
                  okText="Tạo doanh nghiệp"
                  cancelText="Hủy"
                  onConfirm={() => void actTaoDoanhNghiep()}
                >
                  <Button type="primary" loading={saving}>
                    Tạo doanh nghiệp
                  </Button>
                </Popconfirm>
              ) : null}
              {canGuiMail && detail.trangThai === 'DaDuyet' ? (
                <Button icon={<MailOutlined />} onClick={() => moGuiMailCamOn(detail)}>
                  Gửi thư cảm ơn doanh nghiệp
                </Button>
              ) : null}
              {canQuanLy && detail.trangThai === 'DaDuyet' && detail.maDoanhNghiep ? (
                <Button icon={<EditOutlined />} loading={saving} onClick={moNhapHrMentor}>
                  {detail.emailHr || detail.emailMentor ? 'Cập nhật thông tin HR/Mentor' : 'Nhập thông tin HR/Mentor'}
                </Button>
              ) : null}
              {canQuanLy && detail.trangThai === 'DaDuyet' && detail.maDoanhNghiep && !daCapTrongPhien ? (
                <Popconfirm
                  title="Cấp tài khoản HR/Mentor từ đề xuất?"
                  description={
                    detail.emailHr || detail.emailMentor
                      ? 'Mỗi người nhận 1 mail riêng gồm tài khoản và mật khẩu mặc định.'
                      : 'Đề xuất chưa có email HR/Mentor — hãy bấm Nhập thông tin HR/Mentor, lưu lại rồi mới cấp được tài khoản.'
                  }
                  okText="Cấp tài khoản"
                  cancelText="Hủy"
                  onConfirm={() => void actCapTaiKhoan()}
                >
                  <Button type="primary" loading={saving}>
                    Cấp tài khoản HR + Mentor
                  </Button>
                </Popconfirm>
              ) : null}
            </Space>

            {capKetQua ? (
              <Alert
                type="warning"
                showIcon
                style={{ marginBottom: 12 }}
                message={capKetQua.canhBao ? 'Chưa cấp được tài khoản' : 'Đã cấp tài khoản — gửi lại mật khẩu cho người dùng nếu mail lỗi'}
                description={
                  <div>
                    {capKetQua.canhBao ? <div>{capKetQua.canhBao}</div> : null}
                    <div>Mật khẩu mặc định (chỉ hiển thị 1 lần): <strong>{capKetQua.matKhauBanDau}</strong></div>
                    {capKetQua.taiKhoanDaTao.map((tk) => (
                      <div key={tk.maNguoiDung}>
                        {tk.hoTen} — {tk.email} ({VAI_TRO_NOI_BO[tk.vaiTroNoiBo]?.label ?? tk.vaiTroNoiBo}) ·{' '}
                        {tk.daGuiMail ? 'Đã gửi mail' : 'Chưa gửi được mail'}
                      </div>
                    ))}
                  </div>
                }
              />
            ) : null}

            {detail.lyDoTuChoi ? (
              <Alert type="error" showIcon style={{ marginBottom: 12 }} message={`Lý do từ chối: ${detail.lyDoTuChoi}`} />
            ) : null}

            <Descriptions title="Thông tin doanh nghiệp" column={1} bordered size="small">
              <Descriptions.Item label="Tên doanh nghiệp">{detail.tenDoanhNghiep}</Descriptions.Item>
              <Descriptions.Item label="Mã số thuế">{detail.maSoThue}</Descriptions.Item>
              <Descriptions.Item label="Địa chỉ">{detail.diaChi ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Người liên hệ">{detail.nguoiLienHe ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Email liên hệ">{detail.emailLienHe ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Điện thoại liên hệ">{detail.dienThoaiLienHe ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Website">{detail.website ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Số SV dự kiến">{detail.soSvDuKien ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Người đề xuất">{detail.hoTenNguoiDeXuat ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Ngày gửi">{formatDateTime(detail.ngayTao)}</Descriptions.Item>
            </Descriptions>

            {detail.hoTenHr || detail.emailHr ? (
              <Descriptions title="Đầu mối HR" column={1} bordered size="small" style={{ marginTop: 16 }}>
                <Descriptions.Item label="Họ tên HR">{detail.hoTenHr || '—'}</Descriptions.Item>
                <Descriptions.Item label="Email HR">{detail.emailHr || '—'}</Descriptions.Item>
                <Descriptions.Item label="Điện thoại HR">{detail.dienThoaiHr ?? '—'}</Descriptions.Item>
              </Descriptions>
            ) : null}

            {detail.hoTenMentor || detail.emailMentor || detail.dienThoaiMentor ? (
              <Descriptions title="Mentor" column={1} bordered size="small" style={{ marginTop: 16 }}>
                <Descriptions.Item label="Họ tên mentor">{detail.hoTenMentor ?? '—'}</Descriptions.Item>
                <Descriptions.Item label="Email mentor">{detail.emailMentor ?? 'Chưa có email'}</Descriptions.Item>
                <Descriptions.Item label="Điện thoại mentor">{detail.dienThoaiMentor ?? '—'}</Descriptions.Item>
              </Descriptions>
            ) : null}

            <Descriptions title="Xử lý đề xuất" column={1} bordered size="small" style={{ marginTop: 16 }}>
              <Descriptions.Item label="Người duyệt">{detail.hoTenNguoiDuyet ?? '—'}</Descriptions.Item>
              <Descriptions.Item label="Thời điểm duyệt">{detail.ngayDuyet ? formatDateTime(detail.ngayDuyet) : '—'}</Descriptions.Item>
              <Descriptions.Item label="Doanh nghiệp đã tạo">
                {detail.maDoanhNghiep ? (detail.tenDoanhNghiepDaTao ?? 'Đã gắn với doanh nghiệp sẵn có') : 'Chưa tạo'}
              </Descriptions.Item>
              {detail.ghiChu ? <Descriptions.Item label="Ghi chú">{detail.ghiChu}</Descriptions.Item> : null}
            </Descriptions>
          </>
        ) : null}
      </Modal>

      <Modal
        title="Từ chối đề xuất doanh nghiệp"
        open={rejectOpen}
        onCancel={() => setRejectOpen(false)}
        onOk={() => rejectForm.submit()}
        confirmLoading={saving}
        destroyOnHidden
      >
        <Form form={rejectForm} layout="vertical" onFinish={actTuChoi}>
          <Form.Item name="lyDo" label="Lý do từ chối" rules={[{ required: true, message: 'Nhập lý do từ chối.' }]}>
            <Input.TextArea rows={3} maxLength={500} />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
