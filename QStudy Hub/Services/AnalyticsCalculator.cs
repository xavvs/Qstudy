using QStudy_Hub.Models;

namespace QStudy_Hub.Services;

public sealed class AnalyticsCalculator
{
    public DashboardSummary Calculate(DashboardSummary summary, int studyMinutes, int completedThisWeek, int activeDays, int bestStreak)
    {
        var assignmentProgress = summary.TotalAssignments == 0 ? 0 : (decimal)summary.CompletedAssignments / summary.TotalAssignments * 100;
        var taskProgress = summary.TotalAssignments + summary.TasksCompleted == 0 ? 0 : (decimal)summary.TasksCompleted / (summary.TotalAssignments + summary.TasksCompleted) * 100;
        var productivity = Math.Clamp((assignmentProgress + taskProgress + Math.Min(studyMinutes / 60m * 10m, 100m)) / 3m, 0m, 100m);
        return summary with { StudyHours = studyMinutes / 60, StudyStreak = activeDays, ProductivityScore = decimal.Round(productivity, 2), WeeklyProgress = decimal.Round(taskProgress, 2) };
    }
}
