import { BankOutlined, MailOutlined, ReloadOutlined, SwapOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Checkbox,
  Col,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Select,
  Space,
  Statistic,
  Steps,
  Table,
  Tabs,
  Tag,
} from 'antd'
import type { TableColumnsType } from 'antd'
import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { NHOM_PHAN_CONG, TRANG_THAI_TUYEN, TRANG_THAI_YEU_CAU_SLOT } from '../constants/labels'
import { taiHetTheoTrang, useAsync } from '../lib/hooks'
import { useDoanhNghiepOptions } from '../lib/lookups'
import { http, toApiError } from '../lib/http'
import { R, R_TRUONG_BO_MON_ADMIN } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type {
  BaiTuyenDung,
  DangKyMon,
  DotOjt,
  PhienOjt,
  GanGvhdItem,
  GvhdConfirmKetQua,
  GvhdPreview,
  PhanCongSinhVien,
  PhanCongSinhVienItem,
  RandomConfirmKetQua,
  RandomPreview,
  TinRandom,
  YeuCauThemSlot,
} from '../types/models'

interface DuLieuDot {
  nhom: PhanCongSinhVien | null
  tinRandom: { duDieuKien: TinRandom[]; daHetSlotKhongPV: TinRandom[] } | null
  baiCuaDot: BaiTuyenDung[]
  yeuCau: YeuCauThemSlot[]
  /** Số phiên chưa có GVHD (null = chưa tải được). */
  soPhienChuaCoGvhd: number | null
}

/** Phân công đợt (Đợt 2B): nhóm SV, random chốt danh sách, random GVHD, xin thêm chỉ tiêu. */
export function PhanCongPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const navigate = useNavigate()
  const canGhi = hasRole(...R_TRUONG_BO_MON_ADMIN)
  const canGuiMail = hasRole(R.GiaoVu, R.TrungBoMon, R.Admin)


  const [maDot, setMaDot] = useState<string | undefined>(undefined)
  const [tuKhoa, setTuKhoa] = useState('')
  const [saving, setSaving] = useState(false)

  const dots = useAsync(
    () => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items),
    [],
  )

  const duLieu = useAsync<DuLieuDot | null>(async () => {
    if (!maDot) return null
    const [nhom, tinRandom, baiTrang, yeuCau, phienTrang] = await Promise.all([
      http.get<PhanCongSinhVien>(`/dot/${maDot}/phan-cong/sinh-vien`),
      http.get<{ duDieuKien: TinRandom[]; daHetSlotKhongPV: TinRandom[] }>(`/dot/${maDot}/phan-cong/tin-random`),
      http.get<PagedResult<BaiTuyenDung>>('/bai-tuyen-dung', { page: 1, pageSize: 100 }),
      http.get<YeuCauThemSlot[]>(`/dot/${maDot}/yeu-cau-them-slot`),
      http
        .get<PagedResult<{ maGiangVien?: string | null }>>('/phien-ojt', { page: 1, pageSize: 200, maDot })
        .catch(() => null),
    ])
    return {
      nhom,
      tinRandom,
      baiCuaDot: baiTrang.items,
      yeuCau,
      soPhienChuaCoGvhd: phienTrang ? phienTrang.items.filter((p) => !p.maGiangVien).length : null,
    }
  }, [maDot])

  const locTheoTuKhoa = (ds: PhanCongSinhVienItem[]) => {
    const tk = tuKhoa.trim().toLowerCase()
    if (!tk) return ds
    return ds.filter(
      (s) => s.hoTen.toLowerCase().includes(tk) || s.maSoSinhVien.toLowerCase().includes(tk),
    )
  }

  const cotSv: TableColumnsType<PhanCongSinhVienItem> = [
    {
      title: 'Sinh viên',
      key: 'sv',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTen}</div>
          <div className="ojt-muted">{record.maSoSinhVien} · Lớp {record.lop ?? '—'}</div>
        </div>
      ),
    },
    {
      title: 'Email',
      dataIndex: 'email',
      render: (value: string | null) => value ?? '—',
    },
    {
      title: 'Nhóm',
      dataIndex: 'nhom',
      width: 140,
      render: (value: string) => <StatusTag map={NHOM_PHAN_CONG} value={value} />,
    },
  ]

  const reloadSauThaoTac = () => {
    duLieu.reload()
  }

  // ---- Gán tập trung cả lớp vào 1 công ty (KTPPM / Công nghệ mới): SV không tự tìm DN,
  // TBM chọn 1 doanh nghiệp chịu được số lượng lớn rồi hệ thống tạo phiên cho toàn bộ SV đã đăng ký môn đó.
  const [tapTrungDn, setTapTrungDn] = useState<string | undefined>(undefined)
  const [tapTrungHp, setTapTrungHp] = useState<string | undefined>(undefined)
  const [dangGanTapTrung, setDangGanTapTrung] = useState(false)
  const dnTapTrung = useDoanhNghiepOptions(canGhi)

  const dangKyTapTrung = useAsync(async () => {
    if (!maDot) return [] as DangKyMon[]
    const res = await taiHetTheoTrang<DangKyMon>((page, pageSize) =>
      http.get<PagedResult<DangKyMon>>(`/dot-ojt/${maDot}/dang-ky`, { page, pageSize }),
    )
    return res.items.filter((d) => d.trangThai === 'DaDangKy')
  }, [maDot])

  const phienTapTrung = useAsync(async () => {
    if (!maDot) return [] as PhienOjt[]
    const res = await taiHetTheoTrang<PhienOjt>((page, pageSize) =>
      http.get<PagedResult<PhienOjt>>('/phien-ojt', { page, pageSize, maDot }),
    )
    return res.items
  }, [maDot])

  const cacHocPhanTapTrung = useMemo(() => {
    const map = new Map<string, string>()
    for (const d of dangKyTapTrung.data ?? []) map.set(d.maHocPhan, `${d.tenHocPhan} (${d.loaiMon === 'ThucTapTotNghiep' ? 'TTTN' : 'HKDN'})`)
    return [...map.entries()].map(([value, label]) => ({ value, label }))
  }, [dangKyTapTrung.data])

  const svTapTrung = useMemo(() => {
    if (!tapTrungHp) return [] as DangKyMon[]
    const daCoPhien = new Set(
      (phienTapTrung.data ?? []).filter((p) => p.laPhienChinh && p.trangThai === 'DangThucTap').map((p) => p.maSinhVien),
    )
    return (dangKyTapTrung.data ?? []).filter((d) => d.maHocPhan === tapTrungHp && !daCoPhien.has(d.maSinhVien))
  }, [dangKyTapTrung.data, phienTapTrung.data, tapTrungHp])

  const ganTapTrung = async () => {
    if (!maDot || !tapTrungDn || !tapTrungHp || !svTapTrung.length) return
    const dotChon = (dots.data ?? []).find((d) => d.maDot === maDot)
    setDangGanTapTrung(true)
    let thanhCong = 0
    let boQua = 0
    let loiDau = ''
    try {
      for (const dk of svTapTrung) {
        try {
          await http.post('/phien-ojt', {
            maDot,
            maSinhVien: dk.maSinhVien,
            maDoanhNghiep: tapTrungDn,
            viTriThucTap: dk.tenHocPhan,
            ngayBatDau: dotChon?.ngayBatDau ?? null,
            ngayKetThuc: dotChon?.ngayKetThuc ?? null,
          })
          thanhCong++
        } catch (err) {
          const st = (err as { response?: { status?: number } })?.response?.status
          if (st === 409) boQua++
          else if (!loiDau) loiDau = `${dk.hoTen}: ${toApiError(err).message}`
        }
      }
    } finally {
      setDangGanTapTrung(false)
    }
    if (thanhCong > 0) {
      message.success(
        `Đã gán tập trung ${thanhCong} sinh viên vào công ty${boQua > 0 ? `, bỏ qua ${boQua} dòng (đã có phiên/trùng)` : ''}`,
      )
      reloadSauThaoTac()
      phienTapTrung.reload()
      dangKyTapTrung.reload()
    }
    if (loiDau) message.warning(loiDau)
    if (!thanhCong && !loiDau) message.info('Không có sinh viên nào mới để gán.')
  }

  // ---- Random chốt danh sách ----
  const [randomOpen, setRandomOpen] = useState(false)
  const [cacBaiDaChon, setCacBaiDaChon] = useState<string[]>([])
  const [preview, setPreview] = useState<RandomPreview | null>(null)
  const [ketQuaRandom, setKetQuaRandom] = useState<RandomConfirmKetQua | null>(null)

  const moRandom = () => {
    setPreview(null)
    setKetQuaRandom(null)
    setCacBaiDaChon((duLieu.data?.tinRandom?.duDieuKien ?? []).map((b) => b.maBai))
    setRandomOpen(true)
  }

  const xemTruocRandom = async () => {
    if (!maDot) return
    setSaving(true)
    try {
      const kq = await http.post<RandomPreview>(`/dot/${maDot}/phan-cong/random/preview`, {
        maCacBai: cacBaiDaChon.length > 0 ? cacBaiDaChon : undefined,
      })
      setPreview(kq)
      setKetQuaRandom(null)
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const xacNhanRandom = async () => {
    if (!maDot || !preview) return
    setSaving(true)
    try {
      const kq = await http.post<RandomConfirmKetQua>(`/dot/${maDot}/phan-cong/random/confirm`, {
        assignments: preview.assignments.map((a) => ({ maSinhVien: a.maSinhVien, maBai: a.maBai })),
      })
      setKetQuaRandom(kq)
      message.success(`Đã phân công bắt buộc ${kq.daTao} sinh viên`)
      reloadSauThaoTac()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  // ---- Random GVHD ----
  const [gvhdOpen, setGvhdOpen] = useState(false)
  const [gvhdPreview, setGvhdPreview] = useState<GvhdPreview | null>(null)
  const [gvhdKetQua, setGvhdKetQua] = useState<GvhdConfirmKetQua | null>(null)

  const moRandomGvhd = async () => {
    if (!maDot) return
    setGvhdOpen(true)
    setGvhdPreview(null)
    setGvhdKetQua(null)
    setSaving(true)
    try {
      const kq = await http.post<GvhdPreview>(`/dot/${maDot}/phan-cong/random-gvhd/preview`)
      setGvhdPreview(kq)
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const xacNhanGvhd = async () => {
    if (!maDot || !gvhdPreview) return
    setSaving(true)
    try {
      const kq = await http.post<GvhdConfirmKetQua>(`/dot/${maDot}/phan-cong/random-gvhd/confirm`, {
        assignments: gvhdPreview.assignments.map((a: GanGvhdItem) => ({
          maPhien: a.maPhien,
          maGiangVien: a.maGiangVien,
        })),
      })
      setGvhdKetQua(kq)
      message.success(`Đã gán GVHD cho ${kq.daGan} phiên`)
      reloadSauThaoTac()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  // ---- Xin thêm chỉ tiêu ----
  const [xinSlotTarget, setXinSlotTarget] = useState<BaiTuyenDung | null>(null)
  const [formXinSlot] = Form.useForm<{ soLuongCanThem: number; ghiChu?: string }>()

  const guiYeuCau = async (values: { soLuongCanThem: number; ghiChu?: string }) => {
    if (!xinSlotTarget) return
    setSaving(true)
    try {
      await http.post(`/bai-tuyen-dung/${xinSlotTarget.maBai}/yeu-cau-them-slot`, {
        soLuongCanThem: values.soLuongCanThem,
        ghiChu: values.ghiChu?.trim() || null,
      })
      message.success('Đã gửi yêu cầu mở thêm chỉ tiêu tới doanh nghiệp')
      setXinSlotTarget(null)
      formXinSlot.resetFields()
      reloadSauThaoTac()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const cotBai: TableColumnsType<BaiTuyenDung> = [
    {
      title: 'Tin tuyển dụng',
      key: 'bai',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenViTri}</div>
          <div className="ojt-muted">{record.tenDoanhNghiep ?? record.maDoanhNghiep} · {record.tenDot ?? record.maDot}</div>
        </div>
      ),
    },
    {
      title: 'Còn lại / Chỉ tiêu',
      key: 'slot',
      width: 150,
      render: (_, record) => (
        <span>
          {record.soLuongConLai}/{record.soLuong}
          {!record.canPhongVan ? <Tag color="blue" style={{ marginLeft: 6 }}>Không PV</Tag> : null}
        </span>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThaiTuyen',
      width: 140,
      render: (value: string) => <StatusTag map={TRANG_THAI_TUYEN} value={value} />,
    },
    ...(canGhi
      ? [
          {
            title: '',
            key: 'actions',
            width: 170,
            render: (_: unknown, record: BaiTuyenDung) => (
              <Button
                size="small"
                onClick={() => {
                  formXinSlot.resetFields()
                  setXinSlotTarget(record)
                }}
              >
                Xin thêm chỉ tiêu
              </Button>
            ),
          },
        ]
      : []),
  ]

  const cotYeuCau: TableColumnsType<YeuCauThemSlot> = [
    {
      title: 'Tin / Doanh nghiệp',
      key: 'bai',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenViTri ?? record.maBai}</div>
          <div className="ojt-muted">{record.tenDoanhNghiep ?? ''}</div>
        </div>
      ),
    },
    { title: 'Cần thêm', dataIndex: 'soLuongCanThem', width: 110 },
    {
      title: 'Phản hồi DN',
      key: 'phanHoi',
      width: 220,
      render: (_, record) => (
        <span>
          {record.trangThai === 'DaChapNhan'
            ? `Đã mở thêm ${record.soLuongThemThucTe ?? 0}`
            : record.trangThai === 'DaTuChoi'
              ? `Từ chối: ${record.lyDoTuChoi ?? ''}`
              : 'Đang chờ phản hồi'}
        </span>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 150,
      render: (value: string) => <StatusTag map={TRANG_THAI_YEU_CAU_SLOT} value={value} />,
    },
    {
      title: 'Thao tác',
      key: 'thaoTac',
      width: 170,
      render: (_, record) =>
        record.trangThai === 'DaChapNhan' && canGuiMail ? (
          <Button
            size="small"
            icon={<MailOutlined />}
            onClick={() => {
              const tenDot =
                (dots.data ?? []).find((d) => d.maDot === record.maDot)?.tenDot ?? record.maDot
              const params = new URLSearchParams({
                maMau: 'CamOnMoThemSlot',
                bien_TenDoanhNghiep: record.tenDoanhNghiep ?? '',
                bien_TenViTri: record.tenViTri ?? '',
                bien_SoLuong: String(record.soLuongThemThucTe ?? record.soLuongCanThem),
                bien_TenDot: tenDot,
              })
              navigate(`/gui-mail?${params.toString()}`)
            }}
          >
            Gửi thư cảm ơn
          </Button>
        ) : null,
    },
  ]

  const nhom = duLieu.data?.nhom
  const tongSv = (nhom?.daCoViec.length ?? 0) + (nhom?.dangXuLy.length ?? 0) + (nhom?.chuaCoViec.length ?? 0)
  const tongSlotConLai = (duLieu.data?.tinRandom?.duDieuKien ?? []).reduce((s, b) => s + b.soLuongConLai, 0)
  const soSlotThieu = Math.max(0, (nhom?.chuaCoViec.length ?? 0) - tongSlotConLai)
  const soYeuCauDangCho = (duLieu.data?.yeuCau ?? []).filter((y) => y.trangThai === 'ChoPhanHoi').length
  const cacBuocChotDot = [
    {
      title: 'Sinh viên đã có việc',
      description: `${nhom?.daCoViec.length ?? 0}/${tongSv} SV · đang xử lý ${nhom?.dangXuLy.length ?? 0}`,
      status: tongSv > 0 && (nhom?.chuaCoViec.length ?? 0) === 0 ? ('finish' as const) : ('process' as const),
    },
    {
      title: 'Random chốt danh sách',
      description:
        tongSv === 0
          ? 'Chọn đợt để bắt đầu'
          : (nhom?.chuaCoViec.length ?? 0) > 0
            ? `${nhom!.chuaCoViec.length} SV chưa có việc — bấm “Random chốt danh sách” ở trên`
            : 'Không còn SV chưa có việc',
      status: tongSv > 0 && (nhom?.chuaCoViec.length ?? 0) === 0 ? ('finish' as const) : ('process' as const),
    },
    {
      title: 'Gán GVHD cho phiên',
      description:
        duLieu.data?.soPhienChuaCoGvhd == null
          ? 'Chưa tải được danh sách phiên'
          : duLieu.data.soPhienChuaCoGvhd === 0
            ? 'Mọi phiên đã có GVHD'
            : `${duLieu.data.soPhienChuaCoGvhd} phiên chưa có GVHD — bấm “Random GVHD” ở trên`,
      status:
        duLieu.data?.soPhienChuaCoGvhd === 0
          ? ('finish' as const)
          : (nhom?.chuaCoViec.length ?? 0) === 0 && tongSv > 0
            ? ('process' as const)
            : ('wait' as const),
    },
    {
      title: 'Xin thêm chỉ tiêu khi thiếu slot',
      description:
        soSlotThieu > 0
          ? `Thiếu khoảng ${soSlotThieu} slot không phỏng vấn (đang chờ ${soYeuCauDangCho} yêu cầu DN phản hồi)`
          : 'Slot đủ cho số SV chưa có việc',
      status: soSlotThieu > 0 ? (soYeuCauDangCho > 0 ? ('process' as const) : ('error' as const)) : ('finish' as const),
    },
  ]
  const buocHienTai = Math.max(
    0,
    cacBuocChotDot.findIndex((b) => b.status === 'process' || b.status === 'error'),
  )
  const cacTab = [
      {
        key: 'daCoViec',
        label: `Đã có việc (${nhom?.daCoViec.length ?? 0})`,
        children: (
          <Table<PhanCongSinhVienItem>
            rowKey="maSinhVien"
            columns={cotSv}
            dataSource={locTheoTuKhoa(nhom?.daCoViec ?? [])}
            pagination={{ pageSize: 20, showSizeChanger: true }}
            scroll={{ x: 'max-content' }}
            locale={{ emptyText: 'Chưa có sinh viên nào ở nhóm này' }}
          />
        ),
      },
      {
        key: 'dangXuLy',
        label: `Đang xử lý (${nhom?.dangXuLy.length ?? 0})`,
        children: (
          <Table<PhanCongSinhVienItem>
            rowKey="maSinhVien"
            columns={cotSv}
            dataSource={locTheoTuKhoa(nhom?.dangXuLy ?? [])}
            pagination={{ pageSize: 20, showSizeChanger: true }}
            scroll={{ x: 'max-content' }}
            locale={{ emptyText: 'Chưa có sinh viên nào ở nhóm này' }}
          />
        ),
      },
      {
        key: 'chuaCoViec',
        label: `Chưa có việc (${nhom?.chuaCoViec.length ?? 0})`,
        children: (
          <Table<PhanCongSinhVienItem>
            rowKey="maSinhVien"
            columns={cotSv}
            dataSource={locTheoTuKhoa(nhom?.chuaCoViec ?? [])}
            pagination={{ pageSize: 20, showSizeChanger: true }}
            scroll={{ x: 'max-content' }}
            locale={{ emptyText: 'Chưa có sinh viên nào ở nhóm này' }}
          />
        ),
      },
  ]

  return (
    <div>
      <PageHeader
        title="Phân công đợt thực tập"
        description="Theo dõi sinh viên đã có việc/chưa có việc, chốt danh sách bằng random bắt buộc vào tin không phỏng vấn còn slot, phân công GVHD và xin DN mở thêm chỉ tiêu."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={reloadSauThaoTac}>
              Làm mới
            </Button>
            {canGhi ? (
              <>
                <Button icon={<SwapOutlined />} onClick={moRandom} disabled={!maDot}>
                  Random chốt danh sách
                </Button>
                <Button icon={<SwapOutlined />} onClick={() => void moRandomGvhd()} disabled={!maDot}>
                  Random GVHD
                </Button>
              </>
            ) : null}
          </Space>
        }
      />

      <Card>
        <Row gutter={12} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={10} md={8}>
            <Select
              placeholder="Chọn đợt thực tập"
              style={{ width: '100%' }}
              value={maDot}
              onChange={setMaDot}
              loading={dots.loading}
              options={(dots.data ?? []).map((item) => ({ value: item.maDot, label: item.tenDot }))}
            />
          </Col>
          <Col xs={24} sm={10} md={8}>
            <Input.Search placeholder="Tìm theo tên/MSSV…" allowClear onSearch={setTuKhoa} />
          </Col>
        </Row>

        {duLieu.error ? (
          <Alert type="error" showIcon message="Không tải được dữ liệu phân công" description={duLieu.error} />
        ) : (
          <>
            <Row gutter={12} style={{ marginBottom: 16 }}>
              <Col xs={8}>
                <Statistic title="Đã có việc" value={nhom?.daCoViec.length ?? 0} />
              </Col>
              <Col xs={8}>
                <Statistic title="Đang xử lý" value={nhom?.dangXuLy.length ?? 0} />
              </Col>
              <Col xs={8}>
                <Statistic title="Chưa có việc" value={nhom?.chuaCoViec.length ?? 0} />
              </Col>
            </Row>

            {maDot ? (
              <div style={{ marginBottom: 16 }}>
                <Steps current={buocHienTai} items={cacBuocChotDot} />
                {soSlotThieu > 0 && soYeuCauDangCho === 0 ? (
                  <Alert
                    type="warning"
                    showIcon
                    style={{ marginTop: 12 }}
                    message={`Còn thiếu khoảng ${soSlotThieu} slot không phỏng vấn cho SV chưa có việc — hãy gửi yêu cầu mở thêm chỉ tiêu ở bảng “Tin tuyển dụng còn slot” bên dưới trước khi random.`}
                  />
                ) : null}
              </div>
            ) : null}

            <Tabs items={cacTab} />
          </>
        )}
      </Card>

      {canGhi && maDot ? (
        <Card title="Gán tập trung cả lớp vào 1 công ty (KTPPM / Công nghệ mới)" style={{ marginTop: 16 }}>
          <Alert
            type="info"
            showIcon
            style={{ marginBottom: 12 }}
            message="Dùng cho môn được Khoa chỉ định thực hiện tại một công ty chịu được số lượng lớn: chọn học phần + doanh nghiệp đích, hệ thống tạo phiên thực tập cho toàn bộ SV đã đăng ký môn đó mà chưa có phiên đang thực tập (mentor/GVHD gán sau)."
          />
          <Space wrap>
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn học phần"
              style={{ minWidth: 300 }}
              value={tapTrungHp}
              onChange={setTapTrungHp}
              loading={dangKyTapTrung.loading}
              options={cacHocPhanTapTrung}
            />
            <Select
              allowClear
              showSearch
              optionFilterProp="label"
              placeholder="Chọn doanh nghiệp đích"
              style={{ minWidth: 300 }}
              value={tapTrungDn}
              onChange={setTapTrungDn}
              loading={dnTapTrung.loading}
              options={(dnTapTrung.data ?? []).map((d) => ({ value: d.maDoanhNghiep, label: d.tenDoanhNghiep }))}
            />
            <Button
              type="primary"
              icon={<BankOutlined />}
              loading={dangGanTapTrung}
              disabled={!tapTrungDn || !tapTrungHp || svTapTrung.length === 0}
              onClick={() => void ganTapTrung()}
            >
              Gán {svTapTrung.length} SV vào công ty
            </Button>
          </Space>
        </Card>
      ) : null}

      <Card title="Tin tuyển dụng còn slot (mọi đợt) — xin thêm chỉ tiêu" style={{ marginTop: 16 }}>
        <Table<BaiTuyenDung>
          rowKey="maBai"
          columns={cotBai}
          dataSource={duLieu.data?.baiCuaDot ?? []}
          loading={duLieu.loading}
          pagination={{ pageSize: 20, showSizeChanger: true }}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: 'Chưa có tin tuyển dụng nào còn slot' }}
        />
        <Alert
          type="info"
          showIcon
          style={{ marginTop: 12 }}
          message="Tin không phỏng vấn còn slot đủ điều kiện random chốt danh sách được lấy từ cùng màn hình này (mục Random ở trên)."
        />
      </Card>

      <Card title="Yêu cầu mở thêm chỉ tiêu đã gửi" style={{ marginTop: 16 }}>
        <Table<YeuCauThemSlot>
          rowKey="maYeuCau"
          columns={cotYeuCau}
          dataSource={duLieu.data?.yeuCau ?? []}
          loading={duLieu.loading}
          pagination={{ pageSize: 20, showSizeChanger: true }}
          scroll={{ x: 'max-content' }}
          locale={{ emptyText: 'Chưa gửi yêu cầu mở thêm chỉ tiêu nào' }}
        />
      </Card>

      <Modal
        title="Random chốt danh sách"
        open={randomOpen}
        onCancel={() => setRandomOpen(false)}
        width={880}
        confirmLoading={saving}
        okButtonProps={{ disabled: !preview }}
        okText="Xác nhận phân công"
        cancelText="Đóng"
        onOk={() => void xacNhanRandom()}
        destroyOnHidden
      >
        <div style={{ marginBottom: 8, fontWeight: 600 }}>Chọn tin không phỏng vấn còn slot đưa vào random:</div>
        <Checkbox.Group
          value={cacBaiDaChon}
          onChange={(v) => {
            setCacBaiDaChon(v as string[])
            setPreview(null)
          }}
          style={{ marginBottom: 12 }}
        >
          <Space direction="vertical">
            {(duLieu.data?.tinRandom?.duDieuKien ?? []).map((b) => (
              <Checkbox key={b.maBai} value={b.maBai}>
                {b.tenViTri} — {b.tenDoanhNghiep} (còn {b.soLuongConLai} slot){b.tenDot ? ` · ${b.tenDot}` : ''}
              </Checkbox>
            ))}
          </Space>
        </Checkbox.Group>
        {(duLieu.data?.tinRandom?.duDieuKien ?? []).length === 0 ? (
          <Alert type="warning" showIcon message="Không có tin không phỏng vấn nào còn slot của doanh nghiệp đang hợp tác." />
        ) : null}

        <div style={{ marginTop: 12 }}>
          <Button onClick={() => void xemTruocRandom()} loading={saving} disabled={cacBaiDaChon.length === 0}>
            Xem trước kết quả random
          </Button>
        </div>

        {preview?.boQua.length ? (
          <Alert
            type="warning"
            showIcon
            style={{ marginTop: 12 }}
            message="Một số tin bị bỏ qua"
            description={preview.boQua.map((b) => `${b.maBai}: ${b.lyDo}`).join(' · ')}
          />
        ) : null}

        {preview ? (
          <>
            <Table
              style={{ marginTop: 12 }}
              size="small"
              rowKey="maSinhVien"
              pagination={false}
              dataSource={preview.assignments}
              locale={{ emptyText: 'Không có phân công nào trong bản xem trước' }}
              columns={[
                { title: 'Sinh viên', key: 'sv', render: (_, r) => (r.maSoSinhVien ? `${r.hoTen} (${r.maSoSinhVien})` : r.hoTen) },
                { title: 'Vị trí', dataIndex: 'tenViTri' },
                { title: 'Doanh nghiệp', dataIndex: 'tenDn' },
              ]}
            />
            {preview.chuaPhanDuoc.length > 0 ? (
              <Alert
                type="info"
                showIcon
                style={{ marginTop: 12 }}
                message={`Chưa phân công được ${preview.chuaPhanDuoc.length} sinh viên (thiếu slot): ${preview.chuaPhanDuoc.map((s) => s.hoTen).join(', ')}`}
              />
            ) : null}
          </>
        ) : null}

        {ketQuaRandom ? (
          <Alert
            type={ketQuaRandom.thatBai.length > 0 ? 'warning' : 'success'}
            showIcon
            style={{ marginTop: 12 }}
            message={`Đã tạo ${ketQuaRandom.daTao} hồ sơ tiếp nhận bắt buộc`}
            description={
              ketQuaRandom.thatBai.length > 0
                ? ketQuaRandom.thatBai.map((t) => `${t.maSinhVien}/${t.maBai}: ${t.lyDo}`).join(' · ')
                : undefined
            }
          />
        ) : null}
      </Modal>

      <Modal
        title="Random GVHD (cân bằng tải)"
        open={gvhdOpen}
        onCancel={() => setGvhdOpen(false)}
        width={880}
        confirmLoading={saving}
        okButtonProps={{ disabled: !gvhdPreview || gvhdPreview.assignments.length === 0 }}
        okText="Xác nhận gán GVHD"
        cancelText="Đóng"
        onOk={() => void xacNhanGvhd()}
        destroyOnHidden
      >
        {saving && !gvhdPreview ? <Alert type="info" showIcon message="Đang xem trước phân công GVHD…" /> : null}
        {gvhdPreview ? (
          <>
            <Table
              size="small"
              rowKey="maPhien"
              pagination={false}
              dataSource={gvhdPreview.assignments}
              locale={{ emptyText: 'Không có phiên nào cần gán GVHD' }}
              columns={[
                { title: 'Sinh viên', key: 'sv', render: (_, r) => `${r.hoTenSv} (${r.maSinhVien})` },
                { title: 'GVHD được gán', dataIndex: 'tenGiangVien' },
              ]}
            />
            {gvhdPreview.chuaPhanDuoc.length > 0 ? (
              <Alert
                type="warning"
                showIcon
                style={{ marginTop: 12 }}
                message={`Chưa gán được ${gvhdPreview.chuaPhanDuoc.length} phiên (không đủ GV theo tải tối đa): ${gvhdPreview.chuaPhanDuoc.map((p) => p.hoTenSv).join(', ')}`}
              />
            ) : null}
          </>
        ) : null}
        {gvhdKetQua ? (
          <Alert
            type={gvhdKetQua.thatBai.length > 0 ? 'warning' : 'success'}
            showIcon
            style={{ marginTop: 12 }}
            message={`Đã gán GVHD cho ${gvhdKetQua.daGan} phiên`}
            description={
              gvhdKetQua.thatBai.length > 0
                ? gvhdKetQua.thatBai.map((t) => `${t.maPhien}: ${t.lyDo}`).join(' · ')
                : undefined
            }
          />
        ) : null}
      </Modal>

      <Modal
        title={`Xin thêm chỉ tiêu — ${xinSlotTarget?.tenViTri ?? ''}`}
        open={Boolean(xinSlotTarget)}
        okText="Gửi yêu cầu"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setXinSlotTarget(null)}
        onOk={() => formXinSlot.submit()}
        destroyOnHidden
      >
        <Form form={formXinSlot} layout="vertical" onFinish={guiYeuCau}>
          <Form.Item
            name="soLuongCanThem"
            label="Số lượng cần mở thêm"
            rules={[{ required: true, message: 'Nhập số lượng cần thêm.' }, { type: 'number', min: 1, message: 'Phải lớn hơn 0.' }]}
          >
            <InputNumber min={1} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="ghiChu" label="Ghi chú cho doanh nghiệp">
            <Input.TextArea rows={2} maxLength={500} />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
