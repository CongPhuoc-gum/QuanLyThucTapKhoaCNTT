import {
  CloudUploadOutlined,
  DeleteOutlined,
  DownloadOutlined,
  EditOutlined,
  FileTextOutlined,
  PlusOutlined,
  ReloadOutlined,
} from '@ant-design/icons'
import {
  App as AntdApp,
  Button,
  Card,
  Col,
  Form,
  Input,
  Modal,
  Popconfirm,
  Progress,
  Row,
  Space,
  Tag,
  Typography,
  Upload,
} from 'antd'
import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { PageHeader } from '../components/PageHeader'
import { EmptyState } from '../components/EmptyState'
import { taiFileApi } from '../lib/download'
import { formatBytes, formatDate, formatDateTime } from '../lib/format'
import { http, toApiError } from '../lib/http'
import type { ChungChi, DanhMucKyNang, HoSoCaNhan, KinhNghiem, KyNangSinhVien } from '../types/models'

const { Text, Paragraph } = Typography

interface FormValues {
  tieuDe: string
  viTriMongMuon?: string
  urlFileCv?: string
  urlHoSoNangLucSo?: string
  thuGioiThieu?: string
  maKyNangs: string[]
  maKinhNghiems: string[]
  maChungChis: string[]
}

const KICH_THUOC_CV_TOI_DA = 4 * 1024 * 1024

/**
 * Hồ sơ ứng tuyển (CV) của sinh viên: mỗi sinh viên tạo nhiều hồ sơ,
 * đính kèm file PDF hoặc xây dựng nội dung ngay trên web.
 */
export function HoSoCaNhanPage() {
  const { message } = AntdApp.useApp()
  const [form] = Form.useForm<FormValues>()

  const [danhSach, setDanhSach] = useState<HoSoCaNhan[]>([])
  const [kyNangs, setKyNangs] = useState<KyNangSinhVien[]>([])
  const [kinhNghiems, setKinhNghiems] = useState<KinhNghiem[]>([])
  const [chungChis, setChungChis] = useState<ChungChi[]>([])
  const [, setDanhMucKyNangs] = useState<DanhMucKyNang[]>([])

  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [moForm, setMoForm] = useState(false)
  const [dangSua, setDangSua] = useState<HoSoCaNhan | null>(null)
  const [fileMoi, setFileMoi] = useState<File | null>(null)
  const [xoaFile, setXoaFile] = useState(false)
  const navigate = useNavigate()
  const [dangTai, setDangTai] = useState<string | null>(null)

  const mucHoanThien = (hoSo: HoSoCaNhan) => {
    const cacMuc: { ten: string; co: boolean }[] = [
      { ten: 'vị trí mong muốn', co: Boolean(hoSo.viTriMongMuon) },
      { ten: 'thư giới thiệu', co: Boolean(hoSo.thuGioiThieu) },
      { ten: 'file PDF / link hồ sơ năng lực số', co: Boolean(hoSo.coFileCv || hoSo.urlFileCv || hoSo.urlHoSoNangLucSo) },
      { ten: 'kỹ năng', co: hoSo.kyNangs.length > 0 },
      { ten: 'kinh nghiệm', co: hoSo.kinhNghiems.length > 0 },
      { ten: 'chứng chỉ', co: hoSo.chungChis.length > 0 },
    ]
    const daCo = cacMuc.filter((m) => m.co).length
    return { percent: Math.round((daCo / cacMuc.length) * 100), thieu: cacMuc.filter((m) => !m.co).map((m) => m.ten) }
  }


  const taiDanhSach = async () => {
    try {
      const data = await http.get<HoSoCaNhan[]>('/ho-so-ca-nhan')
      setDanhSach(data)
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setLoading(false)
    }
  }

  const taiDuLieuChon = async () => {
    try {
      const [kn, kinhNghiem, chungChi, danhMuc] = await Promise.all([
        http.get<KyNangSinhVien[]>('/ho-so-sinh-vien/ky-nang'),
        http.get<KinhNghiem[]>('/ho-so-sinh-vien/kinh-nghiem'),
        http.get<ChungChi[]>('/ho-so-sinh-vien/chung-chi'),
        http.get<DanhMucKyNang[]>('/bai-tuyen-dung/ky-nang'),
      ])
      setKyNangs(kn)
      setKinhNghiems(kinhNghiem)
      setChungChis(chungChi)
      setDanhMucKyNangs(danhMuc)
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  useEffect(() => {
    // oxlint-disable-next-line react/set-state-in-effect
    void taiDanhSach()
    void taiDuLieuChon()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  const moTaoMoi = () => {
    setDangSua(null)
    setFileMoi(null)
    setXoaFile(false)
    form.resetFields()
    // CV là bản xuất từ hồ sơ cá nhân (nguồn duy nhất): tự snapshot toàn bộ mục hiện có lúc tạo.
    form.setFieldsValue({
      maKyNangs: kyNangs.map((k) => k.maKyNang),
      maKinhNghiems: kinhNghiems.map((k) => k.maKinhNghiem),
      maChungChis: chungChis.map((c) => c.maChungChi),
    })
    setMoForm(true)
  }

  const moSua = (hoSo: HoSoCaNhan) => {
    setDangSua(hoSo)
    setFileMoi(null)
    setXoaFile(false)
    form.setFieldsValue({
      tieuDe: hoSo.tieuDe,
      viTriMongMuon: hoSo.viTriMongMuon ?? undefined,
      urlFileCv: hoSo.urlFileCv ?? undefined,
      urlHoSoNangLucSo: hoSo.urlHoSoNangLucSo ?? undefined,
      thuGioiThieu: hoSo.thuGioiThieu ?? undefined,
      maKyNangs: hoSo.kyNangs.map((item) => item.maKyNang),
      maKinhNghiems: hoSo.kinhNghiems.map((item) => item.maKinhNghiem),
      maChungChis: hoSo.chungChis.map((item) => item.maChungChi),
    })
    setMoForm(true)
  }

  const luu = async (values: FormValues) => {
    setSaving(true)
    const body = {
      tieuDe: values.tieuDe.trim(),
      viTriMongMuon: values.viTriMongMuon?.trim() || null,
      // undefined = giữ nguyên link cũ (dữ liệu cũ); chuỗi rỗng = bỏ link.
      urlFileCv: dangSua?.urlFileCv ? (values.urlFileCv?.trim() ?? '') : undefined,
      urlHoSoNangLucSo: values.urlHoSoNangLucSo?.trim() || null,
      thuGioiThieu: values.thuGioiThieu?.trim() || null,
      maKyNangs: kyNangs.map((k) => k.maKyNang),
      maKinhNghiems: kinhNghiems.map((k) => k.maKinhNghiem),
      maChungChis: chungChis.map((c) => c.maChungChi),
    }

    try {
      let maHoSo = dangSua?.maHoSoCaNhan
      if (dangSua) {
        await http.put(`/ho-so-ca-nhan/${dangSua.maHoSoCaNhan}`, body)
      } else {
        const created = await http.post<HoSoCaNhan>('/ho-so-ca-nhan', body)
        maHoSo = created.maHoSoCaNhan
      }

      let loiFile: string | null = null
      if (maHoSo) {
        try {
          if (fileMoi) {
            const formData = new FormData()
            formData.append('file', fileMoi)
            await http.post(`/ho-so-ca-nhan/${maHoSo}/file-cv`, formData)
          } else if (xoaFile && dangSua?.coFileCv) {
            await http.del(`/ho-so-ca-nhan/${maHoSo}/file-cv`)
          }
        } catch (err) {
          loiFile = toApiError(err).message
        }
      }

      if (loiFile) {
        message.warning(`Đã lưu hồ sơ nhưng file CV chưa cập nhật: ${loiFile}`)
      } else {
        message.success(dangSua ? 'Đã cập nhật hồ sơ ứng tuyển' : 'Đã tạo hồ sơ ứng tuyển')
      }
      setMoForm(false)
      await taiDanhSach()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const xoa = async (hoSo: HoSoCaNhan) => {
    try {
      await http.del(`/ho-so-ca-nhan/${hoSo.maHoSoCaNhan}`)
      message.success('Đã xóa hồ sơ ứng tuyển')
      await taiDanhSach()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const taiCv = async (hoSo: HoSoCaNhan) => {
    setDangTai(hoSo.maHoSoCaNhan)
    try {
      await taiFileApi(`/ho-so-ca-nhan/${hoSo.maHoSoCaNhan}/file-cv`, undefined, hoSo.tenFileCv ?? 'cv.pdf')
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setDangTai(null)
    }
  }

  const chonFile = (file: File) => {
    if (!file.name.toLowerCase().endsWith('.pdf')) {
      message.error('Chỉ chấp nhận file PDF (.pdf).')
      return Upload.LIST_IGNORE
    }
    if (file.size > KICH_THUOC_CV_TOI_DA) {
      message.error('File CV tối đa 4 MB.')
      return Upload.LIST_IGNORE
    }
    setFileMoi(file)
    setXoaFile(false)
    return false
  }

  return (
    <div>
      <PageHeader
        title="CV ứng tuyển"
        description="Tạo nhiều hồ sơ với nội dung khác nhau, đính kèm PDF hoặc nhập trực tiếp kỹ năng, kinh nghiệm, chứng chỉ."
        actions={
          <Space wrap>
            <Button
              icon={<ReloadOutlined />}
              onClick={() => {
                setLoading(true)
                void taiDanhSach()
              }}
              loading={loading}
            >
              Làm mới
            </Button>
            <Button type="primary" icon={<PlusOutlined />} onClick={moTaoMoi}>
              Tạo hồ sơ
            </Button>
          </Space>
        }
      />

      {danhSach.length === 0 && !loading ? (
        <Card>
          <EmptyState
            title="Bạn chưa có hồ sơ ứng tuyển nào"
            action={
              <Button type="primary" icon={<PlusOutlined />} onClick={moTaoMoi}>
                Tạo hồ sơ đầu tiên
              </Button>
            }
          />
        </Card>
      ) : (
        <Row gutter={[16, 16]}>
          {danhSach.map((hoSo) => (
            <Col key={hoSo.maHoSoCaNhan} xs={24} lg={12} xxl={8}>
              <Card
                loading={loading}
                title={
                  <Space size={8} wrap>
                    <FileTextOutlined />
                    <span>{hoSo.tieuDe}</span>
                  </Space>
                }
                extra={
                  <Space size={4}>
                    <Button size="small" icon={<EditOutlined />} onClick={() => moSua(hoSo)}>
                      Sửa
                    </Button>
                    <Popconfirm
                      title="Xóa hồ sơ này?"
                      description="Hồ sơ đã dùng để ứng tuyển sẽ không xóa được."
                      okText="Xóa"
                      cancelText="Hủy"
                      onConfirm={() => void xoa(hoSo)}
                    >
                      <Button size="small" danger title="Xóa" icon={<DeleteOutlined />} />
                    </Popconfirm>
                  </Space>
                }
                styles={{ body: { paddingTop: 12 } }}
              >
                <Space direction="vertical" size={8} style={{ width: '100%' }}>
                  {hoSo.viTriMongMuon ? (
                    <Text>
                      <Text type="secondary">Vị trí mong muốn: </Text>
                      {hoSo.viTriMongMuon}
                    </Text>
                  ) : null}

                  {(() => {
                    const muc = mucHoanThien(hoSo)
                    return (
                      <div>
                        <Progress percent={muc.percent} size="small" status={muc.percent === 100 ? 'success' : 'active'} />
                        <Text type="secondary" style={{ fontSize: 12 }}>
                          {muc.percent === 100
                            ? 'Hồ sơ đầy đủ mọi mục.'
                            : `Hoàn thiện ${muc.percent}% — còn thiếu: ${muc.thieu.join(', ')}.`}
                        </Text>
                      </div>
                    )
                  })()}

                  {hoSo.coFileCv ? (
                    <Space wrap size={6}>
                      <FileTextOutlined />
                      <Text>{hoSo.tenFileCv ?? 'cv.pdf'}</Text>
                      {hoSo.kichThuocFileCv ? <Text type="secondary">({formatBytes(hoSo.kichThuocFileCv)})</Text> : null}
                      <Button
                        size="small"
                        type="link"
                        icon={<DownloadOutlined />}
                        loading={dangTai === hoSo.maHoSoCaNhan}
                        onClick={() => void taiCv(hoSo)}
                      >
                        Tải PDF
                      </Button>
                    </Space>
                  ) : hoSo.urlFileCv ? (
                    <a href={hoSo.urlFileCv} target="_blank" rel="noreferrer">
                      <FileTextOutlined /> Xem link CV cũ
                    </a>
                  ) : (
                    <Text type="secondary">
                      <FileTextOutlined /> Chưa đính kèm file PDF
                    </Text>
                  )}

                  {hoSo.urlHoSoNangLucSo ? (
                    <Space wrap size={6}>
                      <FileTextOutlined />
                      <a href={hoSo.urlHoSoNangLucSo} target="_blank" rel="noreferrer">
                        Hồ sơ năng lực số
                      </a>
                      <Tag color="geekblue" bordered={false}>
                        Link năng lực số
                      </Tag>
                    </Space>
                  ) : null}

                  {hoSo.thuGioiThieu ? (
                    <Paragraph type="secondary" ellipsis={{ rows: 3, expandable: true, symbol: 'Xem thêm' }} style={{ marginBottom: 0 }}>
                      {hoSo.thuGioiThieu}
                    </Paragraph>
                  ) : null}

                  <div>
                    <Text strong>Kỹ năng ({hoSo.kyNangs.length})</Text>
                    <div style={{ marginTop: 4 }}>
                      {hoSo.kyNangs.length ? (
                        <Space size={[4, 4]} wrap>
                          {hoSo.kyNangs.map((kn) => (
                            <Tag key={kn.maKyNang} color="blue" bordered={false}>
                              {kn.tenKyNang ?? kn.maDanhMucKyNang}
                              {kn.mucDo ? ` · ${kn.mucDo}/10` : ''}
                            </Tag>
                          ))}
                        </Space>
                      ) : (
                        <Text type="secondary">Chưa chọn kỹ năng</Text>
                      )}
                    </div>
                  </div>

                  <div>
                    <Text strong>Kinh nghiệm ({hoSo.kinhNghiems.length})</Text>
                    {hoSo.kinhNghiems.length ? (
                      <ul style={{ margin: '4px 0 0', paddingLeft: 18 }}>
                        {hoSo.kinhNghiems.map((item) => (
                          <li key={item.maKinhNghiem}>
                            {item.viTriLamViec || 'Kinh nghiệm'} — {item.tenCongTy || '—'}
                            {item.tuNgay ? ` (${formatDate(item.tuNgay)}${item.denNgay ? ` → ${formatDate(item.denNgay)}` : ''})` : ''}
                          </li>
                        ))}
                      </ul>
                    ) : (
                      <Text type="secondary"> Chưa chọn kinh nghiệm</Text>
                    )}
                  </div>

                  <div>
                    <Text strong>Chứng chỉ ({hoSo.chungChis.length})</Text>
                    {hoSo.chungChis.length ? (
                      <ul style={{ margin: '4px 0 0', paddingLeft: 18 }}>
                        {hoSo.chungChis.map((item) => (
                          <li key={item.maChungChi}>
                            {item.tenChungChi || 'Chứng chỉ'} {item.capDo ? `· ${item.capDo}` : ''}{' '}
                            {item.soDiem ? `· ${item.soDiem} điểm` : ''}
                          </li>
                        ))}
                      </ul>
                    ) : (
                      <Text type="secondary"> Chưa chọn chứng chỉ</Text>
                    )}
                  </div>

                  <Text type="secondary" style={{ fontSize: 12 }}>
                    Cập nhật: {formatDateTime(hoSo.ngaySua ?? hoSo.ngayTao)}
                  </Text>
                </Space>
              </Card>
            </Col>
          ))}
        </Row>
      )}

      <Modal
        open={moForm}
        title={dangSua ? 'Sửa hồ sơ ứng tuyển' : 'Tạo hồ sơ ứng tuyển'}
        okText={dangSua ? 'Lưu thay đổi' : 'Tạo hồ sơ'}
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setMoForm(false)}
        onOk={() => form.submit()}
        width={"min(760px, calc(100vw - 32px))"}
        forceRender
      >
        <Form<FormValues> form={form} layout="vertical" onFinish={luu}>
          <Row gutter={12}>
            <Col xs={24} sm={14}>
              <Form.Item
                name="tieuDe"
                label="Tên hồ sơ"
                rules={[{ required: true, message: 'Nhập tên hồ sơ.' }, { max: 150, message: 'Tối đa 150 ký tự.' }]}
              >
                <Input placeholder="Ví dụ: CV Backend .NET" maxLength={150} showCount />
              </Form.Item>
            </Col>
            <Col xs={24} sm={10}>
              <Form.Item name="viTriMongMuon" label="Vị trí mong muốn" rules={[{ max: 150, message: 'Tối đa 150 ký tự.' }]}>
                <Input placeholder="Backend Intern" maxLength={150} />
              </Form.Item>
            </Col>
          </Row>

          <Form.Item label="File CV (PDF, tối đa 4 MB)">
            <Space direction="vertical" size={8} style={{ width: '100%' }}>
              {fileMoi ? (
                <Space wrap>
                  <FileTextOutlined />
                  <Text>{fileMoi.name}</Text>
                  <Text type="secondary">({formatBytes(fileMoi.size)})</Text>
                  <Button size="small" type="link" danger onClick={() => setFileMoi(null)}>
                    Bỏ chọn
                  </Button>
                </Space>
              ) : dangSua?.coFileCv && !xoaFile ? (
                <Space wrap>
                  <FileTextOutlined />
                  <Text>{dangSua.tenFileCv ?? 'cv.pdf'}</Text>
                  {dangSua.kichThuocFileCv ? <Text type="secondary">({formatBytes(dangSua.kichThuocFileCv)})</Text> : null}
                  <Button size="small" onClick={() => void taiCv(dangSua)} loading={dangTai === dangSua.maHoSoCaNhan}>
                    Tải về
                  </Button>
                  <Button size="small" danger onClick={() => setXoaFile(true)}>
                    Xóa file
                  </Button>
                </Space>
              ) : xoaFile ? (
                <Space wrap>
                  <Text type="warning">File PDF sẽ bị xóa khi lưu hồ sơ.</Text>
                  <Button size="small" type="link" onClick={() => setXoaFile(false)}>
                    Hoàn tác
                  </Button>
                </Space>
              ) : (
                <Text type="secondary">Chưa có file PDF. Bạn có thể tải file lên hoặc chỉ dùng nội dung nhập trên web.</Text>
              )}

              <Upload accept=".pdf,application/pdf" showUploadList={false} beforeUpload={chonFile} maxCount={1}>
                <Button icon={<CloudUploadOutlined />}>{fileMoi || (dangSua?.coFileCv && !xoaFile) ? 'Chọn file khác' : 'Chọn file PDF'}</Button>
              </Upload>
            </Space>
          </Form.Item>

          <Form.Item
            name="urlHoSoNangLucSo"
            label="Link hồ sơ năng lực số (tùy chọn)"
            extra="Dán link hồ sơ của chính bạn (https://<ten>.id.vn) — hệ thống kiểm tra trang có đúng họ tên/mã sinh viên của bạn và thuộc Trường ĐH Sư phạm Kỹ thuật - ĐH Đà Nẵng; link của người khác sẽ bị chặn."
            rules={[
              { max: 500, message: 'Tối đa 500 ký tự.' },
              { pattern: /^https?:\/\//i, message: 'Đường dẫn phải bắt đầu bằng http:// hoặc https://' },
            ]}
          >
            <Input placeholder="https://hosonanglucso.ute.udn.vn/…" maxLength={500} />
          </Form.Item>

          {dangSua?.urlFileCv ? (
            <Form.Item
              name="urlFileCv"
              label="Link CV cũ (không bắt buộc)"
              extra="Để trống nếu muốn bỏ link cũ và chỉ dùng file PDF / nội dung trên web."
              rules={[
                { max: 255, message: 'Tối đa 255 ký tự.' },
                { pattern: /^https?:\/\//i, message: 'Đường dẫn phải bắt đầu bằng http:// hoặc https://' },
              ]}
            >
              <Input placeholder="https://drive.google.com/…" maxLength={255} />
            </Form.Item>
          ) : null}

          <Form.Item
            name="thuGioiThieu"
            label="Thư giới thiệu"
            rules={[{ max: 2000, message: 'Tối đa 2.000 ký tự.' }]}
          >
            <Input.TextArea rows={4} maxLength={2000} showCount placeholder="Giới thiệu ngắn về bản thân, điểm mạnh, mục tiêu thực tập…" />
          </Form.Item>

          <div style={{ marginBottom: 16 }}>
            <Space wrap size={8} style={{ marginBottom: 8 }}>
              <Text strong>Nội dung kèm theo (từ hồ sơ cá nhân)</Text>
              {(kyNangs.length === 0 && kinhNghiems.length === 0 && chungChis.length === 0) ? (
                <Tag color="orange">Hồ sơ cá nhân đang trống</Tag>
              ) : (
                <Tag color="blue">
                  Kỹ năng ({kyNangs.length}) · Kinh nghiệm ({kinhNghiems.length}) · Chứng chỉ ({chungChis.length})
                </Tag>
              )}
              <Button type="link" size="small" style={{ padding: 0 }} onClick={() => navigate('/ho-so')}>
                Mở Hồ sơ cá nhân để bổ sung/sửa
              </Button>
            </Space>
            <Text type="secondary" style={{ fontSize: 12, display: 'block' }}>
              Kỹ năng, kinh nghiệm và chứng chỉ chỉ khai một lần ở Hồ sơ cá nhân (nguồn duy nhất).
              CV này sẽ tự lấy toàn bộ dữ liệu đó khi lưu; doanh nghiệp xem đúng nội dung này khi bạn ứng tuyển.
            </Text>
          </div>

        </Form>
      </Modal>

    </div>
  )
}
