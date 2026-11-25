# Frontend — Hệ thống quản lý thực tập tốt nghiệp (OJT)

Giao diện React 18 + TypeScript + Vite + Ant Design 5, phục vụ **8 vai trò**: Admin, GiaoVu,
GiangVien, SinhVien, NhanVienDN, LanhDaoKhoa, TrungKhoa, TrungBoMon. Trong `NhanVienDN` có
2 vai trò nội bộ **HR** / **Mentor** (hoặc `CaHai`), menu và thao tác tự lọc theo `vaiTroNoiBo`.

## Công nghệ

| Thư viện | Phiên bản | Ghi chú |
|----------|-----------|---------|
| React | 18.3 | Function component + hooks |
| TypeScript | 5.x | `strict`, build bằng `tsc -b` |
| Vite | 8.x | Dev server + build production |
| Ant Design | 5.29 | UI, form, table, modal, drawer |
| React Router | 6.30 | Route theo vai trò, `lazy()` code-split |
| axios | 1.x | Interceptor tự refresh token |
| dayjs | 1.x | Định dạng ngày giờ |

## Chạy ở máy

```powershell
cd frontend
npm install          # lần đầu
npm run dev          # http://localhost:5173
```

Dev server proxy `/api` → `http://localhost:5080` (xem `vite.config.ts`), nên cần chạy API backend trước.

```powershell
# Cửa sổ khác, tại thư mục gốc
dotnet run --project backend\src\Ojt.Api --urls "http://localhost:5080"
```

## Build & kiểm tra

```powershell
npm run build        # tsc -b + vite build → dist/
npm run preview      # xem thử bản build
npm run lint         # oxlint
```

Build production dùng nginx (xem `Dockerfile`, `nginx.conf`) và được chạy trong `docker-compose.yml`
tại **http://localhost:5081**, proxy `/api/` sang container `api:8080`.

## Cấu trúc

```
src/
├── App.tsx              # router + lazy() từng trang + guard theo vai trò
├── config.ts            # API_BASE_URL, STORAGE_KEYS, APP_NAME
├── types/               # api.ts (envelope, paged), models.ts (DTO response)
├── constants/labels.ts  # nhãn enum tiếng Việt + màu tag
├── lib/                 # storage, http (axios + refresh), format, hooks, apiHelpers, lookups
├── auth/                # AuthContext, RequireAuth / RequireRole
├── components/          # DataTable, StatusTag, PageHeader, ChonHoSoModal (chọn CV)
├── layout/              # navigation.tsx (menu theo vai trò + HR/Mentor), AppLayout.tsx
└── pages/               # 1 trang/khu tài nguyên dùng chung; bang-tin/ (feed SV), HoSoCaNhanPage (nhiều CV)
```

Nguyên tắc:

- Mỗi khu tài nguyên chỉ có **một trang**, hành động hiển thị theo `roles` của người dùng.
- Guard `RequireAuth` / `RequireRole` chặn URL sai quyền → `/403`.
- Không hard-code URL/màu/nhãn nghiệp vụ trong component: dùng `config.ts`, `constants/labels.ts`.
- Token lưu `localStorage`; axios tự refresh khi 401, hết hạn hoàn toàn thì phát sự kiện
  `ojt:unauthorized` để `AuthContext` đăng xuất.

## Tài khoản mẫu

Xem bảng trong `README.md` ở thư mục gốc (9 tài khoản seed, gồm `hr01@gmail.com` — HR và
`mentor01@gmail.com` — Mentor). Sau khi chạy `backend\scripts\demo-seed.ps1` (hoặc `.\run.ps1 -Demo`
tại thư mục gốc), hệ thống có sẵn dữ liệu cho mọi màn hình.
