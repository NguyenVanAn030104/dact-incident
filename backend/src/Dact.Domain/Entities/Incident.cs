using Dact.Domain;

namespace Dact.Domain.Entities;

public class Incident
{
    public int Id { get; set; }
    public int ReporterId { get; set; }
    public User Reporter { get; set; } = null!;
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;

    public string? Description { get; set; }
    public IncidentCategory Category { get; set; }
    public IncidentSeverity Severity { get; set; }
    public IncidentStatus Status { get; set; } = IncidentStatus.New;

    public float? AiConfidence { get; set; }
    public IncidentCategory? AiCategory { get; set; }
    public bool? AiMatch { get; set; }
    public string? AiReason { get; set; }
    public string? AiStatus { get; set; }
    public bool IsLabelCorrectedByHuman { get; set; } = false;

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; set; }

    public List<IncidentImage> Images { get; set; } = new();
    public List<IncidentStatusHistory> StatusHistories { get; set; } = new();
    public List<Assignment> Assignments { get; set; } = new();
}