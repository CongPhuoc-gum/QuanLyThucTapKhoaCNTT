import {
  ArrowRightOutlined,
  BankOutlined,
  BarChartOutlined,
  BellOutlined,
  CalendarOutlined,
  CheckSquareOutlined,
  FileProtectOutlined,
  FileTextOutlined,
  FormOutlined,
  IdcardOutlined,
  ReadOutlined,
  SolutionOutlined,
  StarOutlined,
  TeamOutlined,
  TrophyOutlined,
  UserOutlined,
} from '@ant-design/icons'
import { Alert, Button, Card, Col, Row, Space, Tag, Typography } from 'antd'
import dayjs from 'dayjs'
import type { ReactNode } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { EmptyState } from '../components/EmptyState'
import { PageHeader } from '../components/PageHeader'
import { SCHOOL_NAME_FULL } from '../constants/brand'
import { meta, VAI_TRO, VAI_TRO_NOI_BO } from '../constants/labels'
import { countOf } from '../lib/apiHelpers'
import { useAsync } from '../lib/hooks'
import { http } from '../lib/http'
import type { PagedResult } from '../types/api'
import type { PhienOjt } from '../types/models'
import { R, R_QUAN_LY, R_XEM_TOAN_BO } from '../layout/navigation'

const { Text } = Typography

interface StatItem {
  key: string
  title: string
  icon: ReactNode
  link: string
  load: () => Promise<number>
}

interface QuickLink {
  show: boolean
  to: string
  label: string
  icon: ReactNode
}

function buildStatsForRole(vaiTro: string, vaiTroNoiBo?: string): StatItem[] {
  if (vaiTro === R.SinhVien) {
    return [
      {
        key: 'phien',
        title: 'Phiên thực tập',
        icon: <IdcardOutlined />,
        link: '/phien-ojt',
        load: () => countOf('/phien-ojt'),
      },
      {
        key: 'nhat-ky',
        title: 'Nhật ký đã nộp',
        icon: <FileProtectOutlined />,
        link: '/nhat-ky',
        load: () => countOf('/nhat-ky-tuan'),
      },
      {
        key: 'ung-tuyen',
        title: 'Hồ sơ ứng tuyển',
        icon: <SolutionOutlined />,
        link: '/ung-tuyen',
        load: () => countOf('/ung-tuyen'),
      },
      {
        key: 'diem',
        title: 'Điểm đã công bố',
        icon: <TrophyOutlined />,
        link: '/diem-cua-toi',
        load: () => countOf('/diem-tong-ket'),
      },
    ]
  }

  if (vaiTro === R.NhanVienDN) {
    // Doanh nghiệp tách 2 vai trò nội bộ: HR tuyển dụng, Mentor hướng dẫn/chấm điểm.
    // Thiếu thông tin (dữ liệu cũ) thì coi như kiêm nhiệm cả hai.
    const laHr = !vaiTroNoiBo || vaiTroNoiBo === 'HR' || vaiTroNoiBo === 'CaHai'
    const laMentor = !vaiTroNoiBo || vaiTroNoiBo === 'Mentor' || vaiTroNoiBo === 'CaHai'

    return [
      ...(laHr
        ? [
            {
              key: 'bai',
              title: 'Bài tuyển dụng',
              icon: <CalendarOutlined />,
              link: '/bai-tuyen-dung',
              load: () => countOf('/bai-tuyen-dung'),
            } satisfies StatItem,
          ]
        : []),
      {
        key: 'ung-tuyen',
        title: 'Hồ sơ ứng tuyển',
        icon: <SolutionOutlined />,
        link: '/ung-tuyen',
        load: () => countOf('/ung-tuyen'),
      },
      {
        key: 'phien',
        title: 'Sinh viên đang thực tập',
        icon: <IdcardOutlined />,
        link: '/phien-ojt',
        load: () => countOf('/phien-ojt'),
      },
      ...(laMentor
        ? [
            {
              key: 'nhat-ky',
              title: 'Nhật ký chờ duyệt',
              icon: <CheckSquareOutlined />,
              link: '/nhat-ky',
              load: () => countOf('/nhat-ky-tuan', { trangThaiDuyet: 'ChoDuyet' }),
            } satisfies StatItem,
          ]
        : []),
    ]
  }

  if (vaiTro === R.GiangVien) {
    return [
      {
        key: 'phien',
        title: 'Sinh viên hướng dẫn',
        icon: <IdcardOutlined />,
        link: '/phien-ojt',
        load: () => countOf('/phien-ojt'),
      },
      {
        key: 'nhat-ky',
        title: 'Nhật ký chờ duyệt',
        icon: <CheckSquareOutlined />,
        link: '/nhat-ky',
        load: () => countOf('/nhat-ky-tuan', { trangThaiDuyet: 'ChoDuyet' }),
      },
      {
        key: 'bai-nop',
        title: 'Bài nộp chờ chấm',
        icon: <FileProtectOutlined />,
        link: '/bai-nop',
        load: () => countOf('/bai-nop', { trangThaiDuyet: 'ChoDuyet' }),
      },
      {
        key: 'diem',
        title: 'Điểm tổng kết',
        icon: <TrophyOutlined />,
        link: '/diem-tong-ket',
        load: () => countOf('/diem-tong-ket'),
      },
    ]
  }

  if (R_QUAN_LY.includes(vaiTro)) {
    // Giáo vụ chỉ còn gửi mail + quản lý tài khoản: thẻ chờ duyệt bài/tờ trình
    // (việc của Trưởng bộ môn) chỉ hiện với Admin.
    const laAdmin = vaiTro === R.Admin
    return [
      {
        key: 'dot',
        title: 'Đợt thực tập',
        icon: <CalendarOutlined />,
        link: '/dot-ojt',
        load: () => countOf('/dot-ojt'),
      },
      {
        key: 'nguoi-dung',
        title: 'Tài khoản',
        icon: <TeamOutlined />,
        link: '/nguoi-dung',
        load: () => countOf('/nguoi-dung'),
      },
      ...(laAdmin
        ? [
            {
              key: 'bai-cho-duyet',
              title: 'Bài tuyển dụng chờ duyệt',
              icon: <BankOutlined />,
              link: '/bai-tuyen-dung',
              load: () => countOf('/bai-tuyen-dung', { trangThaiDuyet: 'ChoDuyet' }),
            } satisfies StatItem,
            {
              key: 'to-trinh',
              title: 'Tờ trình chờ duyệt',
              icon: <SolutionOutlined />,
              link: '/to-trinh',
              load: () => countOf('/to-trinh-dn-ngoai', { trangThaiDuyet: 'ChoDuyet' }),
            } satisfies StatItem,
          ]
        : []),
    ]
  }

  if (vaiTro === R.TrungBoMon || vaiTro === R.LanhDaoKhoa || vaiTro === R.TrungKhoa) {
    const laTrungBoMon = vaiTro === R.TrungBoMon
    const laLanhDaoKhoa = vaiTro === R.LanhDaoKhoa
    return [
      ...(laTrungBoMon
        ? [
            {
              key: 'bai-cho-duyet',
              title: 'Bài tuyển dụng chờ duyệt',
              icon: <BankOutlined />,
              link: '/bai-tuyen-dung',
              load: () => countOf('/bai-tuyen-dung', { trangThaiDuyet: 'ChoDuyet' }),
            } satisfies StatItem,
          ]
        : []),
      {
        key: 'de-xuat-cho-duyet',
        title: 'Đề xuất DN chờ duyệt',
        icon: <BankOutlined />,
        link: '/de-xuat-doanh-nghiep',
        load: () => countOf('/de-xuat-doanh-nghiep', { trangThai: 'ChoDuyet' }),
      } satisfies StatItem,
      ...(laTrungBoMon || laLanhDaoKhoa
        ? [
            {
              key: 'don-cho-duyet',
              title: 'Đơn SV chờ duyệt',
              icon: <SolutionOutlined />,
              link: '/don-sv',
              load: () => countOf('/don-sv', { trangThai: 'ChoDuyet' }),
            } satisfies StatItem,
          ]
        : []),
      {
        key: 'to-trinh',
        title: 'Tờ trình chờ duyệt',
        icon: <SolutionOutlined />,
        link: '/to-trinh',
        load: () => countOf('/to-trinh-dn-ngoai', { trangThaiDuyet: 'ChoDuyet' }),
      } satisfies StatItem,
      {
        key: 'dot',
        title: 'Đợt thực tập',
        icon: <CalendarOutlined />,
        link: '/dot-ojt',
        load: () => countOf('/dot-ojt'),
      } satisfies StatItem,
    ]
  }

  if (R_XEM_TOAN_BO.includes(vaiTro)) {
    return [
      {
        key: 'phien',
        title: 'Phiên thực tập',
        icon: <IdcardOutlined />,
        link: '/phien-ojt',
        load: () => countOf('/phien-ojt'),
      },
      {
        key: 'diem',
        title: 'Bảng điểm tổng kết',
        icon: <TrophyOutlined />,
        link: '/diem-tong-ket',
        load: () => countOf('/diem-tong-ket'),
      },
      {
        key: 'dot',
        title: 'Đợt thực tập',
        icon: <CalendarOutlined />,
        link: '/dot-ojt',
        load: () => countOf('/dot-ojt'),
      },
    ]
  }

  return []
}

/**
 * Gộp thẻ số liệu của MỌI vai trò trong tài khoản (chính + kiêm nhiệm phụ),
 * khử trùng theo key — tài khoản kiêm nhiệm thấy cả việc của vai trò chính lẫn phụ.
 */
function buildStats(cacVaiTro: string[], vaiTroNoiBo?: string): StatItem[] {
  const ketQua: StatItem[] = []
  const seen = new Set<string>()
  for (const vaiTro of cacVaiTro) {
    for (const item of buildStatsForRole(vaiTro, vaiTroNoiBo)) {
      if (!seen.has(item.key)) {
        seen.add(item.key)
        ketQua.push(item)
      }
    }
  }
  return ketQua.slice(0, 8)
}

/** Tổng quan sau đăng nhập: lời chào, số liệu theo vai trò và lối tắt công việc. */
export function DashboardPage() {
  const { user, hasRole } = useAuth()
  const navigate = useNavigate()
  const vaiTro = user?.vaiTro ?? ''
  const vaiTroNoiBo = user?.vaiTroNoiBo
  const laHrNoiBo = !vaiTroNoiBo || vaiTroNoiBo === 'HR' || vaiTroNoiBo === 'CaHai'
  const laMentorNoiBo = !vaiTroNoiBo || vaiTroNoiBo === 'Mentor' || vaiTroNoiBo === 'CaHai'
  const cacVaiTro = [vaiTro, ...(user?.vaiTroPhu ?? '').split(',').map((s) => s.trim()).filter(Boolean)]
  const stats = buildStats(cacVaiTro, vaiTroNoiBo ?? undefined)

  const { data: values, error } = useAsync(async () => {
    const results = await Promise.all(stats.map((item) => item.load().catch(() => 0)))
    return results
  }, [vaiTro, vaiTroNoiBo, user?.vaiTroPhu])

  // Sinh viên: phiên chính đang thực tập (hiển thị doanh nghiệp trên tổng quan).
  const phienHienTai = useAsync(async () => {
    if (!hasRole(R.SinhVien)) return null
    const data = await http.get<PagedResult<PhienOjt>>('/phien-ojt', { page: 1, pageSize: 20 })
    return data.items.find((p) => p.laPhienChinh && p.trangThai === 'DangThucTap') ?? null
  }, [vaiTro])

  const role = meta(VAI_TRO, vaiTro)
  const noiBoRole = vaiTroNoiBo ? meta(VAI_TRO_NOI_BO, vaiTroNoiBo) : null
  const vaiTroPhu = (user?.vaiTroPhu ?? '')
    .split(',')
    .map((item) => item.trim())
    .filter(Boolean)
    .map((item) => meta(VAI_TRO, item).label)

  const homNay = dayjs().format('dddd, DD/MM/YYYY')
  const homNayText = homNay.charAt(0).toUpperCase() + homNay.slice(1)

  const quickLinks: QuickLink[] = [
    { show: hasRole(R.SinhVien), to: '/bang-tin', label: 'Lướt bảng tin thực tập', icon: <ReadOutlined /> },
    { show: hasRole(R.SinhVien), to: '/nhat-ky', label: 'Viết nhật ký tuần', icon: <FormOutlined /> },
    { show: hasRole(R.SinhVien), to: '/bai-nop', label: 'Nộp báo cáo theo lịch', icon: <FileProtectOutlined /> },
    { show: hasRole(R.GiangVien), to: '/nhat-ky', label: 'Duyệt nhật ký tuần', icon: <CheckSquareOutlined /> },
    { show: hasRole(R.GiangVien), to: '/cham-diem-san-pham', label: 'Chấm điểm sản phẩm', icon: <StarOutlined /> },
    {
      show: hasRole(R.NhanVienDN) && laHrNoiBo,
      to: '/bai-tuyen-dung',
      label: 'Đăng bài tuyển dụng',
      icon: <FileTextOutlined />,
    },
    {
      show: hasRole(R.NhanVienDN) && laHrNoiBo,
      to: '/ung-tuyen',
      label: 'Xử lý hồ sơ ứng tuyển',
      icon: <SolutionOutlined />,
    },
    {
      show: hasRole(R.NhanVienDN) && laMentorNoiBo,
      to: '/cham-diem-doanh-nghiep',
      label: 'Chấm điểm quá trình',
      icon: <CheckSquareOutlined />,
    },
    { show: hasRole(R.TrungBoMon, R.Admin), to: '/bai-tuyen-dung', label: 'Duyệt bài tuyển dụng', icon: <FileTextOutlined /> },
    { show: hasRole(R.GiaoVu, R.Admin), to: '/nguoi-dung', label: 'Cấp tài khoản / Import Excel', icon: <TeamOutlined /> },
    { show: hasRole(R.TrungBoMon, R.Admin), to: '/dot-ojt', label: 'Quản lý đợt thực tập', icon: <CalendarOutlined /> },
    { show: hasRole(R.TrungBoMon), to: '/phan-cong', label: 'Phân công đợt', icon: <IdcardOutlined /> },
    { show: hasRole(R.TrungBoMon, R.LanhDaoKhoa), to: '/de-xuat-doanh-nghiep', label: 'Duyệt đề xuất doanh nghiệp', icon: <BankOutlined /> },
    { show: hasRole(R.TrungBoMon, R.LanhDaoKhoa), to: '/don-sv', label: 'Duyệt đơn của sinh viên', icon: <SolutionOutlined /> },
    { show: hasRole(R.LanhDaoKhoa, R.Admin), to: '/diem-tong-ket', label: 'Khóa công bố điểm', icon: <TrophyOutlined /> },
    { show: hasRole(R.GiaoVu, R.Admin), to: '/thong-ke-diem', label: 'Xem thống kê điểm', icon: <BarChartOutlined /> },
    {
      show: hasRole(R.LanhDaoKhoa, R.TrungKhoa, R.TrungBoMon),
      to: '/thong-ke-diem',
      label: 'Xem thống kê điểm',
      icon: <BarChartOutlined />,
    },
  ].filter((item) => item.show)

  return (
    <div>
      <PageHeader
        title="Tổng quan"
        description="Theo dõi nhanh tình hình thực tập và các việc cần xử lý theo vai trò của bạn."
      />

      <div className="ojt-welcome-card">
        <span className="ojt-welcome-avatar" aria-hidden="true">
          <UserOutlined />
        </span>
        <div className="ojt-welcome-main">
          <div className="ojt-welcome-title">Xin chào, {user?.hoTen ?? 'bạn'}</div>
          <div className="ojt-welcome-sub">
            {homNayText} · Vai trò <Tag color={role.color}>{role.label}</Tag>
            {noiBoRole ? <Tag color={noiBoRole.color}>{noiBoRole.label}</Tag> : null}
            {vaiTroPhu.map((label) => (
              <Tag key={label} color="geekblue">
                {label}
              </Tag>
            ))}
            {user?.email ? <span> · {user.email}</span> : null}
          </div>
        </div>
        <div className="ojt-welcome-actions">
          <Button icon={<BellOutlined />} onClick={() => navigate('/thong-bao')}>
            Thông báo
          </Button>
          <Button type="primary" icon={<IdcardOutlined />} onClick={() => navigate('/tai-khoan')}>
            Tài khoản
          </Button>
        </div>
      </div>

      {error ? (
        <Alert
          type="error"
          showIcon
          message="Không tải được số liệu tổng quan"
          description={error}
          style={{ marginBottom: 16 }}
        />
      ) : null}

      <Row gutter={[16, 16]}>
        {stats.map((item, index) => (
          <Col xs={24} sm={12} xl={6} key={item.key}>
            <Link to={item.link} className="ojt-focusable">
              <Card className="ojt-stat-card">
                <span className={`ojt-stat-icon ojt-tone-${index % 4}`} aria-hidden="true">
                  {item.icon}
                </span>
                <div>
                  <div className="ojt-stat-label">{item.title}</div>
                  <div className="ojt-stat-value">
                    {values ? (values[index] ?? 0).toLocaleString('vi-VN') : error ? '—' : '…'}
                  </div>
                </div>
                <ArrowRightOutlined className="ojt-stat-arrow" />
              </Card>
            </Link>
          </Col>
        ))}
      </Row>

      {hasRole(R.SinhVien) ? (
        <Card
          className="ojt-dash-card"
          title="Đang thực tập"
          style={{ marginTop: 16 }}
          extra={<Link to="/phien-ojt">Xem phiên thực tập</Link>}
        >
          {phienHienTai.loading ? (
            <Text type="secondary">Đang tải…</Text>
          ) : phienHienTai.data ? (
            <Space direction="vertical" size={4}>
              <Text>
                <Text type="secondary">Doanh nghiệp: </Text>
                <Text strong>{phienHienTai.data.tenDoanhNghiep ?? '—'}</Text>
              </Text>
              <Text>
                <Text type="secondary">Vị trí: </Text>
                {phienHienTai.data.viTriThucTap ?? '—'}
              </Text>
              <Text>
                <Text type="secondary">Mentor: </Text>
                {phienHienTai.data.tenNhanVien ?? '—'}
                <Text type="secondary"> · GVHD: </Text>
                {phienHienTai.data.tenGiangVien ?? '—'}
              </Text>
              <Text type="secondary">
                {phienHienTai.data.ngayBatDau ? dayjs(phienHienTai.data.ngayBatDau).format('DD/MM/YYYY') : '—'}
                {' → '}
                {phienHienTai.data.ngayKetThuc ? dayjs(phienHienTai.data.ngayKetThuc).format('DD/MM/YYYY') : '—'}
              </Text>
            </Space>
          ) : (
            <Text type="secondary">
              Bạn chưa có phiên thực tập đang diễn ra. Khi được doanh nghiệp tiếp nhận, thông tin nơi thực tập sẽ
              hiện tại đây.
            </Text>
          )}
        </Card>
      ) : null}

      <Row gutter={[16, 16]} style={{ marginTop: 16 }}>
        <Col xs={24} lg={15}>
          <Card
            className="ojt-dash-card"
            title="Việc cần làm"
            extra={<Text type="secondary" style={{ fontSize: 12 }}>Theo vai trò của bạn</Text>}
          >
            {quickLinks.length === 0 ? (
              <EmptyState title="Không có việc cần xử lý" description="Các lối tắt theo vai trò của bạn sẽ hiện tại đây." />
            ) : (
              <div className="ojt-quick-grid">
                {quickLinks.map((link) => (
                  <Link to={link.to} key={link.to + link.label} className="ojt-quick-item">
                    <span className="ojt-quick-icon" aria-hidden="true">
                      {link.icon}
                    </span>
                    <span>{link.label}</span>
                    <ArrowRightOutlined />
                  </Link>
                ))}
              </div>
            )}
          </Card>
        </Col>

        <Col xs={24} lg={9}>
          <Card
            className="ojt-dash-card"
            title="Thông báo & nhắc hạn"
            extra={<Link to="/thong-bao">Xem tất cả</Link>}
          >
            <Text type="secondary" style={{ fontSize: 13, lineHeight: 1.7 }}>
              Hệ thống tự động gửi thông báo khi có kết quả phỏng vấn, bài tuyển dụng được duyệt, nhật ký được duyệt,
              điểm được công bố và nhắc hạn nộp báo cáo.
            </Text>
            <div style={{ marginTop: 14 }}>
              <Button block icon={<BellOutlined />} onClick={() => navigate('/thong-bao')}>
                Mở trung tâm thông báo
              </Button>
            </div>
          </Card>

          <Card className="ojt-dash-card" title="Mẹo sử dụng" style={{ marginTop: 16 }}>
            <ul className="ojt-tips">
              <li>Dùng menu bên trái để chuyển nhanh giữa các nhóm chức năng.</li>
              <li>Biểu tượng chuông hiển thị số thông báo chưa đọc và tự làm mới mỗi phút.</li>
              <li>Cập nhật hồ sơ, CV và đổi mật khẩu trong mục Tài khoản của tôi.</li>
              <li>
                Cần hỗ trợ? Liên hệ giáo vụ khoa – {SCHOOL_NAME_FULL}.
              </li>
            </ul>
          </Card>
        </Col>
      </Row>
    </div>
  )
}
