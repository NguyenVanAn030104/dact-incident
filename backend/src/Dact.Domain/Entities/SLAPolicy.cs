using Dact.Domain;

namespace Dact.Domain.Entities;

public class SLAPolicy
{
    public int Id { get; set; }
    public IncidentSeverity Severity { get; set; }
    public int ResponseMinutes { get; set; }
    public int ResolveMinutes { get; set; }
}