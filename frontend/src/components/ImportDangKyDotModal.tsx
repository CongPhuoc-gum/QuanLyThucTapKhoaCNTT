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
import { LOAI_HOC_PHAN, meta } from '../constants/labels'
import {
  docFileDangKyMon,
  taiFileMauDangKyMon,
  xuatKetQuaImportDangKyMon,
  type DongDangKyMonImport,
  type ImportDangKyMonKetQua,
  type KetQuaDocDangKyMonExcel,
} from '../lib/excelImportDangKyDot'
import { http, toApiError } from '../lib/http'
import { useHocPhanOptions } from '../lib/lookups'
import type { DotOjt } from '../types/models'

interface ImportFormValues {
  maHocPhan: string
  taoTaiKhoanThieu: boolean
}

interface Props {
  open: boolean
  onClose: () => void
  onDone: () => void
  dot: DotOjt | null
}

/**
 * Import danh sách sinh viên đăng ký một học phần trong đợt (HKDN hoặc TTTN).
 * Mỗi đợt import hai lần: một file cho Học kỳ doanh nghiệp, một file cho Thực tập tốt nghiệp.
 */
export function ImportDangKyDotModal({ open, onClose, onDone, dot }: Props) {
  const { message } = AntdApp.useApp()
  const [form] = Form.useForm<ImportFormValues>()
  const hocPhans = useHocPhanOptions(open)
  const maHocPhanChon = Form.useWatch('maHocPhan', form)
  const hocPhanChon = (hocPhans.data ?? []).find((hp) => hp.maHocPhan === maHocPhanChon)

  const [tepDangDoc, setTepDangDoc] = useState(false)
  const [importFile, setImportFile] = useState<{ ten: string; ketQua: KetQuaDocDangKyMonExcel } | null>(null)
  const [importDaGui, setImportDaGui] = useState<DongDangKyMonImport[]>([])
  const [importKetQua, setImportKetQua] = useState<ImportDangKyMonKetQua | null>(null)
  const [importDangGui, setImportDangGui] = useState(false)

  const dongLoi = importFile?.ketQua.dong.filter((dong) => dong.loi.length).length ?? 0
  const dongHopLe = (importFile?.ketQua.dong.length ?? 0) - dongLoi

  const reset = () => {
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

  const chonFile: UploadProps['beforeUpload'] = async (file) => {
    if (!/\.(xlsx|xlsm)$/i.test(file.name)) {
      message.error('Chỉ hỗ trợ file Excel .xlsx (Excel 2007 trở lên).')
      return Upload.LIST_IGNORE
    }

    setTepDangDoc(true)
    try {
      const ketQua = await docFileDangKyMon(file)
      setImportFile({ ten: file.name, ketQua })
      setImportDaGui([])
      setImportKetQua(null)
    } catch {
      setImportFile(null)
      message.error('Không đọc được file Excel. Kiểm tra lại định dạng file (.xlsx).')
    } finally {
      setTepDangDoc(false)
    }
    return Upload.LIST_IGNORE
  }

  const submitImport = async () => {
    if (!importFile || !dot) return

    try {
      const giaTri = await form.validateFields()
      const dongGui = importFile.ketQua.dong.filter((dong) => !dong.loi.length)

      if (!dongGui.length) {
        message.error('Không có dòng hợp lệ để import.')
        return
      }

      setImportDangGui(true)
      setImportDaGui(dongGui)

      const data = await http.post<ImportDangKyMonKetQua>(
        `/dot-ojt/${dot.maDot}/dang-ky/import`,
        {
          maHocPhan: giaTri.maHocPhan,
          taoTaiKhoanThieu: giaTri.taoTaiKhoanThieu,
          tenFile: importFile.ten,
          danhSach: dongGui.map((dong) => ({
            dong: dong.dong,
            sheet: dong.sheet,
            maMonQldt: dong.maMonQldt,
            maSoSinhVien: dong.maSoSinhVien,
            hoTen: dong.hoTen,
            lop: dong.lop || null,
            khoa: dong.khoa || null,
            nganhHoc: dong.nganhHoc || null,
            heDaoTao: dong.heDaoTao || null,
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
      message.error(toApiError(err).message)
    } finally {
      setImportDangGui(false)
    }
  }

  const taiKetQua = async () => {
    if (!importFile || !importKetQua) return
    try {
      await xuatKetQuaImportDangKyMon(importFile.ten, importFile.ketQua.dong, importDaGui, importKetQua)
    } catch {
      message.error('Không xuất được file kết quả.')
    }
  }

  const columns: TableColumnsType<DongDangKyMonImport> = [
    { title: 'Dòng', dataIndex: 'dong', width: 65 },
    { title: 'Mã môn (QLDT)', dataIndex: 'maMonQldt', width: 130 },
    { title: 'MSSV', dataIndex: 'maSoSinhVien', width: 120 },
    { title: 'Họ tên', dataIndex: 'hoTen', width: 200 },
    { title: 'Lớp', dataIndex: 'lop', width: 110 },
    { title: 'Khoa', dataIndex: 'khoa', width: 190 },
    { title: 'Ngành học', dataIndex: 'nganhHoc', width: 190 },
    { title: 'Hệ đào tạo', dataIndex: 'heDaoTao', width: 120 },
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
      title={`Import đăng ký học phần${dot ? ` — ${dot.tenDot}` : ''}`}
      width="min(1080px, 96vw)"
      onCancel={dongModal}
      footer={footer}
      maskClosable={!importDangGui}
      afterOpenChange={(moRa) => {
        if (!moRa) return
        form.resetFields()
        form.setFieldsValue({ taoTaiKhoanThieu: true })
      }}
    >
      {!importKetQua ? (
        <>
          <Alert
            type="info"
            showIcon
            style={{ marginBottom: 16 }}
            message="Mỗi học phần import một danh sách riêng"
            description={
              <span>
                Chọn <strong>Học kỳ doanh nghiệp</strong> rồi tải danh sách sinh viên đăng ký HKDN; sau đó chọn{' '}
                <strong>Thực tập tốt nghiệp</strong> và tải danh sách TTTN. Mỗi sinh viên chỉ được đăng ký một học
                phần trong một đợt.
              </span>
            }
          />

          <Space wrap style={{ marginBottom: 12 }}>
            <Tag color="blue">HKDN: {dot?.soDangKyHocKyDoanhNghiep ?? 0} SV</Tag>
            <Tag color="purple">TTTN: {dot?.soDangKyThucTapTotNghiep ?? 0} SV</Tag>
          </Space>

          <Form<ImportFormValues>
            form={form}
            layout="vertical"
            initialValues={{ taoTaiKhoanThieu: true }}
          >
            <Row gutter={12}>
              <Col xs={24} md={12}>
                <Form.Item
                  name="maHocPhan"
                  label="Học phần"
                  rules={[{ required: true, message: 'Chọn học phần.' }]}
                >
                  <Select
                    showSearch
                    optionFilterProp="label"
                    placeholder="Chọn học phần cần import danh sách"
                    loading={hocPhans.loading}
                    options={(hocPhans.data ?? []).map((hocPhan) => ({
                      value: hocPhan.maHocPhan,
                      label: `${hocPhan.tenHocPhan}${hocPhan.maQldt ? ` · Mã QLDT ${hocPhan.maQldt}` : ''} (${meta(LOAI_HOC_PHAN, hocPhan.loaiMon).label})`,
                    }))}
                  />
                </Form.Item>
              </Col>
              <Col xs={24} md={12}>
                <Form.Item name="taoTaiKhoanThieu" valuePropName="checked">
                  <Checkbox>Tự tạo tài khoản sinh viên chưa có (email MSSV@sv.ute.udn.vn)</Checkbox>
                </Form.Item>
              </Col>
            </Row>
          </Form>

          {hocPhans.error ? (
            <Alert type="error" showIcon style={{ marginBottom: 12 }} message="Không tải được danh sách học phần" description={hocPhans.error} />
          ) : null}
          {hocPhanChon?.maQldt ? (
            <Alert
              type="info"
              showIcon
              style={{ marginBottom: 12 }}
              message={`File Excel bắt buộc có cột «Mã môn (Mã QLDT)» = ${hocPhanChon.maQldt} của học phần «${hocPhanChon.tenHocPhan}».`}
              description="Mã QLDT lấy đúng từ Danh mục học phần QLDT kỳ này. Thiếu hoặc sai mã → dòng đó báo lỗi, không được import."
            />
          ) : null}

          <Space style={{ marginBottom: 12 }} wrap>
            <Button onClick={() => void taiFileMauDangKyMon()}>Tải file Excel mẫu</Button>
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
            <p className="ant-upload-hint">
              Chỉ hỗ trợ .xlsx · tối đa 500 dòng · đọc mọi sheet có đủ cột Mã môn (Mã QLDT) + Mã sinh viên + Họ tên
            </p>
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
              <Table<DongDangKyMonImport>
                size="small"
                rowKey={(dong) => `${dong.sheet}-${dong.dong}`}
                columns={columns}
                dataSource={importFile.ketQua.dong}
                pagination={false} scroll={{ y: 320 }}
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
                <Tag color="blue">{importKetQua.tenHocPhan}</Tag>
                <Tag color="green">{importKetQua.thanhCong} thành công</Tag>
                <Tag color="orange">{importKetQua.boQua} bỏ qua</Tag>
                <Tag color="red">{importKetQua.thatBai} lỗi</Tag>
                <Tag color="cyan">{importKetQua.taiKhoanMoi} tài khoản mới</Tag>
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
