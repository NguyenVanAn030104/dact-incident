using System.Security.Claims;
using Dact.Api.Services;
using Dact.Application.Storage;
using Dact.Domain;
using Dact.Domain.Entities;
using Dact.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dact.Api.Controllers;

public record ChangeStatusRequest(IncidentStatus ToStatus, string? Note);

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class IncidentsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IFileStorage _storage;
    private readonly AssignmentService _assign;
    private readonly AiAnalysisService _ai;

    public IncidentsController(AppDbContext db, IFileStorage storage, AssignmentService assign, AiAnalysisService ai)
    {
        _db = db;
        _storage = storage;
        _assign = assign;
        _ai = ai;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> Create(
        [FromForm] int roomId,
        [FromForm] string? description,
        [FromForm] IncidentCategory? category,
        IFormFile? image)
    {
        if (!await _db.Rooms.AnyAsync(r => r.Id == roomId))
            return BadRequest(new { message = "Phòng không tồn tại" });

        var incident = new Incident
        {
            ReporterId = CurrentUserId,
            RoomId = roomId,
            Description = description,
            Category = category ?? IncidentCategory.Other,
            Severity = IncidentSeverity.Medium,
            Status = IncidentStatus.New
        };

        byte[]? imageBytes = null;
        if (image != null && image.Length > 0)
        {
            using var ms = new MemoryStream();
            await image.CopyToAsync(ms);
            imageBytes = ms.ToArray();
            ms.Position = 0;
            var path = await _storage.SaveAsync(ms, image.FileName);
            incident.Images.Add(new IncidentImage { FilePath = path });
        }

        _db.Incidents.Add(incident);
        await _db.SaveChangesAsync();

        _db.IncidentStatusHistories.Add(new IncidentStatusHistory
        {
            IncidentId = incident.Id,
            FromStatus = IncidentStatus.New,
            ToStatus = IncidentStatus.New,
            ChangedByUserId = CurrentUserId,
            Note = "Tạo sự cố"
        });
        await _db.SaveChangesAsync();

        if (imageBytes != null)
            await _ai.ApplyAsync(incident, imageBytes, image!.ContentType);

        var assignee = await _assign.AutoAssignAsync(incident);

        return Ok(new { incident.Id, Status = incident.Status.ToString(), AssignedTo = assignee?.FullName });
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var q = _db.Incidents.AsNoTracking().AsQueryable();
        if (User.IsInRole(UserRole.Reporter.ToString()))
            q = q.Where(i => i.ReporterId == CurrentUserId);

        var items = await q.OrderByDescending(i => i.CreatedAt)
            .Select(i => new
            {
                i.Id,
                Room = i.Room.Name,
                Category = i.Category.ToString(),
                Severity = i.Severity.ToString(),
                Status = i.Status.ToString(),
                i.Description,
                i.CreatedAt
            }).ToListAsync();
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var i = await _db.Incidents.AsNoTracking()
            .Include(x => x.Room)
            .Include(x => x.Images)
            .Include(x => x.StatusHistories)
            .Include(x => x.Assignments).ThenInclude(a => a.AssignedToUser)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (i == null) return NotFound();

        if (User.IsInRole(UserRole.Reporter.ToString()) && i.ReporterId != CurrentUserId)
            return Forbid();

        return Ok(new
        {
            i.Id,
            Room = i.Room.Name,
            Category = i.Category.ToString(),
            Severity = i.Severity.ToString(),
            Status = i.Status.ToString(),
            i.Description,
            i.CreatedAt,
            AiCategory = i.AiCategory?.ToString(),
            i.AiConfidence,
            i.AiMatch,
            i.AiReason,
            i.AiStatus,
            AssignedTo = i.Assignments.OrderByDescending(a => a.AssignedAt)
                .Select(a => a.AssignedToUser.FullName).FirstOrDefault(),
            Images = i.Images.Select(x => x.FilePath),
            History = i.StatusHistories.OrderBy(h => h.ChangedAt).Select(h => new
            {
                From = h.FromStatus.ToString(),
                To = h.ToStatus.ToString(),
                h.ChangedAt,
                h.Note
            })
        });
    }

    private static bool IsAllowed(string? role, int userId, Incident i, IncidentStatus to)
    {
        var from = i.Status;
        if (from == to) return false;

        if (role == nameof(UserRole.Reporter))
            return i.ReporterId == userId
                && from == IncidentStatus.WaitingConfirmation
                && (to == IncidentStatus.Closed || to == IncidentStatus.Reopened);

        var staffOk =
            (to == IncidentStatus.InProgress &&
                (from is IncidentStatus.New or IncidentStatus.Classified or IncidentStatus.Assigned or IncidentStatus.Reopened))
            || (from == IncidentStatus.InProgress && to == IncidentStatus.WaitingConfirmation);

        if (role == nameof(UserRole.Staff)) return staffOk;

        if (role is nameof(UserRole.Dispatcher) or nameof(UserRole.Admin))
            return staffOk || (to == IncidentStatus.Closed && from != IncidentStatus.Closed);

        return false;
    }

    [HttpPost("{id:int}/status")]
    public async Task<IActionResult> ChangeStatus(int id, ChangeStatusRequest req)
    {
        var i = await _db.Incidents.FirstOrDefaultAsync(x => x.Id == id);
        if (i == null) return NotFound();

        var role = User.FindFirstValue(ClaimTypes.Role);
        if (!IsAllowed(role, CurrentUserId, i, req.ToStatus))
            return StatusCode(403, new { message = "Không được phép chuyển trạng thái này" });

        var from = i.Status;
        i.Status = req.ToStatus;
        i.ClosedAt = req.ToStatus == IncidentStatus.Closed ? DateTime.UtcNow : null;

        _db.IncidentStatusHistories.Add(new IncidentStatusHistory
        {
            IncidentId = i.Id,
            FromStatus = from,
            ToStatus = req.ToStatus,
            ChangedByUserId = CurrentUserId,
            Note = req.Note
        });
        await _db.SaveChangesAsync();
        return Ok(new { i.Id, Status = i.Status.ToString() });
    }
}