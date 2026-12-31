import { CalendarOutlined, CheckCircleOutlined, CloseCircleOutlined, DownloadOutlined, ReloadOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Button, Card, Col, DatePicker, Form, Input, Modal, Row, Segmented, Select, Space, Spin, Switch, Tabs, Tag, Typography } from 'antd'
import type { TableColumnsType } from 'antd'
import dayjs from 'dayjs'
import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { DataTable } from '../components/DataTable'
import { PageHeader } from '../components/PageHeader'
import { StatusTag } from '../components/StatusTag'
import { HINH_THUC_PHONG_VAN, TRANG_THAI_UNG_TUYEN, optionsOf } from '../constants/labels'
import { taiFileApi } from '../lib/download'
import { formatDate, formatDateTime, toIso } from '../lib/format'
import { taiHetTheoTrang, useAsync, usePagedList } from '../lib/hooks'
import { http, toApiError } from '../lib/http'
import { R, R_QUAN_LY } from '../layout/navigation'
import type { PagedResult } from '../types/api'
import type { HoSoCaNhan, HoSoUngTuyen } from '../types/models'

const { Paragraph, Text } = Typography

interface MoiPvValues {
  ngayPhongVan: dayjs.Dayjs
  hinhThuc: string
  ghiChu?: string
}

interface KetQuaValues {
  tiepNhan: boolean
  lyDoTuChoi?: string
  ketQuaPhongVan?: string
  maMentor?: string
}

interface GanMentorValues {
  maMentor: string
}

interface NhanVienDnOption {
  maNhanVien: string
  hoTen: string | null
  email: string | null
  chucDanh: string | null
  vaiTroNoiBo: string
}

/** Hồ sơ ứng tuyển: doanh nghiệp mời phỏng vấn / nhập kết quả, sinh viên theo dõi. */
export function UngTuyenPage() {
  const { user, hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const [searchParams] = useSearchParams()

  const [trangThai, setTrangThai] = useState<string | undefined>(undefined)
  const [maBai] = useState<string | undefined>(searchParams.get('maBai') ?? undefined)
  const [tuKhoa, setTuKhoa] = useState('')

  const [detail, setDetail] = useState<HoSoUngTuyen | null>(null)
  const [pvTarget, setPvTarget] = useState<HoSoUngTuyen | null>(null)
  const [resultTarget, setResultTarget] = useState<HoSoUngTuyen | null>(null)
  const [mentorTarget, setMentorTarget] = useState<HoSoUngTuyen | null>(null)
  const [mentors, setMentors] = useState<NhanVienDnOption[]>([])
  const [saving, setSaving] = useState(false)
  const [pvForm] = Form.useForm<MoiPvValues>()
  const [resultForm] = Form.useForm<KetQuaValues>()
  const [mentorForm] = Form.useForm<GanMentorValues>()

  const [cv, setCv] = useState<HoSoCaNhan | null>(null)
  const [cvLoading, setCvLoading] = useState(false)
  const [dangTaiCv, setDangTaiCv] = useState(false)

  // Khi mở chi tiết, tải nội dung CV đầy đủ (kỹ năng/kinh nghiệm/chứng chỉ)
  // để doanh nghiệp đọc ngay trên web, không phải mở link ngoài.
  useEffect(() => {
    const maHoSoCaNhan = detail?.maHoSoCaNhan
    if (!maHoSoCaNhan) {
      // oxlint-disable-next-line react/set-state-in-effect
      setCv(null)
      setCvLoading(false)
      return
    }

    let huy = false
    setCv(null)
    setCvLoading(true)
    http
      .get<HoSoCaNhan>(`/ho-so-ca-nhan/${maHoSoCaNhan}`)
      .then((data) => {
        if (!huy) setCv(data)
      })
      .catch(() => {
        if (!huy) setCv(null)
      })
      .finally(() => {
        if (!huy) setCvLoading(false)
      })

    return () => {
      huy = true
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [detail?.maHoSoCaNhan])

  const taiCv = async (hoSo: { maHoSoCaNhan?: string | null; tenFileCv?: string | null }) => {
    if (!hoSo.maHoSoCaNhan) return
    setDangTaiCv(true)
    try {
      await taiFileApi(`/ho-so-ca-nhan/${hoSo.maHoSoCaNhan}/file-cv`, undefined, hoSo.tenFileCv ?? 'cv.pdf')
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setDangTaiCv(false)
    }
  }

  // HR/CaHai của doanh nghiệp hoặc Giáo vụ/Admin được lọc hồ sơ, mời PV và gán mentor.
  const laHr =
    hasRole(...R_QUAN_LY) ||
    (hasRole(R.NhanVienDN) && (user?.vaiTroNoiBo === 'HR' || user?.vaiTroNoiBo === 'CaHai'))
  const canDecide = laHr

  const list = usePagedList<HoSoUngTuyen>(
    (page, pageSize) =>
      http.get<PagedResult<HoSoUngTuyen>>('/ung-tuyen', {
        page,
        pageSize,
        maBai,
        trangThai,
        tuKhoa: tuKhoa || undefined,
      }),
    [maBai, trangThai, tuKhoa],
  )

  // Chế độ pipeline (chỉ HR/CaHai và giáo vụ quản lý): kéo theo cột trạng thái thay vì bảng dài.
  const [cheDoXem, setCheDoXem] = useState<'bang' | 'pipeline'>('bang')
  const pipeline = useAsync(async () => {
    if (cheDoXem !== 'pipeline' || !laHr) return { items: [] as HoSoUngTuyen[], totalItems: 0, page: 1, pageSize: 200, totalPages: 0 }
    const trang = await taiHetTheoTrang((page, pageSize) =>
      http.get<PagedResult<HoSoUngTuyen>>('/ung-tuyen', { page, pageSize, maBai, tuKhoa: tuKhoa || undefined }),
    )
    return { items: trang.items, totalItems: trang.totalItems, page: 1, pageSize: 200, totalPages: 0 }
  }, [cheDoXem, laHr, maBai, tuKhoa])

  const loadMentors = async () => {
    if (mentors.length > 0) return
    try {
      const data = await http.get<NhanVienDnOption[]>('/ung-tuyen/mentor')
      setMentors(data)
    } catch {
      setMentors([])
    }
  }

  const submitMoiPv = async (values: MoiPvValues) => {
    if (!pvTarget) return
    setSaving(true)
    try {
      await http.patch(`/ung-tuyen/${pvTarget.maHoSo}/moi-phong-van`, {
        ngayPhongVan: toIso(values.ngayPhongVan),
        hinhThuc: values.hinhThuc,
        ghiChu: values.ghiChu?.trim() || null,
      })
      message.success('Đã gửi lời mời phỏng vấn cho sinh viên')
      setPvTarget(null)
      list.reload()
      pipeline.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const submitKetQua = async (values: KetQuaValues) => {
    if (!resultTarget) return
    setSaving(true)
    try {
      const data = await http.patch<{ soLuongConLai: number; daGuiEmail: boolean }>(
        `/ung-tuyen/${resultTarget.maHoSo}/ket-qua`,
        {
          tiepNhan: values.tiepNhan,
          lyDoTuChoi: values.tiepNhan ? null : values.lyDoTuChoi?.trim() || null,
          ketQuaPhongVan: values.ketQuaPhongVan?.trim() || null,
          maMentor: values.tiepNhan ? values.maMentor || null : null,
        },
      )
      message.success(
        values.tiepNhan
          ? `Đã tiếp nhận sinh viên. Số lượng còn lại của bài tuyển dụng: ${data.soLuongConLai}`
          : 'Đã ghi nhận từ chối ứng viên',
      )
      setResultTarget(null)
      list.reload()
      pipeline.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const submitGanMentor = async (values: GanMentorValues) => {
    if (!mentorTarget) return
    setSaving(true)
    try {
      await http.patch(`/ung-tuyen/${mentorTarget.maHoSo}/gan-mentor`, { maMentor: values.maMentor })
      message.success('Đã gán mentor phụ trách hồ sơ')
      setMentorTarget(null)
      list.reload()
      pipeline.reload()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  const columns: TableColumnsType<HoSoUngTuyen> = [
    {
      title: 'Sinh viên',
      dataIndex: 'hoTenSinhVien',
      width: 180,
      render: (_, record) => (
        <div>
          <div style={{ fontWeight: 600 }}>{record.hoTenSinhVien ?? record.maSinhVien}</div>
          <div className="ojt-muted">
            {record.maSoSinhVien ?? '—'} · {record.lop ?? '—'} · {record.emailSinhVien ?? ''}
          </div>
        </div>
      ),
    },
    {
      title: 'Vị trí / doanh nghiệp',
      key: 'viTri',
      width: 200,
      render: (_, record) => (
        <div>
          <div>{record.tenViTri ?? '—'}</div>
          <div className="ojt-muted">{record.tenDoanhNghiep ?? '—'}</div>
        </div>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'trangThai',
      width: 120,
      render: (value: string) => <StatusTag map={TRANG_THAI_UNG_TUYEN} value={value} />,
    },
    {
      title: 'Nộp / phỏng vấn',
      key: 'thoiGian',
      width: 170,
      render: (_, record) => (
        <div>
          <div>Nộp: {formatDateTime(record.ngayNop)}</div>
          <div className="ojt-muted">
            {record.ngayPhongVan
              ? `PV: ${formatDateTime(record.ngayPhongVan)}${record.hinhThucPhongVan ? ` · ${record.hinhThucPhongVan}` : ''}`
              : 'Chưa có lịch PV'}
          </div>
        </div>
      ),
    },
    {
      title: 'Mentor phụ trách',
      key: 'mentor',
      width: 150,
      render: (_, record) =>
        record.tenMentor ? (
          <div>
            <div>{record.tenMentor}</div>
            <div className="ojt-muted">{record.emailMentor ?? ''}</div>
          </div>
        ) : (
          <span className="ojt-muted">Chưa gán</span>
        ),
    },
    {
      title: '',
      key: 'actions',
      width: 180,
      fixed: 'right' as const,
      render: (_, record) => (
        <Space wrap>
          <Button size="small" onClick={() => setDetail(record)}>
            Chi tiết
          </Button>
          {canDecide && record.trangThai !== 'TuChoi' ? (
            <Button
              size="small"
              onClick={() => {
                void loadMentors()
                mentorForm.setFieldsValue({ maMentor: record.maMentor ?? undefined })
                setMentorTarget(record)
              }}
            >
              Gán mentor
            </Button>
          ) : null}
          {canDecide && record.trangThai === 'ChoDuyet' ? (
            <Button
              size="small"
              type="primary"
              icon={<CalendarOutlined />}
              onClick={() => {
                pvForm.setFieldsValue({ ngayPhongVan: dayjs().add(3, 'day').hour(9).minute(0), hinhThuc: 'ONLINE' })
                setPvTarget(record)
              }}
            >
              Mời PV
            </Button>
          ) : null}
          {canDecide && record.trangThai === 'MoiPV' ? (
            <Button
              size="small"
              type="primary"
              onClick={() => {
                void loadMentors()
                resultForm.setFieldsValue({ tiepNhan: true })
                setResultTarget(record)
              }}
            >
              Kết quả
            </Button>
          ) : null}
        </Space>
      ),
    },
  ]

  return (
    <div>
      <PageHeader
        title="Hồ sơ ứng tuyển"
        description={
          hasRole(R.SinhVien)
            ? 'Các hồ sơ bạn đã nộp và kết quả xử lý từ doanh nghiệp.'
            : hasRole(R.NhanVienDN) && user?.vaiTroNoiBo === 'Mentor'
              ? 'Các hồ sơ HR đã gán bạn phụ trách hướng dẫn.'
              : 'Danh sách sinh viên ứng tuyển vào bài tuyển dụng của doanh nghiệp.'
        }
        actions={
          <Button icon={<ReloadOutlined />} onClick={list.reload}>
            Làm mới
          </Button>
        }
      />

      <Card>
        <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
          <Col xs={24} sm={12} md={8}>
            <Input.Search placeholder="Tên sinh viên, MSSV, email…" allowClear onSearch={setTuKhoa} />
          </Col>
          <Col xs={24} sm={12} md={5}>
            <Select
              allowClear
              placeholder="Trạng thái"
              style={{ width: '100%' }}
              value={trangThai}
              onChange={setTrangThai}
              options={optionsOf(TRANG_THAI_UNG_TUYEN)}
            />
          </Col>
          {laHr ? (
            <Col xs={24} sm={12} md={4}>
              <Segmented
                block
                value={cheDoXem}
                onChange={(v) => setCheDoXem(v as 'bang' | 'pipeline')}
                options={[
                  { label: 'Bảng', value: 'bang' },
                  { label: 'Pipeline', value: 'pipeline' },
                ]}
              />
            </Col>
          ) : null}
          <Col xs={24} sm={12} md={5}>
            <Button
              disabled={!maBai}
              onClick={() => {
                window.location.href = '/ung-tuyen'
              }}
            >
              Bỏ lọc theo bài tuyển dụng
            </Button>
          </Col>
          {hasRole(...R_QUAN_LY) ? (
            <Col xs={24} sm={12} md={6}>
              <Alert type="info" showIcon message={`Tổng ${list.total} hồ sơ`} />
            </Col>
          ) : null}
        </Row>

        {cheDoXem === 'pipeline' && laHr && pipeline.data && pipeline.data.totalItems > 2000 ? (
          <Alert
            type="warning"
            showIcon
            style={{ marginBottom: 12 }}
            message={`Tổng ${pipeline.data.totalItems} hồ sơ — pipeline đã tải tối đa 2.000 hồ sơ gần nhất; dùng bộ lọc để thu hẹp hoặc chuyển sang chế độ Bảng.`}
          />
        ) : null}
        {cheDoXem === 'pipeline' && laHr ? (
          <div style={{ display: 'flex', gap: 12, overflowX: 'auto', paddingBottom: 8 }}>
            {(['ChoDuyet', 'MoiPV', 'TiepNhan', 'TuChoi'] as const).map((tt) => {
              const cacHoSo = (pipeline.data?.items ?? []).filter((h) => h.trangThai === tt)
              return (
                <div key={tt} style={{ minWidth: 262, flex: 1 }}>
                  <div style={{ marginBottom: 8, display: 'flex', alignItems: 'center', gap: 8 }}>
                    <StatusTag map={TRANG_THAI_UNG_TUYEN} value={tt} />
                    <Tag>{cacHoSo.length}</Tag>
                  </div>
                  <Space direction="vertical" size={8} style={{ width: '100%' }}>
                    {cacHoSo.map((record) => (
                      <Card key={record.maHoSo} size="small">
                        <div style={{ fontWeight: 600 }}>{record.hoTenSinhVien ?? record.maSinhVien}</div>
                        <div className="ojt-muted">
                          {record.maSoSinhVien ?? '—'} · {record.lop ?? '—'}
                        </div>
                        <div style={{ marginTop: 4 }}>{record.tenViTri ?? '—'}</div>
                        <div className="ojt-muted">
                          {record.tenDoanhNghiep ?? '—'} · Nộp {formatDateTime(record.ngayNop)}
                        </div>
                        {record.tenMentor ? (
                          <div className="ojt-muted">Mentor: {record.tenMentor}</div>
                        ) : null}
                        <Space wrap style={{ marginTop: 8 }}>
                          <Button size="small" onClick={() => setDetail(record)}>
                            Chi tiết
                          </Button>
                          {tt === 'ChoDuyet' ? (
                            <Button
                              size="small"
                              type="primary"
                              icon={<CalendarOutlined />}
                              onClick={() => {
                                pvForm.setFieldsValue({
                                  ngayPhongVan: dayjs().add(3, 'day').hour(9).minute(0),
                                  hinhThuc: 'ONLINE',
                                })
                                setPvTarget(record)
                              }}
                            >
                              Mời PV
                            </Button>
                          ) : null}
                          {tt === 'MoiPV' ? (
                            <Button
                              size="small"
                              type="primary"
                              onClick={() => {
                                void loadMentors()
                                resultForm.setFieldsValue({ tiepNhan: true })
                                setResultTarget(record)
                              }}
                            >
                              Kết quả
                            </Button>
                          ) : null}
                          {tt !== 'TuChoi' ? (
                            <Button
                              size="small"
                              onClick={() => {
                                void loadMentors()
                                mentorForm.setFieldsValue({ maMentor: record.maMentor ?? undefined })
                                setMentorTarget(record)
                              }}
                            >
                              Gán mentor
                            </Button>
                          ) : null}
                        </Space>
                      </Card>
                    ))}
                    {cacHoSo.length === 0 ? <div className="ojt-muted">Trống</div> : null}
                  </Space>
                </div>
              )
            })}
          </div>
        ) : (
          <DataTable list={list} columns={columns} rowKey="maHoSo" scrollX={1000} emptyText="Chưa có hồ sơ ứng tuyển" />
        )}
      </Card>

      <Modal
        title="Chi tiết hồ sơ ứng tuyển"
        open={Boolean(detail)}
        width="min(960px, 94vw)"
      centered
      styles={{ body: { maxHeight: "72vh", overflowY: "auto", padding: 24 } }}
        onCancel={() => setDetail(null)}
        footer={<Button onClick={() => setDetail(null)}>Đóng</Button>}
      >
        {detail ? (
          <Space direction="vertical" size={8} style={{ width: '100%' }}>
            <div>
              <b>{detail.hoTenSinhVien}</b> — {detail.maSoSinhVien} ({detail.lop})
            </div>
            <div>Vị trí: {detail.tenViTri}</div>
            <div>Doanh nghiệp: {detail.tenDoanhNghiep}</div>
            <div>
              Trạng thái: <StatusTag map={TRANG_THAI_UNG_TUYEN} value={detail.trangThai} />
            </div>
            <div>Ngày nộp: {formatDateTime(detail.ngayNop)}</div>

            <Tabs
              items={[
                {
                  key: 'cv',
                  label: 'Hồ sơ CV',
                  children: (
                    <>
            <div>
              <b>{detail.tieuDeHoSo ?? 'Chưa gắn hồ sơ'}</b>
              {detail.viTriMongMuon ? <Text type="secondary"> · {detail.viTriMongMuon}</Text> : null}
            </div>

            {cvLoading ? (
              <Spin size="small" />
            ) : cv ? (
              <>
                {cv.thuGioiThieu ? <Paragraph style={{ marginBottom: 0 }}>{cv.thuGioiThieu}</Paragraph> : null}

                {cv.coFileCv ? (
                  <Button size="small" icon={<DownloadOutlined />} loading={dangTaiCv} onClick={() => void taiCv(cv)}>
                    Tải CV PDF{cv.tenFileCv ? `: ${cv.tenFileCv}` : ''}
                  </Button>
                ) : cv.urlFileCv ? (
                  <a href={cv.urlFileCv} target="_blank" rel="noreferrer">
                    Xem link CV cũ
                  </a>
                ) : (
                  <Text type="secondary">CV chưa đính kèm file PDF.</Text>
                )}

                {cv.urlHoSoNangLucSo ? (
                  <div>
                    <a href={cv.urlHoSoNangLucSo} target="_blank" rel="noreferrer">
                      Hồ sơ năng lực số của sinh viên
                    </a>
                  </div>
                ) : null}

                <div>
                  <Text strong>Kỹ năng ({cv.kyNangs.length})</Text>
                  {cv.kyNangs.length ? (
                    <div style={{ marginTop: 4 }}>
                      <Space size={[4, 4]} wrap>
                        {cv.kyNangs.map((kn) => (
                          <Tag key={kn.maKyNang} color="blue" bordered={false}>
                            {kn.tenKyNang ?? kn.maDanhMucKyNang}
                            {kn.mucDo ? ` · ${kn.mucDo}/10` : ''}
                          </Tag>
                        ))}
                      </Space>
                    </div>
                  ) : (
                    <div>
                      <Text type="secondary">Chưa chọn kỹ năng</Text>
                    </div>
                  )}
                </div>

                <div>
                  <Text strong>Kinh nghiệm ({cv.kinhNghiems.length})</Text>
                  {cv.kinhNghiems.length ? (
                    <ul style={{ margin: '4px 0 0', paddingLeft: 18 }}>
                      {cv.kinhNghiems.map((item) => (
                        <li key={item.maKinhNghiem}>
                          <b>{item.viTriLamViec || 'Kinh nghiệm'}</b> — {item.tenCongTy || '—'}
                          {item.tuNgay
                            ? ` (${formatDate(item.tuNgay)}${item.denNgay ? ` → ${formatDate(item.denNgay)}` : ''})`
                            : ''}
                          {item.moTaCongViec ? <div className="ojt-muted">{item.moTaCongViec}</div> : null}
                        </li>
                      ))}
                    </ul>
                  ) : (
                    <div>
                      <Text type="secondary">Chưa chọn kinh nghiệm</Text>
                    </div>
                  )}
                </div>

                <div>
                  <Text strong>Chứng chỉ ({cv.chungChis.length})</Text>
                  {cv.chungChis.length ? (
                    <ul style={{ margin: '4px 0 0', paddingLeft: 18 }}>
                      {cv.chungChis.map((item) => (
                        <li key={item.maChungChi}>
                          {item.tenChungChi || 'Chứng chỉ'} {item.capDo ? `· ${item.capDo}` : ''}{' '}
                          {item.soDiem ? `· ${item.soDiem} điểm` : ''}
                          {item.noiCap ? <span className="ojt-muted"> · {item.noiCap}</span> : null}
                        </li>
                      ))}
                    </ul>
                  ) : (
                    <div>
                      <Text type="secondary">Chưa chọn chứng chỉ</Text>
                    </div>
                  )}
                </div>
              </>
            ) : detail.coFileCv ? (
              <Button size="small" icon={<DownloadOutlined />} loading={dangTaiCv} onClick={() => void taiCv(detail)}>
                Tải CV PDF{detail.tenFileCv ? `: ${detail.tenFileCv}` : ''}
              </Button>
            ) : detail.urlFileCv ? (
              <a href={detail.urlFileCv} target="_blank" rel="noreferrer">
                Xem link CV cũ
              </a>
            ) : (
              <Text type="secondary">Hồ sơ ứng tuyển này chưa có nội dung CV.</Text>
            )}

            {detail.urlHoSoNangLucSo ? (
              <div>
                <a href={detail.urlHoSoNangLucSo} target="_blank" rel="noreferrer">
                  Hồ sơ năng lực số của sinh viên
                </a>
              </div>
            ) : null}

                    </>
                  ),
                },
                {
                  key: 'xuly',
                  label: 'Xử lý ứng tuyển',
                  children: (
                    <Space direction="vertical" size={4} style={{ width: '100%' }}>
            <div>
              Mentor phụ trách: {detail.tenMentor ?? '—'}
              {detail.ngayGanMentor ? ` · gán ${formatDateTime(detail.ngayGanMentor)}` : ''}
            </div>
            <div>Phỏng vấn: {detail.ngayPhongVan ? formatDateTime(detail.ngayPhongVan) : '—'}</div>
            <div>Kết quả phỏng vấn: {detail.ketQuaPhongVan || '—'}</div>
            <div>Lý do từ chối: {detail.lyDoTuChoi || '—'}</div>
            <div>Ngày quyết định: {formatDateTime(detail.ngayQuyetDinh)}</div>
                    </Space>
                  ),
                },
              ]}
            />

          </Space>
        ) : null}
      </Modal>

      <Modal
        open={Boolean(pvTarget)}
        title={`Mời phỏng vấn: ${pvTarget?.hoTenSinhVien ?? ''}`}
        okText="Gửi lời mời"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setPvTarget(null)}
        onOk={() => pvForm.submit()}
        forceRender
      >
        <Alert type="info" showIcon style={{ marginBottom: 16 }} message="Hệ thống gửi thông báo + email cho sinh viên." />
        <Form<MoiPvValues> form={pvForm} layout="vertical" onFinish={submitMoiPv} initialValues={{ hinhThuc: 'ONLINE' }}>
          <Form.Item name="ngayPhongVan" label="Thời gian phỏng vấn" rules={[{ required: true, message: 'Chọn thời gian.' }]}>
            <DatePicker showTime format="DD/MM/YYYY HH:mm" style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="hinhThuc" label="Hình thức" rules={[{ required: true }]}>
            <Select options={optionsOf(HINH_THUC_PHONG_VAN)} />
          </Form.Item>
          <Form.Item name="ghiChu" label="Ghi chú">
            <Input.TextArea rows={2} maxLength={500} showCount placeholder="Link phỏng vấn, địa điểm…" />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={Boolean(resultTarget)}
        title={`Kết quả phỏng vấn: ${resultTarget?.hoTenSinhVien ?? ''}`}
        okText="Lưu kết quả"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setResultTarget(null)}
        onOk={() => resultForm.submit()}
        forceRender
      >
        <Form<KetQuaValues> form={resultForm} layout="vertical" onFinish={submitKetQua} initialValues={{ tiepNhan: true }}>
          <Form.Item name="tiepNhan" label="Quyết định" valuePropName="checked">
            <Switch checkedChildren={<CheckCircleOutlined />} unCheckedChildren={<CloseCircleOutlined />} />
          </Form.Item>
          <Form.Item noStyle shouldUpdate={(prev, next) => prev.tiepNhan !== next.tiepNhan}>
            {({ getFieldValue }) =>
              getFieldValue('tiepNhan') ? (
                <>
                  <Alert
                    type="success"
                    showIcon
                    style={{ marginBottom: 16 }}
                    message="Tiếp nhận sinh viên sẽ trừ 1 slot tuyển dụng của bài đăng."
                  />
                  <Form.Item
                    name="maMentor"
                    label="Mentor phụ trách"
                    rules={
                      mentors.length > 0
                        ? [{ required: true, message: 'Chọn mentor phụ trách cho sinh viên.' }]
                        : []
                    }
                    extra={
                      mentors.length > 0
                        ? 'HR lọc hồ sơ rồi chuyển cho mentor hướng dẫn.'
                        : 'Doanh nghiệp chưa có nhân viên loại Mentor — có thể bổ sung khi tạo phiên thực tập.'
                    }
                  >
                    <Select
                      allowClear
                      placeholder="Chọn mentor"
                      options={mentors.map((m) => ({
                        value: m.maNhanVien,
                        label: `${m.hoTen ?? m.email ?? m.maNhanVien}${m.chucDanh ? ` — ${m.chucDanh}` : ''}`,
                      }))}
                      onOpenChange={(open) => {
                        if (open) void loadMentors()
                      }}
                    />
                  </Form.Item>
                </>
              ) : (
                <Form.Item name="lyDoTuChoi" label="Lý do từ chối" rules={[{ required: true, message: 'Nhập lý do từ chối.' }]}>
                  <Input.TextArea rows={2} maxLength={500} showCount />
                </Form.Item>
              )
            }
          </Form.Item>
          <Form.Item name="ketQuaPhongVan" label="Nhận xét / kết quả phỏng vấn">
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        open={Boolean(mentorTarget)}
        title={`Gán mentor phụ trách: ${mentorTarget?.hoTenSinhVien ?? ''}`}
        okText="Gán mentor"
        cancelText="Hủy"
        confirmLoading={saving}
        onCancel={() => setMentorTarget(null)}
        onOk={() => mentorForm.submit()}
        forceRender
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Mentor sẽ thấy hồ sơ này, hướng dẫn nhật ký và chấm điểm quá trình."
        />
        <Form<GanMentorValues> form={mentorForm} layout="vertical" onFinish={submitGanMentor}>
          <Form.Item name="maMentor" label="Mentor" rules={[{ required: true, message: 'Chọn mentor phụ trách.' }]}>
            <Select
              placeholder="Chọn mentor của doanh nghiệp"
              options={mentors.map((m) => ({
                value: m.maNhanVien,
                label: `${m.hoTen ?? m.email ?? m.maNhanVien}${m.chucDanh ? ` — ${m.chucDanh}` : ''}`,
              }))}
            />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}
