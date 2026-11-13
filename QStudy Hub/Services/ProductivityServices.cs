using MySqlConnector;
using QStudy_Hub.Models;
using QStudy_Hub.Repositories;
using QStudy_Hub.Utilities;

namespace QStudy_Hub.Services;

public sealed class NoteService
{
    private readonly NoteRepository repository;
    public NoteService(NoteRepository? repository = null) => this.repository = repository ?? new NoteRepository();
    public async Task<IReadOnlyList<Note>> SearchAsync(int userId, string? query = null, string? subject = null, CancellationToken token = default)
    {
        try { return await repository.ListAsync(userId, query, subject, token); }
        catch (MySqlException) { return DemoDataStore.ListNotes(userId, query, subject); }
    }

    public async Task<int> AutoSaveAsync(Note note, CancellationToken token = default)
    {
        try { return await repository.SaveAsync(note, token); }
        catch (MySqlException) { return DemoDataStore.SaveNote(note); }
    }

    public async Task DeleteAsync(int userId, int noteId, CancellationToken token = default)
    {
        try { await repository.DeleteAsync(userId, noteId, token); }
        catch (MySqlException) { DemoDataStore.DeleteNote(userId, noteId); }
    }

    public async Task TogglePinAsync(int userId, int noteId, bool value, CancellationToken token = default)
    {
        try { await repository.TogglePinAsync(userId, noteId, value, token); }
        catch (MySqlException) { DemoDataStore.SetNotePin(userId, noteId, value); }
    }

    public async Task ToggleFavoriteAsync(int userId, int noteId, bool value, CancellationToken token = default)
    {
        try { await repository.ToggleFavoriteAsync(userId, noteId, value, token); }
        catch (MySqlException) { DemoDataStore.SetNoteFavorite(userId, noteId, value); }
    }
}

public sealed class ReviewerService
{
    private readonly ReviewerRepository repository;
    private readonly FileStorage storage;
    public ReviewerService(ReviewerRepository? repository = null, FileStorage? storage = null) { this.repository = repository ?? new ReviewerRepository(); this.storage = storage ?? new FileStorage(); }
    public Task<IReadOnlyList<Reviewer>> ListAsync(int userId, CancellationToken token = default) => repository.ListAsync(userId, token);
    public async Task<int> UploadAsync(int userId, string title, string subject, string? category, string sourcePath, CancellationToken token = default)
    {
        var file = await storage.SaveReviewerAsync(sourcePath, token);
        try { return await repository.AddAsync(userId, InputValidator.Required(title, "Title", 180), InputValidator.Required(subject, "Subject", 120), category, file.FileName, file.RelativePath, token); }
        catch { storage.Delete(file.RelativePath); throw; }
    }
}

public sealed class AnalyticsService
{
    private readonly DashboardRepository repository;
    public AnalyticsService(DashboardRepository? repository = null) => this.repository = repository ?? new DashboardRepository();
    public Task<DashboardSummary> GetDashboardAsync(int userId, CancellationToken token = default) => repository.GetSummaryAsync(userId, token);
}

public sealed class NotificationService
{
    public async Task GenerateAsync(int userId, CancellationToken token = default)
    {
        await using var connection = new MySqlConnection(DatabaseSettings.ConnectionString);
        await connection.OpenAsync(token);
        await using var transaction = await connection.BeginTransactionAsync(token);
        await using var command = connection.CreateCommand(); command.Transaction = transaction;
        command.CommandText = "INSERT INTO notifications(user_id,message,type) SELECT @user, CONCAT('Assignment due: ', title), 'Deadline' FROM assignments WHERE user_id=@user AND status <> 'Completed' AND due_date BETWEEN CURDATE() AND DATE_ADD(CURDATE(), INTERVAL 1 DAY) AND NOT EXISTS (SELECT 1 FROM notifications n WHERE n.user_id=@user AND n.type='Deadline' AND n.message=CONCAT('Assignment due: ', title) AND n.created_at >= CURDATE())";
        command.Parameters.AddWithValue("@user", userId); await command.ExecuteNonQueryAsync(token); await transaction.CommitAsync(token);
    }
}

public sealed class ActivityLogService
{
    public async Task WriteAsync(int userId, string activityType, string? entityType, int? entityId, string? description, CancellationToken token = default)
    {
        await using var connection = new MySqlConnection(DatabaseSettings.ConnectionString); await connection.OpenAsync(token); await using var command = connection.CreateCommand(); command.CommandText = "INSERT INTO activity_logs(user_id,activity_type,entity_type,entity_id,description) VALUES(@user,@type,@entity,@id,@description)"; command.Parameters.AddWithValue("@user", userId); command.Parameters.AddWithValue("@type", activityType); command.Parameters.AddWithValue("@entity", entityType ?? (object)DBNull.Value); command.Parameters.AddWithValue("@id", entityId ?? (object)DBNull.Value); command.Parameters.AddWithValue("@description", description ?? (object)DBNull.Value); await command.ExecuteNonQueryAsync(token);
    }
}
