using System.Security.Claims;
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

    public IncidentsController(AppDbContext db, IFileStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // Tạo sự cố: multipart/form-data gồm roomId, description, category (không bắt buộc), file ảnh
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

        if (image != null && image.Length > 0)
        {
            await using var s = image.OpenReadStream();
            var path = await _storage.SaveAsync(s, image.FileName);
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

        return Ok(new { incident.Id, Status = incident.Status.ToString() });
    }

    // Danh sách: Reporter chỉ thấy của mình, các vai trò khác thấy tất cả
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

    // Đổi trạng thái (chỉ nhân viên, điều phối, admin)
    [HttpPost("{id:int}/status")]
    [Authorize(Roles = "Staff,Dispatcher,Admin")]
    public async Task<IActionResult> ChangeStatus(int id, ChangeStatusRequest req)
    {
        var i = await _db.Incidents.FirstOrDefaultAsync(x => x.Id == id);
        if (i == null) return NotFound();

        var from = i.Status;
        i.Status = req.ToStatus;
        if (req.ToStatus == IncidentStatus.Closed) i.ClosedAt = DateTime.UtcNow;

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