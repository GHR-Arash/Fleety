namespace Fleety.Application.Alerts;

public sealed record AlertAssigneeDto(
    Guid UserId,
    string DisplayName,
    string Email);
