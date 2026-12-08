import { DeleteOutlined, DownloadOutlined, ImportOutlined, ReloadOutlined } from '@ant-design/icons'
import {
  App as AntdApp,
  Button,
  Col,
  Drawer,
  Input,
  Popconfirm,
  Row,
  Select,
  Space,
  Tag,
  Tooltip,
} from 'antd'
import type { TableColumnsType } from 'antd'
import { useState } from 'react'
import { DataTable } from './DataTable'
import { ImportDangKyDotModal } from './ImportDangKyDotModal'
import { LOAI_HOC_PHAN, TRANG_THAI_DANG_KY, meta, optionsOf } from '../constants/labels'
import { xuatFilePhanCongThucTap } from '../lib/excelImportPhienOjt'
import { formatDateTime } from '../lib/format'
import { usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import type { PagedResult } from '../types/api'
import type { DangKyMon, DotOjt } from '../types/models'

interface Props {
  open: boolean
  dot: DotOjt | null
  onClose: () => void
  /** Gọi sau khi import/xoá để màn hình đợt tải lại số lượng đăng ký. */
  onChanged: () => void
}

/**
 * Danh sách sinh viên đã đăng ký học phần trong một đợt.
 * Giáo vụ import theo từng học phần (HKDN / TTTN) và xoá đăng ký sai.
 */
export function QuanLyDangKyMonDrawer({ open, dot, onClose, onChanged }: Props) {
  const { message } = AntdApp.useApp()
  const [loaiMon, setLoaiMon] = useState<string | undefined>(undefined)
  const [trangThai, setTrangThai] = useState<string | undefined>(undefined)
  const [tuKhoa, setTuKhoa] = useState('')
  const [openImport, setOpenImport] = useState(false)
  const [dangXuat, setDangXuat] = useState(false)

  const list = usePagedList<DangKyMon>(
    (page, pageSize) => {
      if (!dot) {
        return Promise.resolve<PagedResult<DangKyMon>>({
          items: [],
          page: 1,
          pageSize,
          totalItems: 0,
          totalPages: 0,
        })
      }

      return http.get<PagedResult<DangKyMon>>(`/dot-ojt/${dot.maDot}/dang-ky`, {
        page,
        pageSize,
        loaiMon,
        trangThai,
        tuKhoa: tuKhoa || undefined,
      })
    },
    [dot?.maDot, loaiMon, trangThai, tuKhoa],
    20,
  )

  const reload = () => {
    list.reload()
    onChanged()
  }

  const xoa = async (record: DangKyMon) => {
    try {
      await http.del(`/dot-ojt/${record.maDot}/dang-ky/${record.maDangKy}`)
      message.success('Đã xoá đăng ký học phần')
      reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  /**
   * Xuất Excel phân công: điền sẵn thông tin sinh viên + đợt, để trống doanh nghiệp/
   * địa chỉ/mentor (sinh viên điền) và giảng viên hướng dẫn (giáo vụ điền).
   */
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
        {
          tenDot: dot.tenDot,
          hocKy: dot.hocKy,
          namHoc: dot.namHoc,
          ngayBatDauThucTap: dot.ngayBatDauThucTap,
          ngayKetThucThucTap: dot.ngayKetThucThucTap,
        },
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
    <Drawer
      open={open}
      onClose={onClose}
      width={1000}
      title={`Đăng ký học phần${dot ? ` — ${dot.tenDot}` : ''}`}
      destroyOnHidden
      extra={
        <Space wrap>
          <Button icon={<ReloadOutlined />} onClick={reload}>
            Làm mới
          </Button>
          <Button icon={<DownloadOutlined />} loading={dangXuat} onClick={() => void xuatPhanCong()}>
            Xuất Excel phân công
          </Button>
          <Button type="primary" icon={<ImportOutlined />} onClick={() => setOpenImport(true)}>
            Import danh sách
          </Button>
        </Space>
      }
    >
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
    </Drawer>
  )
}
