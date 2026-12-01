using AI.MIS.Domain.Entities;

namespace AI.MIS.Application.Copilot.Interface;

public interface IShaktiSectorRepository
{
    Task<IList<ShaktiSector>> GetActiveLoanPurposeSectorsAsync();
}
