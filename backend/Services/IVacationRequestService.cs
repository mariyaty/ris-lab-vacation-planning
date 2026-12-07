using RisVacationPlanning.Backend.Models;

namespace RisVacationPlanning.Backend.Services;

public interface IVacationRequestService
{
    Task<IReadOnlyList<VacationRequest>> GetAllAsync();

    Task<VacationRequest?> GetByIdAsync(int id);

    Task<VacationRequest> CreateAsync(string title, int siteId, string description);

    Task<VacationRequest?> AssignAsync(int id, int assigneeUserId);

    Task<(VacationRequest? Item, string? Conflict)> ChangeStatusAsync(int id, string status);
}
