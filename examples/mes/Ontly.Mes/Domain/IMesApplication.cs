using Ontly.Mes.Contracts;

namespace Ontly.Mes.Domain;

public interface IMesApplication : ManufacturingExecutionService
{
    MesDashboard GetDashboard();
}

