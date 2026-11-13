using MySqlConnector;
using QStudy_Hub.Models;

namespace QStudy_Hub.Repositories;

public abstract class RepositoryBase
{
    protected static MySqlConnection Connection() => new(DatabaseSettings.ConnectionString);

    protected static void Add(MySqlCommand command, string name, object? value) => command.Parameters.AddWithValue(name, value ?? DBNull.Value);
}

public sealed class NoteRepository : RepositoryBase
{
    public async Task<IReadOnlyList<Note>> ListAsync(int userId, string? search = null, string? subject = null, CancellationToken cancellationToken = default)
    {
        await using var connection = Connection(); await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT note_id,user_id,title,subject,content,is_pinned,is_favorite,created_at,updated_at FROM notes WHERE user_id=@user AND (@search='' OR title LIKE @pattern OR content LIKE @pattern) AND (@subject='' OR subject=@subject) ORDER BY is_pinned DESC, updated_at DESC";
        Add(command, "@user", userId); Add(command, "@search", search ?? string.Empty); Add(command, "@pattern", $"%{search ?? string.Empty}%"); Add(command, "@subject", subject ?? string.Empty);
        var result = new List<Note>(); await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) result.Add(new Note(reader.GetInt32("note_id"), reader.GetInt32("user_id"), reader.GetString("title"), reader.GetString("subject"), reader.GetString("content"), reader.GetBoolean("is_pinned"), reader.GetBoolean("is_favorite"), reader.GetDateTime("created_at"), reader.GetDateTime("updated_at")));
        return result;
    }

    public async Task<int> SaveAsync(Note note, CancellationToken cancellationToken = default)
    {
        await using var connection = Connection(); await connection.OpenAsync(cancellationToken); await using var command = connection.CreateCommand();
        command.CommandText = note.NoteId == 0 ? "INSERT INTO notes(user_id,title,subject,content,is_pinned,is_favorite) VALUES(@user,@title,@subject,@content,@pinned,@favorite); SELECT LAST_INSERT_ID();" : "UPDATE notes SET title=@title,subject=@subject,content=@content,is_pinned=@pinned,is_favorite=@favorite WHERE note_id=@id AND user_id=@user; SELECT @id;";
        Add(command, "@id", note.NoteId); Add(command, "@user", note.UserId); Add(command, "@title", note.Title); Add(command, "@subject", note.Subject); Add(command, "@content", note.Content); Add(command, "@pinned", note.IsPinned); Add(command, "@favorite", note.IsFavorite);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task DeleteAsync(int userId, int noteId, CancellationToken cancellationToken = default) => await ExecuteAsync("DELETE FROM notes WHERE note_id=@id AND user_id=@user", userId, noteId, cancellationToken);
    public async Task TogglePinAsync(int userId, int noteId, bool value, CancellationToken cancellationToken = default) => await ExecuteAsync("UPDATE notes SET is_pinned=@value WHERE note_id=@id AND user_id=@user", userId, noteId, cancellationToken, ("@value", value));
    public async Task ToggleFavoriteAsync(int userId, int noteId, bool value, CancellationToken cancellationToken = default) => await ExecuteAsync("UPDATE notes SET is_favorite=@value WHERE note_id=@id AND user_id=@user", userId, noteId, cancellationToken, ("@value", value));

    private static async Task ExecuteAsync(string sql, int userId, int id, CancellationToken token, params (string Name, object Value)[] values)
    { await using var connection = Connection(); await connection.OpenAsync(token); await using var command = connection.CreateCommand(); command.CommandText = sql; Add(command, "@user", userId); Add(command, "@id", id); foreach (var value in values) Add(command, value.Name, value.Value); await command.ExecuteNonQueryAsync(token); }
}

public sealed class AssignmentRepository : RepositoryBase
{
    public async Task<IReadOnlyList<Assignment>> ListAsync(int userId, CancellationToken token = default)
    {
        await using var c = Connection(); await c.OpenAsync(token); await using var cmd = c.CreateCommand(); cmd.CommandText = "SELECT assignment_id,user_id,subject,title,description,due_date,priority,status,created_at FROM assignments WHERE user_id=@user ORDER BY due_date"; Add(cmd,"@user",userId); var result=new List<Assignment>(); await using var r=await cmd.ExecuteReaderAsync(token); while(await r.ReadAsync(token)) result.Add(new Assignment(r.GetInt32("assignment_id"),r.GetInt32("user_id"),r.GetString("subject"),r.GetString("title"),r.IsDBNull(r.GetOrdinal("description"))?null:r.GetString("description"),r.GetDateTime("due_date"),r.GetString("priority"),r.GetString("status"),r.GetDateTime("created_at"))); return result;
    }
    public async Task SetStatusAsync(int userId,int id,string status,CancellationToken token=default) { await using var c=Connection(); await c.OpenAsync(token); await using var cmd=c.CreateCommand(); cmd.CommandText="UPDATE assignments SET status=@status WHERE assignment_id=@id AND user_id=@user"; Add(cmd,"@status",status);Add(cmd,"@id",id);Add(cmd,"@user",userId);await cmd.ExecuteNonQueryAsync(token); }
}

public sealed class ReviewerRepository : RepositoryBase
{
    public async Task<IReadOnlyList<Reviewer>> ListAsync(int userId, CancellationToken token=default) { await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT reviewer_id,user_id,title,subject,category,file_name,file_path,upload_date FROM reviewers WHERE user_id=@user ORDER BY upload_date DESC";Add(cmd,"@user",userId);var result=new List<Reviewer>();await using var r=await cmd.ExecuteReaderAsync(token);while(await r.ReadAsync(token))result.Add(new Reviewer(r.GetInt32("reviewer_id"),r.GetInt32("user_id"),r.GetString("title"),r.GetString("subject"),r.IsDBNull(r.GetOrdinal("category"))?null:r.GetString("category"),r.GetString("file_name"),r.GetString("file_path"),r.GetDateTime("upload_date")));return result; }
    public async Task<int> AddAsync(int userId,string title,string subject,string? category,string fileName,string filePath,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="INSERT INTO reviewers(user_id,title,subject,category,file_name,file_path) VALUES(@user,@title,@subject,@category,@name,@path); SELECT LAST_INSERT_ID();";Add(cmd,"@user",userId);Add(cmd,"@title",title);Add(cmd,"@subject",subject);Add(cmd,"@category",category);Add(cmd,"@name",fileName);Add(cmd,"@path",filePath);return Convert.ToInt32(await cmd.ExecuteScalarAsync(token));}
    public async Task DeleteAsync(int userId, int reviewerId, CancellationToken token = default) { await using var c=Connection(); await c.OpenAsync(token); await using var cmd=c.CreateCommand(); cmd.CommandText="DELETE FROM reviewers WHERE reviewer_id=@id AND user_id=@user"; Add(cmd,"@id",reviewerId); Add(cmd,"@user",userId); await cmd.ExecuteNonQueryAsync(token); }
}

public sealed class PlannerRepository : RepositoryBase
{
    public async Task<IReadOnlyList<PlannerTask>> ListAsync(int userId,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT task_id,user_id,task_name,description,due_date,priority,status,created_at FROM study_tasks WHERE user_id=@user ORDER BY due_date";Add(cmd,"@user",userId);var result=new List<PlannerTask>();await using var r=await cmd.ExecuteReaderAsync(token);while(await r.ReadAsync(token))result.Add(new PlannerTask(r.GetInt32("task_id"),r.GetInt32("user_id"),r.GetString("task_name"),r.IsDBNull(r.GetOrdinal("description"))?null:r.GetString("description"),r.GetDateTime("due_date"),r.GetString("priority"),r.GetString("status"),r.GetDateTime("created_at")));return result;}
}

public sealed class CourseRepository : RepositoryBase
{
    public async Task<IReadOnlyList<Course>> ListAsync(int userId,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT course_id,user_id,name,instructor,room,schedule_text,color FROM courses WHERE user_id=@user ORDER BY name";Add(cmd,"@user",userId);var result=new List<Course>();await using var r=await cmd.ExecuteReaderAsync(token);while(await r.ReadAsync(token))result.Add(new Course(r.GetInt32("course_id"),r.GetInt32("user_id"),r.GetString("name"),r.IsDBNull(r.GetOrdinal("instructor"))?null:r.GetString("instructor"),r.IsDBNull(r.GetOrdinal("room"))?null:r.GetString("room"),r.IsDBNull(r.GetOrdinal("schedule_text"))?null:r.GetString("schedule_text"),r.GetString("color")));return result;}
}

public sealed class DashboardRepository : RepositoryBase
{
    public async Task<DashboardSummary> GetSummaryAsync(int userId,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT (SELECT COUNT(*) FROM notes WHERE user_id=@u),(SELECT COUNT(*) FROM reviewers WHERE user_id=@u),(SELECT COUNT(*) FROM assignments WHERE user_id=@u),(SELECT COUNT(*) FROM assignments WHERE user_id=@u AND status='Completed'),(SELECT COUNT(*) FROM study_tasks WHERE user_id=@u AND status='Completed'),(SELECT COALESCE(SUM(minutes),0) DIV 60 FROM study_sessions WHERE user_id=@u),(SELECT COUNT(DISTINCT DATE(started_at)) FROM study_sessions WHERE user_id=@u AND started_at >= DATE_SUB(UTC_TIMESTAMP(), INTERVAL 7 DAY)),(SELECT COALESCE(AVG(completed_count / NULLIF(target_count,0) * 100),0) FROM study_goals WHERE user_id=@u),(SELECT COALESCE(SUM(minutes),0) / 60 FROM study_sessions WHERE user_id=@u AND started_at >= DATE_SUB(UTC_TIMESTAMP(), INTERVAL 7 DAY))";Add(cmd,"@u",userId);await using var r=await cmd.ExecuteReaderAsync(token);await r.ReadAsync(token);return new DashboardSummary(r.GetInt32(0),r.GetInt32(1),r.GetInt32(2),r.GetInt32(3),r.GetInt32(4),r.GetInt32(5),r.GetInt32(6),r.GetDecimal(7),r.GetDecimal(8));}

    public async Task<DashboardSnapshot> GetSnapshotAsync(int userId, CancellationToken token = default)
    {
        var summaryTask = GetSummaryAsync(userId, token);
        var schedulesTask = GetUpcomingScheduleAsync(userId, token);
        var plannerTask = GetPlannerTasksAsync(userId, token);
        var notesTask = GetRecentNotesAsync(userId, token);
        var assignmentsTask = GetLatestAssignmentsAsync(userId, token);
        var flashcardsTask = GetCountAsync("SELECT COUNT(*) FROM flashcards WHERE user_id=@user", userId, token);
        var minutesTask = GetCountAsync("SELECT COALESCE(SUM(minutes),0) FROM study_sessions WHERE user_id=@user AND started_at >= DATE_SUB(UTC_TIMESTAMP(), INTERVAL 7 DAY)", userId, token);
        await Task.WhenAll(summaryTask, schedulesTask, plannerTask, notesTask, assignmentsTask, flashcardsTask, minutesTask);
        return new DashboardSnapshot(await summaryTask, await schedulesTask, await plannerTask, await notesTask, await assignmentsTask, await flashcardsTask, await minutesTask);
    }

    private async Task<IReadOnlyList<ScheduleItem>> GetUpcomingScheduleAsync(int userId, CancellationToken token)
    {
        await using var c=Connection(); await c.OpenAsync(token); await using var cmd=c.CreateCommand(); cmd.CommandText="SELECT schedule_id,user_id,title,schedule_type,subject,starts_at,ends_at,location FROM schedules WHERE user_id=@user AND starts_at >= UTC_TIMESTAMP() ORDER BY starts_at LIMIT 5"; Add(cmd,"@user",userId); var result=new List<ScheduleItem>(); await using var r=await cmd.ExecuteReaderAsync(token); while(await r.ReadAsync(token)) result.Add(new ScheduleItem(r.GetInt32(0),r.GetInt32(1),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetString(4),r.GetDateTime(5),r.GetDateTime(6),r.IsDBNull(7)?null:r.GetString(7))); return result;
    }

    private async Task<IReadOnlyList<PlannerTask>> GetPlannerTasksAsync(int userId, CancellationToken token)
    {
        await using var c=Connection(); await c.OpenAsync(token); await using var cmd=c.CreateCommand(); cmd.CommandText="SELECT task_id,user_id,task_name,description,due_date,priority,status,created_at FROM study_tasks WHERE user_id=@user AND status <> 'Completed' ORDER BY due_date LIMIT 5"; Add(cmd,"@user",userId); var result=new List<PlannerTask>(); await using var r=await cmd.ExecuteReaderAsync(token); while(await r.ReadAsync(token)) result.Add(new PlannerTask(r.GetInt32(0),r.GetInt32(1),r.GetString(2),r.IsDBNull(3)?null:r.GetString(3),r.GetDateTime(4),r.GetString(5),r.GetString(6),r.GetDateTime(7))); return result;
    }

    private async Task<IReadOnlyList<Note>> GetRecentNotesAsync(int userId, CancellationToken token)
    {
        await using var c=Connection(); await c.OpenAsync(token); await using var cmd=c.CreateCommand(); cmd.CommandText="SELECT note_id,user_id,title,subject,content,is_pinned,is_favorite,created_at,updated_at FROM notes WHERE user_id=@user ORDER BY updated_at DESC LIMIT 5"; Add(cmd,"@user",userId); var result=new List<Note>(); await using var r=await cmd.ExecuteReaderAsync(token); while(await r.ReadAsync(token)) result.Add(new Note(r.GetInt32(0),r.GetInt32(1),r.GetString(2),r.GetString(3),r.GetString(4),r.GetBoolean(5),r.GetBoolean(6),r.GetDateTime(7),r.GetDateTime(8))); return result;
    }

    private async Task<IReadOnlyList<Assignment>> GetLatestAssignmentsAsync(int userId, CancellationToken token)
    {
        await using var c=Connection(); await c.OpenAsync(token); await using var cmd=c.CreateCommand(); cmd.CommandText="SELECT assignment_id,user_id,subject,title,description,due_date,priority,status,created_at FROM assignments WHERE user_id=@user ORDER BY due_date LIMIT 5"; Add(cmd,"@user",userId); var result=new List<Assignment>(); await using var r=await cmd.ExecuteReaderAsync(token); while(await r.ReadAsync(token)) result.Add(new Assignment(r.GetInt32(0),r.GetInt32(1),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetString(4),r.GetDateTime(5),r.GetString(6),r.GetString(7),r.GetDateTime(8))); return result;
    }

    private async Task<int> GetCountAsync(string sql, int userId, CancellationToken token)
    { await using var c=Connection(); await c.OpenAsync(token); await using var cmd=c.CreateCommand(); cmd.CommandText=sql; Add(cmd,"@user",userId); return Convert.ToInt32(await cmd.ExecuteScalarAsync(token)); }
}
