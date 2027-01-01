import { PlusOutlined, ThunderboltOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Button, Form, Input, Popconfirm, Select, Space, Switch } from 'antd'
import { useState } from 'react'
import { PageHeader } from '../components/PageHeader'
import { VAI_TRO_OPTIONS } from '../constants/labels'
import { useAsync } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { useAuth } from '../auth/AuthContext'
import type { PagedResult } from '../types/api'
import type { DotOjt, GuiThongBaoKetQua, MauMail, NguoiDung } from '../types/models'
import { R, R_QUAN_LY } from '../layout/navigation'


const NHOM_TRIEN_KHAI_OPTIONS = [
  { value: 'SinhVienCuaToi', label: 'Sinh viên của tôi (GVHD của đợt)' },
  { value: 'GiangVienCuaDot', label: 'Giảng viên hướng dẫn của đợt (TBM)' },
  { value: 'MentorCuaDot', label: 'Mentor của các phiên trong đợt' },
  { value: 'SinhVienCuaDot', label: 'Sinh viên đang thực tập của đợt (TBM)' },
  { value: 'NhanVienDnCuaDot', label: 'Nhân viên DN liên kết với đợt' },
]

interface GuiThongBaoValues {
  kieuGui: 'vaiTro' | 'nguoiDung' | 'theoDot'
  vaiTro?: string
  maNguoiDung?: string
  maDot?: string
  nhomTrienKhai?: string
  maMau?: string
  tieuDe: string
  noiDung: string
  urlDiDen?: string
  guiMail: boolean
}

/** Soạn & triển khai thông báo theo vai trò / người dùng / đợt (tách riêng khỏi hộp thư). */
export function GuiThongBaoPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const canQuanLy = hasRole(...R_QUAN_LY)
  const canBroadcast = canQuanLy || hasRole(R.TrungBoMon)
  const [form] = Form.useForm<GuiThongBaoValues>()
  const [sending, setSending] = useState(false)
  const [nhacHanDangChay, setNhacHanDangChay] = useState(false)
  const kieuGui = Form.useWatch('kieuGui', form) ?? 'vaiTro'

  const dots = useAsync(async () => {
    if (kieuGui !== 'theoDot') return [] as DotOjt[]
    const trang = await http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 })
    return trang.items
  }, [kieuGui])

  const users = useAsync(async () => {
    if (kieuGui !== 'nguoiDung') return [] as NguoiDung[]
    const result = await http.get<PagedResult<NguoiDung>>('/nguoi-dung', { page: 1, pageSize: 300 })
    return result.items
  }, [kieuGui])

  const mauMails = useAsync(async () => http.get<MauMail[]>('/thong-bao/mau-mail'), [])

  const apDungMau = (maMau: string) => {
    const mau = (mauMails.data ?? []).find((m) => m.maMau === maMau)
    if (!mau) return
    form.setFieldsValue({
      tieuDe: mau.tieuDeMau,
      noiDung: mau.noiDungMau,
      urlDiDen: mau.urlMacDinh ?? undefined,
    })
  }

  const submit = async (values: GuiThongBaoValues) => {
    setSending(true)
    try {
      const data = await http.post<GuiThongBaoKetQua>('/thong-bao', {
        maNguoiDung: values.kieuGui === 'nguoiDung' ? values.maNguoiDung : undefined,
        vaiTro: values.kieuGui === 'vaiTro' ? values.vaiTro : undefined,
        maDot: values.kieuGui === 'theoDot' ? values.maDot : undefined,
        nhomTrienKhai: values.kieuGui === 'theoDot' ? values.nhomTrienKhai : undefined,
        tieuDe: values.tieuDe,
        noiDung: values.noiDung,
        urlDiDen: values.urlDiDen || undefined,
        guiMail: values.guiMail,
      })
      message.success(`Đã gửi thông báo cho ${data.soNguoiNhan} người`)
      form.resetFields()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSending(false)
    }
  }

  const runNhacHan = async () => {
    setNhacHanDangChay(true)
    try {
      const data = await http.post<{ soLichSapHetHan: number; soThongBaoDaGui: number; soThongBaoBoQua: number }>(
        '/thong-bao/nhac-han-nop',
      )
      message.success(
        `Có ${data.soLichSapHetHan} lịch sắp hết hạn, đã gửi ${data.soThongBaoDaGui} thông báo (bỏ qua ${data.soThongBaoBoQua}).`,
      )
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setNhacHanDangChay(false)
    }
  }

  return (
    <div>
      <PageHeader
        title="Triển khai thông báo"
        description="Soạn thông báo gửi cho một vai trò, một người dùng cụ thể hoặc triển khai theo đợt thực tập."
        actions={
          canQuanLy ? (
            <Popconfirm
              title="Chạy nhắc hạn nộp báo cáo?"
              description="Gửi thông báo cho các lịch nộp sắp hết hạn trong 3 ngày."
              okText="Chạy"
              cancelText="Hủy"
              onConfirm={() => void runNhacHan()}
            >
              <Button icon={<ThunderboltOutlined />} loading={nhacHanDangChay}>
                Nhắc hạn nộp
              </Button>
            </Popconfirm>
          ) : null
        }
      />

      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 16 }}
        message={
          canBroadcast
            ? 'Gửi cho một người dùng cụ thể, toàn bộ một vai trò, hoặc triển khai theo đợt (TBM gửi cho GVHD/SV/mentor/DN của đợt; GVHD chỉ gửi trong phạm vi phiên mình hướng dẫn).'
            : 'Giảng viên hướng dẫn chỉ triển khai thông báo theo đợt, trong phạm vi sinh viên/mentor/doanh nghiệp thuộc các phiên mình phụ trách.'
        }
      />

      <div className="ojt-form-card">
        <Form<GuiThongBaoValues>
          form={form}
          layout="vertical"
          onFinish={submit}
          initialValues={{ kieuGui: canBroadcast ? 'vaiTro' : 'theoDot', guiMail: true }}
        >
          <Form.Item name="kieuGui" label="Gửi theo" rules={[{ required: true }]}>
            <Select
              options={
                canBroadcast
                  ? [
                      { value: 'vaiTro', label: 'Vai trò' },
                      { value: 'nguoiDung', label: 'Người dùng cụ thể' },
                      { value: 'theoDot', label: 'Theo đợt (TBM/GVHD triển khai)' },
                    ]
                  : [{ value: 'theoDot', label: 'Theo đợt (trong phạm vi phiên mình hướng dẫn)' }]
              }
            />
          </Form.Item>

          {kieuGui === 'vaiTro' ? (
            <Form.Item name="vaiTro" label="Vai trò nhận" rules={[{ required: true, message: 'Chọn vai trò nhận.' }]}>
              <Select options={VAI_TRO_OPTIONS} placeholder="Chọn vai trò" />
            </Form.Item>
          ) : kieuGui === 'theoDot' ? (
            <>
              <Form.Item name="maDot" label="Đợt triển khai" rules={[{ required: true, message: 'Chọn đợt.' }]}>
                <Select
                  showSearch
                  loading={dots.loading}
                  placeholder="Chọn đợt thực tập"
                  optionFilterProp="label"
                  options={(dots.data ?? []).map((d) => ({ value: d.maDot, label: d.tenDot }))}
                />
              </Form.Item>
              <Form.Item
                name="nhomTrienKhai"
                label="Triển khai cho"
                rules={[{ required: true, message: 'Chọn nhóm nhận.' }]}
              >
                <Select
                  options={
                    canBroadcast
                      ? NHOM_TRIEN_KHAI_OPTIONS
                      : NHOM_TRIEN_KHAI_OPTIONS.filter((o) =>
                          ['SinhVienCuaToi', 'MentorCuaDot', 'NhanVienDnCuaDot'].includes(o.value),
                        )
                  }
                  placeholder="Chọn nhóm nhận trong đợt"
                />
              </Form.Item>
            </>
          ) : (
            <Form.Item name="maNguoiDung" label="Người nhận" rules={[{ required: true, message: 'Chọn người nhận.' }]}>
              <Select
                showSearch
                loading={users.loading}
                placeholder="Tìm theo họ tên hoặc email"
                optionFilterProp="label"
                options={(users.data ?? []).map((item) => ({
                  value: item.maNguoiDung,
                  label: `${item.hoTen} — ${item.email}`,
                }))}
              />
            </Form.Item>
          )}

          <Form.Item
            name="maMau"
            label="Mẫu nội dung (chọn để tự điền tiêu đề/nội dung)"
            extra="Chọn mẫu theo nhu cầu gửi (mời phỏng vấn, nhắc hạn nộp bài, cấp tài khoản…); sửa biến trong ngoặc {} trước khi gửi."
          >
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn mẫu có sẵn…"
              loading={mauMails.loading}
              options={(mauMails.data ?? []).map((m) => ({ value: m.maMau, label: `${m.tenMau} (${m.nhomNguoiNhan})` }))}
              onChange={(v) => v && apDungMau(v)}
            />
          </Form.Item>

          <Form.Item
            name="tieuDe"
            label="Tiêu đề"
            rules={[{ required: true, message: 'Nhập tiêu đề.' }, { max: 150, message: 'Tối đa 150 ký tự.' }]}
          >
            <Input placeholder="Tiêu đề thông báo" />
          </Form.Item>

          <Form.Item
            name="noiDung"
            label="Nội dung"
            rules={[{ required: true, message: 'Nhập nội dung.' }, { max: 1000, message: 'Tối đa 1.000 ký tự.' }]}
          >
            <Input.TextArea rows={5} placeholder="Nội dung thông báo" showCount maxLength={1000} />
          </Form.Item>

          <Form.Item name="urlDiDen" label="Đường dẫn liên kết (tùy chọn)">
            <Input placeholder="/phien-ojt" />
          </Form.Item>

          <Form.Item name="guiMail" label="Gửi kèm email" valuePropName="checked">
            <Switch />
          </Form.Item>

          <Space>
            <Button type="primary" htmlType="submit" icon={<PlusOutlined />} loading={sending}>
              Gửi thông báo
            </Button>
            <Button onClick={() => form.resetFields()}>Nhập lại</Button>
          </Space>
        </Form>
      </div>
    </div>
  )
}
