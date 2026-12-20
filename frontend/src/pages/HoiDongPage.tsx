import { DeleteOutlined, EditOutlined, PlusOutlined, ReloadOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Checkbox,
  Col,
  Dropdown,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Progress,
  Radio,
  Row,
  Select,
  Space,
  Steps,
  Table,
  Tag,
  Tooltip,
} from 'antd'
import type { TableColumnsType } from 'antd'
import { useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { PageHeader } from '../components/PageHeader'
import { useAsync } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_TRUONG_BO_MON_ADMIN } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { DotOjt, GiangVienChonItem, HoiDong, HoiDongSinhVien, PhanCongSinhVienItem } from '../types/models'

interface HoiDongFormValues {
  tenHoiDong: string
  phong?: string
  ghiChu?: string
  maCacGiangVien: string[]
}

interface WizardHoiDong {
  tenHoiDong: string
  phong?: string
  maCacGiangVien: string[]
}

type CheDoChia = 'deu' | 'lop' | 'tay'

const cheDoOptions: Array<{ value: CheDoChia; label: string; desc: string }> = [
  { value: 'deu', label: 'Chia đều tự động', desc: 'Toàn bộ SV chưa phân được chia vòng tròn theo thứ tự (lớp, MSSV).' },
  { value: 'lop', label: 'Chia theo lớp', desc: 'Giữ nguyên lớp; lớp lớn nhất gán trước vào hội đồng ít SV nhất.' },
  { value: 'tay', label: 'Chọn tay', desc: 'Tích chọn từng sinh viên và gán vào hội đồng đích đã chọn.' },
]

/** Hội đồng chấm điểm (Đợt 3B): TBM/Admin quản trị; GV thành viên nhập điểm blind 0–10. Tạo mới qua wizard Chia hội đồng. */
export function HoiDongPage() {
  const { hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const canQuanLy = hasRole(...R_TRUONG_BO_MON_ADMIN)
  const laGiangVien = hasRole(R.GiangVien)

  const [searchParams] = useSearchParams()
  const [maDot, setMaDot] = useState<string | undefined>(() => searchParams.get('maDot') ?? undefined)
  const [saving, setSaving] = useState(false)
  const [daChon, setDaChon] = useState<HoiDong | null>(null)

  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<HoiDong | null>(null)
  const [form] = Form.useForm<HoiDongFormValues>()

  const [ganOpen, setGanOpen] = useState(false)
  const [cacSinhVienDaChon, setCacSinhVienDaChon] = useState<string[]>([])

  const [nhapTarget, setNhapTarget] = useState<HoiDongSinhVien | null>(null)
  const [luoiOpen, setLuoiOpen] = useState(false)
  const [luoiDiem, setLuoiDiem] = useState<Record<string, number | undefined>>({})
  const [luoiDangLuu, setLuoiDangLuu] = useState(false)
  const [nhapForm] = Form.useForm<{ diem: number; ghiChu?: string }>()

  // Wizard "Chia hội đồng"
  const [wizardOpen, setWizardOpen] = useState(false)
  const [wizardStep, setWizardStep] = useState(0)
  const [soHoiDong, setSoHoiDong] = useState(2)
  const [cacHd, setCacHd] = useState<WizardHoiDong[]>([])
  const [cheDoChia, setCheDoChia] = useState<CheDoChia>('deu')
  const [manualMap, setManualMap] = useState<Record<string, number>>({})
  const [hdDichTay, setHdDichTay] = useState(0)
  const [tuKhoaTay, setTuKhoaTay] = useState('')

  const dots = useAsync(
    () => http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items),
    [],
  )
  // Ô chọn GV dùng endpoint riêng của hội đồng (TBM/Admin) — /nguoi-dung chỉ mở cho Admin/Giáo vụ.
  const giangViens = useAsync(async () => {
    if (!canQuanLy) return [] as GiangVienChonItem[]
    return http.get<GiangVienChonItem[]>('/hoi-dong/giang-vien')
  }, [canQuanLy])

  const list = useAsync(async () => {
    if (!maDot) return [] as HoiDong[]
    return http.get<HoiDong[]>('/hoi-dong', { maDot })
  }, [maDot])

  // Danh sách SV của đợt (cùng nguồn modal gán lẻ): dùng cho banner chưa phân + bước 2 wizard.
  const svCuaDot = useAsync(async () => {
    if (!maDot) return [] as PhanCongSinhVienItem[]
    const kq = await http.get<{ daCoViec: PhanCongSinhVienItem[]; dangXuLy: PhanCongSinhVienItem[]; chuaCoViec: PhanCongSinhVienItem[] }>(
      `/dot/${maDot}/phan-cong/sinh-vien`,
    )
    return [...kq.daCoViec, ...kq.dangXuLy, ...kq.chuaCoViec]
  }, [maDot])

  const tenDotHienTai = useMemo(
    () => (dots.data ?? []).find((d) => d.maDot === maDot)?.tenDot,
    [dots.data, maDot],
  )

  const svDaPhanIds = useMemo(() => {
    const ids = new Set<string>()
    for (const hd of list.data ?? []) {
      for (const s of hd.danhSachSinhVien) ids.add(s.maSinhVien)
    }
    return ids
  }, [list.data])

  const svChuaPhan = useMemo(() => {
    const theoId = new Map<string, PhanCongSinhVienItem>()
    for (const s of svCuaDot.data ?? []) {
      if (!theoId.has(s.maSinhVien)) theoId.set(s.maSinhVien, s)
    }
    return [...theoId.values()].filter((s) => !svDaPhanIds.has(s.maSinhVien))
  }, [svCuaDot.data, svDaPhanIds])

  const reloadVaChonLai = async () => {
    await list.reload()
    // list.data chưa kịp cập nhật đồng bộ — tải lại danh sách để đồng bộ bản đã chọn.
    if (maDot) {
      const moi = await http.get<HoiDong[]>('/hoi-dong', { maDot })
      if (daChon) {
        setDaChon(moi.find((h) => h.maHoiDong === daChon.maHoiDong) ?? null)
      }
    }
  }

  const openEdit = (record: HoiDong) => {
    setEditing(record)
    form.setFieldsValue({
      tenHoiDong: record.tenHoiDong,
      phong: record.phong ?? undefined,
      ghiChu: record.ghiChu ?? undefined,
      maCacGiangVien: record.danhSachThanhVien.map((t) => t.maGiangVien),
    })
    setFormOpen(true)
  }

  const submitHoiDong = async (values: HoiDongFormValues) => {
    if (!editing) return
    setSaving(true)
    try {
      await http.put(`/hoi-dong/${editing.maHoiDong}`, {
        tenHoiDong: values.tenHoiDong.trim(),
        phong: values.phong?.trim() || null,
        ghiChu: values.ghiChu?.trim() || null,
        maCacGiangVien: values.maCacGiangVien ?? [],
      })
      message.success('Đã cập nhật hội đồng')
      setFormOpen(false)
      form.resetFields()
      await reloadVaChonLai()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  // ---------------------------------------------------------------------------
  // Wizard "Chia hội đồng"
  // ---------------------------------------------------------------------------
  const sinhCacHdMacDinh = (soLuong: number, truoc?: WizardHoiDong[]): WizardHoiDong[] =>
    Array.from({ length: soLuong }, (_, i) => truoc?.[i] ?? { tenHoiDong: `Hội đồng ${i + 1}`, maCacGiangVien: [] })

  const openWizard = () => {
    setWizardStep(0)
    setSoHoiDong(2)
    setCacHd(sinhCacHdMacDinh(2))
    setCheDoChia('deu')
    setManualMap({})
    setHdDichTay(0)
    setTuKhoaTay('')
    setWizardOpen(true)
  }

  const doiSoHoiDong = (n: number | null) => {
    const so = Math.min(10, Math.max(1, n ?? 1))
    setSoHoiDong(so)
    setCacHd((prev) => sinhCacHdMacDinh(so, prev))
    if (hdDichTay >= so) setHdDichTay(so - 1)
  }

  const capNhatHd = (index: number, patch: Partial<WizardHoiDong>) =>
    setCacHd((prev) => prev.map((hd, i) => (i === index ? { ...hd, ...patch } : hd)))

  const tenGvTheoId = useMemo(() => {
    const m = new Map<string, GiangVienChonItem>()
    for (const g of giangViens.data ?? []) m.set(g.maGiangVien, g)
    return m
  }, [giangViens.data])

  const cacLoiBuoc1 = useMemo(() => {
    const loi: string[] = []
    const tenSeen = new Map<string, number>()
    cacHd.forEach((hd, i) => {
      const ten = hd.tenHoiDong.trim()
      if (!ten) {
        loi.push(`Hội đồng ${i + 1}: chưa nhập tên hội đồng.`)
      } else {
        const key = ten.toLocaleLowerCase('vi-VN')
        const truoc = tenSeen.get(key)
        if (truoc !== undefined) {
          loi.push(`Tên hội đồng "${ten}" bị trùng với hội đồng ${truoc + 1}.`)
        } else {
          tenSeen.set(key, i)
        }
      }
      if (hd.maCacGiangVien.length === 0) {
        loi.push(`Hội đồng "${ten || i + 1}": chọn ít nhất 1 giảng viên thành viên.`)
      }
    })
    const gvSeen = new Map<string, number>()
    cacHd.forEach((hd, i) => {
      for (const maGv of hd.maCacGiangVien) {
        const truoc = gvSeen.get(maGv)
        if (truoc !== undefined && truoc !== i) {
          const g = tenGvTheoId.get(maGv)
          loi.push(
            `Giảng viên "${g ? `${g.hoTen} (${g.email})` : maGv}" được chọn ở cả hội đồng ${truoc + 1} và hội đồng ${i + 1}.`,
          )
        } else if (truoc === undefined) {
          gvSeen.set(maGv, i)
        }
      }
    })
    return [...new Set(loi)]
  }, [cacHd, tenGvTheoId])

  // Phân bổ SV theo chế độ (tính ở FE; backend vẫn là chốt chặn cuối).
  const phanBoHienTai = useMemo<PhanCongSinhVienItem[][]>(() => {
    const n = cacHd.length
    if (n === 0) return []
    const ds: PhanCongSinhVienItem[][] = Array.from({ length: n }, () => [])

    if (cheDoChia === 'tay') {
      const theoId = new Map(svChuaPhan.map((s) => [s.maSinhVien, s]))
      for (const [maSv, idx] of Object.entries(manualMap)) {
        const sv = theoId.get(maSv)
        if (sv && idx >= 0 && idx < n) ds[idx].push(sv)
      }
      return ds
    }

    const sapXep = [...svChuaPhan].sort((a, b) => {
      const lopCmp = (a.lop ?? '').localeCompare(b.lop ?? '', 'vi-VN')
      return lopCmp !== 0 ? lopCmp : a.maSoSinhVien.localeCompare(b.maSoSinhVien, 'vi-VN')
    })

    if (cheDoChia === 'deu') {
      sapXep.forEach((sv, i) => ds[i % n].push(sv))
      return ds
    }

    // Chia theo lớp: gom lớp nguyên vẹn, lớp lớn nhất trước vào hội đồng ít SV nhất hiện tại.
    const theoLop = new Map<string, PhanCongSinhVienItem[]>()
    for (const sv of sapXep) {
      const key = sv.lop ?? ''
      const nhom = theoLop.get(key) ?? []
      nhom.push(sv)
      theoLop.set(key, nhom)
    }
    const cacNhom = [...theoLop.entries()].sort((a, b) => {
      if (b[1].length !== a[1].length) return b[1].length - a[1].length
      return a[0].localeCompare(b[0], 'vi-VN')
    })
    for (const [, nhom] of cacNhom) {
      let idxMin = 0
      for (let i = 1; i < n; i++) {
        if (ds[i].length < ds[idxMin].length) idxMin = i
      }
      ds[idxMin].push(...nhom)
    }
    return ds
  }, [cacHd.length, cheDoChia, manualMap, svChuaPhan])

  const danhSachTayLoc = useMemo(() => {
    const kw = tuKhoaTay.trim().toLocaleLowerCase('vi-VN')
    if (!kw) return svChuaPhan
    return svChuaPhan.filter((s) =>
      `${s.hoTen} ${s.maSoSinhVien} ${s.lop ?? ''}`.toLocaleLowerCase('vi-VN').includes(kw),
    )
  }, [svChuaPhan, tuKhoaTay])

  const taoHangLoat = async () => {
    if (!maDot) return
    setSaving(true)
    try {
      await http.post('/hoi-dong/them-hang-loat', {
        maDot,
        cacHoiDong: cacHd.map((hd, i) => ({
          tenHoiDong: hd.tenHoiDong.trim(),
          phong: hd.phong?.trim() || null,
          maCacGiangVien: hd.maCacGiangVien,
          maCacSinhVien: (phanBoHienTai[i] ?? []).map((s) => s.maSinhVien),
        })),
      })
      message.success(`Đã tạo ${cacHd.length} hội đồng chấm điểm`)
      setWizardOpen(false)
      await reloadVaChonLai()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  // ---------------------------------------------------------------------------
  // Các thao tác trên hội đồng đã có
  // ---------------------------------------------------------------------------
  const xoaHoiDong = async (record: HoiDong) => {
    setSaving(true)
    try {
      await http.del(`/hoi-dong/${record.maHoiDong}`)
      message.success('Đã xoá hội đồng')
      if (daChon?.maHoiDong === record.maHoiDong) setDaChon(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const ganSinhVien = async () => {
    if (!daChon || cacSinhVienDaChon.length === 0) return
    setSaving(true)
    try {
      await http.post(`/hoi-dong/${daChon.maHoiDong}/sinh-vien`, { maCacSinhVien: cacSinhVienDaChon })
      message.success('Đã gán sinh viên vào hội đồng')
      setGanOpen(false)
      setCacSinhVienDaChon([])
      await reloadVaChonLai()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const goSinhVien = async (record: HoiDongSinhVien) => {
    if (!daChon) return
    setSaving(true)
    try {
      await http.del(`/hoi-dong/${daChon.maHoiDong}/sinh-vien/${record.maSinhVien}`)
      message.success('Đã gỡ sinh viên khỏi hội đồng')
      await reloadVaChonLai()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const chuyenHoiDong = async (record: HoiDongSinhVien, maHdDich: string) => {
    if (!daChon) return
    setSaving(true)
    try {
      await http.del(`/hoi-dong/${daChon.maHoiDong}/sinh-vien/${record.maSinhVien}`)
    } catch (err) {
      message.error(toApiError(err).message)
      setSaving(false)
      return
    }
    try {
      await http.post(`/hoi-dong/${maHdDich}/sinh-vien`, { maCacSinhVien: [record.maSinhVien] })
      message.success('Đã chuyển sinh viên sang hội đồng mới')
    } catch (err) {
      message.error(
        `Đã gỡ khỏi hội đồng cũ nhưng gán vào hội đồng đích lỗi: ${toApiError(err).message} Hãy gán lại bằng nút "Gán sinh viên".`,
      )
    }
    setSaving(false)
    await reloadVaChonLai()
  }

  const submitNhapDiem = async (values: { diem: number; ghiChu?: string }) => {
    if (!nhapTarget?.maDiem) return
    setSaving(true)
    try {
      await http.put(`/diem-tong-ket/${nhapTarget.maDiem}/diem-hoi-dong`, {
        diem: values.diem,
        ghiChu: values.ghiChu?.trim() || null,
      })
      message.success('Đã lưu điểm hội đồng')
      setNhapTarget(null)
      nhapForm.resetFields()
      await reloadVaChonLai()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const luuNhieuDiemLuoi = async () => {
    if (!daChon) return
    const cacDong = daChon.danhSachSinhVien.filter((sv) => sv.maDiem && luoiDiem[sv.maDiem] !== undefined)
    if (cacDong.length === 0) {
      message.warning('Chưa nhập điểm nào trong lưới.')
      return
    }
    setLuoiDangLuu(true)
    let thanhCong = 0
    const loi: string[] = []
    for (const dong of cacDong) {
      try {
        await http.put(`/diem-tong-ket/${dong.maDiem}/diem-hoi-dong`, { diem: luoiDiem[dong.maDiem!], ghiChu: null })
        thanhCong++
      } catch (err) {
        loi.push(`${dong.hoTen ?? dong.maSinhVien}: ${toApiError(err).message}`)
      }
    }
    setLuoiDangLuu(false)
    if (thanhCong > 0) message.success(`Đã lưu điểm hội đồng cho ${thanhCong} sinh viên.`)
    if (loi.length > 0) message.warning(`Có ${loi.length} dòng lưu thất bại — kiểm tra lại các dòng còn báo lỗi.`)
    if (thanhCong > 0) {
      setLuoiOpen(false)
      setLuoiDiem({})
      await reloadVaChonLai()
    }
  }

  const cotSinhVien: TableColumnsType<HoiDongSinhVien> = [
    {
      title: 'Sinh viên',
      key: 'sv',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTen ?? record.maSinhVien}</div>
          <div className="ojt-muted">{record.maSoSinhVien ?? '—'}</div>
        </div>
      ),
    },
    {
      title: 'Trạng thái nhập (của tôi)',
      dataIndex: 'daNhapCuaToi',
      width: 180,
      render: (value: boolean | null, record) =>
        record.diemTrungBinh100 !== null && record.diemTrungBinh100 !== undefined ? (
          <Tag color="green">TB hội đồng: {record.diemTrungBinh100}</Tag>
        ) : value ? (
          <Tag color="blue">Đã nhập</Tag>
        ) : (
          <Tag>Chưa nhập</Tag>
        ),
    },
    {
      title: '',
      key: 'actions',
      width: 220,
      fixed: 'right' as const,
      render: (_, record) => {
        const cacHdKhac = (list.data ?? []).filter((h) => h.maHoiDong !== daChon?.maHoiDong)
        return (
          <Space wrap>
            {laGiangVien && record.maDiem ? (
              <Button
                size="small"
                onClick={() => {
                  nhapForm.setFieldsValue({ diem: undefined, ghiChu: undefined })
                  setNhapTarget(record)
                }}
              >
                Nhập điểm
              </Button>
            ) : null}
            {canQuanLy && cacHdKhac.length > 0 ? (
              <Dropdown
                menu={{
                  items: cacHdKhac.map((h) => ({ key: h.maHoiDong, label: h.tenHoiDong })),
                  onClick: ({ key }) => void chuyenHoiDong(record, key),
                }}
                placement="bottomRight"
              >
                <Button size="small" loading={saving}>
                  Chuyển hội đồng
                </Button>
              </Dropdown>
            ) : null}
            {canQuanLy ? (
              <Popconfirm
                title="Gỡ sinh viên khỏi hội đồng?"
                okText="Gỡ"
                cancelText="Hủy"
                onConfirm={() => void goSinhVien(record)}
              >
                <Button size="small" danger>
                  Gỡ
                </Button>
              </Popconfirm>
            ) : null}
          </Space>
        )
      },
    },
  ]

  const cotXacNhan: TableColumnsType<WizardHoiDong & { _index: number }> = [
    {
      title: 'Hội đồng',
      key: 'ten',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.tenHoiDong.trim() || `Hội đồng ${record._index + 1}`}</div>
          {record.phong ? <div className="ojt-muted">Phòng: {record.phong}</div> : null}
        </div>
      ),
    },
    {
      title: 'Giảng viên thành viên',
      key: 'gv',
      render: (_, record) =>
        record.maCacGiangVien
          .map((maGv) => {
            const g = tenGvTheoId.get(maGv)
            return g ? `${g.hoTen} (${g.email})` : maGv
          })
          .join(', ') || '—',
    },
    {
      title: 'Sĩ số',
      key: 'siSo',
      width: 90,
      render: (_, record) => (phanBoHienTai[record._index] ?? []).length,
    },
    {
      title: 'Sinh viên đầu',
      key: 'svDau',
      render: (_, record) => {
        const ds = phanBoHienTai[record._index] ?? []
        if (ds.length === 0) return <span className="ojt-muted">Chưa gán SV</span>
        const baDau = ds.slice(0, 3).map((s) => s.hoTen).join(', ')
        return ds.length > 3 ? `${baDau}, …` : baDau
      },
    },
  ]

  return (
    <div>
      <PageHeader
        title="Hội đồng chấm điểm"
        description="Trưởng bộ môn/Admin lập hội đồng và gán sinh viên; giảng viên thành viên nhập điểm blind thang 0–10, đủ người mới tính trung bình."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={() => void reloadVaChonLai()}>
              Làm mới
            </Button>
            {canQuanLy ? (
              <Tooltip title={!maDot ? 'Chọn đợt trước khi tạo hội đồng' : undefined}>
                <span>
                  <Button type="primary" icon={<PlusOutlined />} onClick={openWizard} disabled={!maDot}>
                    Tạo hội đồng
                  </Button>
                </span>
              </Tooltip>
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
              onChange={(v) => {
                setMaDot(v)
                setDaChon(null)
              }}
              loading={dots.loading}
              options={(dots.data ?? []).map((item) => ({ value: item.maDot, label: item.tenDot }))}
            />
          </Col>
        </Row>

        {maDot && !svCuaDot.loading && svChuaPhan.length > 0 ? (
          <Alert
            type="warning"
            showIcon
            style={{ marginBottom: 16 }}
            message={`Còn ${svChuaPhan.length} sinh viên chưa được phân hội đồng`}
            description="Mở wizard Chia hội đồng để phân bổ các sinh viên này vào hội đồng."
          />
        ) : null}

        {list.error ? (
          <Alert type="error" showIcon message="Không tải được danh sách hội đồng" description={list.error} />
        ) : (
          <Space direction="vertical" size={12} style={{ width: '100%' }}>
            {(list.data ?? []).map((hd) => {
              const daDuDiem = hd.danhSachSinhVien.filter((s) => s.diemTrungBinh100 !== null && s.diemTrungBinh100 !== undefined).length
              const phanTram = hd.tongSinhVien > 0 ? Math.round((daDuDiem / hd.tongSinhVien) * 100) : 0
              return (
                <Card
                  key={hd.maHoiDong}
                  size="small"
                  title={hd.tenHoiDong}
                  extra={
                    <Space wrap>
                      <Tag>{hd.tongThanhVien} GV</Tag>
                      <Tag>{hd.tongSinhVien} SV</Tag>
                      <Button size="small" onClick={() => setDaChon(hd)}>
                        Xem
                      </Button>
                      {canQuanLy ? (
                        <>
                          <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(hd)}>
                            Sửa
                          </Button>
                          <Popconfirm
                            title="Xoá hội đồng này?"
                            okText="Xoá"
                            cancelText="Hủy"
                            onConfirm={() => void xoaHoiDong(hd)}
                          >
                            <Button size="small" danger icon={<DeleteOutlined />}>
                              Xoá
                            </Button>
                          </Popconfirm>
                        </>
                      ) : null}
                    </Space>
                  }
                >
                  <div className="ojt-muted">
                    {hd.phong ? `Phòng: ${hd.phong} · ` : ''}
                    Thành viên: {hd.danhSachThanhVien.map((t) => t.hoTen ?? t.maGiangVien).join(', ') || '—'}
                  </div>
                  <div style={{ marginTop: 8, maxWidth: 460 }}>
                    <Progress percent={phanTram} size="small" status={phanTram === 100 ? 'success' : undefined} />
                    <span className="ojt-muted">
                      Đã đủ điểm: {daDuDiem}/{hd.tongSinhVien} SV
                    </span>
                  </div>
                </Card>
              )
            })}
            {maDot && (list.data ?? []).length === 0 && !list.loading ? (
              <Alert type="info" showIcon message="Chưa có hội đồng nào trong đợt này." />
            ) : null}
          </Space>
        )}
      </Card>

      {daChon ? (
        <Card
          title={`Chi tiết — ${daChon.tenHoiDong}`}
          style={{ marginTop: 16 }}
          extra={
            <Space wrap>
              {laGiangVien && daChon.danhSachSinhVien.some((sv) => sv.maDiem) ? (
                <Button
                  size="small"
                  onClick={() => {
                    setLuoiDiem({})
                    setLuoiOpen(true)
                  }}
                >
                  Nhập điểm dạng lưới
                </Button>
              ) : null}
              {canQuanLy ? (
                <Button
                  size="small"
                  icon={<PlusOutlined />}
                  onClick={() => {
                    setCacSinhVienDaChon([])
                    setGanOpen(true)
                  }}
                >
                  Gán sinh viên
                </Button>
              ) : null}
            </Space>
          }
        >
          <Table<HoiDongSinhVien>
            rowKey="maSinhVien"
            columns={cotSinhVien}
            dataSource={daChon.danhSachSinhVien}
            pagination={false}
            scroll={{ x: 'max-content' }}
            locale={{ emptyText: 'Hội đồng chưa có sinh viên nào' }}
          />
        </Card>
      ) : null}

      {/* Wizard Chia hội đồng */}
      <Modal
        title="Chia hội đồng chấm điểm"
        open={wizardOpen}
        width="min(960px, calc(100vw - 32px))"
        onCancel={() => setWizardOpen(false)}
        destroyOnHidden
        footer={
          <Space wrap style={{ display: 'flex', justifyContent: 'space-between', width: '100%' }}>
            <span className="ojt-muted">
              Đợt: {tenDotHienTai ?? '—'} · {svChuaPhan.length} SV chưa phân hội đồng
            </span>
            <Space wrap>
              <Button onClick={() => setWizardOpen(false)}>Hủy</Button>
              {wizardStep > 0 ? <Button onClick={() => setWizardStep((s) => s - 1)}>Quay lại</Button> : null}
              {wizardStep === 0 ? (
                <Button type="primary" disabled={cacLoiBuoc1.length > 0} onClick={() => setWizardStep(1)}>
                  Tiếp tục
                </Button>
              ) : wizardStep === 1 ? (
                <Button type="primary" onClick={() => setWizardStep(2)}>
                  Tiếp tục
                </Button>
              ) : (
                <Button type="primary" loading={saving} onClick={() => void taoHangLoat()}>
                  Tạo tất cả hội đồng
                </Button>
              )}
            </Space>
          </Space>
        }
      >
        <Steps
          current={wizardStep}
          items={[{ title: 'Thiết lập' }, { title: 'Phân bổ sinh viên' }, { title: 'Xác nhận' }]}
          style={{ marginBottom: 20 }}
        />

        {wizardStep === 0 ? (
          <div>
            <Space size={12} style={{ marginBottom: 16 }} wrap>
              <span>Số hội đồng:</span>
              <InputNumber min={1} max={10} value={soHoiDong} onChange={doiSoHoiDong} />
              <span className="ojt-muted">Sau khi sinh danh sách, sửa tên/phòng/GV cho từng hội đồng bên dưới.</span>
            </Space>
            {cacLoiBuoc1.length > 0 ? (
              <Alert
                type="error"
                showIcon
                style={{ marginBottom: 16 }}
                message="Chưa thể sang bước tiếp theo"
                description={
                  <ul style={{ margin: 0, paddingLeft: 18 }}>
                    {cacLoiBuoc1.map((loi) => (
                      <li key={loi}>{loi}</li>
                    ))}
                  </ul>
                }
              />
            ) : null}
            <Space direction="vertical" size={12} style={{ width: '100%' }}>
              {cacHd.map((hd, i) => (
                <Card key={i} size="small" title={`Hội đồng ${i + 1}`} style={{ boxShadow: 'none' }}>
                  <Row gutter={12}>
                    <Col xs={24} md={12}>
                      <Input
                        placeholder="Tên hội đồng"
                        maxLength={150}
                        value={hd.tenHoiDong}
                        onChange={(e) => capNhatHd(i, { tenHoiDong: e.target.value })}
                      />
                    </Col>
                    <Col xs={24} md={12}>
                      <Input
                        placeholder="Phòng (tuỳ chọn)"
                        maxLength={100}
                        value={hd.phong ?? ''}
                        onChange={(e) => capNhatHd(i, { phong: e.target.value })}
                      />
                    </Col>
                  </Row>
                  <Select
                    mode="multiple"
                    showSearch
                    optionFilterProp="label"
                    placeholder="Chọn giảng viên thành viên"
                    loading={giangViens.loading}
                    style={{ width: '100%', marginTop: 12 }}
                    value={hd.maCacGiangVien}
                    onChange={(v) => capNhatHd(i, { maCacGiangVien: v })}
                    options={(giangViens.data ?? []).map((g) => ({
                      value: g.maGiangVien,
                      label: `${g.hoTen} (${g.email})`,
                    }))}
                  />
                </Card>
              ))}
            </Space>
          </div>
        ) : wizardStep === 1 ? (
          <div>
            <Radio.Group
              value={cheDoChia}
              onChange={(e) => setCheDoChia(e.target.value as CheDoChia)}
              options={cheDoOptions.map((o) => ({ value: o.value, label: o.label }))}
              optionType="button"
              buttonStyle="solid"
            />
            <div className="ojt-muted" style={{ marginTop: 8, marginBottom: 12 }}>
              {cheDoOptions.find((o) => o.value === cheDoChia)?.desc} Sinh viên đã thuộc hội đồng khác không nằm trong
              danh sách này ({svChuaPhan.length} SV chờ phân bổ).
            </div>

            <Space wrap style={{ marginBottom: 12 }}>
              {cacHd.map((hd, i) => (
                <Tag key={i} color="blue">
                  {hd.tenHoiDong.trim() || `Hội đồng ${i + 1}`}: {(phanBoHienTai[i] ?? []).length} SV
                </Tag>
              ))}
            </Space>

            {cheDoChia === 'tay' ? (
              <div>
                <Row gutter={12} style={{ marginBottom: 12 }}>
                  <Col xs={24} md={12}>
                    <Input.Search
                      placeholder="Tìm theo tên, MSSV, lớp…"
                      allowClear
                      value={tuKhoaTay}
                      onChange={(e) => setTuKhoaTay(e.target.value)}
                    />
                  </Col>
                  <Col xs={24} md={12}>
                    <Space>
                      <span>Gán vào:</span>
                      <Select
                        style={{ width: 220 }}
                        value={hdDichTay}
                        onChange={setHdDichTay}
                        options={cacHd.map((hd, i) => ({
                          value: i,
                          label: hd.tenHoiDong.trim() || `Hội đồng ${i + 1}`,
                        }))}
                      />
                    </Space>
                  </Col>
                </Row>
                <div style={{ maxHeight: 320, overflowY: 'auto', border: '1px solid #e6ebf3', borderRadius: 8, padding: 12 }}>
                  {danhSachTayLoc.length === 0 ? (
                    <span className="ojt-muted">Không có sinh viên chưa phân hội đồng phù hợp.</span>
                  ) : (
                    <Space direction="vertical" size={8} style={{ width: '100%' }}>
                      {danhSachTayLoc.map((s) => {
                        const idx = manualMap[s.maSinhVien]
                        const daGhep = idx !== undefined && idx >= 0 && idx < cacHd.length
                        return (
                          <div key={s.maSinhVien} style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
                            <Checkbox
                              checked={daGhep}
                              onChange={(e) =>
                                setManualMap((prev) => {
                                  const next = { ...prev }
                                  if (e.target.checked) next[s.maSinhVien] = hdDichTay
                                  else delete next[s.maSinhVien]
                                  return next
                                })
                              }
                            >
                              {s.hoTen} ({s.maSoSinhVien}){s.lop ? ` — ${s.lop}` : ''}
                            </Checkbox>
                            {daGhep ? (
                              <Tag color="cyan">{cacHd[idx]?.tenHoiDong.trim() || `Hội đồng ${idx + 1}`}</Tag>
                            ) : null}
                          </div>
                        )
                      })}
                    </Space>
                  )}
                </div>
              </div>
            ) : (
              <Table<PhanCongSinhVienItem>
                size="small"
                rowKey="maSinhVien"
                pagination={false}
                scroll={{ x: 'max-content', y: 300 }}
                dataSource={svChuaPhan}
                columns={[
                  {
                    title: 'Sinh viên',
                    key: 'sv',
                    render: (_, s) => (
                      <span>
                        {s.hoTen} <span className="ojt-muted">({s.maSoSinhVien})</span>
                      </span>
                    ),
                  },
                  { title: 'Lớp', dataIndex: 'lop', width: 140, render: (v: string | null) => v ?? '—' },
                  {
                    title: 'Hội đồng sẽ vào',
                    key: 'hd',
                    width: 220,
                    render: (_, s) => {
                      const idx = phanBoHienTai.findIndex((ds) => ds.some((x) => x.maSinhVien === s.maSinhVien))
                      return idx >= 0 ? (
                        <Tag color="blue">{cacHd[idx]?.tenHoiDong.trim() || `Hội đồng ${idx + 1}`}</Tag>
                      ) : (
                        <span className="ojt-muted">—</span>
                      )
                    },
                  },
                ]}
              />
            )}
          </div>
        ) : (
          <div>
            <Table<WizardHoiDong & { _index: number }>
              size="small"
              rowKey="_index"
              pagination={false}
              scroll={{ x: 'max-content' }}
              dataSource={cacHd.map((hd, i) => ({ ...hd, _index: i }))}
              columns={cotXacNhan}
            />
            <Alert
              type="info"
              showIcon
              style={{ marginTop: 12 }}
              message={`Sẽ tạo ${cacHd.length} hội đồng, phân bổ ${(phanBoHienTai.reduce((s, ds) => s + ds.length, 0))} sinh viên. ${
                cheDoChia === 'tay' && phanBoHienTai.reduce((s, ds) => s + ds.length, 0) < svChuaPhan.length
                  ? `Còn ${svChuaPhan.length - phanBoHienTai.reduce((s, ds) => s + ds.length, 0)} sinh viên chưa chọn tay sẽ tiếp tục hiển thị ở banner cảnh báo.`
                  : ''
              }`}
            />
          </div>
        )}
      </Modal>

      <Modal
        title="Cập nhật hội đồng"
        open={formOpen}
        okText="Lưu"
        cancelText="Hủy"
        width="min(720px, calc(100vw - 32px))"
        confirmLoading={saving}
        onCancel={() => setFormOpen(false)}
        onOk={() => form.submit()}
        destroyOnHidden
      >
        <Form<HoiDongFormValues> form={form} layout="vertical" onFinish={submitHoiDong}>
          <Form.Item name="tenHoiDong" label="Tên hội đồng" rules={[{ required: true, message: 'Nhập tên hội đồng.' }]}>
            <Input maxLength={150} />
          </Form.Item>
          <Row gutter={12}>
            <Col xs={24} md={12}>
              <Form.Item name="phong" label="Phòng (nếu có)">
                <Input maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={12}>
              <Form.Item name="ghiChu" label="Ghi chú">
                <Input maxLength={500} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item
            name="maCacGiangVien"
            label="Giảng viên thành viên"
            rules={[{ required: true, message: 'Chọn ít nhất 1 giảng viên.' }]}
          >
            <Select
              mode="multiple"
              showSearch
              optionFilterProp="label"
              placeholder="Chọn giảng viên thành viên"
              loading={giangViens.loading}
              options={(giangViens.data ?? []).map((g) => ({
                value: g.maGiangVien,
                label: `${g.hoTen} (${g.email})`,
              }))}
            />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title={`Gán sinh viên — ${daChon?.tenHoiDong ?? ''}`}
        open={ganOpen}
        okText="Gán sinh viên"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setGanOpen(false)}
        onOk={() => void ganSinhVien()}
        destroyOnHidden
      >
        <Select
          mode="multiple"
          showSearch
          optionFilterProp="label"
          style={{ width: '100%' }}
          placeholder="Chọn sinh viên đã đăng ký đợt này"
          loading={svCuaDot.loading}
          value={cacSinhVienDaChon}
          onChange={setCacSinhVienDaChon}
          options={(svCuaDot.data ?? []).map((s) => ({
            value: s.maSinhVien,
            label: `${s.hoTen} (${s.maSoSinhVien})`,
          }))}
        />
      </Modal>

      <Modal
        title={`Nhập điểm hội đồng — ${nhapTarget?.hoTen ?? ''}`}
        open={Boolean(nhapTarget)}
        okText="Lưu điểm"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setNhapTarget(null)}
        onOk={() => nhapForm.submit()}
        destroyOnHidden
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Điểm nhập thang 0–10, chỉ bạn thấy điểm của mình cho tới khi đủ mọi thành viên nhập."
        />
        <Form form={nhapForm} layout="vertical" onFinish={submitNhapDiem}>
          <Form.Item
            name="diem"
            label="Điểm hội đồng của tôi (0–10)"
            rules={[
              { required: true, message: 'Nhập điểm hội đồng.' },
              { type: 'number', min: 0, max: 10, message: 'Điểm phải từ 0 đến 10.' },
            ]}
          >
            <InputNumber min={0} max={10} step={0.25} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="ghiChu" label="Ghi chú" rules={[{ max: 500 }]}>
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title={`Nhập điểm hội đồng dạng lưới — ${daChon?.tenHoiDong ?? ''}`}
        open={luoiOpen}
        width="min(860px, calc(100vw - 32px))"
        onCancel={() => setLuoiOpen(false)}
        destroyOnHidden
        footer={
          <Space>
            <Button onClick={() => setLuoiOpen(false)}>Đóng</Button>
            <Button type="primary" loading={luoiDangLuu} onClick={() => void luuNhieuDiemLuoi()}>
              Lưu tất cả điểm đã nhập
            </Button>
          </Space>
        }
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 12 }}
          message="Nhập điểm của bạn cho từng sinh viên (thang 0–10) rồi bấm Lưu tất cả. Điểm vẫn blind: bạn chỉ thấy trạng thái của mình, điểm trung bình chỉ hiện khi đủ thành viên nhập."
        />
        <Table<HoiDongSinhVien>
          size="small"
          rowKey="maSinhVien"
          pagination={false}
          scroll={{ x: 'max-content', y: 420 }}
          dataSource={(daChon?.danhSachSinhVien ?? []).filter((sv) => sv.maDiem)}
          locale={{ emptyText: 'Hội đồng chưa có sinh viên nào có bản ghi điểm' }}
          columns={[
            {
              title: 'Sinh viên',
              key: 'sv',
              render: (_, r) => (
                <div>
                  <div style={{ fontWeight: 600 }}>{r.hoTen ?? r.maSinhVien}</div>
                  <div className="ojt-muted">{r.maSoSinhVien ?? '—'}</div>
                </div>
              ),
            },
            {
              title: 'Của tôi',
              dataIndex: 'daNhapCuaToi',
              width: 120,
              render: (v: boolean | null) =>
                v ? <Tag color="blue">Đã nhập</Tag> : <Tag>Chưa nhập</Tag>,
            },
            {
              title: 'Điểm của tôi (0–10)',
              key: 'diem',
              width: 180,
              render: (_, r) => (
                <InputNumber
                  min={0}
                  max={10}
                  step={0.25}
                  style={{ width: 140 }}
                  value={r.maDiem ? luoiDiem[r.maDiem] : undefined}
                  onChange={(v) =>
                    setLuoiDiem((prev) => ({ ...prev, [r.maDiem!]: v === null ? undefined : (v as number) }))
                  }
                />
              ),
            },
            {
              title: 'TB hội đồng (100)',
              dataIndex: 'diemTrungBinh100',
              width: 170,
              render: (v: number | null) => (v === null || v === undefined ? '—' : <Tag color="green">{v}</Tag>),
            },
          ]}
        />
      </Modal>
    </div>
  )
}
