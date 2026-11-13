using MySqlConnector;
using QStudy_Hub.Models;

namespace QStudy_Hub.Repositories;

public sealed class FlashcardRepository : RepositoryBase
{
    public async Task<IReadOnlyList<Flashcard>> ListAsync(int userId, string? subject = null, CancellationToken token = default)
    {
        await using var connection = Connection(); await connection.OpenAsync(token); await using var command = connection.CreateCommand();
        command.CommandText = "SELECT flashcard_id,user_id,note_id,question,answer,subject,created_at,last_reviewed_at FROM flashcards WHERE user_id=@user AND (@subject='' OR subject=@subject) ORDER BY created_at DESC";
        Add(command, "@user", userId); Add(command, "@subject", subject ?? string.Empty); var result = new List<Flashcard>(); await using var reader = await command.ExecuteReaderAsync(token);
        while (await reader.ReadAsync(token)) result.Add(new Flashcard(reader.GetInt32("flashcard_id"), reader.GetInt32("user_id"), reader.IsDBNull(reader.GetOrdinal("note_id")) ? null : reader.GetInt32("note_id"), reader.GetString("question"), reader.GetString("answer"), reader.GetString("subject"), reader.GetDateTime("created_at"), reader.IsDBNull(reader.GetOrdinal("last_reviewed_at")) ? null : reader.GetDateTime("last_reviewed_at")));
        return result;
    }

    public async Task<int> SaveAsync(Flashcard card, CancellationToken token = default)
    {
        await using var connection = Connection(); await connection.OpenAsync(token); await using var command = connection.CreateCommand();
        command.CommandText = card.FlashcardId == 0 ? "INSERT INTO flashcards(user_id,note_id,question,answer,subject) VALUES(@user,@note,@question,@answer,@subject); SELECT LAST_INSERT_ID();" : "UPDATE flashcards SET question=@question,answer=@answer,subject=@subject,note_id=@note WHERE flashcard_id=@id AND user_id=@user; SELECT @id;";
        Add(command, "@id", card.FlashcardId); Add(command, "@user", card.UserId); Add(command, "@note", card.NoteId); Add(command, "@question", card.Question); Add(command, "@answer", card.Answer); Add(command, "@subject", card.Subject); return Convert.ToInt32(await command.ExecuteScalarAsync(token));
    }

    public async Task DeleteAsync(int userId, int id, CancellationToken token = default) { await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="DELETE FROM flashcards WHERE flashcard_id=@id AND user_id=@user";Add(cmd,"@id",id);Add(cmd,"@user",userId);await cmd.ExecuteNonQueryAsync(token); }
    public async Task MarkReviewedAsync(int userId, int id, CancellationToken token = default) { await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="UPDATE flashcards SET last_reviewed_at=NOW() WHERE flashcard_id=@id AND user_id=@user";Add(cmd,"@id",id);Add(cmd,"@user",userId);await cmd.ExecuteNonQueryAsync(token); }
}

public sealed class ScheduleRepository : RepositoryBase
{
    public async Task<IReadOnlyList<ScheduleItem>> ListAsync(int userId, DateTime from, DateTime to, CancellationToken token = default)
    {
        await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT schedule_id,user_id,title,schedule_type,subject,starts_at,ends_at,location FROM schedules WHERE user_id=@user AND starts_at >= @from AND starts_at < @to ORDER BY starts_at";Add(cmd,"@user",userId);Add(cmd,"@from",from);Add(cmd,"@to",to);var result=new List<ScheduleItem>();await using var r=await cmd.ExecuteReaderAsync(token);while(await r.ReadAsync(token))result.Add(new ScheduleItem(r.GetInt32(0),r.GetInt32(1),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetString(4),r.GetDateTime(5),r.GetDateTime(6),r.IsDBNull(7)?null:r.GetString(7)));return result;
    }

    public async Task<int> SaveAsync(ScheduleItem item, CancellationToken token = default)
    {
        await using var c = Connection(); await c.OpenAsync(token); await using var cmd = c.CreateCommand();
        cmd.CommandText = item.ScheduleId == 0 ? "INSERT INTO schedules(user_id,title,schedule_type,subject,starts_at,ends_at,location) VALUES(@user,@title,@type,@subject,@starts,@ends,@location); SELECT LAST_INSERT_ID();" : "UPDATE schedules SET title=@title,schedule_type=@type,subject=@subject,starts_at=@starts,ends_at=@ends,location=@location WHERE schedule_id=@id AND user_id=@user; SELECT @id;";
        Add(cmd, "@id", item.ScheduleId); Add(cmd, "@user", item.UserId); Add(cmd, "@title", item.Title); Add(cmd, "@type", item.ScheduleType); Add(cmd, "@subject", item.Subject); Add(cmd, "@starts", item.StartsAt); Add(cmd, "@ends", item.EndsAt); Add(cmd, "@location", item.Location);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(token));
    }

    public async Task DeleteAsync(int userId, int id, CancellationToken token = default)
    {
        await using var c = Connection(); await c.OpenAsync(token); await using var cmd = c.CreateCommand(); cmd.CommandText = "DELETE FROM schedules WHERE schedule_id=@id AND user_id=@user"; Add(cmd, "@id", id); Add(cmd, "@user", userId); await cmd.ExecuteNonQueryAsync(token);
    }
}

public sealed class NotificationRepository : RepositoryBase
{
    public async Task<IReadOnlyList<NotificationItem>> UnreadAsync(int userId, CancellationToken token = default) { await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT notification_id,user_id,message,type,is_read,created_at FROM notifications WHERE user_id=@user AND is_read=0 ORDER BY created_at DESC";Add(cmd,"@user",userId);var result=new List<NotificationItem>();await using var r=await cmd.ExecuteReaderAsync(token);while(await r.ReadAsync(token))result.Add(new NotificationItem(r.GetInt32("notification_id"),r.GetInt32("user_id"),r.GetString("message"),r.GetString("type"),r.GetBoolean("is_read"),r.GetDateTime("created_at")));return result; }
    public async Task MarkReadAsync(int userId,int id,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="UPDATE notifications SET is_read=1 WHERE notification_id=@id AND user_id=@user";Add(cmd,"@id",id);Add(cmd,"@user",userId);await cmd.ExecuteNonQueryAsync(token);}
}

public sealed class StudySessionRepository : RepositoryBase
{
    public async Task<long> StartAsync(int userId, DateTime startedAt, CancellationToken token = default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="INSERT INTO study_sessions(user_id,started_at) VALUES(@user,@started); SELECT LAST_INSERT_ID();";Add(cmd,"@user",userId);Add(cmd,"@started",startedAt);return Convert.ToInt64(await cmd.ExecuteScalarAsync(token));}
    public async Task CompleteAsync(int userId,long id,DateTime endedAt,int minutes,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="UPDATE study_sessions SET ended_at=@ended,minutes=@minutes WHERE session_id=@id AND user_id=@user";Add(cmd,"@ended",endedAt);Add(cmd,"@minutes",minutes);Add(cmd,"@id",id);Add(cmd,"@user",userId);await cmd.ExecuteNonQueryAsync(token);}
    public async Task<int> TotalMinutesAsync(int userId, DateTime from, CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT COALESCE(SUM(minutes),0) FROM study_sessions WHERE user_id=@user AND started_at>=@from";Add(cmd,"@user",userId);Add(cmd,"@from",from);return Convert.ToInt32(await cmd.ExecuteScalarAsync(token));}
}
