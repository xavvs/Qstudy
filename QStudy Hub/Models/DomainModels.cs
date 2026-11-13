namespace QStudy_Hub.Models;

public sealed record UserProfile(int UserId, string FullName, string Username, string Email, string? ProfilePicture, string Program = "Computer Science", string Bio = "", string AcademicGoals = "Build consistent study habits and finish the semester strong.");

public sealed record Note(int NoteId, int UserId, string Title, string Subject, string Content, bool IsPinned, bool IsFavorite, DateTime CreatedAt, DateTime UpdatedAt, bool IsCompleted = false);

public sealed record Reviewer(int ReviewerId, int UserId, string Title, string Subject, string? Category, string FileName, string FilePath, DateTime UploadedAt, bool IsRead = false, string Content = "", DateTime? ReadAt = null);

public sealed record PlannerTask(int PlannerId, int UserId, string TaskName, string? Description, DateTime DueDate, string Priority, string Status, DateTime CreatedAt, DateTime? CompletedAt = null);

public sealed record Assignment(int AssignmentId, int UserId, string Subject, string Title, string? Description, DateTime DueDate, string Priority, string Status, DateTime CreatedAt, DateTime? CompletedAt = null);

public sealed record ScheduleItem(int ScheduleId, int UserId, string Title, string ScheduleType, string? Subject, DateTime StartsAt, DateTime EndsAt, string? Location);

public sealed record Course(int CourseId, int UserId, string Name, string? Instructor, string? Room, string? ScheduleText, string Color);

public sealed record NotificationItem(int NotificationId, int UserId, string Message, string Type, bool IsRead, DateTime CreatedAt);

public sealed record Flashcard(int FlashcardId, int UserId, int? NoteId, string Question, string Answer, string Subject, DateTime CreatedAt, DateTime? LastReviewedAt);

public sealed record StudySession(long SessionId, int UserId, DateTime StartedAt, DateTime? EndedAt, int Minutes);

public sealed record AppSetting(int SettingId, int UserId, string Key, string? Value);

public sealed record ReviewerSet(int ReviewerSetId, int UserId, string Name, string? Subject, DateTime CreatedAt);

public sealed record StudyGoal(int GoalId, int UserId, string GoalName, int TargetCount, int CompletedCount, string Status, DateTime CreatedAt);

public sealed record ProgressSnapshot(int ProgressId, int UserId, decimal AssignmentsPercentage, decimal GoalsPercentage, decimal NotesPercentage, decimal ProductivityPercentage, DateTime LastUpdated);

public sealed record ActivityLog(long ActivityId, int UserId, string ActivityType, string? EntityType, int? EntityId, string? Description, DateTime CreatedAt);

public sealed record DashboardSummary(
    int TotalNotes,
    int CompletedNotes,
    int TotalReviewers,
    int CompletedReviewers,
    int TotalAssignments,
    int CompletedAssignments,
    int TotalTasks,
    int CompletedTasks,
    int StudyHours,
    int StudyStreak,
    decimal ProductivityScore,
    decimal WeeklyProgress);

public sealed record SearchResult(string Category, int Id, string Title, string? Description, DateTime UpdatedAt);

public sealed record DashboardSnapshot(
    DashboardSummary Summary,
    IReadOnlyList<ScheduleItem> UpcomingSchedule,
    IReadOnlyList<PlannerTask> PlannerTasks,
    IReadOnlyList<Note> RecentNotes,
    IReadOnlyList<Assignment> LatestAssignments,
    int TotalFlashcards,
    int WeeklyStudyMinutes);
