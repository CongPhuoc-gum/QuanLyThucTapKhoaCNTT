import { DeleteOutlined, EditOutlined, ImportOutlined, LockOutlined, PlusOutlined, ReloadOutlined, UnlockOutlined } from '@ant-design/icons'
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
  Tag,
  Typography,
} from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs from 'dayjs'
import { useState } from 'react'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_NGUOI_DUNG, VAI_TRO, VAI_TRO_OPTIONS, optionsOf } from '../constants/labels'
import { formatDate, formatDateTime } from '../lib/format'
import { usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { useDoanhNghiepOptions } from '../lib/lookups'
import { R } from '../layout/navigation'
import type { ImportKetQua, PagedResult } from '../types/api'
import type { NguoiDung } from '../types/models'

const { Text, Paragraph } = Typography

interface HoSoFormValues {
  maSoSinhVien?: string
  lop?: string
  khoa?: string
  nganhHoc?: string
  heDaoTao?: string
  diemTichLuy?: number | null
  maSoGiangVien?: string
  hocVi?: string
  boMon?: string
  chuyenMon?: string
  soSinhVienToiDa?: number | null
  maSoCanBo?: string
  boPhan?: string
  chucVu?: string
  maDoanhNghiep?: string
  chucDanh?: string
  soSinhVienHuongDanToiDa?: number | null
}

interface NguoiDungFormValues {
  hoTen: string
  email: string
  vaiTro: string
  soDienThoai?: string
  gioiTinh?: string
  ngaySinh?: dayjs.Dayjs | null
  cccd?: string
  diaChiThuongTru?: string
  matKhau?: string
  hoSo?: HoSoFormValues
}

/** Quản lý tài khoản người dùng (P1.4–P1.7): cấp mới, sửa, khóa, mở khóa, import hàng loạt. */
export function NguoiDungPage() {
  const { message } = AntdApp.useApp()

  const [vaiTro, setVaiTro] = useState<string | undefined>(undefined)
  const [trangThai, setTrangThai] = useState<string | undefined>(undefined)
  const [tuKhoa, setTuKhoa] = useState('')
  const [phaiDoiMatKhau, setPhaiDoiMatKhau] = useState<string>('')

  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<NguoiDung | null>(null)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<NguoiDungFormValues>()
  const vaiTroDangChon = Form.useWatch('vaiTro', form)

  const [lockTarget, setLockTarget] = useState<NguoiDung | null>(null)
  const [lockForm] = Form.useForm<{ lyDo: string }>()

  const [passwordResult, setPasswordResult] = useState<{ email: string; matKhau: string } | null>(null)

  const [importOpen, setImportOpen] = useState(false)
  const [importText, setImportText] = useState('')
  const [importKetQua, setImportKetQua] = useState<ImportKetQua | null>(null)

  const doanhNghieps = useDoanhNghiepOptions(formOpen)

  const list = usePagedList<NguoiDung>(
    (page, pageSize) =>
      http.get<PagedResult<NguoiDung>>('/nguoi-dung', {
        page,
        pageSize,
        vaiTro,
        trangThai,
        tuKhoa: tuKhoa || undefined,
        phaiDoiMatKhau: phaiDoiMatKhau === '' ? undefined : phaiDoiMatKhau === 'true',
      }),
    [vaiTro, trangThai, tuKhoa, phaiDoiMatKhau],
  )

  const openCreate = () => {
    setEditing(null)
    form.resetFields()
    form.setFieldsValue({ vaiTro: R.SinhVien, hoSo: {} })
    setFormOpen(true)
  }

  const openEdit = (record: NguoiDung) => {
    setEditing(record)
    form.setFieldsValue({
      hoTen: record.hoTen,
      email: record.email,
      vaiTro: record.vaiTro,
      soDienThoai: record.soDienThoai ?? undefined,
      ngaySinh: record.ngaySinh ? dayjs(record.ngaySinh) : null,
      cccd: record.cccd ?? undefined,
      hoSo: {
        maSoSinhVien: record.hoSo?.maSoSinhVien ?? undefined,
        lop: record.hoSo?.lop ?? undefined,
        khoa: record.hoSo?.khoa ?? undefined,
        nganhHoc: record.hoSo?.nganhHoc ?? undefined,
        heDaoTao: record.hoSo?.heDaoTao ?? undefined,
        diemTichLuy: record.hoSo?.diemTichLuy ?? null,
        maSoGiangVien: record.hoSo?.maSoGiangVien ?? undefined,
        hocVi: record.hoSo?.hocVi ?? undefined,
        boMon: record.hoSo?.boMon ?? undefined,
        chuyenMon: record.hoSo?.chuyenMon ?? undefined,
        soSinhVienToiDa: record.hoSo?.soSinhVienToiDa ?? null,
        maSoCanBo: record.hoSo?.maSoCanBo ?? undefined,
        boPhan: record.hoSo?.boPhan ?? undefined,
        chucVu: record.hoSo?.chucVu ?? undefined,
        maDoanhNghiep: record.hoSo?.maDoanhNghiep ?? undefined,
        chucDanh: record.hoSo?.chucDanh ?? undefined,
      },
    })
    setFormOpen(true)
  }

  const submit = async (values: NguoiDungFormValues) => {
    const hoSo = {
      maSoSinhVien: values.hoSo?.maSoSinhVien?.trim() || null,
      lop: values.hoSo?.lop?.trim() || null,
      khoa: values.hoSo?.khoa?.trim() || null,
      nganhHoc: values.hoSo?.nganhHoc?.trim() || null,
      heDaoTao: values.hoSo?.heDaoTao?.trim() || null,
      diemTichLuy: values.hoSo?.diemTichLuy ?? null,
      maSoGiangVien: values.hoSo?.maSoGiangVien?.trim() || null,
      hocVi: values.hoSo?.hocVi?.trim() || null,
      boMon: values.hoSo?.boMon?.trim() || null,
      chuyenMon: values.hoSo?.chuyenMon?.trim() || null,
      soSinhVienToiDa: values.hoSo?.soSinhVienToiDa ?? null,
      maSoCanBo: values.hoSo?.maSoCanBo?.trim() || null,
      boPhan: values.hoSo?.boPhan?.trim() || null,
      chucVu: values.hoSo?.chucVu?.trim() || null,
      maDoanhNghiep: values.hoSo?.maDoanhNghiep || null,
      chucDanh: values.hoSo?.chucDanh?.trim() || null,
    }

    setSaving(true)
    try {
      if (editing) {
        await http.put(`/nguoi-dung/${editing.maNguoiDung}`, {
          hoTen: values.hoTen.trim(),
          soDienThoai: values.soDienThoai?.trim() || null,
          gioiTinh: values.gioiTinh?.trim() || null,
          ngaySinh: values.ngaySinh ? values.ngaySinh.format('YYYY-MM-DD') : null,
          diaChiThuongTru: values.diaChiThuongTru?.trim() || null,
          hoSo,
        })
        message.success('Đã cập nhật người dùng')
      } else {
        const data = await http.post<{ maNguoiDung: string; email: string; matKhauBanDau: string | null }>(
          '/nguoi-dung',
          {
            hoTen: values.hoTen.trim(),
            email: values.email.trim(),
            vaiTro: values.vaiTro,
            soDienThoai: values.soDienThoai?.trim() || null,
            gioiTinh: values.gioiTinh?.trim() || null,
            ngaySinh: values.ngaySinh ? values.ngaySinh.format('YYYY-MM-DD') : null,
            cccd: values.cccd?.trim() || null,
            diaChiThuongTru: values.diaChiThuongTru?.trim() || null,
            matKhau: values.matKhau?.trim() || null,
            hoSo,
          },
        )
        setPasswordResult({ email: data.email, matKhau: data.matKhauBanDau ?? '(xem cấu hình)' })
        message.success('Đã cấp tài khoản')
      }
      setFormOpen(false)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const submitLock = async (values: { lyDo: string }) => {
    if (!lockTarget) return
    setSaving(true)
    try {
      await http.patch(`/nguoi-dung/${lockTarget.maNguoiDung}/khoa`, { lyDo: values.lyDo.trim() })
      message.success('Đã khóa tài khoản')
      setLockTarget(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const moKhoa = async (record: NguoiDung) => {
    try {
      await http.patch(`/nguoi-dung/${record.maNguoiDung}/mo-khoa`)
      message.success('Đã mở khóa tài khoản')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const remove = async (record: NguoiDung) => {
    try {
      await http.del(`/nguoi-dung/${record.maNguoiDung}`)
      message.success('Đã xóa tài khoản')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const submitImport = async () => {
    const lines = importText
      .split(/\r?\n/)
      .map((line) => line.trim())
      .filter(Boolean)
    if (!lines.length) {
      message.error('Dán dữ liệu CSV trước khi import.')
      return
    }
    const rows = lines.map((line) => {
      const [hoTen = '', email = '', vaiTro2 = ''] = line.split(',').map((part) => part.trim())
      return { hoTen, email, vaiTro: vaiTro2 }
    })
    const invalid = rows.findIndex((row) => !row.hoTen || !row.email || !row.vaiTro)
    if (invalid >= 0) {
      message.error(`Dòng ${invalid + 1} thiếu dữ liệu (họ tên, email, vai trò).`)
      return
    }
    setSaving(true)
    try {
      const data = await http.post<ImportKetQua>('/nguoi-dung/import', { danhSach: rows })
      setImportKetQua(data)
      message.success(`Import xong: ${data.thanhCong} thành công, ${data.thatBai} lỗi`)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const columns: TableColumnsType<NguoiDung> = [
    {
      title: 'Người dùng',
      key: 'nguoiDung',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTen}</div>
          <div className="ojt-muted">{record.email}</div>
        </div>
      ),
    },
    {
      title: 'Vai trò',
      dataIndex: 'vaiTro',
      width: 180,
      render: (value: string) => <StatusTag map={VAI_TRO} value={value} />,
    },
    {
      title: 'Mã hồ sơ',
      key: 'maHoSo',
      width: 150,
      render: (_, record) => (
        <div style={{ fontSize: 12 }}>
          {record.hoSo?.maSoSinhVien ? <div>MSSV: {record.hoSo.maSoSinhVien}</div> : null}
          {record.hoSo?.maSoGiangVien ? <div>MSCB: {record.hoSo.maSoGiangVien}</div> : null}
          {record.hoSo?.maSoCanBo ? <div>MSCB: {record.hoSo.maSoCanBo}</div> : null}
          {record.hoSo?.tenDoanhNghiep ? <div>{record.hoSo.tenDoanhNghiep}</div> : null}
        </div>
      ),
    },
    { title: 'Điện thoại', dataIndex: 'soDienThoai', width: 130, render: (v: string | null) => v ?? '—' },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 140,
      render: (value: string) => <StatusTag map={TRANG_THAI_NGUOI_DUNG} value={value} />,
    },
    {
      title: 'Mật khẩu lần đầu',
      dataIndex: 'phaiDoiMatKhau',
      width: 140,
      render: (value: boolean) =>
        value ? <Tag color="gold">Chưa đổi</Tag> : <Tag color="green">Đã đổi</Tag>,
    },
    {
      title: 'Ngày cấp',
      dataIndex: 'ngayCapTaiKhoan',
      width: 120,
      render: (value: string | null) => formatDate(value),
    },
    {
      title: '',
      key: 'actions',
      width: 190,
      render: (_, record) => (
        <Space wrap>
          <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(record)} />
          {record.trangThai === 'HoatDong' ? (
            <Button
              size="small"
              danger
              icon={<LockOutlined />}
              onClick={() => {
                lockForm.setFieldsValue({ lyDo: '' })
                setLockTarget(record)
              }}
            />
          ) : (
            <Button size="small" icon={<UnlockOutlined />} onClick={() => void moKhoa(record)} />
          )}
          <Popconfirm title="Xóa tài khoản?" okText="Xóa" cancelText="Hủy" onConfirm={() => void remove(record)}>
            <Button size="small" danger icon={<DeleteOutlined />} />
          </Popconfirm>
        </Space>
      ),
    },
  ]

  const isSinhVien = vaiTroDangChon === R.SinhVien
  const isGiangVien = vaiTroDangChon === R.GiangVien
  const isGiaoVu = vaiTroDangChon === R.GiaoVu
  const isNhanVien = vaiTroDangChon === R.NhanVienDN

  return (
    <div>
      <PageHeader
        title="Tài khoản người dùng"
        description="Cấp tài khoản cho sinh viên, giảng viên, giáo vụ, doanh nghiệp và quản trị; mật khẩu ban đầu giống nhau cho mọi tài khoản."
        extra={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            <Button icon={<ImportOutlined />} onClick={() => {
              setImportOpen(true)
              setImportKetQua(null)
            }}>
              Import
            </Button>
            <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
              Cấp tài khoản
            </Button>
          </Space>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={12} md={7}>
            <Input.Search placeholder="Họ tên, email, mã số…" allowClear onSearch={setTuKhoa} />
          </Col>
          <Col xs={12} sm={6} md={5}>
            <Select
              allowClear
              placeholder="Vai trò"
              style={{ width: '100%' }}
              value={vaiTro}
              onChange={setVaiTro}
              options={VAI_TRO_OPTIONS}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Select
              allowClear
              placeholder="Trạng thái"
              style={{ width: '100%' }}
              value={trangThai}
              onChange={setTrangThai}
              options={optionsOf(TRANG_THAI_NGUOI_DUNG)}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Select
              style={{ width: '100%' }}
              value={phaiDoiMatKhau}
              onChange={setPhaiDoiMatKhau}
              options={[
                { value: '', label: 'Mọi mật khẩu' },
                { value: 'true', label: 'Chưa đổi MK' },
                { value: 'false', label: 'Đã đổi MK' },
              ]}
            />
          </Col>
          <Col>
            <Tag color="blue">Tổng: {list.total}</Tag>
          </Col>
        </Row>

        <DataTable list={list} columns={columns} rowKey="maNguoiDung" scrollX={1150} emptyText="Chưa có người dùng" />
      </Card>

      <Modal
        open={formOpen}
        title={editing ? 'Cập nhật người dùng' : 'Cấp tài khoản mới'}
        okText="Lưu"
        cancelText="Hủy"
        width={860}
        confirmLoading={saving}
        onCancel={() => setFormOpen(false)}
        onOk={() => form.submit()}
        forceRender
      >
        <Form<NguoiDungFormValues> form={form} layout="vertical" onFinish={submit}>
          <Row gutter={12}>
            <Col xs={24} md={8}>
              <Form.Item name="hoTen" label="Họ tên" rules={[{ required: true, message: 'Nhập họ tên.' }, { max: 100 }]}>
                <Input maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item
                name="email"
                label="Email đăng nhập"
                rules={[
                  { required: true, message: 'Nhập email.' },
                  { type: 'email', message: 'Email không đúng định dạng.' },
                ]}
              >
                <Input disabled={Boolean(editing)} placeholder="ten@sv.ute.udn.vn" />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="vaiTro" label="Vai trò" rules={[{ required: true, message: 'Chọn vai trò.' }]}>
                <Select disabled={Boolean(editing)} options={VAI_TRO_OPTIONS} />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={12}>
            <Col xs={12} md={6}>
              <Form.Item name="soDienThoai" label="Số điện thoại">
                <Input maxLength={15} />
              </Form.Item>
            </Col>
            <Col xs={12} md={6}>
              <Form.Item name="gioiTinh" label="Giới tính">
                <Select
                  allowClear
                  options={[
                    { value: 'Nam', label: 'Nam' },
                    { value: 'Nu', label: 'Nữ' },
                    { value: 'Khac', label: 'Khác' },
                  ]}
                />
              </Form.Item>
            </Col>
            <Col xs={12} md={6}>
              <Form.Item name="ngaySinh" label="Ngày sinh">
                <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
            <Col xs={12} md={6}>
              <Form.Item name="cccd" label="CCCD">
                <Input maxLength={12} disabled={Boolean(editing)} />
              </Form.Item>
            </Col>
          </Row>

          <Form.Item name="diaChiThuongTru" label="Địa chỉ thường trú">
            <Input maxLength={255} />
          </Form.Item>

          {!editing ? (
            <Form.Item name="matKhau" label="Mật khẩu ban đầu (bỏ trống dùng mật khẩu mặc định)">
              <Input.Password placeholder="Ojt@2026" />
            </Form.Item>
          ) : null}

          <Card size="small" title="Hồ sơ theo vai trò" style={{ marginBottom: 8 }}>
            {isSinhVien ? (
              <Row gutter={12}>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'maSoSinhVien']} label="Mã số sinh viên">
                    <Input maxLength={20} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'lop']} label="Lớp">
                    <Input maxLength={20} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'khoa']} label="Khoa">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'nganhHoc']} label="Ngành học">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'heDaoTao']} label="Hệ đào tạo">
                    <Input maxLength={50} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'diemTichLuy']} label="Điểm tích lũy">
                    <InputNumber min={0} max={100} step={0.01} style={{ width: '100%' }} />
                  </Form.Item>
                </Col>
              </Row>
            ) : null}

            {isGiangVien ? (
              <Row gutter={12}>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'maSoGiangVien']} label="Mã số giảng viên">
                    <Input maxLength={20} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'hocVi']} label="Học vị">
                    <Input maxLength={50} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'boMon']} label="Bộ môn">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'chuyenMon']} label="Chuyên môn">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'soSinhVienToiDa']} label="SV tối đa">
                    <InputNumber min={0} max={100} style={{ width: '100%' }} />
                  </Form.Item>
                </Col>
              </Row>
            ) : null}

            {isGiaoVu ? (
              <Row gutter={12}>
                <Col xs={12} md={8}>
                  <Form.Item name={['hoSo', 'maSoCanBo']} label="Mã số cán bộ">
                    <Input maxLength={20} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={8}>
                  <Form.Item name={['hoSo', 'boPhan']} label="Bộ phận">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={8}>
                  <Form.Item name={['hoSo', 'chucVu']} label="Chức vụ">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
              </Row>
            ) : null}

            {isNhanVien ? (
              <Row gutter={12}>
                <Col xs={24} md={10}>
                  <Form.Item name={['hoSo', 'maDoanhNghiep']} label="Doanh nghiệp">
                    <Select
                      showSearch
                      optionFilterProp="label"
                      allowClear
                      loading={doanhNghieps.loading}
                      options={(doanhNghieps.data ?? []).map((item) => ({
                        value: item.maDoanhNghiep,
                        label: item.tenDoanhNghiep,
                      }))}
                    />
                  </Form.Item>
                </Col>
                <Col xs={12} md={7}>
                  <Form.Item name={['hoSo', 'chucDanh']} label="Chức danh">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={7}>
                  <Form.Item name={['hoSo', 'soSinhVienHuongDanToiDa']} label="SV hướng dẫn tối đa">
                    <InputNumber min={0} max={100} style={{ width: '100%' }} />
                  </Form.Item>
                </Col>
              </Row>
            ) : null}

            {([R.Admin, R.LanhDaoKhoa, R.TrungKhoa, R.TrungBoMon] as string[]).includes(vaiTroDangChon as string) ? (
              <Text type="secondary">Vai trò này không có hồ sơ nghiệp vụ riêng.</Text>
            ) : null}
          </Card>
        </Form>
      </Modal>

      <Modal
        open={Boolean(lockTarget)}
        title={`Khóa tài khoản: ${lockTarget?.hoTen ?? ''}`}
        okText="Khóa"
        cancelText="Hủy"
        okButtonProps={{ danger: true }}
        confirmLoading={saving}
        onCancel={() => setLockTarget(null)}
        onOk={() => lockForm.submit()}
        forceRender
      >
        <Form form={lockForm} layout="vertical" onFinish={submitLock}>
          <Form.Item name="lyDo" label="Lý do khóa" rules={[{ required: true, message: 'Nhập lý do khóa.' }, { max: 300 }]}>
            <Input.TextArea rows={3} maxLength={300} showCount />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={Boolean(passwordResult)}
        title="Cấp tài khoản thành công"
        okText="Đã sao chép"
        onOk={() => setPasswordResult(null)}
        onCancel={() => setPasswordResult(null)}
        cancelButtonProps={{ style: { display: 'none' } }}
        forceRender
      >
        <Alert
          type="success"
          showIcon
          style={{ marginBottom: 12 }}
          message="Mật khẩu ban đầu chỉ hiển thị một lần — hãy gửi cho người dùng ngay."
        />
        <Paragraph>
          Email: <Text copyable>{passwordResult?.email}</Text>
        </Paragraph>
        <Paragraph>
          Mật khẩu ban đầu: <Text strong copyable>{passwordResult?.matKhau}</Text>
        </Paragraph>
        <Paragraph type="secondary" style={{ marginBottom: 0 }}>
          Người dùng phải đổi mật khẩu ở lần đăng nhập đầu tiên (hạn 7 ngày, quá hạn chỉ cảnh báo).
        </Paragraph>
      </Modal>

      <Modal
        open={importOpen}
        title="Cấp tài khoản hàng loạt"
        okText="Import"
        cancelText="Đóng"
        confirmLoading={saving}
        onCancel={() => setImportOpen(false)}
        onOk={() => void submitImport()}
        width={720}
        forceRender
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 12 }}
          message="Mỗi dòng một tài khoản: Họ tên, Email, Vai trò"
          description="Ví dụ: Nguyễn Văn A, nguyenvana@sv.ute.udn.vn, SinhVien"
        />
        <Input.TextArea
          rows={10}
          value={importText}
          onChange={(event) => setImportText(event.target.value)}
          placeholder={'Nguyễn Văn A, nguyenvana@sv.ute.udn.vn, SinhVien\nTrần Thị B, tranthib@gv.ute.udn.vn, GiangVien'}
          disabled={Boolean(importKetQua)}
        />
        {importKetQua ? (
          <Alert
            style={{ marginTop: 16 }}
            type={importKetQua.thatBai > 0 ? 'warning' : 'success'}
            showIcon
            message={`Tổng ${importKetQua.tongSoDong} dòng · Thành công ${importKetQua.thanhCong} · Thất bại ${importKetQua.thatBai}`}
            description={
              importKetQua.loi.length ? (
                <ul style={{ marginBottom: 0 }}>
                  {importKetQua.loi.map((loi, index) => (
                    <li key={index}>{loi}</li>
                  ))}
                </ul>
              ) : (
                'Import hoàn tất. Mật khẩu ban đầu dùng chung theo cấu hình.'
              )
            }
          />
        ) : null}
        {!importKetQua ? (
          <Paragraph type="secondary" style={{ marginTop: 12, marginBottom: 0 }}>
            Import dùng mật khẩu mặc định của hệ thống. Ngày tạo: {formatDateTime(dayjs().toISOString())}
          </Paragraph>
        ) : null}
      </Modal>
    </div>
  )
}
