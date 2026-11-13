using QStudy_Hub.Models;
using QStudy_Hub.Repositories;
using QStudy_Hub.Utilities;
using MySqlConnector;

namespace QStudy_Hub.Services;

public sealed class DashboardService
{
    private readonly DashboardRepository repository;
    public DashboardService(DashboardRepository? repository = null) => this.repository = repository ?? new DashboardRepository();
    public async Task<DashboardSnapshot> LoadAsync(int userId, CancellationToken token = default)
    {
        try { return await repository.GetSnapshotAsync(userId, token); }
        catch (MySqlException) { return DemoDataStore.Snapshot; }
    }
}
