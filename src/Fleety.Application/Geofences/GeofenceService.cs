using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Application.Fleet;
using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;

namespace Fleety.Application.Geofences;

public sealed class GeofenceService(
    ICurrentOrganizationContext currentOrganization,
    IGeofenceRepository geofences,
    IVehicleGroupRepository vehicleGroups)
{
    public async Task<IReadOnlyCollection<GeofenceDto>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        var results = await geofences.ListNonArchivedByOrganizationAsync(
            currentOrganization.OrganizationId,
            cancellationToken);

        return results
            .OrderBy(geofence => geofence.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ToDto)
            .ToArray();
    }

    public async Task<ApplicationResult<GeofenceDto>> GetAsync(
        Guid geofenceId,
        CancellationToken cancellationToken = default)
    {
        var geofence = await geofences.GetByIdAsync(
            currentOrganization.OrganizationId,
            new GeofenceId(geofenceId),
            cancellationToken);

        return geofence is null || geofence.IsArchived
            ? ApplicationResult<GeofenceDto>.Failure(ApplicationError.NotFound("Geofence was not found."))
            : ApplicationResult<GeofenceDto>.Success(ToDto(geofence));
    }

    public async Task<ApplicationResult<GeofenceDto>> CreateAsync(
        CreateGeofenceRequest request,
        CancellationToken cancellationToken = default)
    {
        var vehicleGroupIdsResult = await ValidateVehicleGroupIdsAsync(
            request.VehicleGroupIds,
            cancellationToken);
        if (!vehicleGroupIdsResult.IsSuccess)
        {
            return ApplicationResult<GeofenceDto>.Failure(vehicleGroupIdsResult.Error!);
        }

        Geofence geofence;
        try
        {
            geofence = new Geofence(
                GeofenceId.New(),
                currentOrganization.OrganizationId,
                request.Name,
                request.Category,
                request.CenterLatitude,
                request.CenterLongitude,
                request.RadiusMeters,
                vehicleGroupIdsResult.Value);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<GeofenceDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await geofences.AddAsync(geofence, cancellationToken);
        await geofences.SaveChangesAsync(cancellationToken);

        return ApplicationResult<GeofenceDto>.Success(ToDto(geofence));
    }

    public async Task<ApplicationResult<GeofenceDto>> CreatePolygonAsync(
        CreatePolygonGeofenceRequest request,
        CancellationToken cancellationToken = default)
    {
        var vehicleGroupIdsResult = await ValidateVehicleGroupIdsAsync(
            request.VehicleGroupIds,
            cancellationToken);
        if (!vehicleGroupIdsResult.IsSuccess)
        {
            return ApplicationResult<GeofenceDto>.Failure(vehicleGroupIdsResult.Error!);
        }

        Geofence geofence;
        try
        {
            geofence = Geofence.CreatePolygon(
                GeofenceId.New(),
                currentOrganization.OrganizationId,
                request.Name,
                request.Category,
                ToPolygonCoordinates(request.Vertices),
                vehicleGroupIdsResult.Value);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<GeofenceDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await geofences.AddAsync(geofence, cancellationToken);
        await geofences.SaveChangesAsync(cancellationToken);

        return ApplicationResult<GeofenceDto>.Success(ToDto(geofence));
    }

    public async Task<ApplicationResult<GeofenceDto>> UpdateAsync(
        UpdateGeofenceRequest request,
        CancellationToken cancellationToken = default)
    {
        var geofence = await geofences.GetByIdAsync(
            currentOrganization.OrganizationId,
            new GeofenceId(request.GeofenceId),
            cancellationToken);
        if (geofence is null || geofence.IsArchived)
        {
            return ApplicationResult<GeofenceDto>.Failure(ApplicationError.NotFound("Geofence was not found."));
        }

        var vehicleGroupIdsResult = await ValidateVehicleGroupIdsAsync(
            request.VehicleGroupIds,
            cancellationToken);
        if (!vehicleGroupIdsResult.IsSuccess)
        {
            return ApplicationResult<GeofenceDto>.Failure(vehicleGroupIdsResult.Error!);
        }

        try
        {
            geofence.UpdateDetails(
                request.Name,
                request.Category,
                request.CenterLatitude,
                request.CenterLongitude,
                request.RadiusMeters,
                vehicleGroupIdsResult.Value);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<GeofenceDto>.Failure(ApplicationError.Validation(exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return ApplicationResult<GeofenceDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await geofences.SaveChangesAsync(cancellationToken);

        return ApplicationResult<GeofenceDto>.Success(ToDto(geofence));
    }

    public async Task<ApplicationResult<GeofenceDto>> UpdatePolygonAsync(
        UpdatePolygonGeofenceRequest request,
        CancellationToken cancellationToken = default)
    {
        var geofence = await geofences.GetByIdAsync(
            currentOrganization.OrganizationId,
            new GeofenceId(request.GeofenceId),
            cancellationToken);
        if (geofence is null || geofence.IsArchived)
        {
            return ApplicationResult<GeofenceDto>.Failure(ApplicationError.NotFound("Geofence was not found."));
        }

        var vehicleGroupIdsResult = await ValidateVehicleGroupIdsAsync(
            request.VehicleGroupIds,
            cancellationToken);
        if (!vehicleGroupIdsResult.IsSuccess)
        {
            return ApplicationResult<GeofenceDto>.Failure(vehicleGroupIdsResult.Error!);
        }

        try
        {
            geofence.UpdatePolygonDetails(
                request.Name,
                request.Category,
                ToPolygonCoordinates(request.Vertices),
                vehicleGroupIdsResult.Value);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<GeofenceDto>.Failure(ApplicationError.Validation(exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return ApplicationResult<GeofenceDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await geofences.SaveChangesAsync(cancellationToken);

        return ApplicationResult<GeofenceDto>.Success(ToDto(geofence));
    }

    public async Task<ApplicationResult<GeofenceDto>> ChangeStatusAsync(
        ChangeGeofenceStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var geofence = await geofences.GetByIdAsync(
            currentOrganization.OrganizationId,
            new GeofenceId(request.GeofenceId),
            cancellationToken);
        if (geofence is null || geofence.IsArchived)
        {
            return ApplicationResult<GeofenceDto>.Failure(ApplicationError.NotFound("Geofence was not found."));
        }

        if (request.Status is not (GeofenceStatuses.Active or GeofenceStatuses.Inactive))
        {
            return ApplicationResult<GeofenceDto>.Failure(
                ApplicationError.Validation("Geofence status must be Active or Inactive."));
        }

        try
        {
            geofence.ChangeStatus(request.Status);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<GeofenceDto>.Failure(ApplicationError.Validation(exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return ApplicationResult<GeofenceDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await geofences.SaveChangesAsync(cancellationToken);

        return ApplicationResult<GeofenceDto>.Success(ToDto(geofence));
    }

    private async Task<ApplicationResult<IReadOnlyCollection<VehicleGroupId>>> ValidateVehicleGroupIdsAsync(
        IReadOnlyCollection<Guid> requestedVehicleGroupIds,
        CancellationToken cancellationToken)
    {
        if (requestedVehicleGroupIds.Count == 0)
        {
            return ApplicationResult<IReadOnlyCollection<VehicleGroupId>>.Failure(
                ApplicationError.Validation("At least one vehicle group is required."));
        }

        var vehicleGroupIds = requestedVehicleGroupIds
            .Distinct()
            .Select(vehicleGroupId => new VehicleGroupId(vehicleGroupId))
            .ToArray();
        foreach (var vehicleGroupId in vehicleGroupIds)
        {
            var vehicleGroup = await vehicleGroups.GetByIdAsync(
                currentOrganization.OrganizationId,
                vehicleGroupId,
                cancellationToken);
            if (vehicleGroup is null)
            {
                return ApplicationResult<IReadOnlyCollection<VehicleGroupId>>.Failure(
                    ApplicationError.Validation("Vehicle group was not found."));
            }
        }

        return ApplicationResult<IReadOnlyCollection<VehicleGroupId>>.Success(vehicleGroupIds);
    }

    private static GeofenceDto ToDto(Geofence geofence) =>
        new(
            geofence.Id.Value,
            geofence.OrganizationId.Value,
            geofence.Name,
            geofence.Category,
            geofence.ShapeType,
            geofence.CenterLatitude,
            geofence.CenterLongitude,
            geofence.RadiusMeters,
            geofence.PolygonVertices
                .OrderBy(vertex => vertex.Sequence)
                .Select(vertex => new GeofencePolygonVertexDto(
                    vertex.Sequence,
                    vertex.Latitude,
                    vertex.Longitude))
                .ToArray(),
            geofence.Status,
            geofence.VehicleGroupAssignments
                .Select(assignment => assignment.VehicleGroupId.Value)
                .ToArray(),
            geofence.CreatedAt,
            geofence.UpdatedAt,
            geofence.ArchivedAt);

    private static IReadOnlyCollection<GeofencePolygonCoordinate> ToPolygonCoordinates(
        IReadOnlyCollection<GeofencePolygonVertexDto> vertices) =>
        vertices
            .OrderBy(vertex => vertex.Sequence)
            .Select(vertex => new GeofencePolygonCoordinate(vertex.Latitude, vertex.Longitude))
            .ToArray();
}
