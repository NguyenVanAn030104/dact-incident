namespace Dact.Domain.Entities;

public class IncidentImage
{
    public int Id { get; set; }
    public int IncidentId { get; set; }
    public Incident Incident { get; set; } = null!;
    public string FilePath { get; set; } = "";
    public bool IsAfterFix { get; set; } = false;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}