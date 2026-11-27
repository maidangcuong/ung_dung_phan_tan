namespace DocumentApi.Contracts;

public record DocumentStatusChangedEvent(
    Guid DocumentId,
    string Title,
    string Status,
    string Actor,
    DateTime Timestamp
);

