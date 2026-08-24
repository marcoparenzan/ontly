using Ontly.Mes.Contracts;

namespace Ontly.Mes.Domain;

public sealed record MesDashboard(
    IReadOnlyList<WorkOrder> WorkOrders,
    IReadOnlyList<DowntimeReport> DowntimeEvents,
    IReadOnlyList<QualityInspection> Inspections)
{
    public ProductionQuantity Planned => new(WorkOrders.Sum(order => order.PlannedQuantity.Value));
    public ProductionQuantity Completed => new(WorkOrders.Sum(order => order.CompletedQuantity.Value));
    public ScrapQuantity Scrap => new(WorkOrders.Sum(order => order.ScrapQuantity.Value));
    public DowntimeMinutes? Downtime => DowntimeEvents.Count == 0 ? null : new(DowntimeEvents.Sum(item => item.Duration.Value));
}
