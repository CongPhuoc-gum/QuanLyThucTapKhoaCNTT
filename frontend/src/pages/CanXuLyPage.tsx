import { CheckOutlined, DownloadOutlined, EyeOutlined, ReloadOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Col,
  Row,
  Space,
  Statistic,
  Table,
  Tag,
} from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { LOAI_DON_SV, TRANG_THAI_DUYET_NHAT_KY } from '../constants/labels'
import { taiFileApi } from '../lib/download'
import { formatDateTime } from '../lib/format'
import { usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_QUAN_LY } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { BaiNop, DonSv, HoSoUngTuyen, NhatKyTuan } from '../types/models'

const SO_NGAY_CHO_MENTOR = 7

function duocDuyetThay(record: NhatKyTuan): boolean {
  const moc = record.ngayNop ?? record.ngayTao
  if (!moc) return false
  return dayjs().diff(dayjs(moc), 'day') >= SO_NGAY_CHO_MENTOR
}

/**
 * Việc cần xử lý: hàng đợi tập trung của giảng viên/mentor/giáo vụ —
 * nhật ký chờ duyệt (duyệt nhanh + hàng loạt), bài nộp chưa chấm, đơn SV và hồ sơ ứng tuyển chờ xử lý.
 */
export function CanXuLyPage() {
  const { hasRole, user } = useAuth()
  const { message } = AntdApp.useApp()
  const navigate = useNavigate()

  const laMentor =
    hasRole(R.NhanVienDN) &&
    (!user?.vaiTroNoiBo || user.vaiTroNoiBo === 'Mentor' || user.vaiTroNoiBo === 'CaHai')
  const laHr =
    hasRole(...R_QUAN_LY) ||
    (hasRole(R.NhanVienDN) && (user?.vaiTroNoiBo === 'HR' || user?.vaiTroNoiBo === 'CaHai'))
  const laGiangVien = hasRole(R.GiangVien)
  const laGiaoVu = hasRole(...R_QUAN_LY)
  const laCanBo = hasRole(R.TrungBoMon, R.TrungKhoa, R.LanhDaoKhoa)

  // Phân trang server thật cho cả 4 hàng đợi (không tải hết rồi cắt ở máy).
  const nhatKys = usePagedList<NhatKyTuan>(
    (page, pageSize) =>
      laMentor || laGiangVien
        ? http.get<PagedResult<NhatKyTuan>>('/nhat-ky-tuan', { page, pageSize, trangThaiDuyet: 'ChoDuyet' })
        : Promise.resolve({ items: [], page, pageSize, totalItems: 0, totalPages: 0 }),
    [laMentor, laGiangVien],
  )
  const baiNops = usePagedList<BaiNop>(
    (page, pageSize) =>
      laMentor || laGiangVien
        ? http.get<PagedResult<BaiNop>>('/bai-nop', { page, pageSize, laPhienBanHienTai: true, chuaCham: true })
        : Promise.resolve({ items: [], page, pageSize, totalItems: 0, totalPages: 0 }),
    [laMentor, laGiangVien],
  )
  const dons = usePagedList<DonSv>(
    (page, pageSize) =>
      laGiangVien || laGiaoVu || laCanBo
        ? http.get<PagedResult<DonSv>>('/don-sv', { page, pageSize, trangThai: 'ChoDuyet' })
        : Promise.resolve({ items: [], page, pageSize, totalItems: 0, totalPages: 0 }),
    [laGiangVien, laGiaoVu, laCanBo],
  )
  const hoSos = usePagedList<HoSoUngTuyen>(
    (page, pageSize) =>
      laHr
        ? http.get<PagedResult<HoSoUngTuyen>>('/ung-tuyen', { page, pageSize, trangThai: 'ChoDuyet' })
        : Promise.resolve({ items: [], page, pageSize, totalItems: 0, totalPages: 0 }),
    [laHr],
  )

  const [duocChon, setDuocChon] = useState<React.Key[]>([])
  const [dangDuyetHangLoat, setDangDuyetHangLoat] = useState(false)

  const lamMoiTatCa = () => {
    nhatKys.reload()
    baiNops.reload()
    dons.reload()
    hoSos.reload()
  }

  const duyetMot = async (record: NhatKyTuan) => {
    try {
      if (laMentor) {
        await http.patch(`/nhat-ky-tuan/${record.maNhatKy}/duyet`, { duyet: true, danhGia: null, nhanXet: null })
      } else {
        await http.patch(`/nhat-ky-tuan/${record.maNhatKy}/duyet-thay`, {
          danhGia: 8,
          lyDo: 'Duyệt từ hàng đợi Việc cần xử lý (mentor quá hạn duyệt).',
        })
      }
      message.success(`Đã duyệt nhật ký tuần ${record.tuan} của ${record.hoTenSinhVien ?? 'sinh viên'}.`)
      nhatKys.reload()
      setDuocChon((prev) => prev.filter((k) => k !== record.maNhatKy))
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const duyetHangLoat = async () => {
    if (duocChon.length === 0) return
    const cacBanGhi = nhatKys.items.filter((b) => duocChon.includes(b.maNhatKy))
    setDangDuyetHangLoat(true)
    let thanhCong = 0
    const loi: string[] = []
    for (const banGhi of cacBanGhi) {
      try {
        if (laMentor) {
          await http.patch(`/nhat-ky-tuan/${banGhi.maNhatKy}/duyet`, { duyet: true, danhGia: null, nhanXet: null })
        } else {
          await http.patch(`/nhat-ky-tuan/${banGhi.maNhatKy}/duyet-thay`, {
            danhGia: 8,
            lyDo: 'Duyệt hàng loạt từ hàng đợi Việc cần xử lý (mentor quá hạn duyệt).',
          })
        }
        thanhCong++
      } catch (err) {
        loi.push(`${banGhi.hoTenSinhVien ?? banGhi.maNhatKy}: ${toApiError(err).message}`)
      }
    }
    setDangDuyetHangLoat(false)
    if (thanhCong > 0) message.success(`Đã duyệt ${thanhCong}/${cacBanGhi.length} nhật ký đã chọn.`)
    if (loi.length > 0) message.warning(`Có ${loi.length} nhật ký duyệt thất bại (xem trang Nhật ký tuần để xử lý lẻ).`)
    setDuocChon([])
    nhatKys.reload()
  }

  const coQuyenDuyetNhanh = (record: NhatKyTuan) => laMentor || (laGiangVien && duocDuyetThay(record))

  // Duyệt hàng loạt chỉ dành cho Mentor duyệt thường: GV duyệt thay phải đọc từng nhật ký và ghi lý do.
  const duocDuyetHangLoat = (_record: NhatKyTuan) => laMentor

  const cotNhatKy: TableColumnsType<NhatKyTuan> = [
    {
      title: 'Sinh viên',
      key: 'sv',
      render: (_, r) => (
        <div>
          <div style={{ fontWeight: 600 }}>{r.hoTenSinhVien ?? r.maSinhVien ?? '—'}</div>
          <div className="ojt-muted">{r.maSoSinhVien ?? ''}</div>
        </div>
      ),
    },
    {
      title: 'Tuần',
      dataIndex: 'tuan',
      width: 90,
      render: (v: number) => <Tag color="blue">Tuần {v}</Tag>,
    },
    {
      title: 'Ngày nộp',
      dataIndex: 'ngayNop',
      width: 170,
      render: (v: string | null, r) => (
        <span>
          {formatDateTime(v ?? r.ngayTao)}
          {duocDuyetThay(r) ? <Tag color="orange" style={{ marginLeft: 6 }}>Mentor quá hạn</Tag> : null}
        </span>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThaiDuyet',
      width: 130,
      render: (v: string) => <StatusTag map={TRANG_THAI_DUYET_NHAT_KY} value={v} />,
    },
    {
      title: '',
      key: 'actions',
      width: 210,
      render: (_, r) => (
        <Space wrap>
          <Button size="small" icon={<EyeOutlined />} onClick={() => navigate('/nhat-ky')}>
            Xem
          </Button>
          {coQuyenDuyetNhanh(r) ? (
            <Button size="small" type="primary" icon={<CheckOutlined />} onClick={() => void duyetMot(r)}>
              {laMentor ? 'Duyệt nhanh' : 'Duyệt thay'}
            </Button>
          ) : null}
        </Space>
      ),
    },
  ]

  const cotBaiNop: TableColumnsType<BaiNop> = [
    {
      title: 'Bài nộp',
      dataIndex: 'tenGocFile',
      render: (_, r) => (
        <div>
          <div style={{ fontWeight: 600 }}>{r.tenGocFile ?? '—'}</div>
          <div className="ojt-muted">{r.tenLich ?? r.maLich}</div>
        </div>
      ),
    },
    {
      title: 'Sinh viên',
      key: 'sv',
      width: 170,
      render: (_, r) => (
        <div>
          <div>{r.hoTenSinhVien ?? '—'}</div>
          <div className="ojt-muted">{r.maSoSinhVien ?? ''}</div>
        </div>
      ),
    },
    { title: 'Ngày nộp', dataIndex: 'ngayNop', width: 160, render: (v: string) => formatDateTime(v) },
    {
      title: '',
      key: 'actions',
      width: 170,
      render: (_, r) => (
        <Space wrap>
          {r.coFile ? (
            <Button
              size="small"
              icon={<DownloadOutlined />}
              onClick={() =>
                void taiFileApi(`/bai-nop/${r.maBaiNop}/file`, undefined, r.tenGocFile ?? 'bai-nop').catch((err) =>
                  message.error(toApiError(err).message),
                )
              }
            >
              Tải file
            </Button>
          ) : null}
          <Button size="small" type="primary" onClick={() => navigate('/bai-nop')}>
            Chấm điểm
          </Button>
        </Space>
      ),
    },
  ]

  const cotDon: TableColumnsType<DonSv> = [
    {
      title: 'Loại đơn',
      dataIndex: 'loaiDon',
      width: 200,
      render: (v: string) => <StatusTag map={LOAI_DON_SV} value={v} />,
    },
    {
      title: 'Sinh viên',
      key: 'sv',
      render: (_, r) => (
        <div>
          <div style={{ fontWeight: 600 }}>{r.hoTenSinhVien ?? r.maSinhVien ?? '—'}</div>
          <div className="ojt-muted">{r.maSoSinhVien ?? ''}</div>
        </div>
      ),
    },
    { title: 'Ngày gửi', dataIndex: 'ngayTao', width: 160, render: (v: string) => formatDateTime(v) },
    {
      title: '',
      key: 'actions',
      width: 110,
      render: () => (
        <Button size="small" type="primary" onClick={() => navigate('/don-sv')}>
          Xử lý
        </Button>
      ),
    },
  ]

  const cotHoSo: TableColumnsType<HoSoUngTuyen> = [
    {
      title: 'Sinh viên',
      key: 'sv',
      render: (_, r) => (
        <div>
          <div style={{ fontWeight: 600 }}>{r.hoTenSinhVien ?? r.maSinhVien}</div>
          <div className="ojt-muted">{r.maSoSinhVien ?? ''}</div>
        </div>
      ),
    },
    {
      title: 'Vị trí',
      key: 'viTri',
      width: 220,
      render: (_, r) => r.tenViTri ?? '—',
    },
    { title: 'Ngày nộp', dataIndex: 'ngayNop', width: 160, render: (v: string) => formatDateTime(v) },
    {
      title: '',
      key: 'actions',
      width: 110,
      render: () => (
        <Button size="small" type="primary" onClick={() => navigate('/ung-tuyen')}>
          Xử lý
        </Button>
      ),
    },
  ]

  const tongChoXuLy =
    nhatKys.total + baiNops.total + dons.total + hoSos.total

  return (
    <div>
      <PageHeader
        title="Việc cần xử lý"
        description="Hàng đợi việc chờ của bạn: nhật ký chờ duyệt (duyệt nhanh/hàng loạt), bài nộp chưa chấm, đơn của sinh viên và hồ sơ ứng tuyển mới. Các mục không thuộc quyền của bạn sẽ không hiển thị."
        actions={
          <Button icon={<ReloadOutlined />} onClick={lamMoiTatCa}>
            Làm mới
          </Button>
        }
      />

      <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
        {laMentor || laGiangVien ? (
          <Col xs={12} md={6}>
            <Card>
              <Statistic title="Nhật ký chờ duyệt" value={nhatKys.total} />
            </Card>
          </Col>
        ) : null}
        {laMentor || laGiangVien ? (
          <Col xs={12} md={6}>
            <Card>
              <Statistic title="Bài nộp chưa chấm" value={baiNops.total} />
            </Card>
          </Col>
        ) : null}
        {laGiangVien || laGiaoVu || laCanBo ? (
          <Col xs={12} md={6}>
            <Card>
              <Statistic title="Đơn SV chờ duyệt" value={dons.total} />
            </Card>
          </Col>
        ) : null}
        {laHr ? (
          <Col xs={12} md={6}>
            <Card>
              <Statistic title="Hồ sơ ứng tuyển mới" value={hoSos.total} />
            </Card>
          </Col>
        ) : null}
      </Row>

      {tongChoXuLy === 0 ? (
        <Alert type="success" showIcon style={{ marginBottom: 16 }} message="Không có việc nào đang chờ xử lý thuộc quyền của bạn." />
      ) : null}

      {laMentor || laGiangVien ? (
        <Card
          title={`Nhật ký tuần chờ duyệt (${nhatKys.total})`}
          style={{ marginBottom: 16 }}
          extra={
            laMentor ? (
              <Button
                type="primary"
                icon={<CheckOutlined />}
                disabled={duocChon.length === 0}
                loading={dangDuyetHangLoat}
                onClick={() => void duyetHangLoat()}
              >
                Duyệt đã chọn ({duocChon.length})
              </Button>
            ) : (
              <span className="ojt-muted">Duyệt thay phải xử lý từng nhật ký kèm lý do.</span>
            )
          }
        >
          {nhatKys.error ? <Alert type="error" showIcon message={nhatKys.error} /> : null}
          <Table<NhatKyTuan>
            rowKey="maNhatKy"
            columns={cotNhatKy}
            dataSource={nhatKys.items}
            loading={nhatKys.loading}
            pagination={{
              current: nhatKys.page,
              pageSize: nhatKys.pageSize,
              total: nhatKys.total,
              showSizeChanger: true,
              onChange: (page, pageSize) => { nhatKys.setPage(page); nhatKys.setPageSize(pageSize) },
            }}
            scroll={{ x: 'max-content' }}
            rowSelection={{
              selectedRowKeys: duocChon,
              onChange: setDuocChon,
              getCheckboxProps: (r) => ({ disabled: !duocDuyetHangLoat(r) }),
            }}
            locale={{ emptyText: 'Không có nhật ký nào đang chờ duyệt' }}
          />
        </Card>
      ) : null}

      {laMentor || laGiangVien ? (
        <Card title={`Bài nộp chưa chấm điểm (${baiNops.total})`} style={{ marginBottom: 16 }}>
          {baiNops.error ? <Alert type="error" showIcon message={baiNops.error} /> : null}
          <Table<BaiNop>
            rowKey="maBaiNop"
            columns={cotBaiNop}
            dataSource={baiNops.items}
            loading={baiNops.loading}
            pagination={{
              current: baiNops.page,
              pageSize: baiNops.pageSize,
              total: baiNops.total,
              showSizeChanger: true,
              onChange: (page, pageSize) => { baiNops.setPage(page); baiNops.setPageSize(pageSize) },
            }}
            scroll={{ x: 'max-content' }}
            locale={{ emptyText: 'Không có bài nộp nào chưa chấm' }}
          />
        </Card>
      ) : null}

      {laGiangVien || laGiaoVu || laCanBo ? (
        <Card title={`Đơn của sinh viên chờ duyệt (${dons.total})`} style={{ marginBottom: 16 }}>
          {dons.error ? <Alert type="error" showIcon message={dons.error} /> : null}
          <Table<DonSv>
            rowKey="maDon"
            columns={cotDon}
            dataSource={dons.items}
            loading={dons.loading}
            pagination={{
              current: dons.page,
              pageSize: dons.pageSize,
              total: dons.total,
              showSizeChanger: true,
              onChange: (page, pageSize) => { dons.setPage(page); dons.setPageSize(pageSize) },
            }}
            scroll={{ x: 'max-content' }}
            locale={{ emptyText: 'Không có đơn nào đang chờ duyệt' }}
          />
        </Card>
      ) : null}

      {laHr ? (
        <Card title={`Hồ sơ ứng tuyển mới (${hoSos.total})`}>
          {hoSos.error ? <Alert type="error" showIcon message={hoSos.error} /> : null}
          <Table<HoSoUngTuyen>
            rowKey="maHoSo"
            columns={cotHoSo}
            dataSource={hoSos.items}
            loading={hoSos.loading}
            pagination={{
              current: hoSos.page,
              pageSize: hoSos.pageSize,
              total: hoSos.total,
              showSizeChanger: true,
              onChange: (page, pageSize) => { hoSos.setPage(page); hoSos.setPageSize(pageSize) },
            }}
            scroll={{ x: 'max-content' }}
            locale={{ emptyText: 'Không có hồ sơ ứng tuyển mới nào' }}
          />
        </Card>
      ) : null}
    </div>
  )
}
