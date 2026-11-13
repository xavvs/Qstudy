using QStudy_Hub.Models;
using QStudy_Hub.Repositories;
using QStudy_Hub.Utilities;
using MySqlConnector;

namespace QStudy_Hub.Services;

public sealed class SearchService
{
    private readonly NoteRepository notes;
    private readonly AssignmentRepository assignments;
    private readonly ReviewerRepository reviewers;
    private readonly PlannerRepository planner;
    private readonly CourseRepository courses;

    public SearchService(NoteRepository notes, AssignmentRepository assignments, ReviewerRepository reviewers, PlannerRepository planner, CourseRepository courses)
    {
        this.notes = notes; this.assignments = assignments; this.reviewers = reviewers; this.planner = planner; this.courses = courses;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(int userId, string query, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return Array.Empty<SearchResult>();
        try
        {
            var notesTask = notes.ListAsync(userId, query, cancellationToken: token);
        var assignmentTask = assignments.ListAsync(userId, token);
        var reviewerTask = reviewers.ListAsync(userId, token);
        var plannerTask = planner.ListAsync(userId, token);
        var courseTask = courses.ListAsync(userId, token);
        await Task.WhenAll(notesTask, assignmentTask, reviewerTask, plannerTask, courseTask);
        var result = new List<SearchResult>();
        result.AddRange((await notesTask).Where(x => x.Title.Contains(query, StringComparison.OrdinalIgnoreCase) || x.Content.Contains(query, StringComparison.OrdinalIgnoreCase)).Select(x => new SearchResult("Note", x.NoteId, x.Title, x.Subject, x.UpdatedAt)));
        result.AddRange((await assignmentTask).Where(x => x.Title.Contains(query, StringComparison.OrdinalIgnoreCase) || x.Subject.Contains(query, StringComparison.OrdinalIgnoreCase)).Select(x => new SearchResult("Assignment", x.AssignmentId, x.Title, x.Subject, x.CreatedAt)));
        result.AddRange((await reviewerTask).Where(x => x.Title.Contains(query, StringComparison.OrdinalIgnoreCase) || x.Subject.Contains(query, StringComparison.OrdinalIgnoreCase)).Select(x => new SearchResult("Reviewer", x.ReviewerId, x.Title, x.Subject, x.UploadedAt)));
        result.AddRange((await plannerTask).Where(x => x.TaskName.Contains(query, StringComparison.OrdinalIgnoreCase)).Select(x => new SearchResult("Task", x.PlannerId, x.TaskName, x.Description, x.CreatedAt)));
        result.AddRange((await courseTask).Where(x => x.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).Select(x => new SearchResult("Course", x.CourseId, x.Name, x.Instructor, DateTime.MinValue)));
            return result.OrderByDescending(x => x.UpdatedAt).ToArray();
        }
        catch (MySqlException)
        {
            return DemoDataStore.ListNotes(userId, query).Select(note => new SearchResult("Note", note.NoteId, note.Title, note.Subject, note.UpdatedAt)).ToArray();
        }
    }
}
