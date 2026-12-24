import { Alert, Button, Card, Col, Row, Select, Space, Statistic, Table, Tag, Typography } from 'antd'
import type { TableColumnsType } from 'antd'
import { useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_PHIEN } from '../constants/labels'
import { formatDate } from '../lib/format'
import { taiHetTheoTrang, useAsync, usePagedList } from '../lib/hooks'
import { http } from '../lib/http'
import { useDoanhNghiepOptions } from '../lib/lookups'
import { R } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { DiemTongKet, DotOjt, PhienOjt } from '../types/models'

const { Text } = Typography

interface DongTheoDn {
  ma: string
  ten: string
  soSv: number
  dangThucTap: number
  nhatKyDaDuyet: number
  baiNop: number
}

/**
 * Tiến độ thực tập: Trưởng bộ môn/Admin xem mỗi doanh nghiệp đang nhận những sinh viên nào,
 * tiến độ (nhật ký/bài nộp/điểm) tới đâu; giảng viên xem sinh viên mình hướng dẫn đang ở công ty nào.
 * Backend tự giới hạn phạm vi theo vai trò (GV chỉ thấy phiên mình phụ trách).
 */
export function TienDoPage() {
  const { hasRole } = useAuth()
  const [searchParams] = useSearchParams()
  const laGiangVien = hasRole(R.GiangVien) && !hasRole(R.Admin, R.TrungBoMon)

  const [maDot, setMaDot] = useState<string | undefined>(() => searchParams.get('maDot') ?? undefined)
  const [maDn, setMaDn] = useState<string | undefined>(() => searchParams.get('maDoanhNghiep') ?? undefined)

  const dots = useAsync(() => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }), [])
  const dnOptions = useDoanhNghiepOptions()

  const list = usePagedList<PhienOjt>(
    (page, pageSize) =>
      http.get<PagedResult<PhienOjt>>('/phien-ojt', {
        page,
        pageSize,
        maDot: maDot || undefined,
        maDoanhNghiep: maDn || undefined,
      }),
    [maDot, maDn],
  )

  // Toàn bộ phiên khớp bộ lọc (tối đa 2000) để tổng hợp theo doanh nghiệp.
  const tatCa = useAsync(
    () =>
      taiHetTheoTrang<PhienOjt>((page, pageSize) =>
        http.get<PagedResult<PhienOjt>>('/phien-ojt', {
          page,
          pageSize,
          maDot: maDot || undefined,
          maDoanhNghiep: maDn || undefined,
        }),
      ),
    [maDot, maDn],
  )

  // Điểm DN/GV theo sinh viên trong đợt đã chọn (nếu có bản ghi điểm tổng kết).
  const diemMap = useAsync(async () => {
    if (!maDot) return new Map<string, DiemTongKet>()
    try {
      const res = await taiHetTheoTrang<DiemTongKet>((page, pageSize) =>
        http.get<PagedResult<DiemTongKet>>('/diem-tong-ket', { page, pageSize, maDot }),
      )
      return new Map(res.items.map((d) => [d.maSinhVien, d]))
    } catch {
      return new Map<string, DiemTongKet>()
    }
  }, [maDot])

  const tongHop = useMemo(() => {
    const items = tatCa.data?.items ?? []
    return {
      tong: tatCa.data?.totalItems ?? items.length,
      dangThucTap: items.filter((p) => p.trangThai === 'DangThucTap').length,
      soDn: new Set(items.map((p) => p.maDoanhNghiep)).size,
      nhatKyDaDuyet: items.reduce((s, p) => s + (p.soNhatKyDaDuyet ?? 0), 0),
      choDuyet: items.reduce((s, p) => s + (p.soNhatKyChoDuyet ?? 0), 0),
      daCatBot: tatCa.data?.daCatBot ?? false,
    }
  }, [tatCa.data])

  const theoDn = useMemo<DongTheoDn[]>(() => {
    const map = new Map<string, DongTheoDn>()
    for (const p of tatCa.data?.items ?? []) {
      const cur =
        map.get(p.maDoanhNghiep) ??
        { ma: p.maDoanhNghiep, ten: p.tenDoanhNghiep ?? '—', soSv: 0, dangThucTap: 0, nhatKyDaDuyet: 0, baiNop: 0 }
      cur.soSv += 1
      if (p.trangThai === 'DangThucTap') cur.dangThucTap += 1
      cur.nhatKyDaDuyet += p.soNhatKyDaDuyet ?? 0
      cur.baiNop += p.soBaiNop ?? 0
      map.set(p.maDoanhNghiep, cur)
    }
    return [...map.values()].sort((a, b) => b.soSv - a.soSv)
  }, [tatCa.data])

  const fmtDiem = (v: number | null | undefined) => (v === null || v === undefined ? '—' : v.toLocaleString('vi-VN'))

  const columns: TableColumnsType<PhienOjt> = [
    {
      title: 'Sinh viên',
      key: 'sinhVien',
      width: 200,
      render: (_, r) => (
        <div>
          <div style={{ fontWeight: 600 }}>{r.hoTenSinhVien ?? '—'}</div>
          <div className="ojt-muted">
            {r.maSoSinhVien ?? '—'}
            {r.lop ? ` · ${r.lop}` : ''}
          </div>
        </div>
      ),
    },
    {
      title: 'Doanh nghiệp',
      key: 'doanhNghiep',
      width: 210,
      render: (_, r) => (
        <div>
          <div>{r.tenDoanhNghiep ?? '—'}</div>
          <div className="ojt-muted">{r.viTriThucTap ?? '—'}</div>
        </div>
      ),
    },
    {
      title: 'Mentor / GVHD',
      key: 'huongDan',
      width: 190,
      render: (_, r) => (
        <div>
          <div>{r.tenNhanVien ?? 'Chưa phân công mentor'}</div>
          <div className="ojt-muted">GVHD: {r.tenGiangVien ?? '—'}</div>
        </div>
      ),
    },
    {
      title: 'Bắt đầu',
      dataIndex: 'ngayBatDau',
      width: 105,
      render: (v: string | null) => formatDate(v),
    },
    {
      title: 'Trạng thái',
      key: 'trangThai',
      width: 130,
      render: (_, r) => (
        <Space size={4} wrap>
          <StatusTag map={TRANG_THAI_PHIEN} value={r.trangThai} />
          {!r.laPhienChinh ? <Tag>Phụ</Tag> : null}
        </Space>
      ),
    },
    {
      title: 'Nhật ký tuần',
      key: 'nhatKy',
      width: 140,
      render: (_, r) => (
        <Space size={4} wrap>
          <Text>
            {r.soNhatKyDaDuyet ?? 0}/{r.soNhatKy} đã duyệt
          </Text>
          {(r.soNhatKyChoDuyet ?? 0) > 0 ? <Tag color="orange">chờ {r.soNhatKyChoDuyet}</Tag> : null}
        </Space>
      ),
    },
    { title: 'Bài nộp', dataIndex: 'soBaiNop', width: 85 },
    {
      title: 'Điểm DN',
      key: 'diemDn',
      width: 95,
      render: (_, r) => fmtDiem(diemMap.data?.get(r.maSinhVien)?.diemThucTap),
    },
    {
      title: 'Điểm GV',
      key: 'diemGv',
      width: 95,
      render: (_, r) => fmtDiem(diemMap.data?.get(r.maSinhVien)?.diemSanPham),
    },
  ]

  const cotTheoDn: TableColumnsType<DongTheoDn> = [
    {
      title: 'Doanh nghiệp',
      dataIndex: 'ten',
      key: 'ten',
      render: (v: string) => <Text strong>{v}</Text>,
    },
    { title: 'Số phiên', dataIndex: 'soSv', key: 'soSv', width: 100 },
    { title: 'Đang thực tập', dataIndex: 'dangThucTap', key: 'dangThucTap', width: 130 },
    { title: 'Nhật ký đã duyệt', dataIndex: 'nhatKyDaDuyet', key: 'nhatKyDaDuyet', width: 150 },
    { title: 'Bài nộp đã có', dataIndex: 'baiNop', key: 'baiNop', width: 130 },
  ]

  return (
    <div>
      <PageHeader
        title="Tiến độ thực tập"
        description={
          laGiangVien
            ? 'Sinh viên bạn hướng dẫn đang thực tập ở doanh nghiệp nào, tiến độ nhật ký/bài nộp/điểm tới đâu.'
            : 'Mỗi doanh nghiệp đang nhận những sinh viên nào, tiến độ thực tập (nhật ký, bài nộp, điểm) tới đâu.'
        }
        actions={
          <Button
            onClick={() => {
              list.reload()
              tatCa.reload()
              diemMap.reload()
            }}
          >
            Làm mới
          </Button>
        }
      />

      <Card style={{ marginBottom: 16 }}>
        <Space wrap>
          <Select
            allowClear
            showSearch
            optionFilterProp="label"
            placeholder="Chọn đợt thực tập"
            style={{ minWidth: 280 }}
            value={maDot}
            onChange={(v) => setMaDot(v)}
            loading={dots.loading}
            options={(dots.data?.items ?? []).map((d) => ({ value: d.maDot, label: d.tenDot }))}
          />
          <Select
            allowClear
            showSearch
            optionFilterProp="label"
            placeholder="Chọn doanh nghiệp"
            style={{ minWidth: 280 }}
            value={maDn}
            onChange={(v) => setMaDn(v)}
            loading={dnOptions.loading}
            options={(dnOptions.data ?? []).map((d) => ({ value: d.maDoanhNghiep, label: d.tenDoanhNghiep }))}
          />
        </Space>
      </Card>

      <Row gutter={[16, 16]} style={{ marginBottom: 16 }}>
        <Col xs={12} lg={6}>
          <Card>
            <Statistic title="Phiên thực tập" value={tongHop.tong} loading={tatCa.loading} />
          </Card>
        </Col>
        <Col xs={12} lg={6}>
          <Card>
            <Statistic title="Đang thực tập" value={tongHop.dangThucTap} loading={tatCa.loading} />
          </Card>
        </Col>
        <Col xs={12} lg={6}>
          <Card>
            <Statistic title="Doanh nghiệp liên quan" value={tongHop.soDn} loading={tatCa.loading} />
          </Card>
        </Col>
        <Col xs={12} lg={6}>
          <Card>
            <Statistic
              title="Nhật ký đã duyệt"
              value={tongHop.nhatKyDaDuyet}
              suffix={tongHop.choDuyet > 0 ? <Tag color="orange">{tongHop.choDuyet} chờ duyệt</Tag> : undefined}
              loading={tatCa.loading}
            />
          </Card>
        </Col>
      </Row>

      {tongHop.daCatBot ? (
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 16 }}
          message="Số phiên khớp bộ lọc lớn — tổng hợp theo doanh nghiệp bên dưới tính trên tối đa 2000 phiên đầu."
        />
      ) : null}

      {theoDn.length > 0 ? (
        <Card title="Tiến độ theo doanh nghiệp" style={{ marginBottom: 16 }} bodyStyle={{ paddingTop: 8 }}>
          <Table<DongTheoDn>
            size="small"
            rowKey="ma"
            columns={cotTheoDn}
            dataSource={theoDn}
            pagination={false}
            scroll={{ x: 700 }}
            onRow={(r) => ({ onClick: () => setMaDn(r.ma) })}
          />
          <Text type="secondary" style={{ fontSize: 12 }}>
            Bấm vào một doanh nghiệp để lọc danh sách sinh viên bên dưới.
          </Text>
        </Card>
      ) : null}

      <Card>
        <DataTable
          list={list}
          columns={columns}
          rowKey="maPhien"
          scrollX={1180}
          emptyText={laGiangVien ? 'Bạn chưa được phân công hướng dẫn sinh viên nào trong bộ lọc này.' : 'Chưa có phiên thực tập nào khớp bộ lọc.'}
          renderMobileCard={(r) => (
            <div>
              <div style={{ fontWeight: 600 }}>{r.hoTenSinhVien ?? '—'}</div>
              <div className="ojt-muted">
                {r.maSoSinhVien ?? '—'} · {r.tenDoanhNghiep ?? '—'}
              </div>
              <div style={{ marginTop: 4 }}>
                <Text type="secondary">GVHD: </Text>
                {r.tenGiangVien ?? '—'} · <Text type="secondary">Nhật ký: </Text>
                {r.soNhatKyDaDuyet ?? 0}/{r.soNhatKy} đã duyệt
              </div>
              <div style={{ marginTop: 6 }}>
                <StatusTag map={TRANG_THAI_PHIEN} value={r.trangThai} />
                {!r.laPhienChinh ? <Tag>Phụ</Tag> : null}
              </div>
            </div>
          )}
        />
      </Card>
    </div>
  )
}
