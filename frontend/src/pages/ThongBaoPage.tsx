import {
  BarChartOutlined,
  BellOutlined,
  CalendarOutlined,
  CheckCircleOutlined,
  CheckOutlined,
  ClockCircleOutlined,
  CloseCircleOutlined,
  DeleteOutlined,
  FileDoneOutlined,
  InboxOutlined,
  MailOutlined,
  PlusOutlined,
  RollbackOutlined,
  SearchOutlined,
  SwapOutlined,
  ThunderboltOutlined,
  TrophyOutlined,
} from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  DatePicker,
  Empty,
  Form,
  Input,
  Modal,
  Pagination,
  Popconfirm,
  Select,
  Space,
  Spin,
  Switch,
  Tag,
  Tooltip,
} from 'antd'
import type { Dayjs } from 'dayjs'
import type { ReactNode } from 'react'
import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { LOAI_SU_KIEN_THONG_BAO, VAI_TRO_OPTIONS } from '../constants/labels'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { formatDateTime, formatTimeAgo } from '../lib/format'
import type { PagedResult } from '../types/api'
import type { DotOjt, GuiThongBaoKetQua, MauMail, NguoiDung, ThongBao } from '../types/models'
import { R, R_QUAN_LY } from '../layout/navigation'

// Gửi mail theo mẫu nghiệp vụ nằm ở trang riêng /gui-mail (menu Gửi mail).

/** Icon + màu riêng cho từng loại sự kiện — giúp quét nhanh hộp thư như Gmail. */
const SU_KIEN_GIAO_DIEN: Record<string, { icon: ReactNode; color: string; bg: string }> = {
  MoiPhongVan: { icon: <CalendarOutlined />, color: '#1d6fd6', bg: '#e6f1ff' },
  KetQuaPhongVan: { icon: <TrophyOutlined />, color: '#0891b2', bg: '#e4f8fb' },
  BaiTuyenDungDuyet: { icon: <FileDoneOutlined />, color: '#16803c', bg: '#e6f8ed' },
  BaiTuyenDungTraVe: { icon: <RollbackOutlined />, color: '#d13438', bg: '#fdecec' },
  NhatKyDuyet: { icon: <CheckCircleOutlined />, color: '#16803c', bg: '#e6f8ed' },
  NhatKyKhongDuyet: { icon: <CloseCircleOutlined />, color: '#d13438', bg: '#fdecec' },
  NhatKyDuyetThay: { icon: <SwapOutlined />, color: '#7c3aed', bg: '#f1ebff' },
  NhacHanNop: { icon: <ClockCircleOutlined />, color: '#c26a00', bg: '#fff4e3' },
  CongBoDiem: { icon: <BarChartOutlined />, color: '#2b5fd9', bg: '#e8eeff' },
  LichBaoCao: { icon: <BellOutlined />, color: '#c2410c', bg: '#fff0e6' },
  HeThong: { icon: <BellOutlined />, color: '#475569', bg: '#eef2f6' },
}
const suKienGiaoDien = (loai: string) => SU_KIEN_GIAO_DIEN[loai] ?? SU_KIEN_GIAO_DIEN.HeThong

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
  const [timKiem, setTimKiem] = useState('')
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

  /** Tổng số chưa đọc thật (không chỉ trên trang hiện tại) để hiện huy hiệu ở hộp thư. */
  const unreadStat = useAsync(async () => {
    const result = await http.get<PagedResult<ThongBao>>('/thong-bao', { daDoc: false, page: 1, pageSize: 1 })
    return result.totalItems
  }, [])

  const taiLai = () => {
    list.reload()
    unreadStat.reload()
  }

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
        taiLai()
      } catch {
        // Không chặn việc xem chi tiết nếu đánh dấu đã đọc thất bại
      }
    }
  }

  const markAllRead = async () => {
    try {
      await http.patch('/thong-bao/da-doc-tat-ca')
      message.success('Đã đánh dấu tất cả thông báo là đã đọc')
      taiLai()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const remove = async (item: ThongBao) => {
    try {
      await http.del(`/thong-bao/${item.maThongBao}`)
      message.success('Đã xóa thông báo')
      taiLai()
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
      taiLai()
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
      taiLai()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSending(false)
    }
  }

  /** Lọc thêm theo ô tìm kiếm (tiêu đề / nội dung / người gửi) ngay trên danh sách đã tải. */
  const thuHien = useMemo(() => {
    const tu = timKiem.trim().toLowerCase()
    if (!tu) return list.items
    return list.items.filter((item) =>
      [item.tieuDe, item.noiDung, item.hoTenNguoiGui ?? 'Hệ thống OJT']
        .join(' ')
        .toLowerCase()
        .includes(tu),
    )
  }, [list.items, timKiem])

  const soChuaDoc = unreadStat.data ?? 0

  const danhDauDaDoc = async (item: ThongBao) => {
    try {
      await http.patch(`/thong-bao/${item.maThongBao}/da-doc`)
      taiLai()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const guiLaiMail = async (item: ThongBao) => {
    try {
      await http.post(`/thong-bao/${item.maThongBao}/gui-lai-mail`)
      message.success('Đã gửi lại email.')
      taiLai()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const nhanEmail = (item: ThongBao) => {
    if (!item.daGuiMail) return null
    if (item.ngayClickMail) return <Tag color="green">Đã bấm link</Tag>
    if (item.ngayMoMail) return <Tag color="blue">Đã mở mail</Tag>
    return <Tag>Đã gửi</Tag>
  }

  return (
    <div>
      <PageHeader
        title="Thông báo"
        description="Thông báo của bạn từ hệ thống (kết quả phỏng vấn, duyệt bài, nhật ký, điểm, nhắc hạn nộp…)."
        actions={
          <Space wrap>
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

      <div className="ojt-inbox">
        {/* Thanh thống kê nổi bật — khác biệt với bảng danh sách thông thường */}
        <div className="ojt-inbox-hero">
          <div className="ojt-inbox-hero-left">
            <div className="ojt-inbox-eyebrow">HỘP THƯ OJT · CỔNG THÔNG TIN THỰC TẬP</div>
            <div className="ojt-inbox-hero-title">Thông báo dành cho bạn</div>
            <div className="ojt-inbox-hero-sub">
              {soChuaDoc > 0
                ? `Bạn có ${soChuaDoc} thông báo chưa đọc — nhấn vào thư để xem chi tiết nội dung.`
                : 'Tất cả thông báo đã được đọc. Hệ thống sẽ tự gửi khi có cập nhật mới.'}
            </div>
          </div>
          <div className="ojt-inbox-hero-stats">
            <div className="ojt-inbox-stat ojt-inbox-stat-unread">
              <span className="ojt-inbox-stat-num">{soChuaDoc}</span>
              <span className="ojt-inbox-stat-label">Chưa đọc</span>
            </div>
            <div className="ojt-inbox-stat">
              <span className="ojt-inbox-stat-num">{list.total}</span>
              <span className="ojt-inbox-stat-label">Tổng thư</span>
            </div>
            <div className="ojt-inbox-stat">
              <span className="ojt-inbox-stat-num">
                {list.items.filter((x) => x.daGuiMail).length}
              </span>
              <span className="ojt-inbox-stat-label">Có gửi mail</span>
            </div>
          </div>
        </div>

        <div className="ojt-inbox-layout">
          {/* Thư mục trái kiểu Gmail */}
          <aside className="ojt-inbox-sidebar">
            <div className="ojt-inbox-side-title">HỘP THƯ</div>
            <button
              type="button"
              className={`ojt-inbox-folder ${daDoc === '' ? 'is-active' : ''}`}
              onClick={() => setDaDoc('')}
            >
              <InboxOutlined />
              <span>Tất cả</span>
              <span className="ojt-inbox-folder-count">{list.total}</span>
            </button>
            <button
              type="button"
              className={`ojt-inbox-folder ${daDoc === 'false' ? 'is-active' : ''}`}
              onClick={() => setDaDoc('false')}
            >
              <MailOutlined />
              <span>Chưa đọc</span>
              {soChuaDoc > 0 ? <span className="ojt-inbox-folder-count is-blue">{soChuaDoc}</span> : null}
            </button>
            <button
              type="button"
              className={`ojt-inbox-folder ${daDoc === 'true' ? 'is-active' : ''}`}
              onClick={() => setDaDoc('true')}
            >
              <CheckCircleOutlined />
              <span>Đã đọc</span>
            </button>

            <div className="ojt-inbox-side-title" style={{ marginTop: 20 }}>
              LOẠI SỰ KIỆN
            </div>
            <button
              type="button"
              className={`ojt-inbox-folder ${!loai ? 'is-active' : ''}`}
              onClick={() => setLoai(undefined)}
            >
              <span className="ojt-inbox-dot" style={{ background: '#94a3b8' }} />
              <span>Tất cả loại</span>
            </button>
            {Object.entries(LOAI_SU_KIEN_THONG_BAO).map(([value, item]) => (
              <button
                key={value}
                type="button"
                className={`ojt-inbox-folder ${loai === value ? 'is-active' : ''}`}
                onClick={() => setLoai(loai === value ? undefined : value)}
              >
                <span className="ojt-inbox-dot" style={{ background: item.color }} />
                <span>{item.label}</span>
              </button>
            ))}
          </aside>

          {/* Danh sách thư */}
          <section className="ojt-inbox-main">
            <div className="ojt-inbox-toolbar">
              <Input
                allowClear
                prefix={<SearchOutlined style={{ color: '#94a3b8' }} />}
                placeholder="Tìm tiêu đề, nội dung, người gửi…"
                value={timKiem}
                onChange={(e) => setTimKiem(e.target.value)}
                className="ojt-inbox-search"
              />
              <Space wrap size={8}>
                <Select
                  allowClear
                  placeholder="Tất cả loại"
                  value={loai}
                  onChange={setLoai}
                  style={{ width: 160 }}
                  options={Object.entries(LOAI_SU_KIEN_THONG_BAO).map(([value, item]) => ({
                    value,
                    label: item.label,
                  }))}
                />
                <DatePicker.RangePicker
                  value={range}
                  onChange={(value) => setRange((value as [Dayjs, Dayjs] | null) ?? null)}
                  placeholder={['Từ ngày', 'Đến ngày']}
                />
              </Space>
            </div>

            <div className="ojt-inbox-list-head">
              <span>
                {list.loading ? 'Đang tải thư…' : `${thuHien.length} / ${list.total} thông báo`}
                {loai ? ` · ${LOAI_SU_KIEN_THONG_BAO[loai]?.label ?? loai}` : ''}
              </span>
              <Button type="link" size="small" icon={<CheckOutlined />} onClick={() => void markAllRead()}>
                Đánh dấu tất cả đã đọc
              </Button>
            </div>

            {list.error ? (
              <Alert type="error" showIcon message="Không tải được danh sách" description={list.error} />
            ) : list.loading ? (
              <div className="ojt-inbox-loading">
                <Spin />
              </div>
            ) : thuHien.length === 0 ? (
              <Empty description="Bạn chưa có thông báo nào" style={{ padding: '48px 0' }} />
            ) : (
              <div className="ojt-inbox-list">
                {thuHien.map((item) => {
                  const giaoDien = suKienGiaoDien(item.loaiSuKien)
                  const nguoiGui = item.hoTenNguoiGui || 'Hệ thống OJT'
                  return (
                    <div
                      key={item.maThongBao}
                      className={`ojt-mail-row ${item.daDoc ? '' : 'is-unread'}`}
                      role="button"
                      tabIndex={0}
                      onClick={() => void openDetail(item)}
                      onKeyDown={(e) => {
                        if (e.key === 'Enter' || e.key === ' ') {
                          e.preventDefault()
                          void openDetail(item)
                        }
                      }}
                    >
                      <div
                        className="ojt-mail-icon"
                        style={{ background: giaoDien.bg, color: giaoDien.color }}
                        aria-hidden
                      >
                        {giaoDien.icon}
                      </div>
                      <div className="ojt-mail-body">
                        <div className="ojt-mail-meta">
                          <span className="ojt-mail-sender">{nguoiGui}</span>
                          <StatusTag map={LOAI_SU_KIEN_THONG_BAO} value={item.loaiSuKien} />
                          {nhanEmail(item)}
                          <span className="ojt-mail-time" title={formatDateTime(item.ngayTao)}>
                            {formatTimeAgo(item.ngayTao)}
                          </span>
                        </div>
                        <div className="ojt-mail-subject">
                          {item.daDoc ? null : <span className="ojt-mail-unread-dot" aria-label="Chưa đọc" />}
                          <span>{item.tieuDe}</span>
                        </div>
                        {/* Xem trước nội dung ngay dưới tiêu đề kiểu Gmail (tối đa 2 dòng) */}
                        <div className="ojt-mail-snippet">{item.noiDung}</div>
                      </div>
                      <div className="ojt-mail-actions" onClick={(e) => e.stopPropagation()}>
                        {item.daDoc ? null : (
                          <Tooltip title="Đánh dấu đã đọc">
                            <Button size="small" type="text" icon={<CheckOutlined />} onClick={() => void danhDauDaDoc(item)} />
                          </Tooltip>
                        )}
                        {item.daGuiMail ? (
                          <Tooltip title="Gửi lại email">
                            <Button size="small" type="text" icon={<MailOutlined />} onClick={() => void guiLaiMail(item)} />
                          </Tooltip>
                        ) : null}
                        <Popconfirm
                          title="Xóa thông báo này?"
                          okText="Xóa"
                          cancelText="Hủy"
                          onConfirm={() => void remove(item)}
                        >
                          <Tooltip title="Xóa thông báo">
                            <Button size="small" type="text" danger icon={<DeleteOutlined />} />
                          </Tooltip>
                        </Popconfirm>
                      </div>
                    </div>
                  )
                })}
              </div>
            )}

            {list.total > list.pageSize ? (
              <div className="ojt-inbox-pagination">
                <Pagination
                  current={list.page}
                  pageSize={list.pageSize}
                  total={list.total}
                  showSizeChanger
                  showTotal={(total, range) => `${range[0]}–${range[1]} trên ${total} thông báo`}
                  onChange={(page, pageSize) => {
                    if (pageSize !== list.pageSize) {
                      list.setPageSize(pageSize)
                      list.setPage(1)
                      return
                    }
                    list.setPage(page)
                  }}
                />
              </div>
            ) : null}
          </section>
        </div>
      </div>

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
