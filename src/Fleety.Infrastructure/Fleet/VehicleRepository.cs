using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;
using Fleety.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fleety.Infrastructure.Fleet;

public sealed class VehicleRepository(FleetyDbContext dbContext) : IVehicleRepository
{
    public async Task AddAsync(Vehicle vehicle, CancellationToken cancellationToken)
    {
        await dbContext.Vehicles.AddAsync(vehicle, cancellationToken);
    }

    public Task<bool> ExistsActivePlateAsync(
        OrganizationId organizationId,
        string plateNumber,
        VehicleId? excludedVehicleId,
        CancellationToken cancellationToken)
    {
        var normalizedPlateNumber = plateNumber.Trim().ToLower();

        return dbContext.Vehicles.AnyAsync(
            vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.Status == VehicleStatuses.Active
                && vehicle.PlateNumber.ToLower() == normalizedPlateNumber
                && (excludedVehicleId == null || vehicle.Id != excludedVehicleId),
            cancellationToken);
    }

    public Task<Vehicle?> GetByIdAsync(
        OrganizationId organizationId,
        VehicleId vehicleId,
        CancellationToken cancellationToken)
    {
        return dbContext.Vehicles.SingleOrDefaultAsync(
            vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.Id == vehicleId,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<Vehicle>> ListActiveByOrganizationAsync(
        OrganizationId organizationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Vehicles
            .Where(vehicle =>
                vehicle.OrganizationId == organizationId
                && vehicle.Status == VehicleStatuses.Active)
            .OrderBy(vehicle => vehicle.PlateNumber)
            .ToArrayAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
