using MassTransit;
using DocumentApi.Contracts;

namespace NotificationService;

public class DocumentNotificationConsumer : IConsumer<DocumentStatusChangedEvent>
{
    public async Task Consume(ConsumeContext<DocumentStatusChangedEvent> context)
    {
        var message = context.Message;
        
        Console.WriteLine("--------------------------------------------------");
        Console.WriteLine($"[NOTIFICATION SERVICE] Nhận được sự kiện từ RabbitMQ!");
        Console.WriteLine($"- Mã tài liệu: {message.DocumentId}");
        Console.WriteLine($"- Tiêu đề: {message.Title}");
        Console.WriteLine($"- Trạng thái mới: {message.Status}");
        Console.WriteLine($"- Người thực hiện: {message.Actor}");
        Console.WriteLine($"- Thời gian: {message.Timestamp}");
        Console.WriteLine("--------------------------------------------------");

        await Task.CompletedTask;
    }
}