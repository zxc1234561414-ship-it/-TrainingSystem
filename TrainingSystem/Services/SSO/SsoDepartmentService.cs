
using Microsoft.EntityFrameworkCore;
using TrainingSystem.Models;
using TrainingSystem.Models.SSO;

namespace TrainingSystem.Services.SSO;

public class SsoDepartmentService
{
    private readonly SsoDbContext _ssoDb;

    public SsoDepartmentService(SsoDbContext ssoDb)
    {
        _ssoDb = ssoDb;
    }

    public async Task<List<int>> GetDepartmentAndDescendantIdsAsync(
        int departmentId)
    {
        var departments = await _ssoDb.Departments
            .AsNoTracking()
            .ToListAsync();

        var result = new List<int>();
        var pending = new Queue<int>();

        pending.Enqueue(departmentId);

        while (pending.Count > 0)
        {
            var currentId = pending.Dequeue();

            if (result.Contains(currentId))
                continue;

            result.Add(currentId);

            var children = departments
                .Where(d => d.ParentId == currentId)
                .Select(d => d.Id);

            foreach (var childId in children)
            {
                pending.Enqueue(childId);
            }
        }

        return result;
    }
    public async Task<List<SsoDepartment>> GetAllDepartmentsAsync()
    {
        return await _ssoDb.Departments
            .AsNoTracking()
            .OrderBy(d => d.SortOrder)
            .ThenBy(d => d.Id)
            .ToListAsync();
    }
}
