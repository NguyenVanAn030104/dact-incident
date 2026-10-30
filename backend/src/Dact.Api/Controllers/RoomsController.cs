using Dact.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dact.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RoomsController : ControllerBase
{
    private readonly AppDbContext _db;
    public RoomsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> List() =>
        Ok(await _db.Rooms.AsNoTracking()
            .OrderBy(r => r.Floor.Building.Code).ThenBy(r => r.Code)
            .Select(r => new
            {
                r.Id,
                r.Code,
                r.Name,
                Building = r.Floor.Building.Name,
                Floor = r.Floor.Number,
                r.QrCode
            }).ToListAsync());

    [HttpGet("by-qr/{qr}")]
    public async Task<IActionResult> ByQr(string qr)
    {
        var room = await _db.Rooms.AsNoTracking()
            .Where(r => r.QrCode == qr)
            .Select(r => new
            {
                r.Id,
                r.Code,
                r.Name,
                Building = r.Floor.Building.Name,
                Floor = r.Floor.Number
            }).FirstOrDefaultAsync();
        return room == null ? NotFound() : Ok(room);
    }
}
