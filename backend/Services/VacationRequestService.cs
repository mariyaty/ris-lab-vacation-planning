using Microsoft.EntityFrameworkCore;
using RisVacationPlanning.Backend.Data;
using RisVacationPlanning.Backend.Data.Entities;
using RisVacationPlanning.Backend.Models;

namespace RisVacationPlanning.Backend.Services;

public sealed class VacationRequestService : IVacationRequestService
{
    private readonly ApplicationDataContext _db;

    public VacationRequestService(ApplicationDataContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<VacationRequest>> GetAllAsync()
    {
        var entities = await _db.VacationRequests
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .ToListAsync();

        return entities.Select(ToModel).ToList();
    }

    public async Task<VacationRequest?> GetByIdAsync(int id)
    {
        var entity = await _db.VacationRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        return entity is null ? null : ToModel(entity);
    }

    public async Task<VacationRequest> CreateAsync(
        string title, int siteId, string description)
    {
        // Получаем следующий ID непосредственно из последовательности PostgreSQL.
        var nextId = await _db.Database
            .SqlQueryRaw<long>(
                "SELECT nextval(pg_get_serial_sequence('vacation_requests', 'id')) AS \"Value\"")
            .SingleAsync();

        var id = checked((int)nextId);

        var entity = new VacationRequestEntity
        {
            Id = id,
            Number = $"VR-{id:00000}",
            Title = title.Trim(),
            SiteId = siteId,
            Description = description.Trim(),
            Status = "New",
            CreatedByUserId = 1,
            AssigneeUserId = null,
            CreatedAt = DateTime.UtcNow
        };

        _db.VacationRequests.Add(entity);
        await _db.SaveChangesAsync();

        return ToModel(entity);
    }

    public async Task<VacationRequest?> AssignAsync(int id, int assigneeUserId)
    {
        var entity = await _db.VacationRequests
            .FirstOrDefaultAsync(x => x.Id == id);

        if (entity is null)
            return null;

        var userExists = await _db.Users
            .AnyAsync(x => x.Id == assigneeUserId);

        if (!userExists)
            return null;

        entity.AssigneeUserId = assigneeUserId;

        await _db.SaveChangesAsync();

        return ToModel(entity);
    }

    public async Task<(VacationRequest? Item, string? Conflict)> ChangeStatusAsync(
        int id, string status)
    {
        var entity = await _db.VacationRequests
            .FirstOrDefaultAsync(x => x.Id == id);

        if (entity is null)
            return (null, null);

        if (status == "InProgress" && entity.AssigneeUserId is null)
        {
            return (
                ToModel(entity),
                "Нельзя перевести заявку в InProgress без назначенного исполнителя."
            );
        }

        entity.Status = status;

        await _db.SaveChangesAsync();

        return (ToModel(entity), null);
    }

    private static VacationRequest ToModel(VacationRequestEntity entity) =>
        new(
            entity.Id,
            entity.Number,
            entity.Title,
            entity.SiteId,
            entity.Description,
            entity.Status,
            entity.CreatedByUserId,
            entity.AssigneeUserId,
            entity.CreatedAt
        );
}
