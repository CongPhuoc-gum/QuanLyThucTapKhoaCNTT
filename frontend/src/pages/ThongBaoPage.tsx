import {
  CheckOutlined,
  DeleteOutlined,
  MailOutlined,
  PlusOutlined,
  ThunderboltOutlined,
} from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Badge,
  Button,
  Card,
  Col,
  DatePicker,
  Form,
  Input,
  Modal,
  Popconfirm,
  Row,
  Select,
  Space,
  Switch,
  Tag,
  Typography,
} from 'antd'
import type { TableColumnsType } from 'antd'
import type { Dayjs } from 'dayjs'
import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { LOAI_SU_KIEN_THONG_BAO, VAI_TRO_OPTIONS } from '../constants/labels'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { formatDateTime } from '../lib/format'
import type { PagedResult } from '../types/api'
import type { DotOjt, GuiThongBaoKetQua, MauMail, NguoiDung, ThongBao } from '../types/models'
import { R, R_QUAN_LY } from '../layout/navigation'

// Gửi mail theo mẫu nghiệp vụ nằm ở trang riêng /gui-mail (menu Gửi mail).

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

/** Thông báo trong ứng dụng: hộp thư của tôi + gửi thông báo thủ công (giáo vụ/admin) và triển khai theo đợt (TBM/GVHD). */
export function ThongBaoPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const navigate = useNavigate()
  const [daDoc, setDaDoc] = useState<string>('')
  const [loai, setLoai] = useState<string | undefined>(undefined)
  const [range, setRange] = useState<[Dayjs, Dayjs] | null>(null)
  const [detail, setDetail] = useState<ThongBao | null>(null)
  const [sendOpen, setSendOpen] = useState(false)
  const [sending, setSending] = useState(false)
  const [form] = Form.useForm<GuiThongBaoValues>()
  const kieuGui = Form.useWatch('kieuGui', form) ?? 'vaiTro'

  const canManage = hasRole(...R_QUAN_LY)
  const canTrienKhai = canManage || hasRole(R.TrungBoMon, R.GiangVien)
  const dots = useAsync(async () => {
    if (!sendOpen || kieuGui !== 'theoDot') return [] as DotOjt[]
    const trang = await http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 })
    return trang.items
  }, [sendOpen, kieuGui])

  const list = usePagedList<ThongBao>(
    (page, pageSize) =>
      http.get<PagedResult<ThongBao>>('/thong-bao', {
        page,
        pageSize,
        daDoc: daDoc === '' ? undefined : daDoc === 'true',
        loaiSuKien: loai,
        tuNgay: range?.[0]?.startOf('day').toISOString(),
        denNgay: range?.[1]?.endOf('day').toISOString(),
      }),
    [daDoc, loai, range?.[0]?.valueOf(), range?.[1]?.valueOf()],
  )

  const users = useAsync(async () => {
    if (!sendOpen || kieuGui !== 'nguoiDung') return []
    const result = await http.get<PagedResult<NguoiDung>>('/nguoi-dung', { page: 1, pageSize: 300 })
    return result.items
  }, [sendOpen, kieuGui])

  const mauMails = useAsync(async () => {
    if (!sendOpen) return [] as MauMail[]
    return http.get<MauMail[]>('/thong-bao/mau-mail')
  }, [sendOpen])

  const apDungMau = (maMau: string) => {
    const mau = (mauMails.data ?? []).find((m) => m.maMau === maMau)
    if (!mau) return
    form.setFieldsValue({
      tieuDe: mau.tieuDeMau,
      noiDung: mau.noiDungMau,
      urlDiDen: mau.urlMacDinh ?? undefined,
    })
  }

  const openDetail = async (item: ThongBao) => {
    setDetail(item)
    if (!item.daDoc) {
      try {
        await http.patch(`/thong-bao/${item.maThongBao}/da-doc`)
        list.reload()
      } catch {
        // Không chặn việc xem chi tiết nếu đánh dấu đã đọc thất bại
      }
    }
  }

  const markAllRead = async () => {
    try {
      await http.patch('/thong-bao/da-doc-tat-ca')
      message.success('Đã đánh dấu tất cả thông báo là đã đọc')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const remove = async (item: ThongBao) => {
    try {
      await http.del(`/thong-bao/${item.maThongBao}`)
      message.success('Đã xóa thông báo')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const runNhacHan = async () => {
    try {
      const data = await http.post<{ soLichSapHetHan: number; soThongBaoDaGui: number; soThongBaoBoQua: number }>(
        '/thong-bao/nhac-han-nop',
      )
      message.success(
        `Có ${data.soLichSapHetHan} lịch sắp hết hạn, đã gửi ${data.soThongBaoDaGui} thông báo (bỏ qua ${data.soThongBaoBoQua}).`,
      )
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const submitSend = async (values: GuiThongBaoValues) => {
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
      setSendOpen(false)
      form.resetFields()
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSending(false)
    }
  }

  const columns = useMemo<TableColumnsType<ThongBao>>(
    () => [
      {
        title: 'Tiêu đề',
        dataIndex: 'tieuDe',
        width: 320,
        render: (_, record) => (
          <Space align="start">
            {record.daDoc ? null : <Badge status="processing" />}
            <Typography.Link
              // Tiêu đề dài phải xuống dòng được: <Button> mặc định nowrap sẽ đẩy bảng rộng ra
              style={{ whiteSpace: 'normal', wordBreak: 'break-word' }}
              onClick={() => void openDetail(record)}
            >
              {record.tieuDe}
            </Typography.Link>
          </Space>
        ),
      },
      {
        title: 'Loại',
        dataIndex: 'loaiSuKien',
        width: 190,
        render: (value: string) => <StatusTag map={LOAI_SU_KIEN_THONG_BAO} value={value} />,
      },
      {
        title: 'Thời gian',
        dataIndex: 'ngayTao',
        width: 170,
        render: (value: string) => formatDateTime(value),
      },
      {
        title: 'Email',
        key: 'emailTrangThai',
        width: 150,
        render: (_, record) => {
          if (!record.daGuiMail) return '—'
          if (record.ngayClickMail) return <Tag color="green">Đã bấm link</Tag>
          if (record.ngayMoMail) return <Tag color="blue">Đã mở mail</Tag>
          return <Tag>Đã gửi</Tag>
        },
      },
      {
        title: '',
        key: 'actions',
        width: 130,
        render: (_, record) => (
          <Space>
            {record.daDoc ? null : (
              <Button
                size="small"
                icon={<CheckOutlined />}
                onClick={async () => {
                  try {
                    await http.patch(`/thong-bao/${record.maThongBao}/da-doc`)
                    list.reload()
                  } catch (err) {
                    message.error(toApiError(err).message)
                  }
                }}
              />
            )}
            <Button
              size="small"
              icon={<MailOutlined />}
              title="Gửi lại email"
              onClick={async () => {
                try {
                  await http.post(`/thong-bao/${record.maThongBao}/gui-lai-mail`)
                  message.success('Đã gửi lại email.')
                  list.reload()
                } catch (err) {
                  message.error(toApiError(err).message)
                }
              }}
            />
            <Popconfirm title="Xóa thông báo này?" okText="Xóa" cancelText="Hủy" onConfirm={() => void remove(record)}>
              <Button size="small" danger icon={<DeleteOutlined />} />
            </Popconfirm>
          </Space>
        ),
      },
    ],
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [list.reload],
  )

  return (
    <div>
      <PageHeader
        title="Thông báo"
        description="Thông báo của bạn từ hệ thống (kết quả phỏng vấn, duyệt bài, nhật ký, điểm, nhắc hạn nộp…)."
        actions={
          <Space wrap>
            <Button icon={<CheckOutlined />} onClick={() => void markAllRead()}>
              Đánh dấu tất cả đã đọc
            </Button>
            {hasRole(R.GiaoVu, R.TrungBoMon, R.Admin) ? (
              <Button icon={<MailOutlined />} onClick={() => navigate('/gui-mail')}>
                Gửi mail theo mẫu
              </Button>
            ) : null}
            {canTrienKhai ? (
              <Button
                type="primary"
                icon={<PlusOutlined />}
                onClick={() => {
                  form.setFieldsValue({ kieuGui: 'theoDot', guiMail: true })
                  setSendOpen(true)
                }}
              >
                Triển khai theo đợt
              </Button>
            ) : null}
            {canManage ? (
              <>
                <Popconfirm
                  title="Chạy nhắc hạn nộp báo cáo?"
                  description="Gửi thông báo cho các lịch nộp sắp hết hạn trong 3 ngày."
                  okText="Chạy"
                  cancelText="Hủy"
                  onConfirm={() => void runNhacHan()}
                >
                  <Button icon={<ThunderboltOutlined />}>Nhắc hạn nộp</Button>
                </Popconfirm>
                <Button
                  type="primary"
                  icon={<PlusOutlined />}
                  onClick={() => {
                    form.setFieldsValue({ kieuGui: 'vaiTro', guiMail: true })
                    setSendOpen(true)
                  }}
                >
                  Gửi thông báo
                </Button>
              </>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={8} md={5}>
            <Select
              value={daDoc}
              onChange={setDaDoc}
              style={{ width: '100%' }}
              options={[
                { value: '', label: 'Tất cả trạng thái' },
                { value: 'false', label: 'Chưa đọc' },
                { value: 'true', label: 'Đã đọc' },
              ]}
            />
          </Col>
          <Col xs={24} sm={8} md={6}>
            <Select
              allowClear
              placeholder="Loại sự kiện"
              value={loai}
              onChange={setLoai}
              style={{ width: '100%' }}
              options={Object.entries(LOAI_SU_KIEN_THONG_BAO).map(([value, item]) => ({
                value,
                label: item.label,
              }))}
            />
          </Col>
          <Col xs={24} sm={8} md={8}>
            <DatePicker.RangePicker
              style={{ width: '100%' }}
              value={range}
              onChange={(value) => setRange((value as [Dayjs, Dayjs] | null) ?? null)}
              placeholder={['Từ ngày', 'Đến ngày']}
            />
          </Col>
        </Row>

        <DataTable list={list} columns={columns} rowKey="maThongBao" scrollX={980} emptyText="Bạn chưa có thông báo nào" />
      </Card>

      <Modal
        open={Boolean(detail)}
        title={detail?.tieuDe}
        onCancel={() => setDetail(null)}
        footer={
          <Space>
            {detail?.urlDiDen ? (
              <Button
                type="primary"
                onClick={() => {
                  const url = detail.urlDiDen
                  setDetail(null)
                  if (url) navigate(url)
                }}
              >
                Mở liên kết
              </Button>
            ) : null}
            <Button onClick={() => setDetail(null)}>Đóng</Button>
          </Space>
        }
      >
        {detail ? (
          <div>
            <StatusTag map={LOAI_SU_KIEN_THONG_BAO} value={detail.loaiSuKien} />
            <div style={{ marginTop: 8, color: '#64748b', fontSize: 12 }}>
              {formatDateTime(detail.ngayTao)}
              {detail.hoTenNguoiGui ? ` · Từ: ${detail.hoTenNguoiGui}` : ' · Từ: Hệ thống'}
            </div>
            <div style={{ marginTop: 16, whiteSpace: 'pre-wrap' }}>{detail.noiDung}</div>
          </div>
        ) : null}
      </Modal>

      <Modal
        open={sendOpen}
        title="Gửi thông báo"
        okText="Gửi"
        cancelText="Hủy"
        confirmLoading={sending}
        onCancel={() => setSendOpen(false)}
        onOk={() => form.submit()}
        forceRender
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Gửi cho một người dùng cụ thể, toàn bộ một vai trò, hoặc triển khai theo đợt (TBM gửi cho GVHD/SV/mentor/DN của đợt; GVHD chỉ gửi cho nhóm sinh viên và mentor của mình)."
        />
        <Form<GuiThongBaoValues> form={form} layout="vertical" onFinish={submitSend} initialValues={{ kieuGui: 'vaiTro', guiMail: true }}>
          <Form.Item name="kieuGui" label="Gửi theo" rules={[{ required: true }]}>
            <Select
              options={[
                { value: 'vaiTro', label: 'Vai trò' },
                { value: 'nguoiDung', label: 'Người dùng cụ thể' },
                { value: 'theoDot', label: 'Theo đợt (TBM/GVHD triển khai)' },
              ]}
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
              <Form.Item name="nhomTrienKhai" label="Triển khai cho" rules={[{ required: true, message: 'Chọn nhóm nhận.' }]}>
                <Select options={NHOM_TRIEN_KHAI_OPTIONS} placeholder="Chọn nhóm nhận trong đợt" />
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
            label="Mẫu mail nghiệp vụ (chọn để tự điền tiêu đề/nội dung)"
            extra="Chọn mẫu theo nhu cầu gửi (mời phỏng vấn, nhắc hạn nộp bài, cấp tài khoản…); sửa biến trong ngoặc {} trước khi gửi."
          >
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn mẫu mail có sẵn…"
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
            <Input.TextArea rows={4} placeholder="Nội dung thông báo" showCount maxLength={1000} />
          </Form.Item>

          <Form.Item name="urlDiDen" label="Đường dẫn liên kết (tùy chọn)">
            <Input placeholder="/phien-ojt" />
          </Form.Item>

          <Form.Item name="guiMail" label="Gửi kèm email" valuePropName="checked">
            <Switch />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
