using QStudy_Hub.Repositories;
using QStudy_Hub.Services;

namespace QStudy_Hub.Utilities;

public static class AppServices
{
    public static readonly NoteRepository Notes = new();
    public static readonly DashboardRepository Dashboard = new();
    public static readonly SearchService Search = new(Notes, new AssignmentRepository(), new ReviewerRepository(), new PlannerRepository(), new CourseRepository());
    public static readonly FileStorage Files = new();
}
