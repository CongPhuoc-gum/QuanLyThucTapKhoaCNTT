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
  RollbackOutlined,
  SearchOutlined,
  SwapOutlined,
  TrophyOutlined,
} from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Empty,
  Input,
  Modal,
  Pagination,
  Popconfirm,
  Select,
  Space,
  Spin,
  Tag,
  Tooltip,
} from 'antd'
import type { ReactNode } from 'react'
import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { LOAI_SU_KIEN_THONG_BAO } from '../constants/labels'
import { useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { formatDateTime, formatTimeAgo } from '../lib/format'
import type { PagedResult } from '../types/api'
import type { ThongBao } from '../types/models'

/** Icon + màu riêng cho từng loại sự kiện — quét nhanh hộp thư như Gmail. */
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

/** Hộp thư thông báo: chỉ đọc/tìm/đánh dấu đã đọc/xóa. Soạn & gửi nằm ở /trien-khai-thong-bao, /gui-mail. */
export function ThongBaoPage() {
  const { message } = AntdApp.useApp()
  const navigate = useNavigate()
  const [daDoc, setDaDoc] = useState<string>('')
  const [loai, setLoai] = useState<string | undefined>(undefined)
  const [timKiem, setTimKiem] = useState('')
  const [detail, setDetail] = useState<ThongBao | null>(null)

  const list = usePagedList<ThongBao>(
    (page, pageSize) =>
      http.get<PagedResult<ThongBao>>('/thong-bao', {
        page,
        pageSize,
        daDoc: daDoc === '' ? undefined : daDoc === 'true',
        loaiSuKien: loai,
      }),
    [daDoc, loai],
  )

  /** Tổng số chưa đọc thật (không chỉ trên trang hiện tại). */
  const unreadStat = useAsync(async () => {
    const result = await http.get<PagedResult<ThongBao>>('/thong-bao', { daDoc: false, page: 1, pageSize: 1 })
    return result.totalItems
  }, [])

  const taiLai = () => {
    list.reload()
    unreadStat.reload()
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
      message.success('Đã đánh dấu tất cả là đã đọc')
      taiLai()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const danhDauDaDoc = async (item: ThongBao) => {
    try {
      await http.patch(`/thong-bao/${item.maThongBao}/da-doc`)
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
  const loaiOptions = Object.entries(LOAI_SU_KIEN_THONG_BAO).map(([value, item]) => ({
    value,
    label: item.label,
  }))

  return (
    <div>
      <PageHeader title="Thông báo" description="Hộp thư thông báo của bạn từ hệ thống." />

      {/* Thanh hộp thư gọn, vẫn nổi bật bằng dải gradient + huy hiệu chưa đọc */}
      <div className="ojt-inbox-bar">
        <div className="ojt-inbox-bar-left">
          <InboxOutlined className="ojt-inbox-bar-icon" />
          <span className="ojt-inbox-bar-title">Hộp thư của bạn</span>
          {soChuaDoc > 0 ? <span className="ojt-inbox-bar-pill">{soChuaDoc} chưa đọc</span> : null}
        </div>
        {soChuaDoc > 0 ? (
          <Button type="link" size="small" icon={<CheckOutlined />} onClick={() => void markAllRead()}>
            Đánh dấu tất cả đã đọc
          </Button>
        ) : null}
      </div>

      <div className="ojt-inbox-layout">
        {/* Thư mục gọn: chỉ 3 mục */}
        <aside className="ojt-inbox-sidebar">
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
        </aside>

        <section className="ojt-inbox-main">
          <div className="ojt-inbox-toolbar">
            <Input
              allowClear
              prefix={<SearchOutlined style={{ color: '#94a3b8' }} />}
              placeholder="Tìm tiêu đề, nội dung…"
              value={timKiem}
              onChange={(e) => setTimKiem(e.target.value)}
              className="ojt-inbox-search"
            />
            <Select
              allowClear
              placeholder="Tất cả loại"
              value={loai}
              onChange={setLoai}
              style={{ width: 180 }}
              options={loaiOptions}
            />
          </div>

          {list.error ? (
            <Alert type="error" showIcon message="Không tải được danh sách" description={list.error} />
          ) : list.loading ? (
            <div className="ojt-inbox-loading">
              <Spin />
            </div>
          ) : thuHien.length === 0 ? (
            <Empty description="Bạn chưa có thông báo nào" style={{ padding: '40px 0' }} />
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
                        <span className="ojt-mail-time" title={formatDateTime(item.ngayTao)}>
                          {formatTimeAgo(item.ngayTao)}
                        </span>
                      </div>
                      <div className="ojt-mail-subject">
                        {item.daDoc ? null : <span className="ojt-mail-unread-dot" aria-label="Chưa đọc" />}
                        <span>{item.tieuDe}</span>
                      </div>
                      {/* Xem trước 1 dòng nội dung kiểu Gmail */}
                      <div className="ojt-mail-snippet">{item.noiDung}</div>
                    </div>
                    <div className="ojt-mail-actions" onClick={(e) => e.stopPropagation()}>
                      {item.daDoc ? null : (
                        <Tooltip title="Đánh dấu đã đọc">
                          <Button
                            size="small"
                            type="text"
                            icon={<CheckOutlined />}
                            onClick={() => void danhDauDaDoc(item)}
                          />
                        </Tooltip>
                      )}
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
                showTotal={(total, range) => `${range[0]}–${range[1]} trên ${total} thư`}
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
            <Space wrap>
              <StatusTag map={LOAI_SU_KIEN_THONG_BAO} value={detail.loaiSuKien} />
              {detail.daGuiMail ? <Tag>{detail.ngayClickMail ? 'Đã bấm link mail' : detail.ngayMoMail ? 'Đã mở mail' : 'Đã gửi mail'}</Tag> : null}
            </Space>
            <div style={{ marginTop: 8, color: '#64748b', fontSize: 12 }}>
              {formatDateTime(detail.ngayTao)}
              {detail.hoTenNguoiGui ? ` · Từ: ${detail.hoTenNguoiGui}` : ' · Từ: Hệ thống'}
            </div>
            <div style={{ marginTop: 16, whiteSpace: 'pre-wrap' }}>{detail.noiDung}</div>
          </div>
        ) : null}
      </Modal>
    </div>
  )
}
