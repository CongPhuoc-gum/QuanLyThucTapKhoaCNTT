import { DeleteOutlined, EditOutlined, FileTextOutlined, PlusOutlined, ReloadOutlined } from '@ant-design/icons'
import {
  App as AntdApp,
  Button,
  Card,
  Col,
  Empty,
  Form,
  Input,
  Modal,
  Popconfirm,
  Row,
  Select,
  Space,
  Tag,
  Typography,
} from 'antd'
import { useEffect, useState } from 'react'
import { PageHeader } from '../components/PageHeader'
import { formatDate, formatDateTime } from '../lib/format'
import { http, toApiError } from '../lib/http'
import type { ChungChi, HoSoCaNhan, KinhNghiem, KyNangSinhVien } from '../types/models'

const { Text, Paragraph, Title } = Typography

interface FormValues {
  tieuDe: string
  viTriMongMuon?: string
  urlFileCv?: string
  thuGioiThieu?: string
  maKyNangs: string[]
  maKinhNghiems: string[]
  maChungChis: string[]
}

/**
 * Hồ sơ ứng tuyển (CV) của sinh viên: mỗi sinh viên tạo nhiều hồ sơ,
 * chọn kỹ năng / kinh nghiệm / chứng chỉ đã khai trong hồ sơ cá nhân.
 */
export function HoSoCaNhanPage() {
  const { message } = AntdApp.useApp()
  const [form] = Form.useForm<FormValues>()

  const [danhSach, setDanhSach] = useState<HoSoCaNhan[]>([])
  const [kyNangs, setKyNangs] = useState<KyNangSinhVien[]>([])
  const [kinhNghiems, setKinhNghiems] = useState<KinhNghiem[]>([])
  const [chungChis, setChungChis] = useState<ChungChi[]>([])

  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [moForm, setMoForm] = useState(false)
  const [dangSua, setDangSua] = useState<HoSoCaNhan | null>(null)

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
      const [kn, kinhNghiem, chungChi] = await Promise.all([
        http.get<KyNangSinhVien[]>('/ho-so-sinh-vien/ky-nang'),
        http.get<KinhNghiem[]>('/ho-so-sinh-vien/kinh-nghiem'),
        http.get<ChungChi[]>('/ho-so-sinh-vien/chung-chi'),
      ])
      setKyNangs(kn)
      setKinhNghiems(kinhNghiem)
      setChungChis(chungChi)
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
    form.resetFields()
    form.setFieldsValue({ maKyNangs: [], maKinhNghiems: [], maChungChis: [] })
    setMoForm(true)
  }

  const moSua = (hoSo: HoSoCaNhan) => {
    setDangSua(hoSo)
    form.setFieldsValue({
      tieuDe: hoSo.tieuDe,
      viTriMongMuon: hoSo.viTriMongMuon ?? undefined,
      urlFileCv: hoSo.urlFileCv ?? undefined,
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
      urlFileCv: values.urlFileCv?.trim() || null,
      thuGioiThieu: values.thuGioiThieu?.trim() || null,
      maKyNangs: values.maKyNangs ?? [],
      maKinhNghiems: values.maKinhNghiems ?? [],
      maChungChis: values.maChungChis ?? [],
    }
    try {
      if (dangSua) {
        await http.put(`/ho-so-ca-nhan/${dangSua.maHoSoCaNhan}`, body)
        message.success('Đã cập nhật hồ sơ ứng tuyển')
      } else {
        await http.post('/ho-so-ca-nhan', body)
        message.success('Đã tạo hồ sơ ứng tuyển')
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

  return (
    <div>
      <PageHeader
        title="CV ứng tuyển"
        description="Tạo nhiều hồ sơ với nội dung khác nhau, chọn một hồ sơ khi ứng tuyển vào bài tuyển dụng."
        extra={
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
          <Empty description="Bạn chưa có hồ sơ ứng tuyển nào">
            <Button type="primary" icon={<PlusOutlined />} onClick={moTaoMoi}>
              Tạo hồ sơ đầu tiên
            </Button>
          </Empty>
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
                      <Button size="small" danger icon={<DeleteOutlined />} />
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

                  {hoSo.urlFileCv ? (
                    <a href={hoSo.urlFileCv} target="_blank" rel="noreferrer">
                      <FileTextOutlined /> Xem file CV đính kèm
                    </a>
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
        width={720}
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

          <Form.Item
            name="urlFileCv"
            label="Đường dẫn file CV (PDF)"
            rules={[
              { max: 255, message: 'Tối đa 255 ký tự.' },
              { pattern: /^https?:\/\//i, message: 'Đường dẫn phải bắt đầu bằng http:// hoặc https://' },
            ]}
          >
            <Input placeholder="https://drive.google.com/…" maxLength={255} />
          </Form.Item>

          <Form.Item
            name="thuGioiThieu"
            label="Thư giới thiệu"
            rules={[{ max: 2000, message: 'Tối đa 2.000 ký tự.' }]}
          >
            <Input.TextArea rows={4} maxLength={2000} showCount placeholder="Giới thiệu ngắn về bản thân, điểm mạnh, mục tiêu thực tập…" />
          </Form.Item>

          <Form.Item name="maKyNangs" label="Kỹ năng đính kèm">
            <Select
              mode="multiple"
              allowClear
              placeholder={kyNangs.length ? 'Chọn kỹ năng đã khai trong hồ sơ cá nhân' : 'Bạn chưa khai kỹ năng nào'}
              options={kyNangs.map((item) => ({
                value: item.maKyNang,
                label: `${item.tenKyNang ?? item.maDanhMucKyNang}${item.mucDo ? ` · ${item.mucDo}/10` : ''}`,
              }))}
            />
          </Form.Item>

          <Form.Item name="maKinhNghiems" label="Kinh nghiệm đính kèm">
            <Select
              mode="multiple"
              allowClear
              placeholder={kinhNghiems.length ? 'Chọn kinh nghiệm đã khai' : 'Bạn chưa khai kinh nghiệm nào'}
              options={kinhNghiems.map((item) => ({
                value: item.maKinhNghiem,
                label: [item.viTriLamViec, item.tenCongTy].filter(Boolean).join(' — ') || item.maKinhNghiem,
              }))}
            />
          </Form.Item>

          <Form.Item name="maChungChis" label="Chứng chỉ đính kèm">
            <Select
              mode="multiple"
              allowClear
              placeholder={chungChis.length ? 'Chọn chứng chỉ đã khai' : 'Bạn chưa khai chứng chỉ nào'}
              options={chungChis.map((item) => ({
                value: item.maChungChi,
                label: [item.tenChungChi, item.capDo].filter(Boolean).join(' · ') || item.maChungChi,
              }))}
            />
          </Form.Item>

          <Title level={5} style={{ fontSize: 13, marginBottom: 4 }}>
            Lưu ý
          </Title>
          <Text type="secondary" style={{ fontSize: 12 }}>
            Kỹ năng, kinh nghiệm và chứng chỉ lấy từ mục Hồ sơ sinh viên. Muốn bổ sung thì cập nhật ở trang Hồ sơ sinh viên trước.
          </Text>
        </Form>
      </Modal>
    </div>
  )
}
