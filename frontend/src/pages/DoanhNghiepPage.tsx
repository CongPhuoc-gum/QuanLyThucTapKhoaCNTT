import { PlusOutlined, ReloadOutlined, StopOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Button, Card, Col, Form, Input, Modal, Popconfirm, Row, Select, Space, Table, Tag } from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { Link } from 'react-router-dom'
import { CANH_BAO_TAI_KHOAN, TRANG_THAI_DOANH_NGHIEP, VAI_TRO_NOI_BO_OPTIONS, meta } from '../constants/labels'
import { useAsync } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_DUYET_TO_TRINH } from '../layout/navigation'
import type { DoanhNghiepLookup } from '../types/models'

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
  const laHrCuaDn =
    hasRole(R.NhanVienDN) && (user?.vaiTroNoiBo === 'HR' || user?.vaiTroNoiBo === 'CaHai')

  const [tuKhoa, setTuKhoa] = useState('')
  const [saving, setSaving] = useState(false)
  const [themNvTarget, setThemNvTarget] = useState<DoanhNghiepLookup | null>(null)
  const [form] = Form.useForm<ThemNhanVienFormValues>()
  const [ketQuaThem, setKetQuaThem] = useState<string | null>(null)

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
      render: (value: string | null) => value ?? '—',
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 170,
      render: (value: string | null) => <StatusTag map={TRANG_THAI_DOANH_NGHIEP} value={value} />,
    },
    {
      title: 'Uy tín DN',
      key: 'uyTin',
      width: 170,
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
      width: 230,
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
      width: 200,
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
      width: 260,
      render: (_, record) => (
        <Space wrap>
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
        extra={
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
    </div>
  )
}
