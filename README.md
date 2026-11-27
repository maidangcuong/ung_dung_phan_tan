# Đề tài 12: Hệ thống Phê duyệt Tài liệu Phân tán (Distributed Document Approval System)

Hệ thống quản lý quy trình gửi và phê duyệt tài liệu phân tán, áp dụng kiến trúc hướng sự kiện (**Event-Driven Architecture**) với **RabbitMQ Message Broker** và **MassTransit** trên nền tảng **.NET 10**.

---

## 1. Kiến trúc Hệ thống

```
+-------------------------------------------------------------+
|                         ClientApp                           |
|       (Giao diện Console tương tác trực tiếp người dùng)      |
+-------------------------------------------------------------+
                               | (HTTP REST API)
                               v
+-------------------------------------------------------------+
|                        DocumentApi                          |
|             (ASP.NET Core Minimal API .NET 10)              |
+-------------------------------------------------------------+
          | (EF Core)                       | (Publish Event)
          v                                 v
+-----------------------+         +---------------------------+
|      PostgreSQL       |         |         RabbitMQ          |
|  (Lưu trữ dữ liệu &   |         |      Message Broker       |
|   lịch sử phê duyệt)  |         +---------------------------+
+-----------------------+                       |
                                                | (Subscribe Event)
                                                v
                                  +---------------------------+
                                  |    NotificationService    |
                                  | (Worker Service Consumer) |
                                  +---------------------------+
```

### Các thành phần chính:
1. **DocumentApi**: Service xử lý nghiệp vụ tài liệu, quản lý trạng thái (*Draft ➔ Submitted ➔ Approved / Rejected*), lưu vết lịch sử thao tác (*DocumentHistories*) và phát sự kiện sang RabbitMQ.
2. **PostgreSQL**: Cơ sở dữ liệu quan hệ lưu trữ thông tin tài liệu và lịch sử các bước xử lý.
3. **RabbitMQ & MassTransit**: Message broker trung gian giúp gửi nhận thông điệp sự kiện bất đồng bộ (*Asynchronous Messaging*).
4. **NotificationService**: Worker Service chạy ngầm lắng nghe các sự kiện trạng thái từ RabbitMQ qua `DocumentNotificationConsumer` để xử lý thông báo.
5. **ClientApp**: Ứng dụng Console với menu tương tác trực quan cho phép người dùng tạo tài liệu, gửi duyệt, phê duyệt, từ chối và tra cứu lịch sử.

---

## 2. Công nghệ sử dụng
- **Ngôn ngữ & Nền tảng**: C# / .NET 10
- **Framework API**: ASP.NET Core Minimal API
- **ORM & Database**: Entity Framework Core 10 / PostgreSQL 16
- **Message Broker & Bus**: RabbitMQ 3 (Management Alpine) / MassTransit 8.3.6
- **Containerization**: Docker & Docker Compose đa nền tảng
- **Quản lý mã nguồn**: Git / GitHub

---

## 3. Danh sách API Endpoints

| Method | Endpoint | Mô tả | Chuyển trạng thái | Bắn Event RabbitMQ |
| :--- | :--- | :--- | :---: | :---: |
| `POST` | `/documents` | Tạo mới tài liệu | Mặc định: `Draft` | Không |
| `GET` | `/documents` | Lấy danh sách tài liệu (hỗ trợ lọc `status`, `actor`) | - | Không |
| `GET` | `/documents/{id}` | Xem chi tiết tài liệu kèm toàn bộ lịch sử xử lý | - | Không |
| `POST` | `/documents/{id}/submit` | Gửi tài liệu vào quy trình duyệt | `Draft` ➔ `Submitted` | Có (`DocumentStatusChangedEvent`) |
| `POST` | `/documents/{id}/approve` | Quản lý phê duyệt tài liệu | `Submitted` ➔ `Approved` | Có (`DocumentStatusChangedEvent`) |
| `POST` | `/documents/{id}/reject` | Quản lý từ chối tài liệu | `Submitted` ➔ `Rejected` | Có (`DocumentStatusChangedEvent`) |

---

## 4. Hướng dẫn cài đặt và khởi chạy

### Cách 1: Khởi chạy toàn bộ hệ thống bằng Docker Compose (Khuyên dùng khi chấm thi)
Chỉ với một câu lệnh duy nhất, toàn bộ PostgreSQL, RabbitMQ, DocumentApi và NotificationService sẽ được dựng và tự động kết nối với nhau qua Docker network:

```bash
docker compose up --build -d
```

Sau khi các container đã khởi động thành công:
1. **Khởi chạy ClientApp để tương tác:**
   ```bash
   dotnet run --project src/ClientApp
   ```
2. **Xem log thông báo của NotificationService:**
   ```bash
   docker logs -f doc_approval_notification
   ```
3. **Dừng toàn bộ hệ thống:**
   ```bash
   docker compose down
   ```

---

### Cách 2: Khởi chạy thủ công từng Service trên máy phát triển (Local Development)

#### Bước 1: Khởi động Hạ tầng (PostgreSQL & RabbitMQ)
```bash
docker compose -f docker-compose.infra.yml up -d
```

#### Bước 2: Chạy DocumentApi (Terminal 1)
```bash
dotnet run --project src/DocumentApi
```
*(API sẽ lắng nghe tại `http://localhost:5024`)*

#### Bước 3: Chạy NotificationService (Terminal 2)
```bash
dotnet run --project src/NotificationService
```
*(Worker sẽ kết nối và đứng chờ nhận message từ RabbitMQ)*

#### Bước 4: Chạy ClientApp (Terminal 3)
```bash
dotnet run --project src/ClientApp
```

---

## 5. Cổng dịch vụ & Quản trị

| Dịch vụ | Địa chỉ truy cập | Ghi chú |
| :--- | :--- | :--- |
| **DocumentApi** | `http://localhost:5024` | Cổng HTTP của Web API |
| **PostgreSQL** | `localhost:5433` | User: `admin`, Pass: `password123`, DB: `doc_approval_db` |
| **RabbitMQ AMQP** | `localhost:5672` | Giao thức truyền message |
| **RabbitMQ Web UI** | `http://localhost:15672` | Quản trị hàng đợi (User: `guest`, Pass: `guest`) |

---

## 6. Kiểm thử luồng xử lý (End-to-End Test Flow)
1. Mở `ClientApp`, chọn `1` để tạo tài liệu mới ở trạng thái `Draft`.
2. Chọn `4` để gửi duyệt tài liệu (`Submit`). 
   - Trạng thái chuyển sang `Submitted`.
   - `NotificationService` lập tức nhận sự kiện và in thông báo ra màn hình.
3. Chọn `5` để phê duyệt tài liệu (`Approve`).
   - Trạng thái chuyển sang `Approved`.
   - `NotificationService` tiếp tục nhận sự kiện cập nhật trạng thái mới.
4. Chọn `3` để kiểm tra chi tiết: xem thông tin tài liệu và dòng thời gian các bước xử lý đã được lưu đầy đủ trong cơ sở dữ liệu.
