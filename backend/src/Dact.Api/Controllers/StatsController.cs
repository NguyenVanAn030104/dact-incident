using Dact.Domain;
using Dact.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dact.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Dispatcher,Admin")]
public class StatsController : ControllerBase
{
    private readonly AppDbContext _db;
    public StatsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var inc = await _db.Incidents.AsNoTracking()
            .Select(i => new { i.Category, i.Status, i.CreatedAt, i.ClosedAt })
            .ToListAsync();

        var closed = inc.Where(i => i.ClosedAt != null).ToList();
        double? avgMinutes = closed.Count == 0 ? null
            : Math.Round(closed.Average(i => (i.ClosedAt!.Value - i.CreatedAt).TotalMinutes), 1);

        var today = DateTime.UtcNow.Date;
        var last7 = Enumerable.Range(0, 7).Select(d => today.AddDays(-6 + d))
            .Select(day => new { Date = day.ToString("dd/MM"), Count = inc.Count(i => i.CreatedAt.Date == day) })
            .ToList();

        var staff = await _db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Staff)
            .Select(u => new { u.Id, u.FullName, Dept = u.Department != null ? u.Department.Name : null })
            .ToListAsync();
        var asg = await _db.Assignments.AsNoTracking()
            .Select(a => new { a.AssignedToUserId, Status = a.Incident.Status })
            .ToListAsync();
        var open = new[] { IncidentStatus.Assigned, IncidentStatus.InProgress, IncidentStatus.Reopened };

        return Ok(new
        {
            Total = inc.Count,
            Closed = closed.Count,
            AvgResolveMinutes = avgMinutes,
            ByStatus = inc.GroupBy(i => i.Status.ToString()).ToDictionary(g => g.Key, g => g.Count()),
            ByCategory = inc.GroupBy(i => i.Category.ToString()).ToDictionary(g => g.Key, g => g.Count()),
            Last7Days = last7,
            Workload = staff.Select(s => new
            {
                s.FullName,
                s.Dept,
                Total = asg.Count(a => a.AssignedToUserId == s.Id),
                Open = asg.Count(a => a.AssignedToUserId == s.Id && open.Contains(a.Status))
            })
        });
    }

    [HttpGet("review")]
    public async Task<IActionResult> Review()
    {
        var rows = await _db.Incidents.AsNoTracking()
            .Where(i => i.Status != IncidentStatus.Closed)
            .Select(i => new
            {
                i.Id,
                Room = i.Room.Name,
                i.Category,
                i.Severity,
                i.Status,
                i.Description,
                i.AiMatch,
                i.AiConfidence,
                i.AiStatus,
                i.AiReason,
                i.CreatedAt,
                AssignedTo = i.Assignments.OrderByDescending(a => a.AssignedAt)
                    .Select(a => a.AssignedToUser.FullName).FirstOrDefault()
            })
            .ToListAsync();

        var result = rows
            .Select(i =>
            {
                var flags = new List<string>();
                if (i.Severity == IncidentSeverity.Critical) flags.Add("Khẩn cấp");
                else if (i.Severity == IncidentSeverity.High) flags.Add("Mức cao");
                if (i.AiMatch == false) flags.Add("AI thấy không khớp");
                if (i.AiStatus == "Failed") flags.Add("AI lỗi");
                if (i.AiStatus == "Done" && (i.AiConfidence ?? 1) < 0.6f) flags.Add("AI không chắc");
                return new { Row = i, Flags = flags };
            })
            .Where(x => x.Flags.Count > 0)
            .OrderByDescending(x => (int)x.Row.Severity)
            .ThenByDescending(x => x.Row.CreatedAt)
            .Select(x => new
            {
                x.Row.Id,
                x.Row.Room,
                Category = x.Row.Category.ToString(),
                Severity = x.Row.Severity.ToString(),
                Status = x.Row.Status.ToString(),
                x.Row.Description,
                x.Row.AiReason,
                x.Row.AssignedTo,
                x.Row.CreatedAt,
                x.Flags
            });

        return Ok(result);
    }
}