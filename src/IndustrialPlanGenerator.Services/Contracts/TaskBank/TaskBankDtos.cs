using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using TaskStatus = IndustrialPlanGenerator.Domain.Entities.TaskStatus;
namespace IndustrialPlanGenerator.Services.Contracts.TaskBank;


// Created to operate by rols

/// <summary>
/// Send the information necessary to resolve is user is a Tech
/// </summary>
/// <param name="isTech"> Boolean that say if user is a tech</param>
/// <param name="techId"> Tech's id</param>
public sealed record TaskUserTechInfo(bool isTech, Guid techId);





// Tasks Bank-1

/// <summary>
/// Dto to save filter parameters
/// </summary>
/// <param name="LineId"> Line's Identifier (optional)</param>
/// <param name="SystemId"> System-Equipment's Identifier(optional)</param>
/// <param name="Type"> Task's Type (Preventive, Corrective, Predictive) (optional)</param>
/// <param name="Criticality"> Task's Criticality (Low, Medium, High) (optional)</param>
public sealed record TaskFilterDto(Guid? LineId, Guid? SystemId, MaintenanceType? Type, Criticality? Criticality);

/// <summary>
/// Dto to show information about a task
/// </summary>
/// <param name="id"> Task's Id</param>
/// <param name="description"> Task's Description</param>
/// <param name="type"> Task's Type</param>
/// <param name="criticality"> Task's Criticality</param>
/// <param name="systemId"> Task System's Id</param>
public sealed record TaskDto(Guid id, string description, MaintenanceType type, Criticality criticality, Guid systemId);





// Tasks Bank-3

/// <summary>
/// Dto with the information to create tasks
/// </summary>
/// <param name="Description"> Description of the tasks</param>
/// <param name="SystemId"> Identifier of the Equipment System</param>
/// <param name="Type"> Type (Preventive, Corrective, Predictive)</param>
/// <param name="Criticality"> Criticality (Low, Medium, High)</param>
public sealed record TaskCreateDto(string Description, Guid SystemId, MaintenanceType Type, Criticality Criticality);





// Tasks Bank-4

/// <summary>
/// Reclassify task changing the parameters
/// </summary>
/// <param name="SystemId"> Id of the EquipmentSystem</param>
/// <param name="Type"> Type (Preventive, Corrective, Predictive)</param>
/// <param name="Criticality"> Criticality (Low, Medium, High)</param>
public sealed record TaskUpdateDto(Guid SystemId, MaintenanceType Type, Criticality Criticality);