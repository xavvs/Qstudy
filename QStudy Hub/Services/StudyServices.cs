using QStudy_Hub.Models;
using QStudy_Hub.Repositories;
using QStudy_Hub.Utilities;

namespace QStudy_Hub.Services;

public sealed class FlashcardService
{
    private readonly FlashcardRepository repository;
    public FlashcardService(FlashcardRepository? repository = null) => this.repository = repository ?? new FlashcardRepository();
    public Task<IReadOnlyList<Flashcard>> ListAsync(int userId, string? subject = null, CancellationToken token = default) => repository.ListAsync(userId, subject, token);
    public Task<int> SaveAsync(Flashcard card, CancellationToken token = default) => repository.SaveAsync(card, token);
    public Task DeleteAsync(int userId, int id, CancellationToken token = default) => repository.DeleteAsync(userId, id, token);
    public Task MarkReviewedAsync(int userId, int id, CancellationToken token = default) => repository.MarkReviewedAsync(userId, id, token);
}

public sealed class FlashcardStudyService
{
    private readonly FlashcardService service = new();
    public async Task<Flashcard?> GetNextAsync(int userId, string? subject = null, CancellationToken token = default)
    {
        var cards = await service.ListAsync(userId, subject, token);
        return cards.OrderBy(card => card.LastReviewedAt ?? DateTime.MinValue).FirstOrDefault();
    }
    public Task MarkReviewedAsync(int userId, int flashcardId, CancellationToken token = default) => service.MarkReviewedAsync(userId, flashcardId, token);
}

public sealed class StudyTimerService
{
    private readonly StudySessionRepository repository;
    private long activeSessionId;
    private DateTime startedAt;
    public StudyTimerService(StudySessionRepository? repository = null) => this.repository = repository ?? new StudySessionRepository();
    public bool IsRunning => activeSessionId != 0;
    public async Task StartAsync(int userId, CancellationToken token = default) { if (IsRunning) return; startedAt = DateTime.UtcNow; activeSessionId = await repository.StartAsync(userId, startedAt, token); }
    public async Task<int> StopAsync(int userId, CancellationToken token = default) { if (!IsRunning) return 0; var minutes = Math.Max(1, (int)Math.Round((DateTime.UtcNow - startedAt).TotalMinutes)); await repository.CompleteAsync(userId, activeSessionId, DateTime.UtcNow, minutes, token); activeSessionId = 0; return minutes; }
    public Task<int> GetRecentMinutesAsync(int userId, CancellationToken token = default) => repository.TotalMinutesAsync(userId, DateTime.UtcNow.AddDays(-7), token);
}

public sealed class NotificationQueryService
{
    private readonly NotificationRepository repository = new();
    private readonly NotificationService generator = new();
    public async Task<IReadOnlyList<NotificationItem>> GetUnreadAsync(int userId, CancellationToken token = default) { await generator.GenerateAsync(userId, token); return await repository.UnreadAsync(userId, token); }
    public Task MarkReadAsync(int userId, int notificationId, CancellationToken token = default) => repository.MarkReadAsync(userId, notificationId, token);
}

public sealed class FileExportService
{
    public async Task<string> ExportTextAsPdfAsync(string title, string content, CancellationToken token = default)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "Uploads", "Exports"); Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"{Sanitize(title)}-{DateTime.UtcNow:yyyyMMddHHmmss}.pdf");
        var text = $"{title}{Environment.NewLine}{Environment.NewLine}{content}";
        await File.WriteAllTextAsync(path, text, token);
        return path;
    }
    private static string Sanitize(string value) => string.Concat(value.Where(character => !Path.GetInvalidFileNameChars().Contains(character))).Trim();
}
