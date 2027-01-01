import { CheckSquareOutlined, MailOutlined, SendOutlined, UserAddOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Checkbox,
  Col,
  Form,
  Input,
  Radio,
  Row,
  Select,
  Space,
  Table,
  Tabs,
  Tag,
  Tooltip,
} from 'antd'
import type { ColumnsType } from 'antd/es/table'
import type { Key, ReactNode } from 'react'
import { useEffect, useMemo, useRef, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { MAU_THU_DN, TRANG_THAI_DOANH_NGHIEP } from '../constants/labels'
import { useAsync } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type {
  CapTaiKhoanHangLoatKetQua,
  DoanhNghiepDeGuiMail,
  GuiHangLoatThuKetQua,
  KetQuaThuHangLoatItem,
  GuiThongBaoKetQua,
  MauMail,
  NguoiDung,
} from '../types/models'

interface GuiMailValues {
  maMau: string
  kieuNguoiNhan: 'heThong' | 'emailTiep'
  maNguoiDung?: string
  emailNhan?: string
  tenNguoiNhan?: string
  tieuDe: string
  noiDung: string
  urlDiDen?: string
}

const NHOM_NHAN_LABEL: Record<string, string> = {
  DoanhNghiep: 'Doanh nghiệp',
  SinhVien: 'Sinh viên',
  GiangVien: 'Giảng viên',
  CaNhan: 'Cá nhân',
}

const MAU_THU_OPTIONS = Object.entries(MAU_THU_DN).map(([value, item]) => ({ value, label: item.label }))

/**
 * Gửi mail & cấp tài khoản doanh nghiệp:
 * - Tab «Hàng loạt»: tick checkbox nhiều DN → gửi mẫu thư và/hoặc cấp tài khoản HR/Mentor một lượt.
 * - Tab «Gửi 1 mail»: giữ tương thích các nút «Gửi thư cảm ơn» ở Đề xuất DN / Phân công.
 */
export function GuiMailPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const [searchParams] = useSearchParams()
  const [form] = Form.useForm<GuiMailValues>()
  const daCoPrefill = [...searchParams.keys()].some((k) => k === 'maMau' || k === 'emailNhan' || k.startsWith('bien_'))
  const [tab, setTab] = useState<string>(daCoPrefill ? 'don' : 'hangloat')
  const [sending, setSending] = useState(false)
  const [ketQua, setKetQua] = useState<string | null>(null)
  const [bienValues, setBienValues] = useState<Record<string, string>>({})
  const [maMauChon, setMaMauChon] = useState<string | undefined>(undefined)
  const daPrefill = useRef(false)

  // Trạng thái hàng loạt
  const [chonDn, setChonDn] = useState<Key[]>([])
  const [tuKhoaDn, setTuKhoaDn] = useState('')
  const [guiMailLo, setGuiMailLo] = useState(true)
  const [capTaiKhoanLo, setCapTaiKhoanLo] = useState(false)
  const [mauThu, setMauThu] = useState('CamOnHopTac')
  const [tieuDeMau, setTieuDeMau] = useState('')
  const [noiDungMau, setNoiDungMau] = useState('')
  const [ketQuaGuiLo, setKetQuaGuiLo] = useState<GuiHangLoatThuKetQua | null>(null)
  const [ketQuaCapLo, setKetQuaCapLo] = useState<CapTaiKhoanHangLoatKetQua | null>(null)
  const [loiLo, setLoiLo] = useState<string[]>([])

  const canPickUser = hasRole(R.GiaoVu, R.Admin)
  const kieuNguoiNhan = Form.useWatch('kieuNguoiNhan', form) ?? 'emailTiep'

  const mauMails = useAsync(async () => http.get<MauMail[]>('/thong-bao/mau-mail'), [])
  const danhSachDn = useAsync(async () => http.get<DoanhNghiepDeGuiMail[]>('/doanh-nghiep/de-gui-mail'), [])
  const users = useAsync(async () => {
    if (!canPickUser) return [] as NguoiDung[]
    const result = await http.get<PagedResult<NguoiDung>>('/nguoi-dung', { page: 1, pageSize: 300 })
    return result.items
  }, [canPickUser])

  const mauDangChon = (mauMails.data ?? []).find((m) => m.maMau === maMauChon)

  const dnsLoc = useMemo(() => {
    const tu = tuKhoaDn.trim().toLowerCase()
    const all = danhSachDn.data ?? []
    if (!tu) return all
    return all.filter((d) => `${d.tenDoanhNghiep} ${d.maSoThue ?? ''}`.toLowerCase().includes(tu))
  }, [danhSachDn.data, tuKhoaDn])

  const apDungMau = (maMau: string, bienMacDinh?: Record<string, string>) => {
    const mau = (mauMails.data ?? []).find((m) => m.maMau === maMau)
    if (!mau) return
    setMaMauChon(maMau)
    setBienValues(bienMacDinh ?? {})
    let tieuDe = mau.tieuDeMau
    let noiDung = mau.noiDungMau
    if (bienMacDinh) {
      for (const [token, giaTri] of Object.entries(bienMacDinh)) {
        if (!giaTri) continue
        tieuDe = tieuDe.split(`{${token}}`).join(giaTri)
        noiDung = noiDung.split(`{${token}}`).join(giaTri)
      }
    }
    form.setFieldsValue({ maMau, tieuDe, noiDung, urlDiDen: mau.urlMacDinh ?? undefined })
  }

  // Prefill từ các nút "Gửi thư cảm ơn" ở màn Đề xuất DN / Phân công (query params bien_<Token>).
  // eslint-disable-next-line react/set-state-in-effect
  useEffect(() => {
    if (daPrefill.current || !mauMails.data || mauMails.data.length === 0) return
    daPrefill.current = true
    const maMauParam = searchParams.get('maMau')
    const bien: Record<string, string> = {}
    searchParams.forEach((value, key) => {
      if (key.startsWith('bien_')) bien[key.slice('bien_'.length)] = value
    })
    const emailNhan = searchParams.get('emailNhan')
    const tenNguoiNhan = searchParams.get('tenNguoiNhan')
    form.setFieldsValue({
      kieuNguoiNhan: emailNhan ? 'emailTiep' : 'heThong',
      emailNhan: emailNhan ?? undefined,
      tenNguoiNhan: tenNguoiNhan ?? undefined,
    })
    // oxlint-disable-next-line react/set-state-in-effect
    if (maMauParam) apDungMau(maMauParam, bien)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [mauMails.data])

  const dienBienVaoNoiDung = () => {
    const values = form.getFieldsValue()
    let tieuDe = values.tieuDe ?? ''
    let noiDung = values.noiDung ?? ''
    for (const [token, giaTri] of Object.entries(bienValues)) {
      if (!giaTri) continue
      tieuDe = tieuDe.split(`{${token}}`).join(giaTri)
      noiDung = noiDung.split(`{${token}}`).join(giaTri)
    }
    form.setFieldsValue({ tieuDe, noiDung })
    message.success('Đã điền các biến vào tiêu đề và nội dung.')
  }

  const submitDon = async (values: GuiMailValues) => {
    setSending(true)
    setKetQua(null)
    try {
      const data = await http.post<GuiThongBaoKetQua>('/thong-bao/gui-mail', {
        maMau: values.maMau,
        maNguoiDung: values.kieuNguoiNhan === 'heThong' ? values.maNguoiDung : undefined,
        emailNhan: values.kieuNguoiNhan === 'emailTiep' ? values.emailNhan?.trim() : undefined,
        tenNguoiNhan:
          values.kieuNguoiNhan === 'emailTiep' ? values.tenNguoiNhan?.trim() || undefined : undefined,
        tieuDe: values.tieuDe.trim(),
        noiDung: values.noiDung.trim(),
        urlDiDen: values.urlDiDen?.trim() || undefined,
      })
      const tb = data.thongBaos?.[0]
      const msg =
        tb && !tb.daGuiMail
          ? 'SMTP lỗi tạm thời — mail đã được xếp hàng đợi và hệ thống sẽ tự gửi lại.'
          : 'Đã gửi mail thành công.'
      setKetQua(msg)
      if (tb && !tb.daGuiMail) message.warning(msg)
      else message.success(msg)
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSending(false)
    }
  }

  const thucHienHangLoat = async () => {
    const maDoanhNghips = chonDn.map(String)
    if (maDoanhNghips.length === 0) {
      message.warning('Hãy tick chọn ít nhất một doanh nghiệp.')
      return
    }
    if (!guiMailLo && !capTaiKhoanLo) {
      message.warning('Hãy chọn ít nhất một thao tác: gửi thư hoặc cấp tài khoản.')
      return
    }
    setSending(true)
    setKetQuaGuiLo(null)
    setKetQuaCapLo(null)
    setLoiLo([])
    const loi: string[] = []
    try {
      if (guiMailLo) {
        const kq = await http.post<GuiHangLoatThuKetQua>('/thu-doanh-nghiep/gui-hang-loat', {
          maDoanhNghips,
          mauThu,
          tieuDe: tieuDeMau.trim() || undefined,
          noiDung: noiDungMau.trim() || undefined,
          kenh: 'HeThong',
        })
        setKetQuaGuiLo(kq)
        message.success(`Đã gửi thư cho ${kq.soThanhCong}/${kq.tongSo} doanh nghiệp.`)
      }
    } catch (err) {
      loi.push(`Gửi thư: ${toApiError(err).message}`)
    }
    try {
      if (capTaiKhoanLo) {
        const kq = await http.post<CapTaiKhoanHangLoatKetQua>('/de-xuat-doanh-nghiep/cap-tai-khoan-hang-loat', {
          maDoanhNghips,
        })
        setKetQuaCapLo(kq)
        message.success(`Đã cấp tài khoản cho ${kq.soDaCap}/${kq.tongSo} doanh nghiệp.`)
      }
    } catch (err) {
      loi.push(`Cấp tài khoản: ${toApiError(err).message}`)
    }
    setLoiLo(loi)
    if (loi.length) message.error(loi.join(' · '))
    setSending(false)
  }

  const columnsDn: ColumnsType<DoanhNghiepDeGuiMail> = [
    {
      title: 'Doanh nghiệp',
      dataIndex: 'tenDoanhNghiep',
      render: (_, r) => (
        <div>
          <div style={{ fontWeight: 600 }}>{r.tenDoanhNghiep}</div>
          <div style={{ fontSize: 12, color: '#8b9bb4' }}>MST: {r.maSoThue || '—'}</div>
        </div>
      ),
    },
    {
      title: 'Email liên hệ',
      dataIndex: 'emailLienHe',
      render: (v?: string | null) =>
        v ? <span>{v}</span> : <Tag color="orange">Chưa có email</Tag>,
    },
    {
      title: 'Thông tin HR/Mentor',
      dataIndex: 'coDeXuatHrMentor',
      width: 160,
      render: (co: boolean) =>
        co ? <Tag color="green">Có đề xuất</Tag> : <Tag>Chưa có đề xuất</Tag>,
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 150,
      render: (v: string) => <StatusTag map={TRANG_THAI_DOANH_NGHIEP} value={v} />,
    },
    {
      title: 'Tài khoản',
      dataIndex: 'soTaiKhoanDangNhap',
      width: 110,
      align: 'center',
      render: (v: number) =>
        v > 0 ? <Tag color="green">{v} TK</Tag> : <Tag color="orange">Chưa có</Tag>,
    },
  ]

  const tabHangLoat = (
    <div>
      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 16 }}
        message="Tick chọn các doanh nghiệp bên dưới, sau đó chọn thao tác cần làm và bấm «Thực hiện hàng loạt»."
        description="Mẫu thư tự điền tên doanh nghiệp & người gửi riêng cho từng DN, lưu lịch sử thư. Cấp tài khoản lấy thông tin HR/Mentor từ đề xuất đã duyệt và tự gửi mail kèm mật khẩu mặc định."
      />

      <Card size="small" style={{ marginBottom: 16 }}>
        <Space direction="vertical" size={12} style={{ width: '100%' }}>
          <Checkbox checked={guiMailLo} onChange={(e) => setGuiMailLo(e.target.checked)}>
            <MailOutlined /> <strong>Gửi thư hàng loạt</strong> cho các DN đã chọn
          </Checkbox>
          {guiMailLo ? (
            <Row gutter={[12, 12]}>
              <Col xs={24} md={8}>
                <div style={{ fontSize: 12, color: '#64748b', marginBottom: 4 }}>Mẫu thư</div>
                <Select
                  style={{ width: '100%' }}
                  value={mauThu}
                  onChange={setMauThu}
                  options={MAU_THU_OPTIONS}
                />
              </Col>
              <Col xs={24} md={8}>
                <div style={{ fontSize: 12, color: '#64748b', marginBottom: 4 }}>
                  Tiêu đề tuỳ chỉnh (để trống = dùng mẫu)
                </div>
                <Input
                  value={tieuDeMau}
                  onChange={(e) => setTieuDeMau(e.target.value)}
                  placeholder="Để trống để tự render theo mẫu"
                />
              </Col>
              <Col xs={24} md={8}>
                <div style={{ fontSize: 12, color: '#64748b', marginBottom: 4 }}>
                  Nội dung tuỳ chỉnh (để trống = dùng mẫu)
                </div>
                <Input
                  value={noiDungMau}
                  onChange={(e) => setNoiDungMau(e.target.value)}
                  placeholder={mauThu === 'TuyChinh' ? 'Nhập nội dung thư…' : 'Để trống để dùng mẫu'}
                />
              </Col>
            </Row>
          ) : null}

          <Checkbox checked={capTaiKhoanLo} onChange={(e) => setCapTaiKhoanLo(e.target.checked)}>
            <UserAddOutlined /> <strong>Cấp tài khoản HR/Mentor hàng loạt</strong> cho các DN đã chọn (tự gửi mail tài khoản)
          </Checkbox>
        </Space>
      </Card>

      <Card
        size="small"
        title={
          <Space wrap>
            <CheckSquareOutlined />
            <span>Danh sách doanh nghiệp</span>
            <Tag color="blue">Đã chọn {chonDn.length}</Tag>
          </Space>
        }
        extra={
          <Space wrap>
            <Input.Search
              allowClear
              placeholder="Tên DN, mã số thuế…"
              value={tuKhoaDn}
              onChange={(e) => setTuKhoaDn(e.target.value)}
              style={{ width: 240 }}
            />
            <Button type="primary" icon={<SendOutlined />} loading={sending} onClick={() => void thucHienHangLoat()}>
              Thực hiện hàng loạt ({chonDn.length})
            </Button>
          </Space>
        }
      >
        <Table<DoanhNghiepDeGuiMail>
          rowKey="maDoanhNghiep"
          size="small"
          loading={danhSachDn.loading}
          columns={columnsDn}
          dataSource={dnsLoc}
          rowSelection={{ selectedRowKeys: chonDn, onChange: setChonDn }}
          pagination={{ pageSize: 10, showSizeChanger: true, showTotal: (t) => `Tổng ${t} doanh nghiệp` }}
        />
      </Card>

      {loiLo.length > 0 ? (
        <Alert type="error" showIcon style={{ marginTop: 16 }} message="Có thao tác không hoàn thành" description={loiLo.join(' · ')} />
      ) : null}

      {ketQuaGuiLo ? (
        <Card size="small" title="Kết quả gửi thư hàng loạt" style={{ marginTop: 16 }}>
          <Alert
            type={ketQuaGuiLo.soLoi > 0 ? 'warning' : 'success'}
            showIcon
            style={{ marginBottom: 12 }}
            message={`${ketQuaGuiLo.soThanhCong}/${ketQuaGuiLo.tongSo} doanh nghiệp đã ghi nhận gửi thư (${ketQuaGuiLo.soDaGuiMail} mail gửi được ngay), ${ketQuaGuiLo.soLoi} lỗi.`}
            description="Nếu SMTP chưa bật, thư vẫn được lưu lịch sử và xếp hàng đợi để hệ thống tự gửi lại."
          />
          <Table<KetQuaThuHangLoatItem>
            rowKey="maDoanhNghiep"
            size="small"
            pagination={false}
            dataSource={ketQuaGuiLo.ketQua}
            columns={[
              { title: 'Doanh nghiệp', dataIndex: 'tenDoanhNghiep' },
              { title: 'Email đích', dataIndex: 'emailDich', render: (v?: string) => v || '—' },
              {
                title: 'Kết quả',
                dataIndex: 'thanhCong',
                width: 140,
                render: (ok: boolean, r) =>
                  ok ? (
                    <Tag color={r.daGuiMail ? 'green' : 'gold'}>{r.daGuiMail ? 'Đã gửi mail' : 'Đã xếp hàng'}</Tag>
                  ) : (
                    <Tag color="red">{r.loi || 'Lỗi'}</Tag>
                  ),
              },
            ]}
          />
        </Card>
      ) : null}

      {ketQuaCapLo ? (
        <Card size="small" title="Kết quả cấp tài khoản hàng loạt" style={{ marginTop: 16 }}>
          <Alert
            type={ketQuaCapLo.soLoi > 0 ? 'warning' : 'success'}
            showIcon
            style={{ marginBottom: 12 }}
            message={`${ketQuaCapLo.soDaCap}/${ketQuaCapLo.tongSo} doanh nghiệp được cấp mới · ${ketQuaCapLo.soBoQua} bỏ qua · ${ketQuaCapLo.soLoi} lỗi.`}
            description={
              ketQuaCapLo.matKhauBanDau
                ? `Mật khẩu ban đầu (chỉ hiển thị 1 lần): ${ketQuaCapLo.matKhauBanDau}. Hệ thống đã tự gửi mail tài khoản cho từng nhân viên.`
                : undefined
            }
          />
          <Table
            rowKey="maDoanhNghiep"
            size="small"
            pagination={false}
            dataSource={ketQuaCapLo.ketQua}
            columns={[
              { title: 'Doanh nghiệp', dataIndex: 'tenDoanhNghiep' },
              {
                title: 'Tài khoản tạo mới',
                dataIndex: 'taiKhoanDaTao',
                render: (ds: { email: string; vaiTroNoiBo: string; daGuiMail: boolean }[] = []) =>
                  ds.length === 0 ? '—' : ds.map((x) => `${x.email} (${x.vaiTroNoiBo})`).join(', '),
              },
              {
                title: 'Trạng thái',
                dataIndex: 'trangThai',
                width: 160,
                render: (v: string, r: { loi?: string | null; canhBao?: string | null }) => {
                  const color =
                    v === 'DaCap' ? 'green' : v === 'DaCoTaiKhoan' ? 'blue' : v === 'Loi' ? 'red' : 'orange'
                  return (
                    <TooltipText text={r.loi || r.canhBao || ''}>
                      <Tag color={color}>{v}</Tag>
                    </TooltipText>
                  )
                },
              },
            ]}
          />
        </Card>
      ) : null}
    </div>
  )

  const tabDon = (
    <Card>
      {ketQua ? <Alert type="success" showIcon style={{ marginBottom: 16 }} message={ketQua} /> : null}
      <Form<GuiMailValues> form={form} layout="vertical" onFinish={submitDon} initialValues={{ kieuNguoiNhan: 'emailTiep' }}>
        <Row gutter={16}>
          <Col xs={24} md={12}>
            <Form.Item
              name="maMau"
              label="Mẫu mail nghiệp vụ"
              rules={[{ required: true, message: 'Hãy chọn mẫu mail.' }]}
              extra="Ví dụ: “Thư cảm ơn doanh nghiệp” sau khi duyệt đề xuất, “Cảm ơn mở thêm chỉ tiêu” sau khi DN đồng ý mở slot."
            >
              <Select
                showSearch
                optionFilterProp="label"
                placeholder="Chọn mẫu mail…"
                loading={mauMails.loading}
                options={(mauMails.data ?? []).map((m) => ({
                  value: m.maMau,
                  label: `${m.tenMau} — ${NHOM_NHAN_LABEL[m.nhomNguoiNhan] ?? m.nhomNguoiNhan}`,
                }))}
                onChange={(v) => apDungMau(v)}
              />
            </Form.Item>
          </Col>
          <Col xs={24} md={12}>
            <Form.Item name="urlDiDen" label="Đường dẫn mở trong hệ thống (tùy chọn)">
              <Input placeholder="/bai-tuyen-dung" maxLength={255} />
            </Form.Item>
          </Col>
        </Row>

        <Form.Item name="kieuNguoiNhan" label="Người nhận" rules={[{ required: true }]}>
          <Radio.Group
            options={[
              { value: 'heThong', label: 'Người dùng trong hệ thống (SV/GV/DN…)' },
              { value: 'emailTiep', label: 'Email trực tiếp (DN ngoài chưa có tài khoản)' },
            ]}
          />
        </Form.Item>

        {kieuNguoiNhan === 'heThong' ? (
          canPickUser ? (
            <Form.Item
              name="maNguoiDung"
              label="Người nhận"
              rules={[{ required: true, message: 'Hãy chọn người nhận trong hệ thống.' }]}
            >
              <Select
                showSearch
                loading={users.loading}
                optionFilterProp="label"
                placeholder="Tìm theo họ tên hoặc email"
                options={(users.data ?? []).map((u) => ({
                  value: u.maNguoiDung,
                  label: `${u.hoTen} — ${u.email}`,
                }))}
              />
            </Form.Item>
          ) : (
            <Alert
              type="info"
              showIcon
              style={{ marginBottom: 16 }}
              message="Chỉ Giáo vụ/Admin chọn được người dùng hệ thống. Bạn hãy chuyển sang “Email trực tiếp” và nhập địa chỉ email của người nhận."
            />
          )
        ) : (
          <Row gutter={16}>
            <Col xs={24} md={12}>
              <Form.Item
                name="emailNhan"
                label="Email người nhận"
                rules={[
                  { required: true, message: 'Nhập email người nhận.' },
                  { type: 'email', message: 'Email không hợp lệ.' },
                ]}
              >
                <Input placeholder="hr@congty.com" maxLength={150} />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="tenNguoiNhan" label="Tên người nhận (lời chào, tùy chọn)">
                <Input placeholder="Anh/Chị phụ trách nhân sự" maxLength={150} />
              </Form.Item>
            </Col>
          </Row>
        )}

        {mauDangChon && mauDangChon.bienDung.length > 0 ? (
          <>
            <Row gutter={16} align="bottom">
              {mauDangChon.bienDung.map((token) => {
                const tenBien = token.replace(/[{}]/g, '')
                return (
                  <Col xs={24} sm={12} md={8} key={token}>
                    <Form.Item label={`Biến ${token}`}>
                      <Input
                        value={bienValues[tenBien] ?? ''}
                        placeholder={`Nhập ${tenBien}…`}
                        maxLength={200}
                        onChange={(e) => setBienValues((prev) => ({ ...prev, [tenBien]: e.target.value }))}
                      />
                    </Form.Item>
                  </Col>
                )
              })}
            </Row>
            <div style={{ marginBottom: 16 }}>
              <Space wrap>
                <Button icon={<MailOutlined />} onClick={dienBienVaoNoiDung}>
                  Điền biến vào tiêu đề/nội dung
                </Button>
                <span className="ojt-muted">Hoặc sửa trực tiếp các chữ trong ngoặc {'{...}'} bên dưới.</span>
              </Space>
            </div>
          </>
        ) : null}

        <Form.Item
          name="tieuDe"
          label="Tiêu đề"
          rules={[{ required: true, message: 'Nhập tiêu đề.' }, { max: 150, message: 'Tối đa 150 ký tự.' }]}
        >
          <Input placeholder="Tiêu đề mail" maxLength={150} showCount />
        </Form.Item>

        <Form.Item
          name="noiDung"
          label="Nội dung"
          rules={[{ required: true, message: 'Nhập nội dung.' }, { max: 2000, message: 'Tối đa 2.000 ký tự.' }]}
          extra="Mail được gửi dạng HTML chuyên nghiệp của Khoa (header trường, lời chào người nhận, nút mở hệ thống, footer)."
        >
          <Input.TextArea rows={7} placeholder="Nội dung mail…" maxLength={2000} showCount />
        </Form.Item>

        <Button type="primary" htmlType="submit" icon={<SendOutlined />} loading={sending}>
          Gửi mail
        </Button>
      </Form>
    </Card>
  )

  return (
    <div>
      <PageHeader
        title="Gửi mail & cấp tài khoản doanh nghiệp"
        description="Tick chọn doanh nghiệp để gửi thư cảm ơn / thông báo và cấp tài khoản HR/Mentor hàng loạt."
      />
      <Tabs
        activeKey={tab}
        onChange={setTab}
        items={[
          { key: 'hangloat', label: <span><CheckSquareOutlined /> Hàng loạt theo doanh nghiệp</span>, children: tabHangLoat },
          { key: 'don', label: <span><MailOutlined /> Gửi 1 mail theo mẫu</span>, children: tabDon },
        ]}
      />
    </div>
  )
}

/** Tooltip nhẹ cho mã trạng thái hàng loạt (giữ bảng kết quả gọn). */
function TooltipText({ text, children }: { text: string; children: ReactNode }) {
  if (!text) return <>{children}</>
  return <Tooltip title={text}>{children}</Tooltip>
}
