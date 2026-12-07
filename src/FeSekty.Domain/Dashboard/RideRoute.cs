using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace FeSekty.Dashboard;

public class RideRoute : FullAuditedAggregateRoot<Guid>
{
    public string Name { get; private set; } = string.Empty;
    public double DistanceKm { get; set; }
    public RideRouteStatus Status { get; private set; }

    protected RideRoute()
    {
    }

    public RideRoute(Guid id, string name, double distanceKm) : base(id)
    {
        SetName(name);
        DistanceKm = distanceKm;
    }

    public void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), DashboardConsts.MaxNameLength);
    }

    public void Activate() => Status = RideRouteStatus.Active;

    public void Deactivate() => Status = RideRouteStatus.Inactive;
}
