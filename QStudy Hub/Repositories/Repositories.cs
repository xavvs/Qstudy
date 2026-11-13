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
        await using var c=Connection(); await c.OpenAsync(cancellationToken); await using var cmd=c.CreateCommand();
        cmd.CommandText="SELECT note_id,user_id,title,subject,content,is_pinned,is_favorite,is_completed,created_at,updated_at FROM notes WHERE user_id=@user AND (@search='' OR title LIKE @pattern OR content LIKE @pattern) AND (@subject='' OR subject=@subject) ORDER BY updated_at DESC";
        Add(cmd,"@user",userId); Add(cmd,"@search",search??string.Empty); Add(cmd,"@pattern",$"%{search??string.Empty}%"); Add(cmd,"@subject",subject??string.Empty);
        var result=new List<Note>(); await using var r=await cmd.ExecuteReaderAsync(cancellationToken); while(await r.ReadAsync(cancellationToken)) result.Add(new Note(r.GetInt32("note_id"),r.GetInt32("user_id"),r.GetString("title"),r.GetString("subject"),r.GetString("content"),r.GetBoolean("is_pinned"),r.GetBoolean("is_favorite"),r.GetDateTime("created_at"),r.GetDateTime("updated_at"),r.GetBoolean("is_completed"))); return result;
    }
    public async Task<int> SaveAsync(Note note,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText=note.NoteId==0?"INSERT INTO notes(user_id,title,subject,content,is_pinned,is_favorite,is_completed) VALUES(@user,@title,@subject,@content,@pinned,@favorite,@completed); SELECT LAST_INSERT_ID();":"UPDATE notes SET title=@title,subject=@subject,content=@content,is_pinned=@pinned,is_favorite=@favorite,is_completed=@completed WHERE note_id=@id AND user_id=@user; SELECT @id;";Add(cmd,"@id",note.NoteId);Add(cmd,"@user",note.UserId);Add(cmd,"@title",note.Title);Add(cmd,"@subject",note.Subject);Add(cmd,"@content",note.Content);Add(cmd,"@pinned",note.IsPinned);Add(cmd,"@favorite",note.IsFavorite);Add(cmd,"@completed",note.IsCompleted);return Convert.ToInt32(await cmd.ExecuteScalarAsync(token));}
    public Task DeleteAsync(int userId,int id,CancellationToken token=default)=>ExecuteAsync("DELETE FROM notes WHERE note_id=@id AND user_id=@user",userId,id,token);
    public Task TogglePinAsync(int userId,int id,bool value,CancellationToken token=default)=>ExecuteValueAsync("UPDATE notes SET is_pinned=@value WHERE note_id=@id AND user_id=@user",userId,id,value,token);
    public Task ToggleFavoriteAsync(int userId,int id,bool value,CancellationToken token=default)=>ExecuteValueAsync("UPDATE notes SET is_favorite=@value WHERE note_id=@id AND user_id=@user",userId,id,value,token);
    private static async Task ExecuteAsync(string sql,int userId,int id,CancellationToken token){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText=sql;Add(cmd,"@user",userId);Add(cmd,"@id",id);await cmd.ExecuteNonQueryAsync(token);}
    private static async Task ExecuteValueAsync(string sql,int userId,int id,bool value,CancellationToken token){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText=sql;Add(cmd,"@user",userId);Add(cmd,"@id",id);Add(cmd,"@value",value);await cmd.ExecuteNonQueryAsync(token);}
}

public sealed class AssignmentRepository : RepositoryBase
{
    public async Task<IReadOnlyList<Assignment>> ListAsync(int userId,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT assignment_id,user_id,subject,title,description,due_date,priority,status,created_at,completed_at FROM assignments WHERE user_id=@user ORDER BY due_date";Add(cmd,"@user",userId);var result=new List<Assignment>();await using var r=await cmd.ExecuteReaderAsync(token);while(await r.ReadAsync(token))result.Add(new Assignment(r.GetInt32("assignment_id"),r.GetInt32("user_id"),r.GetString("subject"),r.GetString("title"),r.IsDBNull(r.GetOrdinal("description"))?null:r.GetString("description"),r.GetDateTime("due_date"),r.GetString("priority"),r.GetString("status"),r.GetDateTime("created_at"),r.IsDBNull(r.GetOrdinal("completed_at"))?null:r.GetDateTime("completed_at")));return result;}
    public async Task SetStatusAsync(int userId,int id,string status,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="UPDATE assignments SET status=@status,completed_at=CASE WHEN @status='Completed' THEN COALESCE(completed_at,CURRENT_TIMESTAMP) ELSE NULL END WHERE assignment_id=@id AND user_id=@user";Add(cmd,"@status",status);Add(cmd,"@id",id);Add(cmd,"@user",userId);await cmd.ExecuteNonQueryAsync(token);}
}

public sealed class ReviewerRepository : RepositoryBase
{
    public async Task<IReadOnlyList<Reviewer>> ListAsync(int userId,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT reviewer_id,user_id,title,subject,category,file_name,file_path,upload_date,is_read,read_at FROM reviewers WHERE user_id=@user ORDER BY upload_date DESC";Add(cmd,"@user",userId);var result=new List<Reviewer>();await using var r=await cmd.ExecuteReaderAsync(token);while(await r.ReadAsync(token))result.Add(new Reviewer(r.GetInt32("reviewer_id"),r.GetInt32("user_id"),r.GetString("title"),r.GetString("subject"),r.IsDBNull(r.GetOrdinal("category"))?null:r.GetString("category"),r.GetString("file_name"),r.GetString("file_path"),r.GetDateTime("upload_date"),r.GetBoolean("is_read"),"",r.IsDBNull(r.GetOrdinal("read_at"))?null:r.GetDateTime("read_at")));return result;}
    public async Task<int> AddAsync(int userId,string title,string subject,string? category,string fileName,string filePath,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="INSERT INTO reviewers(user_id,title,subject,category,file_name,file_path) VALUES(@user,@title,@subject,@category,@name,@path); SELECT LAST_INSERT_ID();";Add(cmd,"@user",userId);Add(cmd,"@title",title);Add(cmd,"@subject",subject);Add(cmd,"@category",category);Add(cmd,"@name",fileName);Add(cmd,"@path",filePath);return Convert.ToInt32(await cmd.ExecuteScalarAsync(token));}
    public Task DeleteAsync(int userId,int id,CancellationToken token=default)=>ExecuteAsync("DELETE FROM reviewers WHERE reviewer_id=@id AND user_id=@user",userId,id,token);
    private static async Task ExecuteAsync(string sql,int userId,int id,CancellationToken token){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText=sql;Add(cmd,"@user",userId);Add(cmd,"@id",id);await cmd.ExecuteNonQueryAsync(token);}
}

public sealed class PlannerRepository : RepositoryBase
{
    public async Task<IReadOnlyList<PlannerTask>> ListAsync(int userId,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT planner_id,user_id,task_name,description,due_date,priority,status,created_at,completed_at FROM study_planner WHERE user_id=@user ORDER BY due_date";Add(cmd,"@user",userId);var result=new List<PlannerTask>();await using var r=await cmd.ExecuteReaderAsync(token);while(await r.ReadAsync(token))result.Add(new PlannerTask(r.GetInt32("planner_id"),r.GetInt32("user_id"),r.GetString("task_name"),r.IsDBNull(r.GetOrdinal("description"))?null:r.GetString("description"),r.GetDateTime("due_date"),r.GetString("priority"),r.GetString("status"),r.GetDateTime("created_at"),r.IsDBNull(r.GetOrdinal("completed_at"))?null:r.GetDateTime("completed_at")));return result;}
}

public sealed class CourseRepository : RepositoryBase
{
    public async Task<IReadOnlyList<Course>> ListAsync(int userId,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT course_id,user_id,name,instructor,room,schedule_text,color FROM courses WHERE user_id=@user ORDER BY name";Add(cmd,"@user",userId);var result=new List<Course>();await using var r=await cmd.ExecuteReaderAsync(token);while(await r.ReadAsync(token))result.Add(new Course(r.GetInt32("course_id"),r.GetInt32("user_id"),r.GetString("name"),r.IsDBNull(r.GetOrdinal("instructor"))?null:r.GetString("instructor"),r.IsDBNull(r.GetOrdinal("room"))?null:r.GetString("room"),r.IsDBNull(r.GetOrdinal("schedule_text"))?null:r.GetString("schedule_text"),r.GetString("color")));return result;}
}

public sealed class DashboardRepository : RepositoryBase
{
    public async Task<DashboardSummary> GetSummaryAsync(int userId,CancellationToken token=default)
    {
        try
        {
            await using var c=Connection(); await c.OpenAsync(token); await using var cmd=c.CreateCommand(); cmd.CommandText="SELECT (SELECT COUNT(*) FROM notes WHERE user_id=@u),(SELECT COUNT(*) FROM notes WHERE user_id=@u AND is_completed=1),(SELECT COUNT(*) FROM reviewers WHERE user_id=@u),(SELECT COUNT(*) FROM reviewers WHERE user_id=@u AND is_read=1),(SELECT COUNT(*) FROM assignments WHERE user_id=@u),(SELECT COUNT(*) FROM assignments WHERE user_id=@u AND status='Completed'),(SELECT COUNT(*) FROM study_planner WHERE user_id=@u),(SELECT COUNT(*) FROM study_planner WHERE user_id=@u AND status='Completed'),(SELECT COALESCE(SUM(minutes),0) DIV 60 FROM study_sessions WHERE user_id=@u),(SELECT COUNT(DISTINCT DATE(started_at)) FROM study_sessions WHERE user_id=@u AND started_at >= DATE_SUB(UTC_TIMESTAMP(), INTERVAL 7 DAY))"; Add(cmd,"@u",userId); await using var r=await cmd.ExecuteReaderAsync(token); await r.ReadAsync(token); return CreateSummary(r.GetInt32(0),r.GetInt32(1),r.GetInt32(2),r.GetInt32(3),r.GetInt32(4),r.GetInt32(5),r.GetInt32(6),r.GetInt32(7),r.GetInt32(8),r.GetInt32(9));
        }
        catch (MySqlException exception) when (exception.Number == 1146)
        {
            await using var c=Connection(); await c.OpenAsync(token); await using var cmd=c.CreateCommand(); cmd.CommandText="SELECT (SELECT COUNT(*) FROM notes WHERE user_id=@u),(SELECT COUNT(*) FROM notes WHERE user_id=@u AND is_completed=1),(SELECT COUNT(*) FROM reviewers WHERE user_id=@u),(SELECT COUNT(*) FROM reviewers WHERE user_id=@u AND is_read=1),(SELECT COUNT(*) FROM assignments WHERE user_id=@u),(SELECT COUNT(*) FROM assignments WHERE user_id=@u AND status='Completed'),(SELECT COUNT(*) FROM study_planner WHERE user_id=@u),(SELECT COUNT(*) FROM study_planner WHERE user_id=@u AND status='Completed')"; Add(cmd,"@u",userId); await using var r=await cmd.ExecuteReaderAsync(token); await r.ReadAsync(token); return CreateSummary(r.GetInt32(0),r.GetInt32(1),r.GetInt32(2),r.GetInt32(3),r.GetInt32(4),r.GetInt32(5),r.GetInt32(6),r.GetInt32(7),0,0);
        }
    }
    private static DashboardSummary CreateSummary(int totalNotes,int completedNotes,int totalReviewers,int completedReviewers,int totalAssignments,int completedAssignments,int totalTasks,int completedTasks,int studyHours,int studyStreak){var productivity=Percent(completedNotes+completedReviewers+completedAssignments+completedTasks,totalNotes+totalReviewers+totalAssignments+totalTasks);return new DashboardSummary(totalNotes,completedNotes,totalReviewers,completedReviewers,totalAssignments,completedAssignments,totalTasks,completedTasks,studyHours,studyStreak,productivity,productivity);}
    private static decimal Percent(int completed,int total)=>total==0?0:decimal.Round((decimal)completed*100/total,2);
    public async Task<DashboardSnapshot> GetSnapshotAsync(int userId,CancellationToken token=default){var summary=GetSummaryAsync(userId,token);var schedules=GetUpcomingScheduleAsync(userId,token);var tasks=GetPlannerTasksAsync(userId,token);var notes=GetRecentNotesAsync(userId,token);var assignments=GetLatestAssignmentsAsync(userId,token);var minutes=GetCountAsync("SELECT COALESCE(SUM(minutes),0) FROM study_sessions WHERE user_id=@user AND started_at >= DATE_SUB(UTC_TIMESTAMP(), INTERVAL 7 DAY)",userId,token);await Task.WhenAll(summary,schedules,tasks,notes,assignments,minutes);return new DashboardSnapshot(await summary,await schedules,await tasks,await notes,await assignments,0,await minutes);}
    private async Task<IReadOnlyList<ScheduleItem>> GetUpcomingScheduleAsync(int userId,CancellationToken token){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT schedule_id,user_id,title,schedule_type,subject,starts_at,ends_at,location FROM schedules WHERE user_id=@user AND starts_at >= UTC_TIMESTAMP() ORDER BY starts_at LIMIT 5";Add(cmd,"@user",userId);var result=new List<ScheduleItem>();await using var r=await cmd.ExecuteReaderAsync(token);while(await r.ReadAsync(token))result.Add(new ScheduleItem(r.GetInt32(0),r.GetInt32(1),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetString(4),r.GetDateTime(5),r.GetDateTime(6),r.IsDBNull(7)?null:r.GetString(7)));return result;}
    private async Task<IReadOnlyList<PlannerTask>> GetPlannerTasksAsync(int userId,CancellationToken token){return await new PlannerRepository().ListAsync(userId,token);}
    private async Task<IReadOnlyList<Note>> GetRecentNotesAsync(int userId,CancellationToken token){var list=await new NoteRepository().ListAsync(userId,cancellationToken:token);return list.Take(5).ToArray();}
    private async Task<IReadOnlyList<Assignment>> GetLatestAssignmentsAsync(int userId,CancellationToken token){var list=await new AssignmentRepository().ListAsync(userId,token);return list.Take(5).ToArray();}
    private async Task<int> GetCountAsync(string sql,int userId,CancellationToken token){try{await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText=sql;Add(cmd,"@user",userId);return Convert.ToInt32(await cmd.ExecuteScalarAsync(token));}catch(MySqlException exception) when(exception.Number==1146){return 0;}}
}
