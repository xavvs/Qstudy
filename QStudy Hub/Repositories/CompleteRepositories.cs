using MySqlConnector;
using QStudy_Hub.Models;

namespace QStudy_Hub.Repositories;

public sealed class CourseCrudRepository : RepositoryBase
{
    public async Task<int> SaveAsync(Course course, CancellationToken token = default)
    {
        await using var c=Connection(); await c.OpenAsync(token); await using var cmd=c.CreateCommand(); cmd.CommandText=course.CourseId==0?"INSERT INTO courses(user_id,name,instructor,room,schedule_text,color) VALUES(@user,@name,@instructor,@room,@schedule,@color); SELECT LAST_INSERT_ID();":"UPDATE courses SET name=@name,instructor=@instructor,room=@room,schedule_text=@schedule,color=@color WHERE course_id=@id AND user_id=@user; SELECT @id;"; Add(cmd,"@id",course.CourseId);Add(cmd,"@user",course.UserId);Add(cmd,"@name",course.Name);Add(cmd,"@instructor",course.Instructor);Add(cmd,"@room",course.Room);Add(cmd,"@schedule",course.ScheduleText);Add(cmd,"@color",course.Color);return Convert.ToInt32(await cmd.ExecuteScalarAsync(token));
    }
    public Task DeleteAsync(int userId,int id,CancellationToken token=default)=>ExecuteAsync("DELETE FROM courses WHERE course_id=@id AND user_id=@user",userId,id,token);
    private static async Task ExecuteAsync(string sql,int userId,int id,CancellationToken token){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText=sql;Add(cmd,"@user",userId);Add(cmd,"@id",id);await cmd.ExecuteNonQueryAsync(token);}
}

public sealed class StudyTaskRepository : RepositoryBase
{
    public async Task<IReadOnlyList<PlannerTask>> ListAsync(int userId, DateTime? from=null, DateTime? to=null, string? status=null, CancellationToken token=default)
    {
        await using var c=Connection(); await c.OpenAsync(token); await using var cmd=c.CreateCommand();
        cmd.CommandText="SELECT planner_id,user_id,task_name,description,due_date,priority,status,created_at,completed_at FROM study_planner WHERE user_id=@user AND (@from IS NULL OR due_date>=@from) AND (@to IS NULL OR due_date<@to) AND (@status='' OR status=@status) ORDER BY due_date";
        Add(cmd,"@user",userId); Add(cmd,"@from",from); Add(cmd,"@to",to); Add(cmd,"@status",status??string.Empty);
        var result=new List<PlannerTask>(); await using var r=await cmd.ExecuteReaderAsync(token);
        while(await r.ReadAsync(token)) result.Add(new PlannerTask(r.GetInt32(0),r.GetInt32(1),r.GetString(2),r.IsDBNull(3)?null:r.GetString(3),r.GetDateTime(4),r.GetString(5),r.GetString(6),r.GetDateTime(7),r.IsDBNull(8)?null:r.GetDateTime(8)));
        return result;
    }
    public async Task<int> SaveAsync(PlannerTask task,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText=task.PlannerId==0?"INSERT INTO study_planner(user_id,task_name,description,due_date,priority,status,completed_at) VALUES(@user,@name,@description,@due,@priority,@status,@completed); SELECT LAST_INSERT_ID();":"UPDATE study_planner SET task_name=@name,description=@description,due_date=@due,priority=@priority,status=@status,completed_at=@completed WHERE planner_id=@id AND user_id=@user; SELECT @id;";Add(cmd,"@id",task.PlannerId);Add(cmd,"@user",task.UserId);Add(cmd,"@name",task.TaskName);Add(cmd,"@description",task.Description);Add(cmd,"@due",task.DueDate);Add(cmd,"@priority",task.Priority);Add(cmd,"@status",task.Status);Add(cmd,"@completed",task.CompletedAt);return Convert.ToInt32(await cmd.ExecuteScalarAsync(token));}
    public Task DeleteAsync(int userId,int id,CancellationToken token=default)=>ExecuteAsync("DELETE FROM study_planner WHERE planner_id=@id AND user_id=@user",userId,id,token);
    public Task SetStatusAsync(int userId,int id,string status,CancellationToken token=default)=>ExecuteAsync("UPDATE study_planner SET status=@status,completed_at=CASE WHEN @status='Completed' THEN COALESCE(completed_at,CURRENT_TIMESTAMP) ELSE NULL END WHERE planner_id=@id AND user_id=@user",userId,id,token,("@status",status));
    private static async Task ExecuteAsync(string sql,int userId,int id,CancellationToken token,params (string Name,object Value)[] values){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText=sql;Add(cmd,"@user",userId);Add(cmd,"@id",id);foreach(var value in values)Add(cmd,value.Name,value.Value);await cmd.ExecuteNonQueryAsync(token);}
}

public sealed class AssignmentCrudRepository : RepositoryBase
{
    public async Task<int> SaveAsync(Assignment item,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText=item.AssignmentId==0?"INSERT INTO assignments(user_id,subject,title,description,due_date,priority,status,completed_at) VALUES(@user,@subject,@title,@description,@due,@priority,@status,@completed); SELECT LAST_INSERT_ID();":"UPDATE assignments SET subject=@subject,title=@title,description=@description,due_date=@due,priority=@priority,status=@status,completed_at=@completed WHERE assignment_id=@id AND user_id=@user; SELECT @id;";Add(cmd,"@id",item.AssignmentId);Add(cmd,"@user",item.UserId);Add(cmd,"@subject",item.Subject);Add(cmd,"@title",item.Title);Add(cmd,"@description",item.Description);Add(cmd,"@due",item.DueDate);Add(cmd,"@priority",item.Priority);Add(cmd,"@status",item.Status);Add(cmd,"@completed",item.CompletedAt);return Convert.ToInt32(await cmd.ExecuteScalarAsync(token));}
    public Task DeleteAsync(int userId,int id,CancellationToken token=default)=>ExecuteAsync("DELETE FROM assignments WHERE assignment_id=@id AND user_id=@user",userId,id,token);
    private static async Task ExecuteAsync(string sql,int userId,int id,CancellationToken token){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText=sql;Add(cmd,"@user",userId);Add(cmd,"@id",id);await cmd.ExecuteNonQueryAsync(token);}
}

public sealed class SettingsRepository : RepositoryBase
{
    public async Task<string?> GetAsync(int userId,string key,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT setting_value FROM settings WHERE user_id=@user AND setting_key=@key";Add(cmd,"@user",userId);Add(cmd,"@key",key);var value=await cmd.ExecuteScalarAsync(token);return value is DBNull or null?null:Convert.ToString(value);}
    public async Task SetAsync(int userId,string key,string? value,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="INSERT INTO settings(user_id,setting_key,setting_value) VALUES(@user,@key,@value) ON DUPLICATE KEY UPDATE setting_value=VALUES(setting_value)";Add(cmd,"@user",userId);Add(cmd,"@key",key);Add(cmd,"@value",value);await cmd.ExecuteNonQueryAsync(token);}
}

public sealed class GoalRepository : RepositoryBase
{
    public async Task<IReadOnlyList<StudyGoal>> ListAsync(int userId,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="SELECT goal_id,user_id,goal_name,target_count,completed_count,status,created_at FROM study_goals WHERE user_id=@user ORDER BY created_at DESC";Add(cmd,"@user",userId);var result=new List<StudyGoal>();await using var r=await cmd.ExecuteReaderAsync(token);while(await r.ReadAsync(token))result.Add(new StudyGoal(r.GetInt32(0),r.GetInt32(1),r.GetString(2),r.GetInt32(3),r.GetInt32(4),r.GetString(5),r.GetDateTime(6)));return result;}
}

public sealed class ActivityLogRepository : RepositoryBase
{
    public async Task WriteAsync(ActivityLog log,CancellationToken token=default){await using var c=Connection();await c.OpenAsync(token);await using var cmd=c.CreateCommand();cmd.CommandText="INSERT INTO activity_logs(user_id,activity_type,entity_type,entity_id,description) VALUES(@user,@type,@entity,@id,@description)";Add(cmd,"@user",log.UserId);Add(cmd,"@type",log.ActivityType);Add(cmd,"@entity",log.EntityType);Add(cmd,"@id",log.EntityId);Add(cmd,"@description",log.Description);await cmd.ExecuteNonQueryAsync(token);}
}
