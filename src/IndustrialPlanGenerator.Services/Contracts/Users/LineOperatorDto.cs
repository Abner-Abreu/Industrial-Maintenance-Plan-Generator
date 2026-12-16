namespace IndustrialPlanGenerator.Services.Contracts.Users;

/// <summary>Operator assigned to a production line.</summary>
/// <param name="Id">Operator ID (the same as the user ID).</param>
/// <param name="Name">User name.</param>
/// <param name="Age">Operator age.</param>
public sealed record LineOperatorDto(Guid Id, string Name, int Age);