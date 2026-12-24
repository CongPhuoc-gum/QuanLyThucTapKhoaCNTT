import {
  DeleteOutlined,
  DownloadOutlined,
  EditOutlined,
  ImportOutlined,
  InboxOutlined,
  KeyOutlined,
  LockOutlined,
  PlusOutlined,
  ReloadOutlined,
  UnlockOutlined,
} from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Card,
  Checkbox,
  Col,
  DatePicker,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Progress,
  Row,
  Select,
  Space,
  Table,
  Tag,
  Tooltip,
  Typography,
  Upload,
} from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs from 'dayjs'
import { useRef, useState } from 'react'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { TRANG_THAI_NGUOI_DUNG, VAI_TRO, VAI_TRO_NOI_BO, VAI_TRO_NOI_BO_OPTIONS, VAI_TRO_OPTIONS, optionsOf } from '../constants/labels'
import {
  NHAN_VAI_TRO_IMPORT,
  SO_DONG_IMPORT_TOI_DA,
  docFileNguoiDung,
  taiFileMauNguoiDung,
  taoPayloadNguoiDung,
  xuatKetQuaImport,
  type DongNguoiDungImport,
  type KetQuaDocExcel,
} from '../lib/excelImport'
import { formatDate } from '../lib/format'
import { usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { taiDoanhNghiepOptions, useDoanhNghiepOptions } from '../lib/lookups'
import { R } from '../layout/navigation'
import type { ImportKetQua, PagedResult } from '../types/api'
import type { NguoiDung } from '../types/models'

const { Text, Paragraph } = Typography

interface HoSoFormValues {
  maSoSinhVien?: string
  lop?: string
  khoa?: string
  nganhHoc?: string
  heDaoTao?: string
  diemTichLuy?: number | null
  maSoGiangVien?: string
  hocVi?: string
  boMon?: string
  chuyenMon?: string
  soSinhVienToiDa?: number | null
  maSoCanBo?: string
  boPhan?: string
  chucVu?: string
  maDoanhNghiep?: string
  chucDanh?: string
  soSinhVienHuongDanToiDa?: number | null
  vaiTroNoiBo?: string
}

interface NguoiDungFormValues {
  hoTen: string
  email: string
  vaiTro: string
  /** Vai trò phụ (kiêm nhiệm): LanhDaoKhoa | TrungKhoa | TrungBoMon. */
  vaiTroPhu?: string
  soDienThoai?: string
  gioiTinh?: string
  ngaySinh?: dayjs.Dayjs | null
  cccd?: string
  diaChiThuongTru?: string
  matKhau?: string
  hoSo?: HoSoFormValues
}

/** Quản lý tài khoản người dùng (P1.4–P1.7): cấp mới, sửa, khóa, mở khóa, import hàng loạt. */
export function NguoiDungPage() {
  const { message } = AntdApp.useApp()
  const { hasRole } = useAuth()
  const laAdmin = hasRole(R.Admin)

  const [vaiTro, setVaiTro] = useState<string | undefined>(undefined)
  const [trangThai, setTrangThai] = useState<string | undefined>(undefined)
  const [tuKhoa, setTuKhoa] = useState('')
  const [phaiDoiMatKhau, setPhaiDoiMatKhau] = useState<string>('')

  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<NguoiDung | null>(null)
  const [saving, setSaving] = useState(false)
  const [form] = Form.useForm<NguoiDungFormValues>()
  const vaiTroDangChon = Form.useWatch('vaiTro', form)

  const [lockTarget, setLockTarget] = useState<NguoiDung | null>(null)
  const [lockForm] = Form.useForm<{ lyDo: string }>()

  const [passwordResult, setPasswordResult] = useState<{
    email: string
    matKhau: string
    phaiDoi: boolean
  } | null>(null)

  const [importOpen, setImportOpen] = useState(false)
  const [importFile, setImportFile] = useState<{ ten: string; ketQua: KetQuaDocExcel } | null>(null)
  const [importDaGui, setImportDaGui] = useState<DongNguoiDungImport[]>([])
  const [importKetQua, setImportKetQua] = useState<ImportKetQua | null>(null)
  const [boQuaDaTonTai, setBoQuaDaTonTai] = useState(true)
  const [dangDocFile, setDangDocFile] = useState(false)
  const [dangTaiMau, setDangTaiMau] = useState(false)

  const doanhNghieps = useDoanhNghiepOptions(formOpen || importOpen)

  const list = usePagedList<NguoiDung>(
    (page, pageSize) =>
      http.get<PagedResult<NguoiDung>>('/nguoi-dung', {
        page,
        pageSize,
        vaiTro,
        trangThai,
        tuKhoa: tuKhoa || undefined,
        phaiDoiMatKhau: phaiDoiMatKhau === '' ? undefined : phaiDoiMatKhau === 'true',
      }),
    [vaiTro, trangThai, tuKhoa, phaiDoiMatKhau],
  )

  const openCreate = () => {
    setEditing(null)
    form.resetFields()
    form.setFieldsValue({ vaiTro: R.SinhVien, hoSo: {} })
    setFormOpen(true)
  }

  const openEdit = (record: NguoiDung) => {
    setEditing(record)
    form.setFieldsValue({
      hoTen: record.hoTen,
      email: record.email,
      vaiTro: record.vaiTro,
      vaiTroPhu: record.vaiTroPhu ?? undefined,
      soDienThoai: record.soDienThoai ?? undefined,
      ngaySinh: record.ngaySinh ? dayjs(record.ngaySinh) : null,
      cccd: record.cccd ?? undefined,
      hoSo: {
        maSoSinhVien: record.hoSo?.maSoSinhVien ?? undefined,
        lop: record.hoSo?.lop ?? undefined,
        khoa: record.hoSo?.khoa ?? undefined,
        nganhHoc: record.hoSo?.nganhHoc ?? undefined,
        heDaoTao: record.hoSo?.heDaoTao ?? undefined,
        diemTichLuy: record.hoSo?.diemTichLuy ?? null,
        maSoGiangVien: record.hoSo?.maSoGiangVien ?? undefined,
        hocVi: record.hoSo?.hocVi ?? undefined,
        boMon: record.hoSo?.boMon ?? undefined,
        chuyenMon: record.hoSo?.chuyenMon ?? undefined,
        soSinhVienToiDa: record.hoSo?.soSinhVienToiDa ?? null,
        maSoCanBo: record.hoSo?.maSoCanBo ?? undefined,
        boPhan: record.hoSo?.boPhan ?? undefined,
        chucVu: record.hoSo?.chucVu ?? undefined,
        maDoanhNghiep: record.hoSo?.maDoanhNghiep ?? undefined,
        chucDanh: record.hoSo?.chucDanh ?? undefined,
        vaiTroNoiBo: record.hoSo?.vaiTroNoiBo ?? undefined,
      },
    })
    setFormOpen(true)
  }

  const submit = async (values: NguoiDungFormValues) => {
    const hoSo = {
      maSoSinhVien: values.hoSo?.maSoSinhVien?.trim() || null,
      lop: values.hoSo?.lop?.trim() || null,
      khoa: values.hoSo?.khoa?.trim() || null,
      nganhHoc: values.hoSo?.nganhHoc?.trim() || null,
      heDaoTao: values.hoSo?.heDaoTao?.trim() || null,
      diemTichLuy: values.hoSo?.diemTichLuy ?? null,
      maSoGiangVien: values.hoSo?.maSoGiangVien?.trim() || null,
      hocVi: values.hoSo?.hocVi?.trim() || null,
      boMon: values.hoSo?.boMon?.trim() || null,
      chuyenMon: values.hoSo?.chuyenMon?.trim() || null,
      soSinhVienToiDa: values.hoSo?.soSinhVienToiDa ?? null,
      maSoCanBo: values.hoSo?.maSoCanBo?.trim() || null,
      boPhan: values.hoSo?.boPhan?.trim() || null,
      chucVu: values.hoSo?.chucVu?.trim() || null,
      maDoanhNghiep: values.hoSo?.maDoanhNghiep || null,
      chucDanh: values.hoSo?.chucDanh?.trim() || null,
      soSinhVienHuongDanToiDa: values.hoSo?.soSinhVienHuongDanToiDa ?? null,
      vaiTroNoiBo: values.hoSo?.vaiTroNoiBo || null,
    }

    setSaving(true)
    try {
      if (editing) {
        await http.put(`/nguoi-dung/${editing.maNguoiDung}`, {
          hoTen: values.hoTen.trim(),
          // Chỉ Admin đổi được vai trò chính (backend kiểm tra); để nguyên khi không đổi.
          vaiTro: values.vaiTro || undefined,
          // Chuỗi rỗng = bỏ hết vai trò phụ; null = giữ nguyên.
          vaiTroPhu: values.vaiTroPhu ?? '',
          soDienThoai: values.soDienThoai?.trim() || null,
          gioiTinh: values.gioiTinh?.trim() || null,
          ngaySinh: values.ngaySinh ? values.ngaySinh.format('YYYY-MM-DD') : null,
          diaChiThuongTru: values.diaChiThuongTru?.trim() || null,
          hoSo,
        })
        message.success('Đã cập nhật người dùng')
      } else {
        const data = await http.post<{
          maNguoiDung: string
          email: string
          matKhauBanDau: string | null
          phaiDoiMatKhau: boolean
        }>('/nguoi-dung', {
          hoTen: values.hoTen.trim(),
          email: values.email.trim(),
          vaiTro: values.vaiTro,
          vaiTroPhu: values.vaiTroPhu || null,
          soDienThoai: values.soDienThoai?.trim() || null,
          gioiTinh: values.gioiTinh?.trim() || null,
          ngaySinh: values.ngaySinh ? values.ngaySinh.format('YYYY-MM-DD') : null,
          cccd: values.cccd?.trim() || null,
          diaChiThuongTru: values.diaChiThuongTru?.trim() || null,
          matKhau: values.matKhau?.trim() || null,
          hoSo,
        })
        setPasswordResult({
          email: data.email,
          matKhau: data.matKhauBanDau ?? '(xem cấu hình)',
          phaiDoi: data.phaiDoiMatKhau,
        })
        message.success('Đã cấp tài khoản')
      }
      setFormOpen(false)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const submitLock = async (values: { lyDo: string }) => {
    if (!lockTarget) return
    setSaving(true)
    try {
      await http.patch(`/nguoi-dung/${lockTarget.maNguoiDung}/khoa`, { lyDo: values.lyDo.trim() })
      message.success('Đã khóa tài khoản')
      setLockTarget(null)
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const moKhoa = async (record: NguoiDung) => {
    try {
      await http.patch(`/nguoi-dung/${record.maNguoiDung}/mo-khoa`)
      message.success('Đã mở khóa tài khoản')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const datLaiMatKhau = async (record: NguoiDung) => {
    try {
      const data = await http.post<{
        email: string
        matKhauBanDau: string | null
        phaiDoiMatKhau: boolean
      }>(`/nguoi-dung/${record.maNguoiDung}/dat-lai-mat-khau`)
      setPasswordResult({
        email: data.email,
        matKhau: data.matKhauBanDau ?? '(xem cấu hình)',
        phaiDoi: data.phaiDoiMatKhau,
      })
      message.success('Đã đặt lại mật khẩu về mặc định')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const remove = async (record: NguoiDung) => {
    try {
      await http.del(`/nguoi-dung/${record.maNguoiDung}`)
      message.success('Đã xóa tài khoản')
      list.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const moImport = () => {
    setImportFile(null)
    setImportDaGui([])
    setImportKetQua(null)
    setBoQuaDaTonTai(true)
    setImportOpen(true)
  }

  const taiMau = async () => {
    setDangTaiMau(true)
    try {
      await taiFileMauNguoiDung()
      message.success('Đã tải file mẫu. Điền dữ liệu vào sheet “Tai khoan” rồi tải lên lại.')
    } catch {
      message.error('Không tạo được file mẫu. Thử lại hoặc dùng trình duyệt khác.')
    } finally {
      setDangTaiMau(false)
    }
  }

  const docFile = async (file: File) => {
    if (!/\.xlsx$/i.test(file.name)) {
      message.error('Chỉ hỗ trợ file Excel .xlsx (Excel 2007 trở lên).')
      return
    }
    if (file.size > 5 * 1024 * 1024) {
      message.error('File tối đa 5MB.')
      return
    }
    setDangDocFile(true)
    setImportKetQua(null)
    setImportDaGui([])
    try {
      // Modal vừa mở thì lookup có thể chưa xong — tải trực tiếp để không báo sai
      // "không tìm thấy doanh nghiệp" cho dòng Nhân viên DN.
      let danhSachDoanhNghiep = doanhNghieps.data
      if (!danhSachDoanhNghiep) {
        try {
          danhSachDoanhNghiep = await taiDoanhNghiepOptions()
        } catch {
          message.error('Không tải được danh sách doanh nghiệp. Thử lại sau.')
          return
        }
      }
      const ketQua = await docFileNguoiDung(file, danhSachDoanhNghiep)
      setImportFile({ ten: file.name, ketQua })
      const soLoi = ketQua.dong.filter((dong) => dong.loi.length).length
      if (ketQua.loiFile.length) {
        message.error(ketQua.loiFile[0])
      } else if (soLoi) {
        message.warning(`Đã đọc ${ketQua.dong.length} dòng, có ${soLoi} dòng cần sửa.`)
      } else {
        message.success(`Đã đọc ${ketQua.dong.length} dòng hợp lệ.`)
      }
    } catch {
      setImportFile(null)
      message.error('Không đọc được file Excel. Kiểm tra lại định dạng file.')
    } finally {
      setDangDocFile(false)
    }
  }

  const dongHopLe = importFile?.ketQua.dong.filter((dong) => !dong.loi.length) ?? []
  const soDongLoi = (importFile?.ketQua.dong.length ?? 0) - dongHopLe.length
  const nhieuSheetTrongFile = new Set(importFile?.ketQua.dong.map((dong) => dong.sheet) ?? []).size > 1

  /** Backend đánh số theo danh sách đã gửi; đổi lại thành số dòng thật trong file Excel. */
  const hienThiLoiImport = (danhSachLoi: string[]) => {
    const nhieuSheet = new Set(importDaGui.map((dong) => dong.sheet)).size > 1
    return danhSachLoi.map((thongBao) => {
      const khop = /^Dòng (\d+):\s*(.*)$/.exec(thongBao)
      if (!khop) return thongBao
      const dongGui = importDaGui[Number(khop[1]) - 1]
      if (!dongGui) return thongBao
      return nhieuSheet
        ? `Dòng ${dongGui.dong} (${dongGui.sheet}): ${khop[2]}`
        : `Dòng ${dongGui.dong} (Excel): ${khop[2]}`
    })
  }

  const lamLaiImport = () => {
    setImportFile(null)
    setImportDaGui([])
    setImportKetQua(null)
  }

  const [importTienDo, setImportTienDo] = useState<{ daGui: number; tong: number } | null>(null)
  const importHuyRef = useRef(false)

  const submitImport = async () => {
    if (!importFile || !dongHopLe.length) {
      message.error('Chưa có dòng hợp lệ để import.')
      return
    }
    // Import theo lô 100 dòng/lần để hiển thị tiến độ và hủy được giữa chừng;
    // backend vẫn báo kết quả từng lô, frontend gộp thành một báo cáo cuối.
    const KICH_THUOC_LO = 100
    importHuyRef.current = false
    setSaving(true)
    setImportTienDo({ daGui: 0, tong: dongHopLe.length })
    let thanhCong = 0
    let thatBai = 0
    let boQua = 0
    const loiGop: string[] = []
    const daBoQuaGop: string[] = []
    try {
      for (let i = 0; i < dongHopLe.length; i += KICH_THUOC_LO) {
        if (importHuyRef.current) {
          message.warning(`Đã hủy import sau ${i} dòng đầu. Phần đã nhập được giữ nguyên.`)
          break
        }
        const lo = dongHopLe.slice(i, i + KICH_THUOC_LO)
        const data = await http.post<ImportKetQua>(
          '/nguoi-dung/import',
          {
            tenFile: importFile.ten,
            danhSach: lo.map(taoPayloadNguoiDung),
            boQuaDaTonTai,
          },
          { timeout: 180_000 },
        )
        thanhCong += data.thanhCong
        thatBai += data.thatBai
        boQua += data.boQua
        loiGop.push(...data.loi)
        daBoQuaGop.push(...data.daBoQua)
        setImportTienDo({ daGui: Math.min(dongHopLe.length, i + KICH_THUOC_LO), tong: dongHopLe.length })
      }
      const data: ImportKetQua = {
        maLanImport: '',
        tongSoDong: dongHopLe.length,
        thanhCong,
        thatBai,
        boQua,
        loi: loiGop,
        daBoQua: daBoQuaGop,
      }
      setImportKetQua(data)
      setImportDaGui(dongHopLe)
      setImportTienDo(null)
      if (data.thanhCong > 0) {
        const boQua = data.boQua > 0 ? `, bỏ qua ${data.boQua} tài khoản đã có` : ''
        message.success(`Import xong: ${data.thanhCong} thành công, ${data.thatBai} lỗi${boQua}`)
        list.reload()
      } else if (data.boQua > 0) {
        message.info(`Không có tài khoản mới — ${data.boQua} tài khoản đã tồn tại được giữ nguyên.`)
      } else {
        message.warning(`Không tạo được tài khoản nào — ${data.thatBai} dòng lỗi.`)
      }
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const columns: TableColumnsType<NguoiDung> = [
    {
      title: 'Người dùng',
      key: 'nguoiDung',
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTen}</div>
          <div className="ojt-muted">{record.email}</div>
        </div>
      ),
    },
    {
      title: 'Vai trò',
      dataIndex: 'vaiTro',
      width: 140,
      render: (value: string, record) => (
        <Space direction="vertical" size={2}>
          <StatusTag map={VAI_TRO} value={value} />
          {record.vaiTroPhu
            ? record.vaiTroPhu
                .split(',')
                .map((vaiTroPhu) => vaiTroPhu.trim())
                .filter(Boolean)
                .map((vaiTroPhu) => (
                  <StatusTag key={vaiTroPhu} map={VAI_TRO} value={vaiTroPhu} />
                ))
            : null}
          {value === R.NhanVienDN && record.hoSo?.vaiTroNoiBo ? (
            <StatusTag map={VAI_TRO_NOI_BO} value={record.hoSo.vaiTroNoiBo} />
          ) : null}
        </Space>
      ),
    },
    {
      title: 'Mã hồ sơ',
      key: 'maHoSo',
      width: 120,
      render: (_, record) => (
        <div style={{ fontSize: 12 }}>
          {record.hoSo?.maSoSinhVien ? <div>MSSV: {record.hoSo.maSoSinhVien}</div> : null}
          {record.hoSo?.maSoGiangVien ? <div>MSCB: {record.hoSo.maSoGiangVien}</div> : null}
          {record.hoSo?.maSoCanBo ? <div>MSCB: {record.hoSo.maSoCanBo}</div> : null}
          {record.hoSo?.tenDoanhNghiep ? <div>{record.hoSo.tenDoanhNghiep}</div> : null}
        </div>
      ),
    },
    { title: 'Điện thoại', dataIndex: 'soDienThoai', width: 100, render: (v: string | null) => v ?? '—' },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 115,
      render: (value: string) => <StatusTag map={TRANG_THAI_NGUOI_DUNG} value={value} />,
    },
    {
      title: 'Cấp tài khoản',
      key: 'capTaiKhoan',
      width: 135,
      render: (_, record) => (
        <div>
          <div>{formatDate(record.ngayCapTaiKhoan)}</div>
          {record.phaiDoiMatKhau ? (
            <Tag color="gold" style={{ marginTop: 4 }}>
              Chưa đổi MK
            </Tag>
          ) : (
            <Tag color="green" style={{ marginTop: 4 }}>
              Đã đổi MK
            </Tag>
          )}
        </div>
      ),
    },
    {
      title: '',
      key: 'actions',
      width: 180,
      render: (_, record) => (
        <Space wrap>
          <Tooltip title="Sửa thông tin">
            <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(record)} />
          </Tooltip>
          {record.trangThai === 'HoatDong' ? (
            <Tooltip title="Khóa tài khoản">
              <Button
                size="small"
                danger
                icon={<LockOutlined />}
                onClick={() => {
                  lockForm.setFieldsValue({ lyDo: '' })
                  setLockTarget(record)
                }}
              />
            </Tooltip>
          ) : (
            <Tooltip title="Mở khóa tài khoản">
              <Button size="small" icon={<UnlockOutlined />} onClick={() => void moKhoa(record)} />
            </Tooltip>
          )}
          <Popconfirm
            title="Đặt lại mật khẩu?"
            description="Mật khẩu sẽ trở về mật khẩu mặc định của hệ thống."
            okText="Đặt lại"
            cancelText="Hủy"
            onConfirm={() => void datLaiMatKhau(record)}
          >
            <Tooltip title="Đặt lại mật khẩu">
              <Button size="small" icon={<KeyOutlined />} />
            </Tooltip>
          </Popconfirm>
          <Popconfirm title="Xóa tài khoản?" okText="Xóa" cancelText="Hủy" onConfirm={() => void remove(record)}>
            <Tooltip title="Xóa tài khoản">
              <Button size="small" danger icon={<DeleteOutlined />} />
            </Tooltip>
          </Popconfirm>
        </Space>
      ),
    },
  ]

  const isSinhVien = vaiTroDangChon === R.SinhVien
  const isGiangVien = vaiTroDangChon === R.GiangVien
  const isGiaoVu = vaiTroDangChon === R.GiaoVu
  const isNhanVien = vaiTroDangChon === R.NhanVienDN

  return (
    <div>
      <PageHeader
        title="Tài khoản người dùng"
        description="Cấp lẻ cho từng người hoặc import hàng loạt từ Excel (cả lớp, cả khoa); mật khẩu ban đầu giống nhau cho mọi tài khoản."
        actions={
          <Space wrap>
            <Button icon={<ReloadOutlined />} onClick={list.reload}>
              Làm mới
            </Button>
            <Tooltip title="Dành cho danh sách lớp/khoa: tải file mẫu .xlsx, điền dữ liệu rồi import hàng loạt">
              <Button icon={<ImportOutlined />} onClick={moImport}>
                Import từ Excel
              </Button>
            </Tooltip>
            <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
              Cấp tài khoản
            </Button>
          </Space>
        }
      />

      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 16 }}
        message="Cấp tài khoản cho cả lớp/khoa nên dùng “Import từ Excel”"
        description="Tải file mẫu, điền theo vai trò, tải lên để xem trước rồi import. Dòng lỗi được báo đúng số dòng Excel và bỏ qua, các dòng hợp lệ vẫn được tạo."
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={12} md={7}>
            <Input.Search placeholder="Họ tên, email, mã số…" allowClear onSearch={setTuKhoa} />
          </Col>
          <Col xs={12} sm={6} md={5}>
            <Select
              allowClear
              placeholder="Vai trò"
              style={{ width: '100%' }}
              value={vaiTro}
              onChange={setVaiTro}
              options={VAI_TRO_OPTIONS}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Select
              allowClear
              placeholder="Trạng thái"
              style={{ width: '100%' }}
              value={trangThai}
              onChange={setTrangThai}
              options={optionsOf(TRANG_THAI_NGUOI_DUNG)}
            />
          </Col>
          <Col xs={12} sm={6} md={4}>
            <Select
              style={{ width: '100%' }}
              value={phaiDoiMatKhau}
              onChange={setPhaiDoiMatKhau}
              options={[
                { value: '', label: 'Mọi mật khẩu' },
                { value: 'true', label: 'Chưa đổi MK' },
                { value: 'false', label: 'Đã đổi MK' },
              ]}
            />
          </Col>
          <Col>
            <Tag color="blue">Tổng: {list.total}</Tag>
          </Col>
        </Row>

        <DataTable
          list={list}
          columns={columns}
          rowKey="maNguoiDung"
          scrollX={1000}
          emptyText="Chưa có người dùng"
          renderMobileCard={(r) => (
            <div>
              <div style={{ fontWeight: 600 }}>{r.hoTen}</div>
              <div className="ojt-muted">{r.email}</div>
              <Space wrap style={{ marginTop: 6 }}>
                <StatusTag map={VAI_TRO} value={r.vaiTro} />
                {(r.vaiTroPhu ?? '')
                  .split(',')
                  .map((v) => v.trim())
                  .filter(Boolean)
                  .map((v) => (
                    <StatusTag key={v} map={VAI_TRO} value={v} />
                  ))}
                {r.vaiTro === R.NhanVienDN && r.hoSo?.vaiTroNoiBo ? (
                  <StatusTag map={VAI_TRO_NOI_BO} value={r.hoSo.vaiTroNoiBo} />
                ) : null}
                <StatusTag map={TRANG_THAI_NGUOI_DUNG} value={r.trangThai} />
              </Space>
              <div className="ojt-muted" style={{ marginTop: 4 }}>
                {r.hoSo?.maSoSinhVien ? `MSSV: ${r.hoSo.maSoSinhVien} · ` : ''}
                {r.hoSo?.maSoGiangVien ? `MSCB: ${r.hoSo.maSoGiangVien} · ` : ''}
                {r.hoSo?.maSoCanBo ? `MSCB: ${r.hoSo.maSoCanBo} · ` : ''}
                {r.hoSo?.tenDoanhNghiep ? `${r.hoSo.tenDoanhNghiep} · ` : ''}
                {r.soDienThoai ?? '—'}
              </div>
              <div className="ojt-muted" style={{ fontSize: 12 }}>
                Cấp: {formatDate(r.ngayCapTaiKhoan)} · {r.phaiDoiMatKhau ? 'Chưa đổi MK' : 'Đã đổi MK'}
              </div>
              <Space wrap style={{ marginTop: 8 }}>
                <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(r)}>
                  Sửa
                </Button>
                {r.trangThai === 'HoatDong' ? (
                  <Button
                    size="small"
                    danger
                    icon={<LockOutlined />}
                    onClick={() => {
                      lockForm.setFieldsValue({ lyDo: '' })
                      setLockTarget(r)
                    }}
                  >
                    Khóa
                  </Button>
                ) : (
                  <Button size="small" icon={<UnlockOutlined />} onClick={() => void moKhoa(r)}>
                    Mở khóa
                  </Button>
                )}
                <Popconfirm
                  title="Đặt lại mật khẩu?"
                  description="Mật khẩu sẽ trở về mật khẩu mặc định của hệ thống."
                  okText="Đặt lại"
                  cancelText="Hủy"
                  onConfirm={() => void datLaiMatKhau(r)}
                >
                  <Button size="small" icon={<KeyOutlined />}>
                    Đặt lại MK
                  </Button>
                </Popconfirm>
                <Popconfirm title="Xóa tài khoản?" okText="Xóa" cancelText="Hủy" onConfirm={() => void remove(r)}>
                  <Button size="small" danger icon={<DeleteOutlined />}>
                    Xóa
                  </Button>
                </Popconfirm>
              </Space>
            </div>
          )}
        />
      </Card>

      <Modal
        open={formOpen}
        title={editing ? 'Cập nhật người dùng' : 'Cấp tài khoản mới'}
        okText="Lưu"
        cancelText="Hủy"
        width={"min(860px, calc(100vw - 32px))"}
        confirmLoading={saving}
        onCancel={() => setFormOpen(false)}
        onOk={() => form.submit()}
        forceRender
      >
        <Form<NguoiDungFormValues> form={form} layout="vertical" onFinish={submit}>
          <Row gutter={12}>
            <Col xs={24} md={8}>
              <Form.Item name="hoTen" label="Họ tên" rules={[{ required: true, message: 'Nhập họ tên.' }, { max: 100 }]}>
                <Input maxLength={100} />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item
                name="email"
                label="Email đăng nhập"
                rules={[
                  { required: true, message: 'Nhập email.' },
                  { type: 'email', message: 'Email không đúng định dạng.' },
                ]}
              >
                <Input disabled={Boolean(editing)} placeholder="ten@sv.ute.udn.vn" />
              </Form.Item>
            </Col>
            <Col xs={24} md={8}>
              <Form.Item name="vaiTro" label="Vai trò" rules={[{ required: true, message: 'Chọn vai trò.' }]}>
                <Select disabled={Boolean(editing) && !laAdmin} options={VAI_TRO_OPTIONS} />
              </Form.Item>
            </Col>
          </Row>

          {isGiangVien || isGiaoVu || vaiTroDangChon === R.Admin ? (
            <Row gutter={12}>
              <Col xs={24} md={12}>
                <Form.Item
                  name="vaiTroPhu"
                  label="Vai trò phụ (kiêm nhiệm)"
                  extra="Ví dụ giảng viên kiêm Phó Trưởng Bộ môn. Quyền ghi vẫn theo vai trò chính; vai trò phụ chỉ mở quyền xem toàn bộ."
                >
                  <Select
                    allowClear
                    placeholder="Không kiêm nhiệm"
                    options={[R.LanhDaoKhoa, R.TrungKhoa, R.TrungBoMon].map((value) => ({
                      value,
                      label: VAI_TRO[value],
                    }))}
                  />
                </Form.Item>
              </Col>
            </Row>
          ) : null}

          <Row gutter={12}>
            <Col xs={12} md={6}>
              <Form.Item name="soDienThoai" label="Số điện thoại">
                <Input maxLength={15} />
              </Form.Item>
            </Col>
            <Col xs={12} md={6}>
              <Form.Item name="gioiTinh" label="Giới tính">
                <Select
                  allowClear
                  options={[
                    { value: 'Nam', label: 'Nam' },
                    { value: 'Nu', label: 'Nữ' },
                    { value: 'Khac', label: 'Khác' },
                  ]}
                />
              </Form.Item>
            </Col>
            <Col xs={12} md={6}>
              <Form.Item name="ngaySinh" label="Ngày sinh">
                <DatePicker style={{ width: '100%' }} format="DD/MM/YYYY" />
              </Form.Item>
            </Col>
            <Col xs={12} md={6}>
              <Form.Item name="cccd" label="CCCD">
                <Input maxLength={12} disabled={Boolean(editing)} />
              </Form.Item>
            </Col>
          </Row>

          <Form.Item name="diaChiThuongTru" label="Địa chỉ thường trú">
            <Input maxLength={255} />
          </Form.Item>

          {!editing ? (
            <Form.Item name="matKhau" label="Mật khẩu ban đầu (bỏ trống dùng mật khẩu mặc định)">
              <Input.Password placeholder="Abc123456@" />
            </Form.Item>
          ) : null}

          <Card size="small" title="Hồ sơ theo vai trò" style={{ marginBottom: 8 }}>
            {isSinhVien ? (
              <Row gutter={12}>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'maSoSinhVien']} label="Mã số sinh viên">
                    <Input maxLength={20} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'lop']} label="Lớp">
                    <Input maxLength={20} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'khoa']} label="Khoa">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'nganhHoc']} label="Ngành học">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'heDaoTao']} label="Hệ đào tạo">
                    <Input maxLength={50} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'diemTichLuy']} label="Điểm tích lũy">
                    <InputNumber min={0} max={100} step={0.01} style={{ width: '100%' }} />
                  </Form.Item>
                </Col>
              </Row>
            ) : null}

            {isGiangVien ? (
              <Row gutter={12}>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'maSoGiangVien']} label="Mã số giảng viên">
                    <Input maxLength={20} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'hocVi']} label="Học vị">
                    <Input maxLength={50} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'boMon']} label="Bộ môn">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'chuyenMon']} label="Chuyên môn">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'chucVu']} label="Chức vụ">
                    <Input maxLength={100} placeholder="Phó Trưởng Bộ môn Công nghệ số" />
                  </Form.Item>
                </Col>
                <Col xs={12} md={6}>
                  <Form.Item name={['hoSo', 'soSinhVienToiDa']} label="SV tối đa">
                    <InputNumber min={0} max={100} style={{ width: '100%' }} />
                  </Form.Item>
                </Col>
              </Row>
            ) : null}

            {isGiaoVu ? (
              <Row gutter={12}>
                <Col xs={12} md={8}>
                  <Form.Item name={['hoSo', 'maSoCanBo']} label="Mã số cán bộ">
                    <Input maxLength={20} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={8}>
                  <Form.Item name={['hoSo', 'boPhan']} label="Bộ phận">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={8}>
                  <Form.Item name={['hoSo', 'chucVu']} label="Chức vụ">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
              </Row>
            ) : null}

            {isNhanVien ? (
              <Row gutter={12}>
                <Col xs={24} md={10}>
                  <Form.Item name={['hoSo', 'maDoanhNghiep']} label="Doanh nghiệp">
                    <Select
                      showSearch
                      optionFilterProp="label"
                      allowClear
                      loading={doanhNghieps.loading}
                      options={(doanhNghieps.data ?? []).map((item) => ({
                        value: item.maDoanhNghiep,
                        label: item.tenDoanhNghiep,
                      }))}
                    />
                  </Form.Item>
                </Col>
                <Col xs={12} md={7}>
                  <Form.Item name={['hoSo', 'chucDanh']} label="Chức danh">
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col xs={12} md={7}>
                  <Form.Item name={['hoSo', 'soSinhVienHuongDanToiDa']} label="SV hướng dẫn tối đa">
                    <InputNumber min={0} max={100} style={{ width: '100%' }} />
                  </Form.Item>
                </Col>
              </Row>
            ) : null}

            {isNhanVien ? (
              <Row gutter={12}>
                <Col xs={24} md={10}>
                  <Form.Item
                    name={['hoSo', 'vaiTroNoiBo']}
                    label="Loại nhân viên"
                    extra="HR đăng bài và lọc hồ sơ; Mentor hướng dẫn, duyệt nhật ký và chấm điểm."
                  >
                    <Select allowClear placeholder="Cả hai (mặc định)" options={VAI_TRO_NOI_BO_OPTIONS} />
                  </Form.Item>
                </Col>
              </Row>
            ) : null}

            {([R.Admin, R.LanhDaoKhoa, R.TrungKhoa, R.TrungBoMon] as string[]).includes(vaiTroDangChon as string) ? (
              <Text type="secondary">Vai trò này không có hồ sơ nghiệp vụ riêng.</Text>
            ) : null}
          </Card>
        </Form>
      </Modal>

      <Modal
        open={Boolean(lockTarget)}
        title={`Khóa tài khoản: ${lockTarget?.hoTen ?? ''}`}
        okText="Khóa"
        cancelText="Hủy"
        okButtonProps={{ danger: true }}
        confirmLoading={saving}
        onCancel={() => setLockTarget(null)}
        onOk={() => lockForm.submit()}
        forceRender
      >
        <Form form={lockForm} layout="vertical" onFinish={submitLock}>
          <Form.Item name="lyDo" label="Lý do khóa" rules={[{ required: true, message: 'Nhập lý do khóa.' }, { max: 300 }]}>
            <Input.TextArea rows={3} maxLength={300} showCount />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={Boolean(passwordResult)}
        title="Mật khẩu tài khoản"
        okText="Đã sao chép"
        onOk={() => setPasswordResult(null)}
        onCancel={() => setPasswordResult(null)}
        cancelButtonProps={{ style: { display: 'none' } }}
        forceRender
      >
        <Alert
          type="success"
          showIcon
          style={{ marginBottom: 12 }}
          message="Mật khẩu chỉ hiển thị một lần — hãy gửi cho người dùng ngay."
        />
        <Paragraph>
          Email: <Text copyable>{passwordResult?.email}</Text>
        </Paragraph>
        <Paragraph>
          Mật khẩu: <Text strong copyable>{passwordResult?.matKhau}</Text>
        </Paragraph>
        <Paragraph type="secondary" style={{ marginBottom: 0 }}>
          {passwordResult?.phaiDoi
            ? 'Người dùng phải đổi mật khẩu ở lần đăng nhập đầu tiên (hạn 7 ngày, quá hạn chỉ cảnh báo).'
            : 'Người dùng có thể đăng nhập ngay và tự đổi mật khẩu trong mục Tài khoản của tôi.'}
        </Paragraph>
      </Modal>

      <Modal
        open={importOpen}
        title="Cấp tài khoản hàng loạt từ Excel"
        onCancel={() => setImportOpen(false)}
        width={"min(900px, calc(100vw - 32px))"}
        forceRender
        footer={[
          <Button key="close" onClick={() => setImportOpen(false)}>
            Đóng
          </Button>,
          <Button key="template" icon={<DownloadOutlined />} loading={dangTaiMau} onClick={() => void taiMau()}>
            Tải file mẫu
          </Button>,
          importKetQua ? (
            <Button
              key="ket-qua"
              icon={<DownloadOutlined />}
              onClick={() =>
                void xuatKetQuaImport(
                  importFile?.ten ?? 'import',
                  importFile?.ketQua.dong ?? [],
                  importDaGui,
                  importKetQua,
                )
              }
            >
              Tải kết quả
            </Button>
          ) : (
            <Button
              key="import"
              type="primary"
              icon={<ImportOutlined />}
              loading={saving}
              disabled={!dongHopLe.length || Boolean(importFile?.ketQua.loiFile.length)}
              onClick={() => void submitImport()}
            >
              {importFile?.ketQua.loiFile.length ? 'Cần sửa file trước' : `Import ${dongHopLe.length} dòng`}
            </Button>
          ),
          importKetQua ? (
            <Button key="lai" onClick={lamLaiImport}>
              Import file khác
            </Button>
          ) : null,
        ]}
      >
        {!importKetQua ? (
          <>
            {importTienDo ? (
              <div style={{ marginBottom: 12 }}>
                <Progress
                  percent={importTienDo.tong > 0 ? Math.round((importTienDo.daGui / importTienDo.tong) * 100) : 0}
                  status="active"
                />
                <Space wrap>
                  <span className="ojt-muted">
                    Đang import: {importTienDo.daGui}/{importTienDo.tong} dòng (theo lô 100 dòng)...
                  </span>
                  <Button size="small" danger onClick={() => { importHuyRef.current = true }}>
                    Hủy import
                  </Button>
                </Space>
              </div>
            ) : null}
            <Alert
              type="info"
              showIcon
              style={{ marginBottom: 12 }}
              message="Quy trình: tải file mẫu → điền dữ liệu → tải file lên → kiểm tra → import (theo lô 100 dòng, có tiến độ và hủy được)"
              description={
                <span>
                  Mỗi dòng là một tài khoản. Cột có dấu (*) là bắt buộc; hồ sơ điền theo vai trò. Tối đa{' '}
                  {SO_DONG_IMPORT_TOI_DA} dòng/lần, file .xlsx không quá 5MB. Mật khẩu ban đầu dùng chung theo cấu
                  hình hệ thống.
                </span>
              }
            />

            <Checkbox
              checked={boQuaDaTonTai}
              onChange={(event) => setBoQuaDaTonTai(event.target.checked)}
              style={{ marginBottom: 12 }}
            >
              Bỏ qua tài khoản đã tồn tại — giữ nguyên email, mật khẩu và hồ sơ gốc
            </Checkbox>

            <Upload.Dragger
              accept=".xlsx"
              maxCount={1}
              showUploadList={false}
              disabled={dangDocFile}
              beforeUpload={(file) => {
                void docFile(file as File)
                return false
              }}
              style={{ marginBottom: 12 }}
            >
              <p className="ant-upload-drag-icon">
                <InboxOutlined />
              </p>
              <p className="ant-upload-text">Nhấn hoặc kéo thả file Excel vào đây</p>
              <p className="ant-upload-hint">
                Hỗ trợ .xlsx · {dangDocFile ? 'Đang đọc file…' : 'Chọn file để xem trước trước khi import'}
              </p>
            </Upload.Dragger>

            {importFile ? (
              <>
                <Space wrap style={{ marginBottom: 12 }}>
                  <Tag color="blue">{importFile.ten}</Tag>
                  {importFile.ketQua.tenSheet ? <Tag>Sheet: {importFile.ketQua.tenSheet}</Tag> : null}
                  {importFile.ketQua.loiFile.length ? (
                    <Tag color="red">{importFile.ketQua.dong.length} dòng · file chưa hợp lệ</Tag>
                  ) : (
                    <Tag color="green">{dongHopLe.length} hợp lệ</Tag>
                  )}
                  {soDongLoi ? <Tag color="red">{soDongLoi} dòng lỗi (bỏ qua)</Tag> : null}
                </Space>

                {importFile.ketQua.loiFile.length ? (
                  <Alert
                    type="error"
                    showIcon
                    style={{ marginBottom: 12 }}
                    message="File chưa dùng được"
                    description={
                      <ul style={{ marginBottom: 0 }}>
                        {importFile.ketQua.loiFile.map((loi, index) => (
                          <li key={index}>{loi}</li>
                        ))}
                      </ul>
                    }
                  />
                ) : null}

                <Table<DongNguoiDungImport>
                  size="small"
                  rowKey={(record) => `${record.sheet}::${record.dong}`}
                  dataSource={importFile.ketQua.dong}
                  pagination={{ pageSize: 8, showSizeChanger: false, hideOnSinglePage: true }}
                  scroll={{ x: 760, y: 300 }}
                  rowClassName={(record) => (record.loi.length ? 'ojt-row-loi' : '')}
                  columns={[
                    {
                      title: 'Dòng',
                      key: 'dong',
                      width: 110,
                      render: (_, record) => (
                        <div>
                          <div>{record.dong}</div>
                          {nhieuSheetTrongFile ? (
                            <div className="ojt-muted" style={{ fontSize: 11 }}>
                              {record.sheet}
                            </div>
                          ) : null}
                        </div>
                      ),
                    },
                    {
                      title: 'Họ tên / Email',
                      key: 'nguoiDung',
                      render: (_, record) => (
                        <div>
                          <div style={{ fontWeight: 600 }}>{record.hoTen || <Text type="danger">(thiếu họ tên)</Text>}</div>
                          <div className="ojt-muted">{record.email || '(thiếu email)'}</div>
                        </div>
                      ),
                    },
                    {
                      title: 'Vai trò',
                      key: 'vaiTro',
                      width: 150,
                      render: (_, record) =>
                        record.vaiTro ? (
                          <Space size={2} wrap>
                            <Tag color="blue">{NHAN_VAI_TRO_IMPORT[record.vaiTro] ?? record.vaiTro}</Tag>
                            {record.vaiTroPhu ? (
                              <Tag color="purple">
                                {NHAN_VAI_TRO_IMPORT[record.vaiTroPhu] ?? record.vaiTroPhu}
                              </Tag>
                            ) : null}
                          </Space>
                        ) : (
                          <Text type="danger">{record.vaiTroNhap || '(thiếu)'}</Text>
                        ),
                    },
                    {
                      title: 'Mã hồ sơ',
                      key: 'hoSo',
                      width: 150,
                      render: (_, record) => {
                        const ma =
                          record.hoSo.maSoSinhVien ?? record.hoSo.maSoGiangVien ?? record.hoSo.maSoCanBo ?? ''
                        if (ma) return ma
                        if (record.vaiTro === 'GiangVien' || record.vaiTro === 'GiaoVu') {
                          return <Text type="secondary">Tự sinh từ email</Text>
                        }
                        if (record.vaiTro === 'NhanVienDN') {
                          const nhanVien = record.tenDoanhNghiep ?? 'Nhân viên DN'
                          return record.hoSo.vaiTroNoiBo ? `${nhanVien} · ${record.hoSo.vaiTroNoiBo}` : nhanVien
                        }
                        return '—'
                      },
                    },
                    {
                      title: 'Kiểm tra',
                      key: 'kiemTra',
                      width: 220,
                      render: (_, record) =>
                        record.loi.length ? (
                          <Tooltip
                            title={
                              <ul style={{ marginBottom: 0, paddingLeft: 16 }}>
                                {record.loi.map((loi, index) => (
                                  <li key={index}>{loi}</li>
                                ))}
                              </ul>
                            }
                          >
                            <Tag color="red">{record.loi.length} lỗi</Tag>
                          </Tooltip>
                        ) : (
                          <Tag color="green">Hợp lệ</Tag>
                        ),
                    },
                  ]}
                />
              </>
            ) : null}
          </>
        ) : (
          <>
            <Alert
              type={importKetQua.thatBai > 0 ? 'warning' : 'success'}
              showIcon
              message={`Tổng ${importKetQua.tongSoDong} dòng · Thành công ${importKetQua.thanhCong} · Bỏ qua ${importKetQua.boQua} · Thất bại ${importKetQua.thatBai}`}
              description={
                importKetQua.loi.length || importKetQua.boQua > 0 ? (
                  <>
                    {importKetQua.loi.length ? (
                      <ul style={{ marginBottom: 0, maxHeight: 220, overflow: 'auto' }}>
                        {hienThiLoiImport(importKetQua.loi).map((loi, index) => (
                          <li key={index}>{loi}</li>
                        ))}
                      </ul>
                    ) : null}
                    {importKetQua.boQua > 0 ? (
                      <div style={{ marginTop: importKetQua.loi.length ? 8 : 0 }}>
                        <Text strong>{importKetQua.boQua} tài khoản đã tồn tại được giữ nguyên:</Text>
                        <ul style={{ marginBottom: 0, maxHeight: 160, overflow: 'auto' }}>
                          {hienThiLoiImport(importKetQua.daBoQua).map((thongBao, index) => (
                            <li key={index}>{thongBao}</li>
                          ))}
                        </ul>
                      </div>
                    ) : null}
                  </>
                ) : (
                  'Import hoàn tất. Người dùng đăng nhập bằng mật khẩu ban đầu chung và có thể tự đổi trong mục Tài khoản của tôi.'
                )
              }
            />
            <Alert
              style={{ marginTop: 12 }}
              type="info"
              showIcon
              message={`Đã gửi ${importDaGui.length} dòng hợp lệ · Tạo mới ${importKetQua.thanhCong} · Bỏ qua ${importKetQua.boQua} · Lỗi ${importKetQua.thatBai}`}
              description={
                soDongLoi
                  ? `${soDongLoi} dòng lỗi trong file chưa được gửi lên. Tải file kết quả để xem chi tiết, sửa lại rồi import tiếp.`
                  : 'Tải file kết quả để lưu danh sách tài khoản đã xử lý.'
              }
            />
          </>
        )}
      </Modal>
    </div>
  )
}
