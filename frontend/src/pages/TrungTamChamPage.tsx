import { ReloadOutlined } from '@ant-design/icons'
import {
  Alert,
  Button,
  Card,
  Col,
  Descriptions,
  Progress,
  Row,
  Select,
  Space,
  Tag,
} from 'antd'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_DANH_GIA } from '../constants/labels'
import { formatDateTime } from '../lib/format'
import { taiHetTheoTrang, useAsync } from '../lib/hooks'
import { http } from '../lib/http'
import type { PagedResult } from '../types/api'
import type { BoRubric, DiemTongKet, DotOjt, HoiDong, PhieuDanhGia, PhienOjt } from '../types/models'

/**
 * Trung tâm chấm điểm theo phiên: chọn một phiên thực tập để xem đủ các đầu điểm
 * (doanh nghiệp, giảng viên, hội đồng, điểm tổng) và đi tới trang chấm tương ứng.
 */
export function TrungTamChamPage() {
  const navigate = useNavigate()
  const { hasRole } = useAuth()
  const laDoanhNghiep = hasRole('NhanVienDN') && !hasRole('GiangVien', 'GiaoVu', 'TrungBoMon', 'TrungKhoa', 'LanhDaoKhoa')
  const [maDot, setMaDot] = useState<string | undefined>(undefined)
  const [maPhien, setMaPhien] = useState<string | undefined>(undefined)

  const dots = useAsync(
    () => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items),
    [],
  )
  const phiens = useAsync(async () => {
    if (!maDot) return [] as PhienOjt[]
    const trang = await http.get<PagedResult<PhienOjt>>('/phien-ojt', { page: 1, pageSize: 200, maDot })
    return trang.items
  }, [maDot])

  const phien = (phiens.data ?? []).find((p) => p.maPhien === maPhien) ?? null

  const chiTiet = useAsync(async () => {
    if (!maDot || !phien) return null
    const [dnTrang, gvTrang, tongTrang, hoiDongs, rubricTrang] = await Promise.all([
      taiHetTheoTrang((page, pageSize) => http.get<PagedResult<PhieuDanhGia>>('/danh-gia-thuc-tap', { page, pageSize, maDot }))
        .then((r) => ({ items: r.items, totalItems: r.totalItems } as PagedResult<PhieuDanhGia>))
        .catch(() => null),
      taiHetTheoTrang((page, pageSize) => http.get<PagedResult<PhieuDanhGia>>('/danh-gia-san-pham', { page, pageSize, maDot }))
        .then((r) => ({ items: r.items, totalItems: r.totalItems } as PagedResult<PhieuDanhGia>))
        .catch(() => null),
      taiHetTheoTrang((page, pageSize) => http.get<PagedResult<DiemTongKet>>('/diem-tong-ket', { page, pageSize, maDot }))
        .then((r) => ({ items: r.items, totalItems: r.totalItems } as PagedResult<DiemTongKet>))
        .catch(() => null),
      laDoanhNghiep ? Promise.resolve([] as HoiDong[]) : http.get<HoiDong[]>('/hoi-dong', { maDot }).catch(() => [] as HoiDong[]),
      http
        .get<PagedResult<BoRubric>>('/rubrics', { page: 1, pageSize: 100, maDot })
        .catch(() => null),
    ])
    const cacRubric = rubricTrang?.items ?? []
    const rubricDn = cacRubric.find((r) => r.loai === 'DN' && r.trangThai === 'DangHoatDong') ?? cacRubric.find((r) => r.loai === 'DN') ?? null
    const rubricGv = cacRubric.find((r) => r.loai === 'GV' && r.trangThai === 'DangHoatDong') ?? cacRubric.find((r) => r.loai === 'GV') ?? null
    const phieuDn = (dnTrang?.items ?? []).find((p) => p.maPhien === phien.maPhien) ?? null
    const phieuGv = (gvTrang?.items ?? []).find((p) => p.maPhien === phien.maPhien) ?? null
    const diemTong = (tongTrang?.items ?? []).find((d) => d.maPhien === phien.maPhien) ?? null
    const hoiDong = (hoiDongs ?? []).find((h) =>
      h.danhSachSinhVien.some((sv) => sv.maSinhVien === phien.maSinhVien),
    ) ?? null
    const svTrongHoiDong = hoiDong?.danhSachSinhVien.find((sv) => sv.maSinhVien === phien.maSinhVien) ?? null
    return { phieuDn, phieuGv, diemTong, hoiDong, svTrongHoiDong, rubricDn, rubricGv, tongVuotMoc: [dnTrang, gvTrang, tongTrang].some((t) => (t?.totalItems ?? 0) > 2000) }
  }, [maDot, maPhien])

  const soDauDiemDaCo = [
    chiTiet.data?.phieuDn,
    chiTiet.data?.phieuGv,
    chiTiet.data?.svTrongHoiDong?.diemTrungBinh100 != null ? chiTiet.data.svTrongHoiDong : null,
    chiTiet.data?.diemTong?.diemCuoiCung != null ? chiTiet.data.diemTong : null,
  ].filter(Boolean).length

  const theDauDiem = (
    tieuDe: string,
    coDuLieu: boolean,
    noiDung: React.ReactNode,
    duongDan: string,
    nhanNut: string,
  ) => (
    <Card
      title={tieuDe}
      extra={
        <Tag color={coDuLieu ? 'green' : 'gold'}>{coDuLieu ? 'Đã có điểm' : 'Chưa có'}</Tag>
      }
    >
      <div style={{ marginBottom: 12 }}>{noiDung}</div>
      <Button type="primary" size="small" onClick={() => navigate(duongDan)}>
        {nhanNut}
      </Button>
    </Card>
  )

  return (
    <div>
      <PageHeader
        title="Trung tâm chấm điểm"
        description="Chọn đợt và phiên thực tập để xem đủ các đầu điểm của sinh viên: doanh nghiệp chấm quá trình, giảng viên chấm sản phẩm, hội đồng chấm điểm và điểm tổng kết."
        actions={
          <Button icon={<ReloadOutlined />} onClick={() => chiTiet.reload()}>
            Làm mới
          </Button>
        }
      />

      <Card style={{ marginBottom: 16 }}>
        <Row gutter={[12, 12]}>
          <Col xs={24} sm={12} md={8}>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn đợt thực tập"
              style={{ width: '100%' }}
              value={maDot}
              onChange={(v) => {
                setMaDot(v)
                setMaPhien(undefined)
              }}
              loading={dots.loading}
              options={(dots.data ?? []).map((d) => ({ value: d.maDot, label: d.tenDot }))}
            />
          </Col>
          <Col xs={24} sm={12} md={10}>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder={maDot ? 'Chọn phiên thực tập (sinh viên)' : 'Chọn đợt trước'}
              style={{ width: '100%' }}
              value={maPhien}
              onChange={setMaPhien}
              disabled={!maDot}
              loading={phiens.loading}
              options={(phiens.data ?? []).map((p) => ({
                value: p.maPhien,
                label: `${p.hoTenSinhVien ?? p.maSinhVien} — ${p.maSoSinhVien ?? ''} · ${p.tenDoanhNghiep ?? ''}`,
              }))}
            />
          </Col>
        </Row>
        {phien ? (
          <div style={{ marginTop: 12 }}>
            <Space wrap size={8}>
              <b>{phien.hoTenSinhVien ?? phien.maSinhVien}</b>
              <span className="ojt-muted">
                {phien.maSoSinhVien ?? ''} · {phien.tenDoanhNghiep ?? ''} · GVHD: {phien.tenGiangVien ?? 'Chưa gán'} ·
                Mentor: {phien.tenNhanVien ?? 'Chưa gán'}
              </span>
            </Space>
            <div style={{ marginTop: 8, maxWidth: 420 }}>
              <Progress
                percent={Math.round((soDauDiemDaCo / 4) * 100)}
                status={soDauDiemDaCo === 4 ? 'success' : 'active'}
                format={() => `${soDauDiemDaCo}/4 đầu điểm đã có`}
              />
            </div>
            {chiTiet.data?.tongVuotMoc ? (
              <Alert
                type="warning"
                showIcon
                style={{ marginTop: 8 }}
                message="Đợt có hơn 2.000 bản ghi ở một đầu điểm — tìm phiên theo danh sách tải về có thể thiếu phiếu; mở trang chấm tương ứng để xem đầy đủ."
              />
            ) : null}
            {chiTiet.data ? (
              <div style={{ marginTop: 8 }}>
                <Space wrap size={8}>
                  <span className="ojt-muted">Rubric của đợt:</span>
                  {chiTiet.data.rubricDn ? (
                    <Tag color="blue">
                      DN: {chiTiet.data.rubricDn.tenBo} ({chiTiet.data.rubricDn.soTieuChi} tiêu chí, tổng{' '}
                      {chiTiet.data.rubricDn.tongTrongSo}%)
                    </Tag>
                  ) : (
                    <Tag>DN: chưa có rubric</Tag>
                  )}
                  {chiTiet.data.rubricGv ? (
                    <Tag color="geekblue">
                      GV: {chiTiet.data.rubricGv.tenBo} ({chiTiet.data.rubricGv.soTieuChi} tiêu chí, tổng{' '}
                      {chiTiet.data.rubricGv.tongTrongSo}%)
                    </Tag>
                  ) : (
                    <Tag>GV: chưa có rubric</Tag>
                  )}
                  <Button type="link" size="small" style={{ paddingLeft: 0 }} onClick={() => navigate('/rubric')}>
                    Quản lý rubric
                  </Button>
                </Space>
              </div>
            ) : null}
          </div>
        ) : null}
      </Card>

      {chiTiet.error ? (
        <Alert type="error" showIcon message="Không tải được các đầu điểm của phiên" description={chiTiet.error} />
      ) : !phien ? (
        <Alert type="info" showIcon message="Chọn đợt và phiên thực tập để xem các đầu điểm của sinh viên." />
      ) : chiTiet.loading || !chiTiet.data ? (
        <Alert type="info" showIcon message="Đang tải các đầu điểm của phiên…" />
      ) : (
        <Row gutter={[12, 12]}>
          <Col xs={24} lg={12}>
            {theDauDiem(
              'Doanh nghiệp chấm quá trình',
              Boolean(chiTiet.data.phieuDn),
              chiTiet.data.phieuDn ? (
                <Descriptions size="small" column={1}>
                  <Descriptions.Item label="Điểm tổng (thang 100)">{chiTiet.data.phieuDn.diemTong}</Descriptions.Item>
                  <Descriptions.Item label="Trạng thái">
                    <StatusTag map={TRANG_THAI_DANH_GIA} value={chiTiet.data.phieuDn.trangThai} />
                  </Descriptions.Item>
                  <Descriptions.Item label="Người chấm">
                    {chiTiet.data.phieuDn.tenNhanVienCham ?? '—'}
                  </Descriptions.Item>
                  <Descriptions.Item label="Ngày chấm">
                    {chiTiet.data.phieuDn.ngayCham ? formatDateTime(chiTiet.data.phieuDn.ngayCham) : '—'}
                  </Descriptions.Item>
                </Descriptions>
              ) : (
                <span className="ojt-muted">Doanh nghiệp chưa chấm điểm quá trình cho phiên này.</span>
              ),
              '/cham-diem-doanh-nghiep',
              'Đi tới chấm điểm quá trình',
            )}
          </Col>
          <Col xs={24} lg={12}>
            {theDauDiem(
              'Giảng viên chấm sản phẩm',
              Boolean(chiTiet.data.phieuGv),
              chiTiet.data.phieuGv ? (
                <Descriptions size="small" column={1}>
                  <Descriptions.Item label="Điểm tổng (thang 100)">{chiTiet.data.phieuGv.diemTong}</Descriptions.Item>
                  <Descriptions.Item label="Trạng thái">
                    <StatusTag map={TRANG_THAI_DANH_GIA} value={chiTiet.data.phieuGv.trangThai} />
                  </Descriptions.Item>
                  <Descriptions.Item label="Giảng viên chấm">
                    {chiTiet.data.phieuGv.tenGiangVienCham ?? '—'}
                  </Descriptions.Item>
                  <Descriptions.Item label="Ngày chấm">
                    {chiTiet.data.phieuGv.ngayCham ? formatDateTime(chiTiet.data.phieuGv.ngayCham) : '—'}
                  </Descriptions.Item>
                </Descriptions>
              ) : (
                <span className="ojt-muted">Giảng viên chưa chấm điểm sản phẩm cho phiên này.</span>
              ),
              '/cham-diem-san-pham',
              'Đi tới chấm điểm sản phẩm',
            )}
          </Col>
          <Col xs={24} lg={12}>
            {theDauDiem(
              'Hội đồng chấm điểm',
              Boolean(chiTiet.data.svTrongHoiDong && chiTiet.data.svTrongHoiDong.diemTrungBinh100 != null),
              chiTiet.data.hoiDong ? (
                <Descriptions size="small" column={1}>
                  <Descriptions.Item label="Hội đồng">{chiTiet.data.hoiDong.tenHoiDong}</Descriptions.Item>
                  <Descriptions.Item label="Số thành viên">
                    {chiTiet.data.hoiDong.tongThanhVien} giảng viên
                  </Descriptions.Item>
                  <Descriptions.Item label="Điểm trung bình hội đồng (thang 100)">
                    {chiTiet.data.svTrongHoiDong?.diemTrungBinh100 ?? 'Chưa đủ thành viên nhập điểm'}
                  </Descriptions.Item>
                </Descriptions>
              ) : laDoanhNghiep ? (
                <span className="ojt-muted">
                  Hội đồng là đầu điểm nội bộ của trường; doanh nghiệp chỉ cần xem điểm quá trình do mentor chấm.
                </span>
              ) : (
                <span className="ojt-muted">Sinh viên chưa được phân vào hội đồng chấm điểm của đợt.</span>
              ),
              '/hoi-dong',
              'Đi tới trang Hội đồng',
            )}
          </Col>
          <Col xs={24} lg={12}>
            {theDauDiem(
              'Điểm tổng kết',
              Boolean(chiTiet.data.diemTong?.diemCuoiCung != null),
              chiTiet.data.diemTong ? (
                <Descriptions size="small" column={1}>
                  <Descriptions.Item label="Điểm cuối cùng">
                    {chiTiet.data.diemTong.diemCuoiCung ?? 'Chưa chốt'}
                  </Descriptions.Item>
                  <Descriptions.Item label="Xếp loại">{chiTiet.data.diemTong.xepLoai ?? '—'}</Descriptions.Item>
                  <Descriptions.Item label="Trạng thái khóa">
                    {chiTiet.data.diemTong.trangThaiKhoa === 'DaKhoa' ? (
                      <Tag color="green">Đã khóa công bố</Tag>
                    ) : (
                      <Tag color="gold">Chưa khóa</Tag>
                    )}
                  </Descriptions.Item>
                </Descriptions>
              ) : (
                <span className="ojt-muted">Chưa chốt điểm tổng kết — dùng nút chốt ở trang Điểm tổng kết.</span>
              ),
              '/diem-tong-ket',
              'Đi tới Điểm tổng kết',
            )}
          </Col>
        </Row>
      )}
    </div>
  )
}
