# Đưa OJT lên mạng (Vercel + PostgreSQL cloud)

Mục tiêu: có một link `https://<ten-du-an>.vercel.app` để ai có link cũng mở được,
không cần bật máy cá nhân.

## Link đang chạy

- Web: **https://ojt-ute.vercel.app**
- API: `https://ojt-ute.vercel.app/api/v1`
- Database: Neon Postgres (Vercel Marketplace), project `ojt-ute`, resource `ojt-db`.
- Mọi tài khoản demo (kể cả admin) dùng mật khẩu mặc định **`Abc123456@`** và không bị
  bắt buộc đổi lần đầu, để tiện demo 8 vai trò; người dùng tự đổi trong **Tài khoản của tôi**.
  Quản trị/giáo vụ có nút **Đặt lại mật khẩu** để trả một tài khoản về mặc định.
  **Không dùng link này cho dữ liệu thật.**

## Kiến trúc

```
Trình duyệt
   │
   ▼
Vercel (1 project, 1 domain)
   ├── /api/*  ──►  service "api"  (ASP.NET Core 8, Docker)
   └── /*      ──►  service "web"  (React + Vite, static)
                         │
                         ▼
                  PostgreSQL cloud (Neon/Supabase)
```

- Frontend là **static site** (Vite build) nên tải nhanh, không tốn function; API chạy trong container.
- Frontend và API **cùng domain** nên không cần CORS, không cần sửa `API_BASE_URL`.
- API chạy trong container, không dùng Vercel Function runtime .NET (Vercel không có runtime .NET native).
- API tự đọc biến `PORT` do Render/Vercel cấp (mặc định container dùng cổng 80).
- Database nằm ngoài Vercel (Neon free là đủ cho demo).
- Redis và SMTP tắt trên môi trường public; ứng dụng tự fallback in-memory / chỉ lưu thông báo trong DB.
- **Test Console mặc định tắt ở Production** để không lộ tài khoản seed. Swagger cũng tắt mặc định.

> Vercel Services + Container Runtime đang ở giai đoạn **Beta**. Nếu build lỗi ở bước
> services/container, xem mục "Nếu Vercel Services lỗi" ở cuối.

## 1. Tạo database

1. Vào https://neon.tech (hoặc Vercel Dashboard → Storage → Neon) tạo project PostgreSQL.
2. Copy **connection string** dạng:

   ```
   postgresql://user:password@ep-xxx.ap-southeast-1.aws.neon.tech/neondb?sslmode=require
   ```

3. Tại thư mục gốc dự án, nạp schema + seed (chỉ chạy lần đầu):

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File deploy\init-db.ps1 `
     -DatabaseUrl "postgresql://user:password@ep-xxx.../neondb?sslmode=require"
   ```

   Script dùng Docker `postgres:15-alpine` để có `psql`, không cần cài PostgreSQL ở máy.
   Kết quả: 34 bảng + dữ liệu seed (9 tài khoản).

## 2. Import project vào Vercel

Cách A — qua Dashboard:

1. https://vercel.com/new → Import Git Repository → chọn repo `QuanLyThucTapKhoaCNTT`.
2. **Root Directory**: để trống (thư mục gốc repo, nơi có `vercel.json`).
3. Framework Preset: **Other**.
4. Thêm Environment Variables (Production):

   | Biến | Giá trị |
   |------|---------|
   | `DATABASE_URL` | connection string Neon ở bước 1 |
   | `Jwt__Key` | chuỗi ngẫu nhiên ≥ 32 ký tự (xem lệnh bên dưới) |
   | `Redis__Enabled` | `false` |
   | `Smtp__Enabled` | `false` |
   | `Notifications__NhacHanNop__Enabled` | `false` |
   | `Swagger__Enabled` | `false` |
   | `TestConsole__Enabled` | `false` |

   Tạo `Jwt__Key`:

   ```powershell
   -join ((48..57) + (65..90) + (97..122) | Get-Random -Count 64 | ForEach-Object { [char]$_ })
   ```

5. Bấm **Deploy**. Vercel sẽ build service `web` (static Vite) và `api` (Docker) theo `vercel.json`.

Cách B — qua CLI (nếu đã cài Vercel CLI):

```powershell
vercel login
vercel link          # tạo project mới, root = thư mục gốc repo
vercel env add DATABASE_URL production
vercel env add Jwt__Key production
# ... thêm các biến còn lại
vercel --prod --regions sin1
```

`--regions sin1` đặt container API gần Neon (`ap-southeast-1`); để mặc định `iad1` thì
import hàng trăm dòng và các request ghi sẽ chậm hơn nhiều.

## 3. Kiểm tra sau khi deploy

Mở link Vercel:

- `/` → trang đăng nhập.
- Đăng nhập admin bằng mật khẩu mới (người triển khai giữ).
- Kiểm tra API: mở `/api/v1/auth/me` khi chưa đăng nhập phải trả **401**.
- `/health` phải trả JSON `{"status":"ok"}` (rewrite sang service `api`).
- `/test` và `/swagger` sẽ trả trang SPA (không mở Test Console/Swagger của API).
  Test Console và Swagger đã tắt ở Production; không bật lại.

## 4. Bảo mật tối thiểu trước khi gửi link

- Đổi mật khẩu `admin@ute.udn.vn`.
- Nếu không cần demo đủ 8 vai trò, đổi/khóa các tài khoản seed còn lại trong màn hình **Tài khoản**.
- Không bật lại `TestConsole__Enabled` / `Swagger__Enabled` trên Production.
- Dữ liệu demo là dữ liệu thật trong DB; đừng nhập thông tin cá nhân/thật.
- Neon free có thể tạm ngủ; request đầu tiên có thể chậm vài giây.

## 4.1. Import tài khoản từ Excel

- Màn hình **Tài khoản** → **Import Excel** đọc **mọi sheet** có đủ cột Họ tên, Email, Vai trò;
  file của Khoa tách sheet sinh viên và giảng viên vẫn dùng được trong một lần import.
- Cột `Email Khoa công bố (@ute.udn.vn)` được ưu tiên hơn cột email chuyển đổi; giảng viên
  dùng email gốc `@ute.udn.vn` vẫn đăng nhập được.
- Thiếu mã số giảng viên/giáo vụ: backend sinh mã tạm từ phần trước `@` của email
  (ví dụ `htmle@ute.udn.vn` → `HTMLE`).
- Mặc định bật **Bỏ qua tài khoản đã tồn tại** để import lại file không sửa/tạo trùng dữ liệu gốc.
- Backend gộp cả lô vào một lần ghi; frontend cho request import chạy tới 180 giây.

## 5. Cập nhật code sau này

GitHub `main` → Vercel tự build lại (nếu đã bật Auto Deploy). Schema thay đổi thì chạy
migration tương ứng trong `database/migrations/` lên Neon trước khi deploy.

## Nếu Vercel Services lỗi

Vercel Services/Container là Beta. Nếu build không nhận 2 service:

1. Kiểm tra `vercel.json` ở đúng thư mục gốc project.
2. Trong Vercel Project Settings → General → Framework Preset chọn **Other**,
   bật **Include source files outside of the Root Directory** nếu dashboard yêu cầu.
3. Xem build log service `api`: Dockerfile phải build được từ context `backend/`.
4. Phương án dự phòng: deploy `api` lên Render (Docker) + `web` lên Vercel, rồi đổi
   `frontend/src/config.ts` sang URL API và thêm domain Vercel vào `Cors__AllowedOrigins`.
