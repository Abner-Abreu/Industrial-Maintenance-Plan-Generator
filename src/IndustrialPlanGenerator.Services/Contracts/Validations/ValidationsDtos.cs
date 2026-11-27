using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
namespace IndustrialPlanGenerator.Services.Contracts.Validations;

//

/// <summary>
/// Saves the informations that says if user is a tech
/// </summary>
/// <param name="isTech"> Boolean that says if user is a tech</param>
/// <param name="techId"> User tech Id</param>
public sealed record ValidUserTechinfo(bool isTech, Guid techId);

// Validation-1

/// <summary>
/// Information to create a validation
/// </summary>
/// <param name="Result"> Result of the validation (Approved, Rejected)</param>
/// <param name="Comments"> Observations of the plan</param>
/// <param name="NewPlanRequest"> Request of a new plan</param>
public sealed record ValidCreateDto(ValidationResult Result, string? Comments, bool NewPlanRequest);

/// <summary>
/// Datos de una validacion
/// </summary>
/// <param name="id"> validation's id</param>
/// <param name="planId"> plan's id</param>
/// <param name="planManagerId"> plan manager's Id</param>
/// <param name="validationDate"> date of the validation</param>
/// <param name="comments"> Observations</param>
/// <param name="result"> Result of the validation</param>
public sealed record ValidationDto(Guid id, Guid planId, Guid planManagerId, DateOnly validationDate, string comments, ValidationResult result);




// Validation-2

/// <summary>
/// Filter to get a Validation
/// </summary>
/// <param name="ReviewerId"> Tech reviewer's Id</param>
/// <param name="Result"> Validation result (Approved, Rejected)</param>
/// <param name="Date"> Date of the validation</param>
public sealed record ValidFilterDto(Guid? ReviewerId, ValidationResult? Result, DateOnly? Date);