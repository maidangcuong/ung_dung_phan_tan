using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var baseUrl = "http://localhost:5024";
using var httpClient = new HttpClient { BaseAddress = new Uri(baseUrl) };

var jsonOptions = new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = true
};

while (true)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("==================================================");
    Console.WriteLine("   HỆ THỐNG PHÊ DUYỆT TÀI LIỆU PHÂN TÁN (CLIENT)   ");
    Console.WriteLine("==================================================");
    Console.ResetColor();
    Console.WriteLine("1. Tạo tài liệu mới (Draft)");
    Console.WriteLine("2. Xem danh sách tất cả tài liệu");
    Console.WriteLine("3. Tra cứu chi tiết tài liệu & lịch sử xử lý");
    Console.WriteLine("4. Gửi tài liệu vào quy trình duyệt (Submit)");
    Console.WriteLine("5. Phê duyệt tài liệu (Approve)");
    Console.WriteLine("6. Từ chối tài liệu (Reject)");
    Console.WriteLine("0. Thoát");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("==================================================");
    Console.ResetColor();
    Console.Write("Chọn chức năng (0-6): ");

    var choice = Console.ReadLine()?.Trim();
    Console.WriteLine();

    try
    {
        switch (choice)
        {
            case "1":
                await CreateDocumentAsync(httpClient, jsonOptions);
                break;
            case "2":
                await ListDocumentsAsync(httpClient, jsonOptions);
                break;
            case "3":
                await ViewDocumentDetailsAsync(httpClient, jsonOptions);
                break;
            case "4":
                await SubmitDocumentAsync(httpClient, jsonOptions);
                break;
            case "5":
                await ApproveDocumentAsync(httpClient, jsonOptions);
                break;
            case "6":
                await RejectDocumentAsync(httpClient, jsonOptions);
                break;
            case "0":
                Console.WriteLine("Tạm biệt!");
                return;
            default:
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Lựa chọn không hợp lệ, vui lòng chọn từ 0 đến 6.");
                Console.ResetColor();
                break;
        }
    }
    catch (HttpRequestException ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[Lỗi kết nối] Không thể kết nối tới DocumentApi tại {baseUrl}.");
        Console.WriteLine($"Chi tiết: {ex.Message}");
        Console.WriteLine("Gợi ý: Hãy chắc chắn bạn đã chạy DocumentApi ('dotnet run --project src/DocumentApi').");
        Console.ResetColor();
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[Lỗi] {ex.Message}");
        Console.ResetColor();
    }
}

// 1. Tạo tài liệu mới
static async Task CreateDocumentAsync(HttpClient client, JsonSerializerOptions options)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("--- TẠO TÀI LIỆU MỚI (BẢN NHÁP) ---");
    Console.ResetColor();

    Console.Write("Nhập tiêu đề tài liệu: ");
    var title = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(title))
    {
        Console.WriteLine("Tiêu đề không được để trống!");
        return;
    }

    Console.Write("Nhập nội dung tài liệu: ");
    var content = Console.ReadLine()?.Trim() ?? string.Empty;

    Console.Write("Nhập tên người tạo (CreatedBy): ");
    var createdBy = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(createdBy))
    {
        Console.WriteLine("Tên người tạo không được để trống!");
        return;
    }

    var payload = new CreateDocDto(title, content, createdBy);
    var response = await client.PostAsJsonAsync("/documents", payload);

    if (response.IsSuccessStatusCode)
    {
        var doc = await response.Content.ReadFromJsonAsync<DocumentModel>(options);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"✓ Tạo tài liệu thành công!");
        Console.WriteLine($"  - Mã ID: {doc?.Id}");
        Console.WriteLine($"  - Tiêu đề: {doc?.Title}");
        Console.WriteLine($"  - Trạng thái: {FormatStatus(doc?.Status ?? 0)}");
        Console.ResetColor();
    }
    else
    {
        await PrintErrorResponseAsync(response);
    }
}

// 2. Xem danh sách tài liệu (hỗ trợ lọc)
static async Task ListDocumentsAsync(HttpClient client, JsonSerializerOptions options)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("--- DANH SÁCH TÀI LIỆU ---");
    Console.ResetColor();

    Console.Write("Lọc theo trạng thái (Draft, Submitted, Approved, Rejected hoặc nhấn Enter để bỏ qua): ");
    var status = Console.ReadLine()?.Trim();

    Console.Write("Lọc theo người liên quan (CreatedBy / Approver hoặc nhấn Enter để bỏ qua): ");
    var actor = Console.ReadLine()?.Trim();

    var queryParams = new List<string>();
    if (!string.IsNullOrEmpty(status)) queryParams.Add($"status={Uri.EscapeDataString(status)}");
    if (!string.IsNullOrEmpty(actor)) queryParams.Add($"actor={Uri.EscapeDataString(actor)}");

    var url = "/documents" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
    var response = await client.GetAsync(url);

    if (response.IsSuccessStatusCode)
    {
        var docs = await response.Content.ReadFromJsonAsync<List<DocumentModel>>(options) ?? new();
        if (docs.Count == 0)
        {
            Console.WriteLine("Không tìm thấy tài liệu nào.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine($"{"ID",-38} | {"Tiêu đề",-30} | {"Trạng thái",-12} | {"Người tạo",-12} | {"Người duyệt",-12}");
        Console.WriteLine(new string('-', 116));

        foreach (var d in docs)
        {
            Console.WriteLine($"{d.Id,-38} | {Truncate(d.Title, 28),-30} | {FormatStatus(d.Status),-12} | {d.CreatedBy,-12} | {d.Approver ?? "-",-12}");
        }
        Console.WriteLine();
    }
    else
    {
        await PrintErrorResponseAsync(response);
    }
}

// 3. Xem chi tiết tài liệu & lịch sử
static async Task ViewDocumentDetailsAsync(HttpClient client, JsonSerializerOptions options)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("--- CHI TIẾT TÀI LIỆU & LỊCH SỬ XỬ LÝ ---");
    Console.ResetColor();

    Console.Write("Nhập mã ID tài liệu: ");
    var idInput = Console.ReadLine()?.Trim();
    if (!Guid.TryParse(idInput, out var id))
    {
        Console.WriteLine("Mã ID không đúng định dạng GUID!");
        return;
    }

    var response = await client.GetAsync($"/documents/{id}");
    if (response.IsSuccessStatusCode)
    {
        var doc = await response.Content.ReadFromJsonAsync<DocumentModel>(options);
        if (doc is null)
        {
            Console.WriteLine("Không có dữ liệu.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine($"Mã tài liệu:    {doc.Id}");
        Console.WriteLine($"Tiêu đề:        {doc.Title}");
        Console.WriteLine($"Nội dung:       {doc.Content}");
        Console.WriteLine($"Trạng thái:     {FormatStatus(doc.Status)}");
        Console.WriteLine($"Người tạo:      {doc.CreatedBy}");
        Console.WriteLine($"Người phê duyệt:{doc.Approver ?? "(Chưa có)"}");
        Console.WriteLine($"Thời gian tạo:  {doc.CreatedAt:dd/MM/yyyy HH:mm:ss}");

        Console.WriteLine("\n--- LỊCH SỬ XỬ LÝ ---");
        if (doc.Histories is { Count: > 0 })
        {
            foreach (var h in doc.Histories)
            {
                Console.WriteLine($"[{h.Timestamp:dd/MM/yyyy HH:mm:ss}] {h.Action,-10} bởi {h.PerformedBy,-12} - Ghi chú: {h.Note ?? "(Không có)"}");
            }
        }
        else
        {
            Console.WriteLine("Chưa có lịch sử xử lý.");
        }
        Console.WriteLine();
    }
    else
    {
        await PrintErrorResponseAsync(response);
    }
}

// 4. Gửi duyệt (Submit)
static async Task SubmitDocumentAsync(HttpClient client, JsonSerializerOptions options)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("--- GỬI TÀI LIỆU VÀO QUY TRÌNH DUYỆT (SUBMIT) ---");
    Console.ResetColor();

    Console.Write("Nhập mã ID tài liệu: ");
    var idInput = Console.ReadLine()?.Trim();
    if (!Guid.TryParse(idInput, out var id))
    {
        Console.WriteLine("Mã ID không hợp lệ!");
        return;
    }

    Console.Write("Tên người thực hiện gửi (Actor): ");
    var actor = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(actor))
    {
        Console.WriteLine("Người thực hiện không được để trống!");
        return;
    }

    Console.Write("Ghi chú (Note - tùy chọn): ");
    var note = Console.ReadLine()?.Trim();

    var payload = new ActionDto(actor, string.IsNullOrEmpty(note) ? null : note);
    var response = await client.PostAsJsonAsync($"/documents/{id}/submit", payload);

    if (response.IsSuccessStatusCode)
    {
        var doc = await response.Content.ReadFromJsonAsync<DocumentModel>(options);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"✓ Gửi tài liệu thành công! Trạng thái hiện tại: {FormatStatus(doc?.Status ?? 1)}");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  ➔ Event đã được gửi tới RabbitMQ. Hãy kiểm tra màn hình NotificationService!");
        Console.ResetColor();
    }
    else
    {
        await PrintErrorResponseAsync(response);
    }
}

// 5. Phê duyệt (Approve)
static async Task ApproveDocumentAsync(HttpClient client, JsonSerializerOptions options)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("--- PHÊ DUYỆT TÀI LIỆU (APPROVE) ---");
    Console.ResetColor();

    Console.Write("Nhập mã ID tài liệu: ");
    var idInput = Console.ReadLine()?.Trim();
    if (!Guid.TryParse(idInput, out var id))
    {
        Console.WriteLine("Mã ID không hợp lệ!");
        return;
    }

    Console.Write("Tên người phê duyệt (Approver): ");
    var actor = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(actor))
    {
        Console.WriteLine("Tên người duyệt không được để trống!");
        return;
    }

    Console.Write("Ghi chú phê duyệt (Note - tùy chọn): ");
    var note = Console.ReadLine()?.Trim();

    var payload = new ActionDto(actor, string.IsNullOrEmpty(note) ? null : note);
    var response = await client.PostAsJsonAsync($"/documents/{id}/approve", payload);

    if (response.IsSuccessStatusCode)
    {
        var doc = await response.Content.ReadFromJsonAsync<DocumentModel>(options);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"✓ Phê duyệt tài liệu thành công! Trạng thái: {FormatStatus(doc?.Status ?? 2)}");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  ➔ Event đã được gửi tới RabbitMQ. Hãy kiểm tra màn hình NotificationService!");
        Console.ResetColor();
    }
    else
    {
        await PrintErrorResponseAsync(response);
    }
}

// 6. Từ chối (Reject)
static async Task RejectDocumentAsync(HttpClient client, JsonSerializerOptions options)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("--- TỪ CHỐI TÀI LIỆU (REJECT) ---");
    Console.ResetColor();

    Console.Write("Nhập mã ID tài liệu: ");
    var idInput = Console.ReadLine()?.Trim();
    if (!Guid.TryParse(idInput, out var id))
    {
        Console.WriteLine("Mã ID không hợp lệ!");
        return;
    }

    Console.Write("Tên người từ chối (Actor): ");
    var actor = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(actor))
    {
        Console.WriteLine("Tên người thực hiện không được để trống!");
        return;
    }

    Console.Write("Lý do từ chối (Note): ");
    var note = Console.ReadLine()?.Trim();

    var payload = new ActionDto(actor, string.IsNullOrEmpty(note) ? null : note);
    var response = await client.PostAsJsonAsync($"/documents/{id}/reject", payload);

    if (response.IsSuccessStatusCode)
    {
        var doc = await response.Content.ReadFromJsonAsync<DocumentModel>(options);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"✓ Đã từ chối tài liệu! Trạng thái hiện tại: {FormatStatus(doc?.Status ?? 3)}");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  ➔ Event đã được gửi tới RabbitMQ. Hãy kiểm tra màn hình NotificationService!");
        Console.ResetColor();
    }
    else
    {
        await PrintErrorResponseAsync(response);
    }
}

// Hàm in lỗi từ API phản hồi
static async Task PrintErrorResponseAsync(HttpResponseMessage response)
{
    Console.ForegroundColor = ConsoleColor.Red;
    var raw = await response.Content.ReadAsStringAsync();
    try
    {
        using var jsonDoc = JsonDocument.Parse(raw);
        if (jsonDoc.RootElement.TryGetProperty("message", out var msg))
        {
            Console.WriteLine($"[Lỗi {(int)response.StatusCode}] {msg.GetString()}");
            return;
        }
    }
    catch { }

    Console.WriteLine($"[Lỗi {(int)response.StatusCode}] {(string.IsNullOrWhiteSpace(raw) ? response.ReasonPhrase : raw)}");
    Console.ResetColor();
}

// Chuyển mã số trạng thái sang tên thân thiện
static string FormatStatus(int status) => status switch
{
    0 => "Draft",
    1 => "Submitted",
    2 => "Approved",
    3 => "Rejected",
    _ => $"Unknown({status})"
};

static string Truncate(string value, int maxLen) =>
    string.IsNullOrEmpty(value) ? string.Empty : (value.Length <= maxLen ? value : value[..(maxLen - 3)] + "...");

// DTO Models
record CreateDocDto(string Title, string Content, string CreatedBy);
record ActionDto(string Actor, string? Note);
record DocumentModel(
    Guid Id,
    string Title,
    string Content,
    int Status,
    string CreatedBy,
    string? Approver,
    DateTime CreatedAt,
    List<DocumentHistoryModel>? Histories
);
record DocumentHistoryModel(
    Guid Id,
    Guid DocumentId,
    string Action,
    string PerformedBy,
    string? Note,
    DateTime Timestamp
);
