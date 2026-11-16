
# Hệ thống OJT — Thực tập sinh tốt nghiệp

Hệ thống quản lý thực tập sinh tốt nghiệp (OJT) cho Khoa Công nghệ số.

## Công nghệ chính

| Lớp | Công nghệ |
|-----|-----------|
| Backend | ASP.NET Core Web API (.NET 8 LTS) + C# |
| Database | PostgreSQL 15 (Docker) |
| ORM | EF Core + Npgsql |
| Auth | JWT + BCrypt |
| Frontend | React 18 + TypeScript + Vite + Ant Design 5 |
| Job nền | Hangfire + Redis |
| File | MinIO |

## Cấu trúc repository

```
F:\DATN\
├── backend\                      # ASP.NET Core API (Clean Architecture)
│   ├── Ojt.sln
│   ├── src\
│   │   ├── Ojt.Domain\           # Entity, BaseEntity
│   │   ├── Ojt.Application\      # DTO, Interface, Use case
│   │   ├── Ojt.Infrastructure\   # EF Core, Auth, JWT
│   │   └── Ojt.Api\              # Controller, Program.cs
│   └── ...
├── database\
│   └── schema.sql                # DDL PostgreSQL (33 bảng)
├── docs\                         # Tài liệu thiết kế
├── KeHoachCode\
│   └── 01_KIEN_TRUC_VA_HA_TANG.md
├── OJT_v4_ERD.mdj                # File MDJ ERD (StarUML v2)
├── AGENTS.md                     # Hướng dẫn cho AI agent
├── docker-compose.yml            # PostgreSQL + pgAdmin
└── .gitignore
```

## Cách chạy

### 1. Khởi động hạ tầng (PostgreSQL + pgAdmin)

```powershell
cd F:\DATN
docker compose up -d
```

### 2. Áp schema SQL vào database

```powershell
Get-Content database\schema.sql | docker exec -i ojt_pg psql -U postgres -d ojt
```

### 3. Chạy Backend

```powershell
cd F:\DATN\backend
dotnet run --project src\Ojt.Api --urls "http://localhost:5080"
```

API Swagger: `http://localhost:5080/swagger`

### 4. Truy cập pgAdmin

- URL: `http://localhost:5050`
- Email: `admin@ute.udn.vn`
- Mật khẩu: `admin`

## Quy tắc nhánh Git

| Nhánh | Mục đích |
|-------|----------|
| `main` | Code ổn định, đã test, ready deploy |
| `develop` | Nhánh phát triển tích hợp các feature |
| `feature/*` | Mỗi tính năng mới (ví dụ: `feature/auth-login`) |

Quy trình làm việc:

```
1. Tạo nhánh feature từ develop:
   git checkout develop
   git checkout -b feature/auth-login

2. Làm xong tính năng, commit và push:
   git add .
   git commit -m "feat(auth): thêm API đăng nhập"
   git push origin feature/auth-login

3. Tạo Pull Request trên GitHub từ feature/auth-login → develop

4. Sau khi review xong, merge PR vào develop

5. Khi develop ổn định, merge develop → main
```

