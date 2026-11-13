using System.Text.Json;
using QStudy_Hub.Models;

namespace QStudy_Hub.Utilities;

public static class DemoDataStore
{
    private static readonly object SyncRoot = new();
    private static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QStudyHub", "demo-data.json");
    private static DemoState state = CreateSeed();

    static DemoDataStore() => Load();
    public static UserProfile DemoUser { get { lock (SyncRoot) return state.Profile; } }
    public static bool IsDarkMode { get { lock (SyncRoot) return state.IsDarkMode; } }
    public static IReadOnlyList<NotificationItem> Notifications => NotificationsForUser(DemoUser.UserId);
    public static IReadOnlyList<NotificationItem> NotificationsForUser(int userId) { lock (SyncRoot) return state.Notifications.Where(item => item.UserId == userId).OrderByDescending(item => item.CreatedAt).ToArray(); }
    public static int UnreadNotificationCount => UnreadNotificationCountForUser(DemoUser.UserId);
    public static int UnreadNotificationCountForUser(int userId) => NotificationsForUser(userId).Count(item => !item.IsRead);

    public static DashboardSnapshot Snapshot => SnapshotForUser(DemoUser.UserId);

    public static DashboardSnapshot SnapshotForUser(int userId)
    {
        lock (SyncRoot)
        {
                var assignments = state.Assignments.Where(item => item.UserId == userId).ToArray();
                var tasks = state.Tasks.Where(item => item.UserId == userId).ToArray();
                var reviewers = state.Reviewers.Where(item => item.UserId == userId).ToArray();
                var notes = state.Notes.Where(item => item.UserId == userId).ToArray();
                var schedules = state.Schedules.Where(item => item.UserId == userId).ToArray();
                var completedAssignments = assignments.Count(item => item.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase));
                var completedTasks = tasks.Count(item => item.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase));
                var assignmentRate = Percent(completedAssignments, assignments.Length);
                var goalRate = Percent(completedTasks, tasks.Length);
                var reviewerRate = Percent(reviewers.Count(item => item.IsRead), reviewers.Length);
                var weekStart = StartOfWeek(DateTime.Today);
                var weekEnd = weekStart.AddDays(7);
                var weeklyTasks = tasks.Where(item => item.CreatedAt >= weekStart && item.CreatedAt < weekEnd).ToArray();
                var weeklyAssignments = assignments.Where(item => item.CreatedAt >= weekStart && item.CreatedAt < weekEnd).ToArray();
                var weeklyReviewers = reviewers.Where(item => item.UploadedAt >= weekStart && item.UploadedAt < weekEnd).ToArray();
                var weeklyNotes = notes.Where(item => item.UpdatedAt >= weekStart && item.UpdatedAt < weekEnd).ToArray();
                var weeklyActivity = weeklyTasks.Length + weeklyAssignments.Length + weeklyReviewers.Length + weeklyNotes.Length;
                var completedNotes = notes.Count(item => item.IsCompleted);
                var weeklyCompleted = weeklyTasks.Count(item => item.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
                    + weeklyAssignments.Count(item => item.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
                    + weeklyReviewers.Count(item => item.IsRead)
                    + weeklyNotes.Count(item => item.IsCompleted);
                var productivity = Percent(completedTasks + completedAssignments + reviewers.Count(item => item.IsRead) + completedNotes, tasks.Length + assignments.Length + reviewers.Length + notes.Length);
                return new DashboardSnapshot(
                    new DashboardSummary(notes.Length, completedNotes, reviewers.Length, reviewers.Count(item => item.IsRead), assignments.Length, completedAssignments, tasks.Length, completedTasks, 0, 0, productivity, productivity),
                    schedules.OrderBy(item => item.StartsAt).ToArray(), tasks.OrderBy(item => item.DueDate).ToArray(),
                    notes.OrderByDescending(item => item.UpdatedAt).Take(3).ToArray(), assignments.OrderBy(item => item.DueDate).Take(3).ToArray(),
                    0, 0);
        }
    }

    public static IReadOnlyList<Note> ListNotes(int userId, string? search = null, string? subject = null)
    {
        lock (SyncRoot)
        {
            IEnumerable<Note> result = state.Notes.Where(item => item.UserId == userId);
            if (!string.IsNullOrWhiteSpace(search)) result = result.Where(item => Matches(search, item.Title, item.Subject, item.Content));
            if (!string.IsNullOrWhiteSpace(subject)) result = result.Where(item => item.Subject.Equals(subject, StringComparison.OrdinalIgnoreCase));
            return result.OrderByDescending(item => item.IsPinned).ThenByDescending(item => item.UpdatedAt).ToArray();
        }
    }
    public static IReadOnlyList<ScheduleItem> ListSchedules() => ListSchedules(DemoUser.UserId);
    public static IReadOnlyList<ScheduleItem> ListSchedules(int userId) { lock (SyncRoot) return state.Schedules.Where(item => item.UserId == userId).OrderBy(item => item.StartsAt).ToArray(); }
    public static IReadOnlyList<PlannerTask> ListTasks() => ListTasks(DemoUser.UserId);
    public static IReadOnlyList<PlannerTask> ListTasks(int userId) { lock (SyncRoot) return state.Tasks.Where(item => item.UserId == userId).OrderBy(item => item.DueDate).ToArray(); }
    public static IReadOnlyList<Assignment> ListAssignments() => ListAssignments(DemoUser.UserId);
    public static IReadOnlyList<Assignment> ListAssignments(int userId) { lock (SyncRoot) return state.Assignments.Where(item => item.UserId == userId).OrderBy(item => item.DueDate).ToArray(); }
    public static IReadOnlyList<Reviewer> ListReviewers() => ListReviewers(DemoUser.UserId);
    public static IReadOnlyList<Reviewer> ListReviewers(int userId) { lock (SyncRoot) return state.Reviewers.Where(item => item.UserId == userId).OrderByDescending(item => item.UploadedAt).ToArray(); }
    public static Note? GetNote(int userId, int id) { lock (SyncRoot) return state.Notes.FirstOrDefault(item => item.UserId == userId && item.NoteId == id); }

    public static int SaveNote(Note note) { lock (SyncRoot) { var value = note.NoteId == 0 ? note with { NoteId = NextId(state.Notes.Select(x => x.NoteId)), CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow } : note with { UpdatedAt = DateTime.UtcNow }; ReplaceUserScoped(state.Notes, value, x => x.NoteId, x => x.UserId); Persist(); return value.NoteId; } }
    public static void SetNoteCompleted(int userId, int id, bool completed) { lock (SyncRoot) { var item = state.Notes.FirstOrDefault(x => x.UserId == userId && x.NoteId == id); if (item is not null) Replace(state.Notes, item with { IsCompleted = completed, UpdatedAt = DateTime.UtcNow }, x => x.NoteId); Persist(); } }
    public static void DeleteNote(int userId, int id) { lock (SyncRoot) { state.Notes.RemoveAll(item => item.UserId == userId && item.NoteId == id); Persist(); } }
    public static void SetNotePin(int userId, int id, bool value) => UpdateNote(userId, id, note => note with { IsPinned = value });
    public static void SetNoteFavorite(int userId, int id, bool value) => UpdateNote(userId, id, note => note with { IsFavorite = value });
    public static int SaveSchedule(ScheduleItem item) { lock (SyncRoot) { var value = item with { ScheduleId = item.ScheduleId == 0 ? NextId(state.Schedules.Select(x => x.ScheduleId)) : item.ScheduleId }; ReplaceUserScoped(state.Schedules, value, x => x.ScheduleId, x => x.UserId); Persist(); return value.ScheduleId; } }
    public static void DeleteSchedule(int id) => DeleteSchedule(DemoUser.UserId, id);
    public static void DeleteSchedule(int userId, int id) { lock (SyncRoot) { state.Schedules.RemoveAll(item => item.UserId == userId && item.ScheduleId == id); Persist(); } }
    public static int SaveTask(PlannerTask item) { lock (SyncRoot) { var value = item with { PlannerId = item.PlannerId == 0 ? NextId(state.Tasks.Select(x => x.PlannerId)) : item.PlannerId }; ReplaceUserScoped(state.Tasks, value, x => x.PlannerId, x => x.UserId); Persist(); return value.PlannerId; } }
    public static void DeleteTask(int id) => DeleteTask(DemoUser.UserId, id);
    public static void DeleteTask(int userId, int id) { lock (SyncRoot) { state.Tasks.RemoveAll(item => item.UserId == userId && item.PlannerId == id); Persist(); } }
    public static int SaveAssignment(Assignment item) { lock (SyncRoot) { var value = item with { AssignmentId = item.AssignmentId == 0 ? NextId(state.Assignments.Select(x => x.AssignmentId)) : item.AssignmentId }; ReplaceUserScoped(state.Assignments, value, x => x.AssignmentId, x => x.UserId); Persist(); return value.AssignmentId; } }
    public static void DeleteAssignment(int id) => DeleteAssignment(DemoUser.UserId, id);
    public static void DeleteAssignment(int userId, int id) { lock (SyncRoot) { state.Assignments.RemoveAll(item => item.UserId == userId && item.AssignmentId == id); Persist(); } }
    public static int SaveReviewer(Reviewer item) { lock (SyncRoot) { var value = item with { ReviewerId = item.ReviewerId == 0 ? NextId(state.Reviewers.Select(x => x.ReviewerId)) : item.ReviewerId }; ReplaceUserScoped(state.Reviewers, value, x => x.ReviewerId, x => x.UserId); Persist(); return value.ReviewerId; } }
    public static void DeleteReviewer(int id) => DeleteReviewer(DemoUser.UserId, id);
    public static void DeleteReviewer(int userId, int id) { lock (SyncRoot) { state.Reviewers.RemoveAll(item => item.UserId == userId && item.ReviewerId == id); Persist(); } }
    public static void SetTaskCompleted(int id, bool completed) => SetTaskCompleted(DemoUser.UserId, id, completed);
    public static void SetTaskCompleted(int userId, int id, bool completed) { lock (SyncRoot) { var item = state.Tasks.FirstOrDefault(x => x.UserId == userId && x.PlannerId == id); if (item is not null) Replace(state.Tasks, item with { Status = completed ? "Completed" : "Pending", CompletedAt = completed ? DateTime.UtcNow : null }, x => x.PlannerId); Persist(); } }
    public static void SetAssignmentStatus(int id, string status) => SetAssignmentStatus(DemoUser.UserId, id, status);
    public static void SetAssignmentStatus(int userId, int id, string status) { lock (SyncRoot) { var item = state.Assignments.FirstOrDefault(x => x.UserId == userId && x.AssignmentId == id); if (item is not null) Replace(state.Assignments, item with { Status = status, CompletedAt = status.Equals("Completed", StringComparison.OrdinalIgnoreCase) ? DateTime.UtcNow : null }, x => x.AssignmentId); Persist(); } }
    public static void SetReviewerRead(int id, bool read) => SetReviewerRead(DemoUser.UserId, id, read);
    public static void SetReviewerRead(int userId, int id, bool read) { lock (SyncRoot) { var item = state.Reviewers.FirstOrDefault(x => x.UserId == userId && x.ReviewerId == id); if (item is not null) Replace(state.Reviewers, item with { IsRead = read, ReadAt = read ? DateTime.UtcNow : null }, x => x.ReviewerId); Persist(); } }
    public static void MarkNotificationRead(int id) => MarkNotificationRead(DemoUser.UserId, id);
    public static void MarkNotificationRead(int userId, int id) { lock (SyncRoot) { var item = state.Notifications.FirstOrDefault(x => x.UserId == userId && x.NotificationId == id); if (item is not null) Replace(state.Notifications, item with { IsRead = true }, x => x.NotificationId); Persist(); } }
    public static void MarkAllNotificationsRead() => MarkAllNotificationsRead(DemoUser.UserId);
    public static void MarkAllNotificationsRead(int userId) { lock (SyncRoot) { for (var i = 0; i < state.Notifications.Count; i++) if (state.Notifications[i].UserId == userId) state.Notifications[i] = state.Notifications[i] with { IsRead = true }; Persist(); } }
    public static void UpdateProfile(UserProfile profile) { lock (SyncRoot) { state.Profile = profile; Persist(); } }
    public static void SetDarkMode(bool enabled) { lock (SyncRoot) { state.IsDarkMode = enabled; Persist(); } }
    public static void Reset() { lock (SyncRoot) { state = CreateSeed(); Persist(); } }

    public static IReadOnlyList<SearchResult> Search(string query) => Search(DemoUser.UserId, query);
    public static IReadOnlyList<SearchResult> Search(int userId, string query)
    {
        lock (SyncRoot)
        {
            if (string.IsNullOrWhiteSpace(query)) return Array.Empty<SearchResult>();
            var result = new List<SearchResult>();
            result.AddRange(state.Notes.Where(x => x.UserId == userId && Matches(query, x.Title, x.Subject, x.Content)).Select(x => new SearchResult("Notes", x.NoteId, x.Title, x.Subject, x.UpdatedAt)));
            result.AddRange(state.Assignments.Where(x => x.UserId == userId && Matches(query, x.Title, x.Subject, x.Description)).Select(x => new SearchResult("Assignments", x.AssignmentId, x.Title, x.Subject, x.DueDate)));
            result.AddRange(state.Schedules.Where(x => x.UserId == userId && Matches(query, x.Title, x.Subject, x.Location)).Select(x => new SearchResult("Schedules", x.ScheduleId, x.Title, x.Subject, x.StartsAt)));
            result.AddRange(state.Tasks.Where(x => x.UserId == userId && Matches(query, x.TaskName, x.Description, x.Priority)).Select(x => new SearchResult("Study Planner", x.PlannerId, x.TaskName, x.Description, x.DueDate)));
            result.AddRange(state.Reviewers.Where(x => x.UserId == userId && Matches(query, x.Title, x.Subject, x.Content, x.FileName)).Select(x => new SearchResult("Reviewers", x.ReviewerId, x.Title, x.Subject, x.UploadedAt)));
            return result.OrderByDescending(x => x.UpdatedAt).Take(20).ToArray();
        }
    }

    private static void UpdateNote(int userId, int id, Func<Note, Note> update) { lock (SyncRoot) { var item = state.Notes.FirstOrDefault(x => x.UserId == userId && x.NoteId == id); if (item is not null) Replace(state.Notes, update(item), x => x.NoteId); Persist(); } }
    private static void Replace<T>(List<T> list, T value, Func<T, int> key) { var index = list.FindIndex(item => key(item) == key(value)); if (index >= 0) list[index] = value; else list.Add(value); }
    private static void ReplaceUserScoped<T>(List<T> list, T value, Func<T, int> key, Func<T, int> userKey) { var index = list.FindIndex(item => key(item) == key(value) && userKey(item) == userKey(value)); if (index >= 0) list[index] = value; else list.Add(value); }
    private static int NextId(IEnumerable<int> ids) => ids.DefaultIfEmpty(0).Max() + 1;
    private static bool Matches(string query, params string?[] values) => values.Any(value => value?.Contains(query, StringComparison.OrdinalIgnoreCase) == true);
    private static int Percent(int completed, int total) => total == 0 ? 0 : Math.Clamp((int)Math.Round(completed * 100d / total), 0, 100);
    private static DateTime StartOfWeek(DateTime date)
    {
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.Date.AddDays(-daysSinceMonday);
    }

    private static DemoState CreateSeed()
    {
        var now = DateTime.Today;
        return new DemoState
        {
            Profile = new UserProfile(1, "Joshua Cerdan", "Joshua", "joshua@example.com", null),
            Notes = new List<Note> { new(1, 1, "Python Basics", "Python", "Variables, functions, loops, and collections.", false, true, now.AddDays(-4), now.AddDays(-1)), new(2, 1, "Algebra Formulas", "Math", "Quadratic formula, exponents, and factoring reminders.", true, false, now.AddDays(-3), now.AddDays(-2)), new(3, 1, "Cell Structure Notes", "Science", "The nucleus stores genetic material and mitochondria produce energy.", false, false, now.AddDays(-2), now.AddDays(-1)) },
            Schedules = new List<ScheduleItem> { new(1, 1, "Mathematics", "Class", "Math", now.AddDays(1).AddHours(8), now.AddDays(1).AddHours(10), "Room 101"), new(2, 1, "Programming", "Class", "Computer Science", now.AddDays(2).AddHours(10), now.AddDays(2).AddHours(12), "Lab 2"), new(3, 1, "English", "Class", "English", now.AddDays(5).AddHours(13), now.AddDays(5).AddHours(15), "Room 204") },
            Tasks = new List<PlannerTask> { new(1, 1, "Review Python Loops", null, now.AddDays(1), "High", "Pending", now.AddDays(-2)), new(2, 1, "Study Statistics", null, now.AddDays(2), "Medium", "Pending", now.AddDays(-1)), new(3, 1, "Finish English Notes", null, now, "Low", "Completed", now.AddDays(-3)), new(4, 1, "Read Chapter 4", null, now.AddDays(3), "Medium", "Pending", now) },
            Assignments = new List<Assignment> { new(1, 1, "Database Systems", "Database Project", "Design and document the semester database project.", now.AddDays(5), "High", "In Progress", now.AddDays(-5)), new(2, 1, "English", "Research Paper", "Complete the first research paper draft.", now.AddDays(10), "Medium", "Pending", now.AddDays(-4)), new(3, 1, "Mathematics", "Math Exercises", "Finish the assigned problem set.", now.AddDays(12), "Low", "Completed", now.AddDays(-6)) },
            Reviewers = new List<Reviewer> { new(1, 1, "Python Fundamentals", "Python", "Flashcards", "python-fundamentals.pdf", "", now.AddDays(-1), true, "Loops, functions, and list comprehensions."), new(2, 1, "Mathematics Formula Sheet", "Math", "PDF", "math-formulas.pdf", "", now.AddDays(-2), true, "Quadratic formula, statistics, and algebra reminders."), new(3, 1, "Biology Cell Structures", "Science", "DOCX", "cell-structures.docx", "", now.AddDays(-3), false, "Cell organelles and their functions.") },
            Notifications = new List<NotificationItem> { new(1, 1, "Database Project is due in 5 days.", "Assignment", false, now.AddHours(-2)), new(2, 1, "Programming class starts tomorrow at 10:00 AM.", "Schedule", false, now.AddHours(-5)), new(3, 1, "Your weekly study goal is on track.", "Progress", true, now.AddDays(-1)) }
        };
    }
    private static void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            var loaded = JsonSerializer.Deserialize<DemoState>(File.ReadAllText(FilePath));
            if (loaded?.Profile is null || IsEmpty(loaded))
            {
                state = CreateSeed();
                Persist();
                return;
            }
            state = loaded;
        }
        catch
        {
            state = CreateSeed();
            Persist();
        }
    }
    private static bool IsEmpty(DemoState value) => value.Notes.Count == 0 && value.Schedules.Count == 0 && value.Tasks.Count == 0 && value.Assignments.Count == 0 && value.Reviewers.Count == 0;
    private static void Persist() { try { Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!); File.WriteAllText(FilePath, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true })); } catch { } }
    private sealed class DemoState
    {
        public UserProfile Profile { get; set; } = new(1, "Joshua Cerdan", "Joshua", "joshua@example.com", null);
        public bool IsDarkMode { get; set; }
        public List<Note> Notes { get; set; } = new(); public List<ScheduleItem> Schedules { get; set; } = new(); public List<PlannerTask> Tasks { get; set; } = new(); public List<Assignment> Assignments { get; set; } = new(); public List<Reviewer> Reviewers { get; set; } = new(); public List<NotificationItem> Notifications { get; set; } = new();
    }
}