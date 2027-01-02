import { ArrowLeftOutlined, DeleteOutlined, DownloadOutlined, ImportOutlined, ReloadOutlined } from '@ant-design/icons'
import { App as AntdApp, Button, Col, Input, Popconfirm, Row, Select, Space, Tag, Tooltip } from 'antd'
import type { TableColumnsType } from 'antd'
import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { DataTable } from '../components/DataTable'
import { ImportDangKyDotModal } from '../components/ImportDangKyDotModal'
import { PageHeader } from '../components/PageHeader'
import { LOAI_HOC_PHAN, TRANG_THAI_DANG_KY, meta, optionsOf } from '../constants/labels'
import { xuatFilePhanCongThucTap } from '../lib/excelImportPhienOjt'
import { formatDateTime } from '../lib/format'
import { usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import type { PagedResult } from '../types/api'
import type { DangKyMon, DotOjt } from '../types/models'

/** Trang riêng: danh sách sinh viên đã đăng ký học phần trong một đợt (thay thế Drawer bên phải). */
export function DangKyMonDotPage() {
  const { maDot } = useParams<{ maDot: string }>()
  const navigate = useNavigate()
  const { message } = AntdApp.useApp()
  const [dot, setDot] = useState<DotOjt | null>(null)
  const [loaiMon, setLoaiMon] = useState<string | undefined>(undefined)
  const [trangThai, setTrangThai] = useState<string | undefined>(undefined)
  const [tuKhoa, setTuKhoa] = useState('')
  const [openImport, setOpenImport] = useState(false)
  const [dangXuat, setDangXuat] = useState(false)

  useEffect(() => {
    if (!maDot) return
    let huy = false
    http
      .get<DotOjt>(`/dot-ojt/${maDot}`)
      .then((data) => {
        if (!huy) setDot(data)
      })
      .catch((err) => message.error(toApiError(err).message))
    return () => {
      huy = true
    }
  }, [maDot, message])

  const list = usePagedList<DangKyMon>(
    (page, pageSize) =>
      http.get<PagedResult<DangKyMon>>(`/dot-ojt/${maDot}/dang-ky`, {
        page,
        pageSize,
        loaiMon,
        trangThai,
        tuKhoa: tuKhoa || undefined,
      }),
    [maDot, loaiMon, trangThai, tuKhoa],
    20,
  )

  const reload = () => list.reload()

  const xoa = async (record: DangKyMon) => {
    try {
      await http.del(`/dot-ojt/${record.maDot}/dang-ky/${record.maDangKy}`)
      message.success('Đã xoá đăng ký học phần')
      reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  /** Xuất Excel phân công: điền sẵn thông tin sinh viên + đợt để giáo vụ/mentor điền tiếp. */
  const xuatPhanCong = async () => {
    if (!dot) return
    setDangXuat(true)
    try {
      const tatCa: DangKyMon[] = []
      let page = 1
      let totalPages = 1
      while (page <= totalPages) {
        const data = await http.get<PagedResult<DangKyMon>>(`/dot-ojt/${dot.maDot}/dang-ky`, {
          page,
          pageSize: 200,
          trangThai: 'DaDangKy',
        })
        tatCa.push(...data.items)
        totalPages = data.totalPages
        page += 1
      }

      if (!tatCa.length) {
        message.warning('Đợt chưa có sinh viên đăng ký học phần nào để xuất phân công.')
        return
      }

      await xuatFilePhanCongThucTap(
        { tenDot: dot.tenDot, hocKy: dot.hocKy, namHoc: dot.namHoc },
        tatCa.map((dangKy) => ({
          hoTen: dangKy.hoTen,
          maSoSinhVien: dangKy.maSoSinhVien,
          lop: dangKy.lop,
          email: dangKy.email,
        })),
      )
      message.success(`Đã xuất file phân công ${tatCa.length} sinh viên.`)
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setDangXuat(false)
    }
  }

  const columns: TableColumnsType<DangKyMon> = [
    {
      title: 'Sinh viên',
      key: 'sinhVien',
      width: 230,
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTen}</div>
          <div className="ojt-muted">
            {record.maSoSinhVien}
            {record.lop ? ` · ${record.lop}` : ''}
          </div>
        </div>
      ),
    },
    { title: 'Khoa', dataIndex: 'khoa', width: 190, render: (value: string | null) => value || '—' },
    { title: 'Ngành học', dataIndex: 'nganhHoc', width: 190, render: (value: string | null) => value || '—' },
    {
      title: 'Học phần',
      key: 'hocPhan',
      width: 230,
      render: (_, record) => (
        <Space direction="vertical" size={2}>
          <Tag color={meta(LOAI_HOC_PHAN, record.loaiMon).color}>
            {meta(LOAI_HOC_PHAN, record.loaiMon).label}
          </Tag>
          <span>{record.tenHocPhan}</span>
          {record.maQldt ? (
            <span className="ojt-muted" style={{ fontSize: 12 }}>
              Mã QLDT {record.maQldt}
            </span>
          ) : null}
        </Space>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 120,
      render: (value: string) => (
        <Tag color={meta(TRANG_THAI_DANG_KY, value).color}>{meta(TRANG_THAI_DANG_KY, value).label}</Tag>
      ),
    },
    {
      title: 'Ngày đăng ký',
      dataIndex: 'ngayDangKy',
      width: 150,
      render: (value: string) => formatDateTime(value),
    },
    {
      title: '',
      key: 'actions',
      width: 60,
      render: (_, record) => (
        <Popconfirm
          title="Xoá đăng ký học phần?"
          description="Sinh viên có thể được import lại vào học phần khác sau khi xoá."
          okText="Xoá"
          cancelText="Hủy"
          onConfirm={() => void xoa(record)}
        >
          <Tooltip title="Xoá đăng ký">
            <Button size="small" danger icon={<DeleteOutlined />} />
          </Tooltip>
        </Popconfirm>
      ),
    },
  ]

  return (
    <div>
      <PageHeader
        breadcrumb={[
          { label: 'Đợt thực tập', href: '/dot-ojt' },
          { label: 'Đăng ký học phần' },
        ]}
        title={`Đăng ký học phần${dot ? ` — ${dot.tenDot}` : ''}`}
        description={`Quản lý danh sách sinh viên đã đăng ký học phần trong đợt${dot?.maQldt ? ` — Mã QLDT ${dot.maQldt}` : ''}. Mỗi đợt 1 học phần; 1 sinh viên có thể đăng ký nhiều đợt khác nhau (HKDN / TTTN / TTCM) trong cùng học kỳ, mỗi đợt gán GVHD riêng. File Excel import bắt buộc có đúng Mã môn (Mã QLDT) của học phần.`}
        actions={
          <>
            <Button icon={<ArrowLeftOutlined />} onClick={() => navigate('/dot-ojt')}>
              Về danh sách đợt
            </Button>
            <Button icon={<ReloadOutlined />} onClick={reload}>
              Làm mới
            </Button>
            <Button icon={<DownloadOutlined />} loading={dangXuat} onClick={() => void xuatPhanCong()}>
              Xuất Excel phân công
            </Button>
            <Button type="primary" icon={<ImportOutlined />} onClick={() => setOpenImport(true)}>
              Import danh sách
            </Button>
          </>
        }
      />

      <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
        <Col xs={24} sm={8}>
          <Input.Search
            placeholder="MSSV, họ tên, lớp…"
            allowClear
            onSearch={(value) => setTuKhoa(value.trim())}
          />
        </Col>
        <Col xs={12} sm={8}>
          <Select
            allowClear
            placeholder="Loại học phần"
            style={{ width: '100%' }}
            value={loaiMon}
            onChange={setLoaiMon}
            options={optionsOf(LOAI_HOC_PHAN)}
          />
        </Col>
        <Col xs={12} sm={8}>
          <Select
            allowClear
            placeholder="Trạng thái"
            style={{ width: '100%' }}
            value={trangThai}
            onChange={setTrangThai}
            options={optionsOf(TRANG_THAI_DANG_KY)}
          />
        </Col>
      </Row>

      <DataTable
        list={list}
        columns={columns}
        rowKey="maDangKy"
        scrollX={1100}
        emptyText="Chưa có sinh viên đăng ký học phần nào trong đợt"
      />

      <ImportDangKyDotModal
        open={openImport && Boolean(dot)}
        dot={dot}
        onClose={() => setOpenImport(false)}
        onDone={reload}
      />
    </div>
  )
}
