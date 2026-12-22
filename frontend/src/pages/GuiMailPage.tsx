import { MailOutlined, SendOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Col,
  Form,
  Input,
  Radio,
  Row,
  Select,
  Space,
} from 'antd'
import { useEffect, useRef, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { useAsync } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { GuiThongBaoKetQua, MauMail, NguoiDung } from '../types/models'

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

/**
 * Trang Gửi mail riêng: chọn mẫu nghiệp vụ (cảm ơn DN, cảm ơn mở thêm chỉ tiêu,
 * thông báo SV/GV…), điền biến, gửi tới người dùng hệ thống hoặc email trực tiếp.
 */
export function GuiMailPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const [searchParams] = useSearchParams()
  const [form] = Form.useForm<GuiMailValues>()
  const [sending, setSending] = useState(false)
  const [ketQua, setKetQua] = useState<string | null>(null)
  const [bienValues, setBienValues] = useState<Record<string, string>>({})
  const [maMauChon, setMaMauChon] = useState<string | undefined>(undefined)
  const daPrefill = useRef(false)

  const canPickUser = hasRole(R.GiaoVu, R.Admin)
  const kieuNguoiNhan = Form.useWatch('kieuNguoiNhan', form) ?? 'emailTiep'

  const mauMails = useAsync(async () => http.get<MauMail[]>('/thong-bao/mau-mail'), [])
  const users = useAsync(async () => {
    if (!canPickUser) return [] as NguoiDung[]
    const result = await http.get<PagedResult<NguoiDung>>('/nguoi-dung', { page: 1, pageSize: 300 })
    return result.items
  }, [canPickUser])

  const mauDangChon = (mauMails.data ?? []).find((m) => m.maMau === maMauChon)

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
    form.setFieldsValue({
      maMau,
      tieuDe,
      noiDung,
      urlDiDen: mau.urlMacDinh ?? undefined,
    })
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

  const submit = async (values: GuiMailValues) => {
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
      if (tb && !tb.daGuiMail) {
        const msg = 'SMTP lỗi tạm thời — mail đã được xếp hàng đợi và hệ thống sẽ tự gửi lại.'
        setKetQua(msg)
        message.warning(msg)
      } else {
        const msg = 'Đã gửi mail thành công.'
        setKetQua(msg)
        message.success(msg)
      }
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSending(false)
    }
  }

  return (
    <div>
      <PageHeader
        title="Gửi mail"
        description="Chọn mẫu nghiệp vụ (thư cảm ơn doanh nghiệp, cảm ơn mở thêm chỉ tiêu, thông báo cho sinh viên/giảng viên…), điền biến rồi gửi tới người dùng hệ thống hoặc email trực tiếp."
      />

      {ketQua ? (
        <Alert type="success" showIcon style={{ marginBottom: 16 }} message={ketQua} />
      ) : null}

      <Card>
        <Form<GuiMailValues>
          form={form}
          layout="vertical"
          onFinish={submit}
          initialValues={{ kieuNguoiNhan: 'emailTiep' }}
        >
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
                          onChange={(e) =>
                            setBienValues((prev) => ({ ...prev, [tenBien]: e.target.value }))
                          }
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
    </div>
  )
}
