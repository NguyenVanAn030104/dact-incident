using Dact.Domain;
using Dact.Domain.Entities;
using Dact.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Dact.Api.Services;

public class AssignmentService
{
    private readonly AppDbContext _db;
    public AssignmentService(AppDbContext db) => _db = db;

    public static DepartmentType DeptFor(IncidentCategory c) => c switch
    {
        IncidentCategory.WaterLeak => DepartmentType.Water,
        IncidentCategory.Electrical => DepartmentType.Electric,
        IncidentCategory.Furniture => DepartmentType.Furniture,
        IncidentCategory.Sanitation => DepartmentType.Sanitation,
        IncidentCategory.DoorLock => DepartmentType.Security,
        IncidentCategory.FireSmoke => DepartmentType.Security,
        _ => DepartmentType.Building
    };

    // Chọn nhân viên đúng bộ phận có ít việc đang mở nhất
    public async Task<User?> AutoAssignAsync(Incident incident)
    {
        var type = DeptFor(incident.Category);
        var dept = await _db.Departments.FirstOrDefaultAsync(d => d.Type == type);

        var staffQuery = _db.Users.Where(u => u.Role == UserRole.Staff && u.IsActive);
        var candidates = dept == null
            ? await staffQuery.ToListAsync()
            : await staffQuery.Where(u => u.DepartmentId == dept.Id).ToListAsync();
        if (candidates.Count == 0) candidates = await staffQuery.ToListAsync();
        if (candidates.Count == 0) return null;

        var ids = candidates.Select(c => c.Id).ToList();
        var openStatuses = new[] { IncidentStatus.Assigned, IncidentStatus.InProgress, IncidentStatus.Reopened };
        var load = await _db.Assignments
            .Where(a => ids.Contains(a.AssignedToUserId) && openStatuses.Contains(a.Incident.Status))
            .GroupBy(a => a.AssignedToUserId)
            .Select(g => new { Id = g.Key, N = g.Count() })
            .ToListAsync();

        var best = candidates
            .OrderBy(c => load.FirstOrDefault(l => l.Id == c.Id)?.N ?? 0)
            .ThenBy(c => c.Id)
            .First();

        var from = incident.Status;
        incident.Status = IncidentStatus.Assigned;
        incident.DepartmentId = dept?.Id;

        _db.Assignments.Add(new Assignment { IncidentId = incident.Id, AssignedToUserId = best.Id });
        _db.IncidentStatusHistories.Add(new IncidentStatusHistory
        {
            IncidentId = incident.Id,
            FromStatus = from,
            ToStatus = IncidentStatus.Assigned,
            Note = $"Tự động phân công cho {best.FullName}"
        });
        await _db.SaveChangesAsync();
        return best;
    }
}