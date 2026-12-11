using QStudy_Hub.Models;

namespace QStudy_Hub.Services;

public sealed class AnalyticsCalculator
{
    public DashboardSummary Calculate(DashboardSummary summary, int studyMinutes, int completedThisWeek, int activeDays, int bestStreak)
    {
        var assignmentProgress = Percent(summary.CompletedAssignments, summary.TotalAssignments);
        var taskProgress = Percent(summary.CompletedTasks, summary.TotalTasks);
        var noteProgress = Percent(summary.CompletedNotes, summary.TotalNotes);
        var reviewerProgress = Percent(summary.CompletedReviewers, summary.TotalReviewers);
        var productivity = Percent(summary.CompletedAssignments + summary.CompletedTasks + summary.CompletedNotes + summary.CompletedReviewers, summary.TotalAssignments + summary.TotalTasks + summary.TotalNotes + summary.TotalReviewers);
        return summary with { StudyHours = studyMinutes / 60, StudyStreak = activeDays, ProductivityScore = productivity, WeeklyProgress = productivity };
    }

    private static decimal Percent(int completed, int total) => total == 0 ? 0 : decimal.Round((decimal)completed / total * 100, 2);
}
