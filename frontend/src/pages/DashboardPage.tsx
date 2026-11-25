import {
  BankOutlined,
  BellOutlined,
  CalendarOutlined,
  CheckSquareOutlined,
  FileProtectOutlined,
  IdcardOutlined,
  SolutionOutlined,
  TeamOutlined,
  TrophyOutlined,
} from '@ant-design/icons'
import { Alert, Card, Col, Empty, Row, Statistic, Tag, Typography } from 'antd'
import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { meta, VAI_TRO } from '../constants/labels'
import { countOf } from '../lib/apiHelpers'
import { useAsync } from '../lib/hooks'
import { R, R_QUAN_LY, R_XEM_TOAN_BO } from '../layout/navigation'

const { Text } = Typography

interface StatItem {
  key: string
  title: string
  icon: ReactNode
  link: string
  load: () => Promise<number>
}

function buildStats(vaiTro: string, vaiTroNoiBo?: string): StatItem[] {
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
        title: 'Bài nộp chờ duyệt',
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
      {
        key: 'bai-cho-duyet',
        title: 'Bài tuyển dụng chờ duyệt',
        icon: <BankOutlined />,
        link: '/bai-tuyen-dung',
        load: () => countOf('/bai-tuyen-dung', { trangThaiDuyet: 'ChoDuyet' }),
      },
      {
        key: 'to-trinh',
        title: 'Tờ trình chờ duyệt',
        icon: <SolutionOutlined />,
        link: '/to-trinh',
        load: () => countOf('/to-trinh-dn-ngoai', { trangThaiDuyet: 'ChoDuyet' }),
      },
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

/** Trang chủ: lời chào + thẻ thống kê theo vai trò + việc cần làm. */
export function DashboardPage() {
  const { user, hasRole } = useAuth()
  const vaiTro = user?.vaiTro ?? ''
  const vaiTroNoiBo = user?.vaiTroNoiBo
  const laHrNoiBo = !vaiTroNoiBo || vaiTroNoiBo === 'HR' || vaiTroNoiBo === 'CaHai'
  const laMentorNoiBo = !vaiTroNoiBo || vaiTroNoiBo === 'Mentor' || vaiTroNoiBo === 'CaHai'
  const stats = buildStats(vaiTro, vaiTroNoiBo ?? undefined)

  const { data: values, error } = useAsync(async () => {
    const results = await Promise.all(stats.map((item) => item.load().catch(() => 0)))
    return results
  }, [vaiTro])

  const role = meta(VAI_TRO, vaiTro)

  const quickLinks = [
    { show: hasRole(R.SinhVien), to: '/bang-tin', label: 'Lướt bảng tin thực tập' },
    { show: hasRole(R.SinhVien), to: '/nhat-ky', label: 'Viết nhật ký tuần' },
    { show: hasRole(R.SinhVien), to: '/bai-nop', label: 'Nộp báo cáo theo lịch' },
    { show: hasRole(R.GiangVien), to: '/nhat-ky', label: 'Duyệt nhật ký tuần' },
    { show: hasRole(R.GiangVien), to: '/cham-diem-san-pham', label: 'Chấm điểm sản phẩm' },
    { show: hasRole(R.NhanVienDN) && laHrNoiBo, to: '/bai-tuyen-dung', label: 'Đăng bài tuyển dụng' },
    { show: hasRole(R.NhanVienDN) && laHrNoiBo, to: '/ung-tuyen', label: 'Xử lý hồ sơ ứng tuyển' },
    { show: hasRole(R.NhanVienDN) && laMentorNoiBo, to: '/cham-diem-doanh-nghiep', label: 'Chấm điểm quá trình' },
    { show: hasRole(R.GiaoVu, R.Admin), to: '/bai-tuyen-dung', label: 'Duyệt bài tuyển dụng' },
    { show: hasRole(R.GiaoVu, R.Admin), to: '/nguoi-dung', label: 'Cấp tài khoản / Import Excel' },
    { show: hasRole(R.GiaoVu, R.Admin), to: '/dot-ojt', label: 'Quản lý đợt thực tập' },
    { show: hasRole(R.GiaoVu, R.Admin), to: '/thong-ke-diem', label: 'Xem thống kê điểm' },
    { show: hasRole(R.LanhDaoKhoa, R.TrungKhoa, R.TrungBoMon), to: '/thong-ke-diem', label: 'Xem thống kê điểm' },
  ].filter((item) => item.show)

  return (
    <div>
      <PageHeader
        title={`Xin chào, ${user?.hoTen ?? ''}`}
        description={
          <span>
            Bạn đang đăng nhập với vai trò <Tag color={role.color}>{role.label}</Tag> ({user?.email})
          </span>
        }
      />

      {error ? <Alert type="error" showIcon message="Không tải được số liệu tổng quan" description={error} /> : null}

      <Row gutter={[16, 16]}>
        {stats.map((item, index) => (
          <Col xs={24} sm={12} lg={6} key={item.key}>
            <Link to={item.link}>
              <Card hoverable>
                <Statistic
                  title={item.title}
                  value={values ? values[index] : undefined}
                  prefix={item.icon}
                  loading={!values && !error}
                />
              </Card>
            </Link>
          </Col>
        ))}
      </Row>

      <Card style={{ marginTop: 16 }} title="Việc cần làm">
        {quickLinks.length === 0 ? (
          <Empty description="Không có việc cần xử lý" />
        ) : (
          <Row gutter={[12, 12]}>
            {quickLinks.map((link) => (
              <Col xs={24} sm={12} lg={8} key={link.to + link.label}>
                <Link to={link.to}>
                  <Card size="small" hoverable>
                    <Text strong>{link.label}</Text>
                    <div>
                      <Text type="secondary" style={{ fontSize: 12 }}>
                        Mở chức năng
                      </Text>
                    </div>
                  </Card>
                </Link>
              </Col>
            ))}
          </Row>
        )}
      </Card>

      <Card style={{ marginTop: 16 }} title="Thông báo" extra={<Link to="/thong-bao">Xem tất cả</Link>}>
        <Text type="secondary">
          <BellOutlined /> Hệ thống gửi thông báo tự động khi có kết quả phỏng vấn, bài tuyển dụng được duyệt, nhật ký
          được duyệt, điểm được công bố và nhắc hạn nộp báo cáo.
        </Text>
      </Card>
    </div>
  )
}
