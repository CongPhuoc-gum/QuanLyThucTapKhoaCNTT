import { Alert, App as AntdApp, Button, InputNumber, Modal, Select, Space, Table, Tag, Typography } from 'antd'
import type { TableColumnsType } from 'antd'
import { useMemo, useState } from 'react'
import { taiHetTheoTrang, useAsync } from '../../lib/hooks'
import { http, toApiError } from '../../lib/http'
import type { PagedResult } from '../../types/api'
import type { BoRubric, DotOjt, PhieuDanhGia, PhienOjt } from '../../types/models'

const { Text } = Typography

interface Props {
  loai: 'DN' | 'GV'
  open: boolean
  onClose: () => void
  onSaved: () => void
}

/**
 * Chấm điểm dạng lưới theo đợt: chọn đợt + bộ rubric → hiện toàn bộ sinh viên của đợt
 * (đã được lọc theo quyền: mentor chỉ thấy phiên mình phụ trách bên DN, GV chỉ thấy SV mình hướng dẫn)
 * → nhập điểm từng tiêu chí cho nhiều SV rồi lưu một lần, thay vì chấm từng người một.
 * Thành phần nào thuộc vai trò nào thì người đó chấm: DN do mentor chấm, GV do giảng viên hướng dẫn chấm.
 */
export function ChamDiemLuoiModal({ loai, open, onClose, onSaved }: Props) {
  const { message } = AntdApp.useApp()
  const endpoint = loai === 'DN' ? '/danh-gia-thuc-tap' : '/danh-gia-san-pham'

  const [maDot, setMaDot] = useState<string | undefined>(undefined)
  const [maBo, setMaBo] = useState<string | undefined>(undefined)
  const [nhap, setNhap] = useState<Record<string, Record<string, number>>>({})
  const [dangLuu, setDangLuu] = useState(false)

  const dots = useAsync(
    () => (open ? http.get<PagedResult<DotOjt>>('/dot-ojt', { page: 1, pageSize: 100 }).then((r) => r.items) : Promise.resolve([] as DotOjt[])),
    [open],
  )

  const rubrics = useAsync(async () => {
    if (!open || !maDot) return [] as BoRubric[]
    const r = await http.get<PagedResult<BoRubric>>('/rubrics', { maDot, loai, trangThai: 'DangHoatDong', page: 1, pageSize: 20 })
    return r.items
  }, [open, maDot, loai])

  const rubricChon = maBo ?? rubrics.data?.[0]?.maBoRubric
  const boChon = rubrics.data?.find((b) => b.maBoRubric === rubricChon) ?? null
  const tieuChis = useMemo(() => [...(boChon?.tieuChis ?? [])].sort((a, b) => a.thuTu - b.thuTu), [boChon])

  const phien = useAsync(async () => {
    if (!open || !maDot) return [] as PhienOjt[]
    const res = await taiHetTheoTrang<PhienOjt>((page, pageSize) =>
      http.get<PagedResult<PhienOjt>>('/phien-ojt', { page, pageSize, maDot }),
    )
    return res.items.filter((p) => p.laPhienChinh)
  }, [open, maDot])

  const phieuTonTai = useAsync(async () => {
    if (!open || !maDot) return [] as PhieuDanhGia[]
    const res = await taiHetTheoTrang<PhieuDanhGia>((page, pageSize) =>
      http.get<PagedResult<PhieuDanhGia>>(endpoint, { page, pageSize, maDot }),
    )
    return res.items
  }, [open, maDot, endpoint])

  const phieuTheoPhien = useMemo(() => {
    const map = new Map<string, PhieuDanhGia>()
    for (const p of phieuTonTai.data ?? []) map.set(p.maPhien, p)
    return map
  }, [phieuTonTai.data])

  const giaTriO = (maPhien: string, maTieuChi: string): number | undefined => {
    const daNhap = nhap[maPhien]?.[maTieuChi]
    if (daNhap !== undefined) return daNhap
    const phieu = phieuTheoPhien.get(maPhien)
    return phieu?.diemChiTiet.find((d) => d.maTieuChi === maTieuChi)?.diem
  }

  const dongBiKhoa = (p: PhienOjt) => {
    const phieu = phieuTheoPhien.get(p.maPhien)
    return !!phieu && !!rubricChon && phieu.maBoRubric !== rubricChon
  }

  const luuTatCa = async () => {
    if (!maDot || !rubricChon || !boChon) {
      message.error('Chọn đợt và bộ rubric trước khi lưu.')
      return
    }
    const cacDong = (phien.data ?? []).filter((p) => !dongBiKhoa(p) && nhap[p.maPhien] && Object.keys(nhap[p.maPhien]).length > 0)
    if (!cacDong.length) {
      message.warning('Chưa nhập điểm cho sinh viên nào.')
      return
    }
    const thieu: string[] = []
    for (const p of cacDong) {
      for (const tc of tieuChis) {
        if (giaTriO(p.maPhien, tc.maTieuChi) === undefined) {
          thieu.push(`${p.hoTenSinhVien ?? p.maPhien}: thiếu điểm “${tc.tenTieuChi}”`)
        }
      }
    }
    if (thieu.length) {
      message.error(`Chưa lưu được — còn thiếu điểm: ${thieu.slice(0, 3).join('; ')}${thieu.length > 3 ? ` (+${thieu.length - 3})` : ''}`)
      return
    }

    setDangLuu(true)
    let thanhCong = 0
    let loiDau = ''
    try {
      for (const p of cacDong) {
        const diemChiTiet = tieuChis.map((tc) => ({
          maTieuChi: tc.maTieuChi,
          diem: giaTriO(p.maPhien, tc.maTieuChi) ?? 0,
        }))
        const phieuCu = phieuTheoPhien.get(p.maPhien)
        try {
          if (phieuCu) {
            await http.put(`${endpoint}/${phieuCu.maDanhGia}`, { maBoRubric: rubricChon, diemChiTiet })
          } else {
            await http.post(endpoint, { maPhien: p.maPhien, maBoRubric: rubricChon, diemChiTiet })
          }
          thanhCong++
        } catch (err) {
          if (!loiDau) loiDau = `${p.hoTenSinhVien ?? p.maPhien}: ${toApiError(err).message}`
        }
      }
    } finally {
      setDangLuu(false)
    }

    if (thanhCong > 0) {
      message.success(`Đã lưu điểm dạng lưới cho ${thanhCong} sinh viên${loiDau ? ' (có dòng lỗi — xem bên dưới)' : ''}`)
      onSaved()
    }
    if (loiDau) message.error(loiDau)
    if (thanhCong > 0 && !loiDau) onClose()
  }

  const columns: TableColumnsType<PhienOjt> = [
    {
      title: 'Sinh viên',
      key: 'sv',
      width: 210,
      fixed: 'left',
      render: (_, r) => (
        <div>
          <div style={{ fontWeight: 600 }}>{r.hoTenSinhVien ?? '—'}</div>
          <div className="ojt-muted">
            {r.maSoSinhVien ?? '—'} · {r.tenDoanhNghiep ?? '—'}
          </div>
          {dongBiKhoa(r) ? (
            <Tag color="gold">Đã chấm bộ rubric khác</Tag>
          ) : phieuTheoPhien.has(r.maPhien) ? (
            <Tag color="green">Đã có phiếu</Tag>
          ) : null}
        </div>
      ),
    },
    ...tieuChis.map((tc) => ({
      title: `${tc.tenTieuChi} (${tc.trongSo}%)`,
      key: tc.maTieuChi,
      width: 140,
      render: (_: unknown, r: PhienOjt) => (
        <InputNumber
          min={0}
          max={10}
          step={0.5}
          precision={1}
          style={{ width: 100 }}
          disabled={dongBiKhoa(r)}
          value={giaTriO(r.maPhien, tc.maTieuChi)}
          placeholder="0–10"
          onChange={(v) => {
            const so = v === null || v === undefined ? undefined : Number(v)
            setNhap((prev) => ({
              ...prev,
              [r.maPhien]: { ...prev[r.maPhien], [tc.maTieuChi]: so as number },
            }))
          }}
        />
      ),
    })),
  ]

  return (
    <Modal
      title={loai === 'DN' ? 'Chấm điểm quá trình (mentor) — dạng lưới theo đợt' : 'Chấm điểm sản phẩm (GV) — dạng lưới theo đợt'}
      open={open}
      onCancel={onClose}
      width="min(1150px, calc(100vw - 32px))"
      destroyOnHidden
      footer={[
        <Button key="dong" onClick={onClose}>
          Đóng
        </Button>,
        <Button key="luu" type="primary" loading={dangLuu} onClick={() => void luuTatCa()} disabled={!maDot || !rubricChon}>
          Lưu tất cả
        </Button>,
      ]}
    >
      <Space wrap style={{ marginBottom: 12 }}>
        <Select
          allowClear
          showSearch
          optionFilterProp="label"
          placeholder="Chọn đợt thực tập"
          style={{ minWidth: 300 }}
          value={maDot}
          onChange={(v) => {
            setMaDot(v)
            setMaBo(undefined)
            setNhap({})
          }}
          loading={dots.loading}
          options={(dots.data ?? []).map((d) => ({ value: d.maDot, label: d.tenDot }))}
        />
        <Select
          allowClear
          showSearch
          optionFilterProp="label"
          placeholder="Chọn bộ rubric"
          style={{ minWidth: 300 }}
          value={rubricChon}
          onChange={setMaBo}
          loading={rubrics.loading}
          disabled={!maDot}
          options={(rubrics.data ?? []).map((b) => ({ value: b.maBoRubric, label: `${b.tenBo} (${b.tongTrongSo}%)` }))}
        />
      </Space>

      {!maDot ? (
        <Text type="secondary">Chọn đợt để hiện toàn bộ sinh viên của đợt rồi nhập điểm từng tiêu chí cho nhiều người trên một bảng.</Text>
      ) : rubrics.loading || phien.loading ? (
        <Text type="secondary">Đang tải danh sách sinh viên của đợt…</Text>
      ) : !boChon ? (
        <Alert type="warning" showIcon message="Đợt này chưa có bộ rubric đang hoạt động cho loại chấm này. Tạo bộ rubric ở mục Bộ rubric trước." />
      ) : (phien.data ?? []).length === 0 ? (
        <Alert type="info" showIcon message="Đợt này chưa có phiên thực tập nào trong phạm vi của bạn." />
      ) : (
        <Table<PhienOjt>
          size="small"
          rowKey="maPhien"
          columns={columns}
          dataSource={phien.data ?? []}
          pagination={false}
          scroll={{ x: 210 + tieuChis.length * 145, y: 480 }}
          locale={{ emptyText: 'Chưa có sinh viên nào trong đợt' }}
        />
      )}
      <div style={{ marginTop: 8 }}>
        <Text type="secondary">
          Chỉ những dòng có chỉnh sửa mới được lưu; dòng đã có phiếu sẽ cập nhật điểm. Sinh viên đã chấm bằng bộ rubric
          khác bị khoá ô nhập.
        </Text>
      </div>
    </Modal>
  )
}
