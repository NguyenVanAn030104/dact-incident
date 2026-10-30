using Dact.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dact.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Floor> Floors => Set<Floor>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentImage> IncidentImages => Set<IncidentImage>();
    public DbSet<IncidentStatusHistory> IncidentStatusHistories => Set<IncidentStatusHistory>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<SLAPolicy> SLAPolicies => Set<SLAPolicy>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<User>().Property(u => u.Role).HasConversion<string>();
        b.Entity<Department>().Property(d => d.Type).HasConversion<string>();
        b.Entity<Building>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Room>().HasIndex(r => r.QrCode).IsUnique();
        b.Entity<Incident>().Property(i => i.Category).HasConversion<string>();
        b.Entity<Incident>().Property(i => i.AiCategory).HasConversion<string>();
    b.Entity<Incident>().Property(i => i.Severity).HasConversion<string>();
    b.Entity<Incident>().Property(i => i.Status).HasConversion<string>();
    b.Entity<IncidentStatusHistory>().Property(h => h.FromStatus).HasConversion<string>();
    b.Entity<IncidentStatusHistory>().Property(h => h.ToStatus).HasConversion<string>();
    b.Entity<SLAPolicy>().Property(s => s.Severity).HasConversion<string>();
    }
}