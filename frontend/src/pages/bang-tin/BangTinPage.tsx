import {
  BankOutlined,
  CheckCircleFilled,
  ClockCircleOutlined,
  EnvironmentOutlined,
  ReloadOutlined,
  SearchOutlined,
  SendOutlined,
  TeamOutlined,
  WalletOutlined,
} from '@ant-design/icons'
import { Alert, App as AntdApp, Avatar, Button, Card, Divider, Input, Select, Skeleton, Space, Tag, Typography } from 'antd'
import { useEffect, useMemo, useRef, useState } from 'react'
import { useAuth } from '../../auth/AuthContext'
import { StatusTag } from '../../components/StatusTag'
import { EmptyState } from '../../components/EmptyState'
import { ChonHoSoModal } from '../../components/ChonHoSoModal'
import { TRANG_THAI_UNG_TUYEN } from '../../constants/labels'
import { daysUntil, formatDate, formatTimeAgo, isPast } from '../../lib/format'
import { useAsync } from '../../lib/hooks'
import { http, toApiError } from '../../lib/http'
import { nganhOptions, useNganhs } from '../../lib/nganh'
import type { PagedResult } from '../../types/api'
import type { BaiTuyenDung, HoSoUngTuyen } from '../../types/models'
import { BaiTuyenDungDetail } from '../bai-tuyen-dung/BaiTuyenDungDetail'

const { Title, Text, Paragraph } = Typography

/** Mỗi lần cuộn thêm bao nhiêu bài (giả lập bảng tin vô hạn). */
const SO_BAI_MOI_LAN = 8

type BoLoc = 'tat-ca' | 'con-han' | 'sap-het' | 'da-nop'

const BO_LOC: Array<{ value: BoLoc; label: string }> = [
  { value: 'tat-ca', label: 'Tất cả' },
  { value: 'con-han', label: 'Còn hạn nộp' },
  { value: 'sap-het', label: 'Sắp hết hạn' },
  { value: 'da-nop', label: 'Đã nộp hồ sơ' },
]

/** Chữ cái đầu của tên doanh nghiệp để làm avatar. */
function initials(name: string): string {
  const words = name.trim().split(/\s+/).filter(Boolean)
  if (words.length === 0) return 'DN'
  if (words.length === 1) return words[0].slice(0, 2).toUpperCase()
  return (words[0][0] + words[words.length - 1][0]).toUpperCase()
}

/** Màu avatar ổn định theo tên doanh nghiệp. */
const MAU_AVATAR = ['#0f5aa8', '#0f766e', '#b45309', '#7c3aed', '#be123c', '#0369a1']
function colorOf(name: string): string {
  let hash = 0
  for (let i = 0; i < name.length; i += 1) hash = (hash * 31 + name.charCodeAt(i)) % 997
  return MAU_AVATAR[hash % MAU_AVATAR.length]
}

/** Hạn nộp còn lại -> nhãn + màu. */
function hanNopMeta(hanNop: string | null): { text: string; color: string } {
  if (!hanNop) return { text: 'Không giới hạn hạn nộp', color: 'default' }
  const conLai = daysUntil(hanNop)
  if (conLai === null) return { text: formatDate(hanNop), color: 'default' }
  if (conLai < 0) return { text: `Đã hết hạn ${formatDate(hanNop)}`, color: 'red' }
  if (conLai === 0) return { text: 'Hạn nộp hôm nay', color: 'red' }
  if (conLai <= 3) return { text: `Còn ${conLai} ngày (${formatDate(hanNop)})`, color: 'volcano' }
  if (conLai <= 7) return { text: `Còn ${conLai} ngày (${formatDate(hanNop)})`, color: 'gold' }
  return { text: `Hạn nộp ${formatDate(hanNop)}`, color: 'default' }
}

/** Hạn nộp hiệu lực = hạn của bài và hạn ứng tuyển chung của đợt, lấy ngày sớm hơn. */
function hanNopHieuLuc(bai: BaiTuyenDung): string | null {
  const cacHan = [bai.hanNopUngTuyen, bai.hanUngTuyenDot].filter((value): value is string => Boolean(value))
  if (!cacHan.length) return null
  return cacHan.reduce((somNhat, value) => (value < somNhat ? value : somNhat))
}

/**
 * Bảng tin thực tập của sinh viên: lướt bài tuyển dụng dạng new feed,
 * cuộn tới đâu tải tới đó, ứng tuyển ngay trên từng bài.
 */
export function BangTinPage() {
  const { user } = useAuth()
  const { message } = AntdApp.useApp()

  const [boLoc, setBoLoc] = useState<BoLoc>('tat-ca')
  const [maNganh, setMaNganh] = useState<string | undefined>(undefined)
  const nganhs = useNganhs()
  const [tuKhoa, setTuKhoa] = useState('')
  const [soBaiHienThi, setSoBaiHienThi] = useState(SO_BAI_MOI_LAN)
  const [dangUngTuyen, setDangUngTuyen] = useState(false)
  const [baiDangNop, setBaiDangNop] = useState<BaiTuyenDung | null>(null)
  const [daNopThem, setDaNopThem] = useState<Record<string, string>>({})
  const [chiTiet, setChiTiet] = useState<BaiTuyenDung | null>(null)
  const sentinel = useRef<HTMLDivElement | null>(null)

  const feed = useAsync(async () => {
    const [bai, hoSo] = await Promise.all([
      http.get<PagedResult<BaiTuyenDung>>('/bai-tuyen-dung', { page: 1, pageSize: 200 }),
      http.get<PagedResult<HoSoUngTuyen>>('/ung-tuyen', { page: 1, pageSize: 200 }).catch(() => null),
    ])
    const daNop: Record<string, string> = {}
    hoSo?.items.forEach((item) => {
      daNop[item.maBai] = item.trangThai
    })
    return { bai: bai.items, daNop }
  }, [])

  const daNop = useMemo(() => ({ ...(feed.data?.daNop ?? {}), ...daNopThem }), [feed.data, daNopThem])

  const baiDaLoc = useMemo(() => {
    const tuKhoaChuan = tuKhoa.trim().toLowerCase()
    return (feed.data?.bai ?? []).filter((bai) => {
      if (maNganh && bai.maNganh !== maNganh) return false
      if (boLoc === 'da-nop' && !daNop[bai.maBai]) return false
      const hanNop = hanNopHieuLuc(bai)
      if (boLoc === 'con-han' && hanNop && isPast(hanNop)) return false

      if (boLoc === 'sap-het') {
        const conLai = daysUntil(hanNop)
        if (conLai === null || conLai < 0 || conLai > 7) return false
      }

      if (!tuKhoaChuan) return true
      const noiDung = [
        bai.tenViTri,
        bai.tenDoanhNghiep ?? '',
        bai.diaDiem ?? '',
        bai.moTaCongViec ?? '',
        ...(bai.yeuCauKyNangs ?? []).map((kn) => kn.tenKyNang ?? ''),
      ]
        .join(' ')
        .toLowerCase()
      return noiDung.includes(tuKhoaChuan)
    })
  }, [feed.data, boLoc, maNganh, tuKhoa, daNop])

  // Đổi bộ lọc / từ khoá thì quay về số bài mặc định
  const doiBoLoc = (value: BoLoc) => {
    setBoLoc(value)
    setSoBaiHienThi(SO_BAI_MOI_LAN)
  }

  const doiTuKhoa = (value: string) => {
    setTuKhoa(value)
    setSoBaiHienThi(SO_BAI_MOI_LAN)
  }

  // Cuộn gần cuối danh sách thì hiện thêm bài
  useEffect(() => {
    const el = sentinel.current
    if (!el) return
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries[0]?.isIntersecting) {
          setSoBaiHienThi((value) => Math.min(value + SO_BAI_MOI_LAN, baiDaLoc.length))
        }
      },
      { rootMargin: '280px' },
    )
    observer.observe(el)
    return () => observer.disconnect()
  }, [baiDaLoc.length])

  const ungTuyen = async (maHoSoCaNhan: string) => {
    if (!baiDangNop) return
    setDangUngTuyen(true)
    try {
      await http.post('/ung-tuyen', { maBai: baiDangNop.maBai, maHoSoCaNhan })
      message.success('Đã nộp hồ sơ ứng tuyển. Theo dõi kết quả ở mục Hồ sơ ứng tuyển.')
      setDaNopThem((value) => ({ ...value, [baiDangNop.maBai]: 'ChoDuyet' }))
      setBaiDangNop(null)
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setDangUngTuyen(false)
    }
  }

  const hienThi = baiDaLoc.slice(0, soBaiHienThi)
  const conNua = soBaiHienThi < baiDaLoc.length

  return (
    <div style={{ maxWidth: 720, margin: '0 auto' }}>
      {/* Đầu trang bảng tin */}
      <Card
        style={{
          marginBottom: 16,
          background: 'linear-gradient(135deg, #0f5aa8 0%, #1a74c9 55%, #38a3d1 100%)',
          border: 'none',
        }}
        styles={{ body: { padding: 20 } }}
      >
        <Title level={4} style={{ color: '#fff', margin: 0 }}>
          Bảng tin thực tập
        </Title>
        <Text style={{ color: 'rgba(255,255,255,0.88)', fontSize: 13 }}>
          {user?.hoTen ? `${user.hoTen}, ` : ''}lướt các vị trí thực tập đã được duyệt và ứng tuyển ngay tại đây.
        </Text>
        <Input
          allowClear
          size="large"
          prefix={<SearchOutlined />}
          placeholder="Tìm vị trí, doanh nghiệp, địa điểm, kỹ năng…"
          value={tuKhoa}
          onChange={(event) => doiTuKhoa(event.target.value)}
          style={{ marginTop: 14 }}
        />
        <Select
          allowClear
          showSearch
          optionFilterProp="label"
          size="large"
          placeholder="Lọc theo ngành tuyển dụng"
          style={{ width: '100%', marginTop: 10 }}
          value={maNganh}
          onChange={(value) => {
            setMaNganh(value)
            setSoBaiHienThi(SO_BAI_MOI_LAN)
          }}
          loading={nganhs.loading}
          options={nganhOptions(nganhs.data)}
        />
      </Card>

      {/* Bộ lọc dạng viên thuốc: xuống dòng trên màn hình hẹp */}
      <div
        style={{
          display: 'flex',
          flexWrap: 'wrap',
          gap: 8,
          paddingBottom: 4,
          marginBottom: 12,
        }}
      >
        {BO_LOC.map((item) => {
          const active = boLoc === item.value
          return (
            <Button
              key={item.value}
              size="small"
              shape="round"
              type={active ? 'primary' : 'default'}
              onClick={() => doiBoLoc(item.value)}
              style={{ flexShrink: 0 }}
            >
              {item.label}
            </Button>
          )
        })}
        <div style={{ flex: 1 }} />
        <Button size="small" shape="round" icon={<ReloadOutlined />} onClick={feed.reload} loading={feed.loading}>
          Làm mới
        </Button>
      </div>

      {feed.error ? (
        <Alert type="error" showIcon message="Không tải được bảng tin" description={feed.error} style={{ marginBottom: 12 }} />
      ) : null}

      {feed.loading && !feed.data ? (
        <Space direction="vertical" size={12} style={{ width: '100%' }}>
          {[0, 1, 2].map((key) => (
            <Card key={key}>
              <Skeleton avatar active paragraph={{ rows: 3 }} />
            </Card>
          ))}
        </Space>
      ) : hienThi.length === 0 ? (
        <Card>
          <EmptyState
            title={
              feed.data?.bai.length
                ? 'Không có bài tuyển dụng nào khớp bộ lọc. Thử đổi bộ lọc hoặc từ khoá khác.'
                : 'Hiện chưa có bài tuyển dụng nào được duyệt.'
            }
          />
        </Card>
      ) : (
        <Space direction="vertical" size={12} style={{ width: '100%' }}>
          {hienThi.map((bai) => {
            const trangThaiNop = daNop[bai.maBai]
            const hanNopCuaBai = hanNopHieuLuc(bai)
            const hanNop = hanNopMeta(hanNopCuaBai)
            const hetHan = hanNopCuaBai ? isPast(hanNopCuaBai) : false
            const hetChiTieu = bai.soLuongConLai <= 0
            const tenDN = bai.tenDoanhNghiep ?? bai.maDoanhNghiep

            return (
              <Card key={bai.maBai} hoverable styles={{ body: { padding: 16 } }}>
                <Space align="start" size={12} style={{ width: '100%' }}>
                  <Avatar size={44} shape="square" style={{ background: colorOf(tenDN), flexShrink: 0, fontWeight: 600 }}>
                    {initials(tenDN)}
                  </Avatar>
                  <div style={{ minWidth: 0, flex: 1 }}>
                    <Text strong style={{ display: 'block' }}>
                      {tenDN}
                    </Text>
                    <Text type="secondary" style={{ fontSize: 12 }}>
                      {formatTimeAgo(bai.ngayTao)} · {bai.tenDot ?? bai.maDot}
                    </Text>
                  </div>
                  {trangThaiNop ? (
                    <StatusTag map={TRANG_THAI_UNG_TUYEN} value={trangThaiNop} />
                  ) : (
                    <Tag color={bai.trangThaiTuyen === 'DangTuyen' ? 'green' : 'default'}>
                      {bai.trangThaiTuyen === 'DangTuyen' ? 'Đang tuyển' : 'Đã đóng'}
                    </Tag>
                  )}
                </Space>

                <Title level={5} style={{ margin: '12px 0 6px' }}>
                  {bai.tenViTri}
                </Title>

                <Space size={[8, 6]} wrap style={{ marginBottom: 10 }}>
                  {bai.diaDiem ? (
                    <Tag icon={<EnvironmentOutlined />} bordered={false}>
                      {bai.diaDiem}
                    </Tag>
                  ) : null}
                  {bai.loaiHinhLamViec ? (
                    <Tag icon={<ClockCircleOutlined />} bordered={false}>
                      {bai.loaiHinhLamViec}
                    </Tag>
                  ) : null}
                  {bai.mucHoTro ? (
                    <Tag icon={<WalletOutlined />} bordered={false}>
                      {bai.mucHoTro}
                    </Tag>
                  ) : null}
                  <Tag icon={<TeamOutlined />} bordered={false}>
                    {bai.soLuongConLai}/{bai.soLuong} chỉ tiêu
                  </Tag>
                  <Tag color={bai.tenNganh ? 'blue' : 'default'} bordered={false}>
                    {bai.tenNganh ?? 'Mọi ngành'}
                  </Tag>
                </Space>

                {bai.moTaCongViec ? (
                  <Paragraph
                    type="secondary"
                    style={{ marginBottom: 10 }}
                    ellipsis={{ rows: 3, expandable: true, symbol: 'Xem thêm' }}
                  >
                    {bai.moTaCongViec}
                  </Paragraph>
                ) : null}

                {bai.yeuCauKyNangs?.length ? (
                  <Space size={[6, 6]} wrap style={{ marginBottom: 10 }}>
                    {bai.yeuCauKyNangs.slice(0, 6).map((kn) => (
                      <Tag key={kn.maDanhMucKyNang} color={kn.batBuoc ? 'blue' : 'default'}>
                        {kn.tenKyNang ?? kn.maDanhMucKyNang}
                      </Tag>
                    ))}
                    {bai.yeuCauKyNangs.length > 6 ? <Tag>+{bai.yeuCauKyNangs.length - 6}</Tag> : null}
                  </Space>
                ) : null}

                <div
                  style={{
                    display: 'flex',
                    flexWrap: 'wrap',
                    gap: 8,
                    alignItems: 'center',
                    justifyContent: 'space-between',
                    background: '#f8fafc',
                    borderRadius: 8,
                    padding: '10px 12px',
                  }}
                >
                  <Space size={8} wrap>
                    <Tag color={hanNop.color} style={{ marginInlineEnd: 0 }}>
                      {hanNop.text}
                    </Tag>
                    <Text type="secondary" style={{ fontSize: 12 }}>
                      <BankOutlined /> {bai.soHoSoUngTuyen} hồ sơ đã nộp
                    </Text>
                  </Space>

                  <Space size={8} wrap>
                    <Button size="small" onClick={() => setChiTiet(bai)}>
                      Xem chi tiết
                    </Button>
                    {trangThaiNop ? (
                      <Button size="small" icon={<CheckCircleFilled />} disabled>
                        Đã nộp hồ sơ
                      </Button>
                    ) : hetHan ? (
                      <Button size="small" disabled>
                        Đã hết hạn
                      </Button>
                    ) : hetChiTieu ? (
                      <Button size="small" disabled>
                        Đã đủ chỉ tiêu
                      </Button>
                    ) : (
                      <Button
                        size="small"
                        type="primary"
                        icon={<SendOutlined />}
                        loading={dangUngTuyen}
                        onClick={() => setBaiDangNop(bai)}
                      >
                        Ứng tuyển ngay
                      </Button>
                    )}
                  </Space>
                </div>
              </Card>
            )
          })}

          <div ref={sentinel} />

          {conNua ? (
            <div style={{ textAlign: 'center', padding: '8px 0 16px' }}>
              <Button onClick={() => setSoBaiHienThi((value) => value + SO_BAI_MOI_LAN)}>Xem thêm bài tuyển dụng</Button>
            </div>
          ) : (
            <>
              <Divider plain style={{ margin: '8px 0' }}>
                <Text type="secondary" style={{ fontSize: 12 }}>
                  Bạn đã xem hết {baiDaLoc.length} bài tuyển dụng
                </Text>
              </Divider>
            </>
          )}
        </Space>
      )}

      <BaiTuyenDungDetail
        record={chiTiet}
        onClose={() => setChiTiet(null)}
        onChanged={feed.reload}
        onEdit={() => undefined}
      />

      <ChonHoSoModal
        open={Boolean(baiDangNop)}
        submitting={dangUngTuyen}
        onCancel={() => setBaiDangNop(null)}
        onChon={(maHoSoCaNhan) => void ungTuyen(maHoSoCaNhan)}
      />
    </div>
  )
}
