import { DownloadOutlined, InboxOutlined } from '@ant-design/icons'
import {
  Alert,
  App as AntdApp,
  Button,
  Checkbox,
  Col,
  Form,
  Modal,
  Row,
  Select,
  Space,
  Table,
  Tag,
  Tooltip,
  Upload,
} from 'antd'
import type { TableColumnsType, UploadProps } from 'antd'
import { useState } from 'react'
import {
  docFilePhienOjt,
  taiFileMauPhienOjt,
  xuatKetQuaImportPhienOjt,
  type DongPhienOjtImport,
  type ImportPhienOjtKetQua,
  type KetQuaDocPhienOjtExcel,
} from '../lib/excelImportPhienOjt'
import { http, toApiError } from '../lib/http'
import type { DoanhNghiepLookup } from '../lib/lookups'
import type { DotOjt, NguoiDung } from '../types/models'

interface ImportFormValues {
  maDot: string
  maGiangVienMacDinh?: string
  maDoanhNghiepMacDinh?: string
  taoTaiKhoanThieu: boolean
  taoDoanhNghiepThieu: boolean
  taoNhanVienHuongDanThieu: boolean
  chiNhanSinhVienDaDangKy: boolean
}

interface Props {
  open: boolean
  onClose: () => void
  onDone: () => void
  dots: DotOjt[]
  giangViens: NguoiDung[]
  doanhNghieps: DoanhNghiepLookup[]
  /** Đợt đang lọc ở màn hình danh sách — điền sẵn cho tiện. */
  maDotMacDinh?: string
}

/**
 * Import phiên thực tập từ Excel theo mẫu QĐ HKDN: xem trước từng dòng,
 * tự tạo tài khoản sinh viên / doanh nghiệp còn thiếu, tải kết quả sau khi import.
 */
export function ImportPhienOjtModal({ open, onClose, onDone, dots, giangViens, doanhNghieps, maDotMacDinh }: Props) {
  const { message } = AntdApp.useApp()
  const [form] = Form.useForm<ImportFormValues>()

  const [tepGoc, setTepGoc] = useState<File | null>(null)
  const [tepDangDoc, setTepDangDoc] = useState(false)
  const [importFile, setImportFile] = useState<{ ten: string; ketQua: KetQuaDocPhienOjtExcel } | null>(null)
  const [importDaGui, setImportDaGui] = useState<DongPhienOjtImport[]>([])
  const [importKetQua, setImportKetQua] = useState<ImportPhienOjtKetQua | null>(null)
  const [importDangGui, setImportDangGui] = useState(false)

  const dongLoi = importFile?.ketQua.dong.filter((dong) => dong.loi.length).length ?? 0
  const dongHopLe = (importFile?.ketQua.dong.length ?? 0) - dongLoi

  const reset = () => {
    setTepGoc(null)
    setImportFile(null)
    setImportDaGui([])
    setImportKetQua(null)
    form.resetFields()
  }

  const dongModal = () => {
    if (importDangGui) return
    reset()
    onClose()
  }

  const docLaiFile = async (file: File, coDoanhNghiepMacDinh: boolean) => {
    setTepDangDoc(true)
    try {
      const ketQua = await docFilePhienOjt(file, coDoanhNghiepMacDinh)
      setImportFile({ ten: file.name, ketQua })
      setImportDaGui([])
      setImportKetQua(null)
    } catch {
      setImportFile(null)
      message.error('Không đọc được file Excel. Kiểm tra lại định dạng file (.xlsx).')
    } finally {
      setTepDangDoc(false)
    }
  }

  const chonFile: UploadProps['beforeUpload'] = async (file) => {
    if (!/\.(xlsx|xlsm)$/i.test(file.name)) {
      message.error('Chỉ hỗ trợ file Excel .xlsx (Excel 2007 trở lên).')
      return Upload.LIST_IGNORE
    }

    setTepGoc(file)
    await docLaiFile(file, Boolean(form.getFieldValue('maDoanhNghiepMacDinh')))
    return Upload.LIST_IGNORE
  }

  const khiDoiTuyChon = (changed: Partial<ImportFormValues>) => {
    if ('maDoanhNghiepMacDinh' in changed && tepGoc) {
      void docLaiFile(tepGoc, Boolean(changed.maDoanhNghiepMacDinh))
    }
  }

  const submitImport = async () => {
    if (!importFile) return

    try {
      const giaTri = await form.validateFields()
      const dongGui = importFile.ketQua.dong.filter((dong) => !dong.loi.length)

      if (!dongGui.length) {
        message.error('Không có dòng hợp lệ để import.')
        return
      }

      setImportDangGui(true)
      setImportDaGui(dongGui)

      const data = await http.post<ImportPhienOjtKetQua>(
        '/phien-ojt/import',
        {
          maDot: giaTri.maDot,
          maGiangVienMacDinh: giaTri.maGiangVienMacDinh || null,
          maDoanhNghiepMacDinh: giaTri.maDoanhNghiepMacDinh || null,
          taoTaiKhoanThieu: giaTri.taoTaiKhoanThieu,
          taoDoanhNghiepThieu: giaTri.taoDoanhNghiepThieu,
          taoNhanVienHuongDanThieu: giaTri.taoNhanVienHuongDanThieu,
          chiNhanSinhVienDaDangKy: giaTri.chiNhanSinhVienDaDangKy,
          tenFile: importFile.ten,
          danhSach: dongGui.map((dong) => ({
            dong: dong.dong,
            sheet: dong.sheet,
            hoTenSinhVien: dong.hoTen,
            maSoSinhVien: dong.maSoSinhVien,
            tenDonVi: dong.tenDonVi,
            diaChi: dong.diaChi || null,
            thoiGianThucTap: dong.thoiGianThucTap || null,
            giangVienHuongDan: dong.giangVien || null,
            tenNhanVienHuongDan: dong.tenNhanVien || null,
            emailNhanVienHuongDan: dong.emailNhanVien || null,
            soDienThoaiNhanVienHuongDan: dong.soDienThoaiNhanVien || null,
          })),
        },
        { timeout: 180_000 },
      )

      setImportKetQua(data)
      message.success(
        `Import xong: ${data.thanhCong} thành công, ${data.boQua} bỏ qua, ${data.thatBai} lỗi.`,
      )
      onDone()
    } catch (err) {
      const loi = toApiError(err)
      if (loi.errors) {
        message.error(loi.message)
      } else {
        message.error(loi.message)
      }
    } finally {
      setImportDangGui(false)
    }
  }

  const taiKetQua = async () => {
    if (!importFile || !importKetQua) return
    try {
      await xuatKetQuaImportPhienOjt(importFile.ten, importFile.ketQua.dong, importDaGui, importKetQua)
    } catch {
      message.error('Không xuất được file kết quả.')
    }
  }

  const columns: TableColumnsType<DongPhienOjtImport> = [
    { title: 'Dòng', dataIndex: 'dong', width: 65 },
    { title: 'Họ tên', dataIndex: 'hoTen', width: 190 },
    { title: 'MSSV', dataIndex: 'maSoSinhVien', width: 120 },
    {
      title: 'Đơn vị thực tập',
      dataIndex: 'tenDonVi',
      width: 230,
      render: (value: string) => value || <span className="ojt-muted">Dùng doanh nghiệp mặc định</span>,
    },
    {
      title: 'Thời gian',
      key: 'thoiGian',
      width: 190,
      render: (_, dong) =>
        dong.ngayBatDau && dong.ngayKetThuc
          ? `${dong.ngayBatDau.split('-').reverse().join('/')} → ${dong.ngayKetThuc.split('-').reverse().join('/')}`
          : <span className="ojt-muted">Theo đợt</span>,
    },
    {
      title: 'Mentor',
      key: 'mentor',
      width: 200,
      render: (_, dong) =>
        dong.tenNhanVien ? (
          <span>
            {dong.tenNhanVien}
            {dong.emailNhanVien ? <div className="ojt-muted">{dong.emailNhanVien}</div> : null}
          </span>
        ) : (
          <span className="ojt-muted">—</span>
        ),
    },
    { title: 'Giảng viên', dataIndex: 'giangVien', width: 170 },
    {
      title: 'Trạng thái',
      key: 'trangThai',
      width: 240,
      render: (_, dong) =>
        dong.loi.length ? (
          <Tooltip title={dong.loi.join(' ')}>
            <Tag color="red" style={{ whiteSpace: 'normal' }}>
              {dong.loi[0]}
            </Tag>
          </Tooltip>
        ) : (
          <Tag color="green">Hợp lệ</Tag>
        ),
    },
  ]

  const footer = importKetQua ? (
    <Space>
      <Button onClick={dongModal}>Đóng</Button>
      <Button type="primary" icon={<DownloadOutlined />} onClick={taiKetQua}>
        Tải kết quả
      </Button>
    </Space>
  ) : (
    <Space>
      <Button onClick={dongModal} disabled={importDangGui}>
        Hủy
      </Button>
      <Button
        type="primary"
        loading={importDangGui}
        disabled={!importFile || dongHopLe === 0 || Boolean(importFile?.ketQua.loiFile.length)}
        onClick={submitImport}
      >
        Import {dongHopLe > 0 ? `${dongHopLe} dòng` : ''}
      </Button>
    </Space>
  )

  return (
    <Modal
      open={open}
      title="Import phiên thực tập từ Excel"
      width={1080}
      onCancel={dongModal}
      footer={footer}
      maskClosable={!importDangGui}
      afterOpenChange={(moRa) => {
        if (!moRa) return
        form.resetFields()
        form.setFieldsValue({
          maDot: maDotMacDinh,
          taoTaiKhoanThieu: true,
          taoDoanhNghiepThieu: true,
          taoNhanVienHuongDanThieu: true,
          chiNhanSinhVienDaDangKy: false,
        })
      }}
    >
      {!importKetQua ? (
        <>
          <Alert
            type="info"
            showIcon
            style={{ marginBottom: 16 }}
            message="File Excel theo mẫu QĐ HKDN"
            description="Cột bắt buộc: Họ và tên sinh viên, Mã sinh viên. Đơn vị thực tập, thời gian, mentor và GVHD có thể bỏ trống nếu đã chọn giá trị mặc định bên dưới. File xuất từ danh sách đăng ký đã có sẵn cột mentor."
          />

          <Form<ImportFormValues>
            form={form}
            layout="vertical"
            onValuesChange={khiDoiTuyChon}
            initialValues={{
              taoTaiKhoanThieu: true,
              taoDoanhNghiepThieu: true,
              taoNhanVienHuongDanThieu: true,
              chiNhanSinhVienDaDangKy: false,
            }}
          >
            <Row gutter={12}>
              <Col xs={24} md={8}>
                <Form.Item name="maDot" label="Đợt thực tập" rules={[{ required: true, message: 'Chọn đợt.' }]}>
                  <Select
                    showSearch
                    optionFilterProp="label"
                    placeholder="Chọn đợt"
                    options={dots.map((dot) => ({ value: dot.maDot, label: dot.tenDot }))}
                  />
                </Form.Item>
              </Col>
              <Col xs={24} md={8}>
                <Form.Item name="maGiangVienMacDinh" label="Giảng viên mặc định">
                  <Select
                    allowClear
                    showSearch
                    optionFilterProp="label"
                    placeholder="Dùng cho dòng bỏ trống GVHD"
                    options={giangViens.map((gv) => ({
                      value: gv.hoSo?.maGiangVien ?? '',
                      label: `${gv.hoTen} (${gv.hoSo?.maSoGiangVien ?? gv.email})`,
                    }))}
                  />
                </Form.Item>
              </Col>
              <Col xs={24} md={8}>
                <Form.Item name="maDoanhNghiepMacDinh" label="Doanh nghiệp mặc định">
                  <Select
                    allowClear
                    showSearch
                    optionFilterProp="label"
                    placeholder="Dùng cho dòng bỏ trống đơn vị"
                    options={doanhNghieps.map((dn) => ({
                      value: dn.maDoanhNghiep,
                      label: dn.tenDoanhNghiep,
                    }))}
                  />
                </Form.Item>
              </Col>
            </Row>

            <Row gutter={12}>
              <Col xs={24} md={8}>
                <Form.Item name="taoTaiKhoanThieu" valuePropName="checked">
                  <Checkbox>Tự tạo tài khoản sinh viên chưa có (MSSV@sv.ute.udn.vn)</Checkbox>
                </Form.Item>
              </Col>
              <Col xs={24} md={8}>
                <Form.Item name="taoDoanhNghiepThieu" valuePropName="checked">
                  <Checkbox>Tự tạo doanh nghiệp chưa có với MST tạm</Checkbox>
                </Form.Item>
              </Col>
              <Col xs={24} md={8}>
                <Form.Item name="taoNhanVienHuongDanThieu" valuePropName="checked">
                  <Checkbox>Tự tạo hồ sơ mentor chưa có (không cấp tài khoản)</Checkbox>
                </Form.Item>
              </Col>
            </Row>

            <Form.Item name="chiNhanSinhVienDaDangKy" valuePropName="checked">
              <Checkbox>
                Chỉ nhận sinh viên đã đăng ký học phần trong đợt (dùng cho file phân công xuất từ danh sách đăng ký)
              </Checkbox>
            </Form.Item>
          </Form>

          <Space style={{ marginBottom: 12 }} wrap>
            <Button onClick={() => void taiFileMauPhienOjt()}>Tải file Excel mẫu</Button>
            {importFile ? <Tag color="blue">{importFile.ten}</Tag> : null}
            {tepDangDoc ? <Tag color="processing">Đang đọc file…</Tag> : null}
          </Space>

          <Upload.Dragger
            accept=".xlsx,.xlsm"
            maxCount={1}
            showUploadList={false}
            beforeUpload={chonFile}
            disabled={importDangGui || tepDangDoc}
          >
            <p className="ant-upload-drag-icon">
              <InboxOutlined />
            </p>
            <p className="ant-upload-text">Nhấn hoặc kéo file Excel vào đây</p>
            <p className="ant-upload-hint">Chỉ hỗ trợ .xlsx · tối đa 500 dòng · đọc mọi sheet có đủ cột Họ tên + Mã sinh viên</p>
          </Upload.Dragger>

          {importFile?.ketQua.loiFile.length ? (
            <Alert
              type="error"
              showIcon
              style={{ marginTop: 12 }}
              message="File có lỗi"
              description={
                <ul style={{ margin: 0, paddingLeft: 18 }}>
                  {importFile.ketQua.loiFile.map((loi) => (
                    <li key={loi}>{loi}</li>
                  ))}
                </ul>
              }
            />
          ) : null}

          {importFile && !importFile.ketQua.loiFile.length ? (
            <>
              <Space style={{ margin: '16px 0 8px' }} wrap>
                <Tag color="green">{dongHopLe} dòng hợp lệ</Tag>
                {dongLoi > 0 ? <Tag color="red">{dongLoi} dòng lỗi (không gửi)</Tag> : null}
                <span className="ojt-muted">Sheet: {importFile.ketQua.tenSheet ?? '—'}</span>
              </Space>
              <Table<DongPhienOjtImport>
                size="small"
                rowKey={(dong) => `${dong.sheet}-${dong.dong}`}
                columns={columns}
                dataSource={importFile.ketQua.dong}
                pagination={false}
                scroll={{ x: 1320, y: 320 }}
              />
            </>
          ) : null}
        </>
      ) : (
        <>
          <Alert
            type={importKetQua.thatBai > 0 ? 'warning' : 'success'}
            showIcon
            message={`Import xong: ${importKetQua.thanhCong}/${importKetQua.tongSoDong} dòng thành công`}
            description={
              <Space wrap>
                <Tag color="green">{importKetQua.thanhCong} thành công</Tag>
                <Tag color="orange">{importKetQua.boQua} bỏ qua</Tag>
                <Tag color="red">{importKetQua.thatBai} lỗi</Tag>
                <Tag color="blue">{importKetQua.taiKhoanMoi} tài khoản mới</Tag>
                <Tag color="purple">{importKetQua.doanhNghiepMoi} doanh nghiệp mới</Tag>
                {importKetQua.nhanVienMoi ? (
                  <Tag color="cyan">{importKetQua.nhanVienMoi} mentor mới</Tag>
                ) : null}
              </Space>
            }
          />

          {importKetQua.loi.length ? (
            <div style={{ marginTop: 16 }}>
              <strong>Chi tiết lỗi</strong>
              <ul style={{ maxHeight: 220, overflow: 'auto', margin: '8px 0 0', paddingLeft: 18 }}>
                {importKetQua.loi.map((loi) => (
                  <li key={loi} style={{ color: '#b91c1c' }}>
                    {loi}
                  </li>
                ))}
              </ul>
            </div>
          ) : null}

          {importKetQua.daBoQua.length ? (
            <div style={{ marginTop: 16 }}>
              <strong>Dòng bỏ qua</strong>
              <ul style={{ maxHeight: 180, overflow: 'auto', margin: '8px 0 0', paddingLeft: 18 }}>
                {importKetQua.daBoQua.map((loi) => (
                  <li key={loi} style={{ color: '#b45309' }}>
                    {loi}
                  </li>
                ))}
              </ul>
            </div>
          ) : null}
        </>
      )}
    </Modal>
  )
}
