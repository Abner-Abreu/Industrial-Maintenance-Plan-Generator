using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Persistence;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Services.Auth;
using IndustrialPlanGenerator.Services.Reinspection;
using Moq;

namespace IndustrialPlanGenerator.Tests.Reinspections;

public class ReinspectionServiceTests
{
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IReinspectionRequestRepository> _reinspections = new();
    private readonly Mock<ITechnicianRepository> _technicians = new();
    private readonly Mock<ICurrentUser> _current = new();
    private readonly ReinspectionService _service;

    private readonly Guid _userId = Guid.CreateVersion7();
    private readonly Guid _lineId = Guid.CreateVersion7();
    private readonly Guid _reinspectionId = Guid.CreateVersion7();
    private readonly Guid _supportTechId = Guid.CreateVersion7();

    public ReinspectionServiceTests()
    {
        _uow.Setup(u => u.ReinspectionRequests).Returns(_reinspections.Object);
        _uow.Setup(u => u.Technicians).Returns(_technicians.Object);
        _current.SetupGet(c => c.Id).Returns(_userId);
        _service = new ReinspectionService(_uow.Object, _current.Object);
    }

    // ------------------------------ Helpers ------------------------------

    private ReinspectionRequest Reinspection(ReinspectionStatus status, Guid? supportTechId = null) =>
        new()
        {
            Id = _reinspectionId,
            ExecutionId = Guid.CreateVersion7(),
            OperatorId = Guid.CreateVersion7(),
            SupportTechnicianId = supportTechId,
            RequestDate = new DateOnly(2026, 12, 1),
            Status = status,
            ManualResult = null,
            ResultDate = null,
            TaskExecution = new TaskExecution
            {
                Id = Guid.CreateVersion7(),
                TaskId = Guid.CreateVersion7(),
                AssignmentId = Guid.CreateVersion7(),
                Date = new DateOnly(2026, 12, 1),
                Observations = "Non-compliant execution",
                Completed = false,
                PlanAssignment = new PlanAssignment
                {
                    Id = Guid.CreateVersion7(),
                    PlanId = Guid.CreateVersion7(),
                    OperatorId = Guid.CreateVersion7(),
                    AssignmentDate = new DateOnly(2026, 12, 1),
                    IsDeleted = false,
                    MaintenancePlan = new MaintenancePlan
                    {
                        Id = Guid.CreateVersion7(),
                        LineId = _lineId,
                        TechnicianCreatorId = Guid.CreateVersion7(),
                        CreationDate = new DateOnly(2026, 12, 1),
                        Status = PlanStatus.Validated,
                        AllCriteriaMet = true
                    }
                }
            }
        };

    private void HayReinspeccion(params ReinspectionRequest[] reinspecciones) =>
        _reinspections.Setup(r => r.GetByIdAsync(_reinspectionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reinspecciones.Length == 1 ? reinspecciones[0] : null);

    private void TecnicoAutorizado(bool autorizado = true) =>
        _technicians.Setup(t => t.IsAuthorizedInLineAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), TechnicianPermission.Validate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(autorizado);

    private void VerifySaved(ReinspectionStatus expectedStatus, Guid expectedSupportTechId)
    {
        _reinspections.Verify(r => r.Update(It.Is<ReinspectionRequest>(x =>
            x.Id == _reinspectionId
            && x.Status == expectedStatus
            && x.SupportTechnicianId == expectedSupportTechId)), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ------------------------------ PutReinspectionStatus (REI-5) ------------------------------

    [Fact]
    public async Task NotFound_WhenTheReinspectionDoesNotExist()
    {
        HayReinspeccion();

        var (notFound, unauthorized, unprocessable) =
            await _service.PutReinspectionStatus(_reinspectionId, ReinspectionStatus.InProgress);

        Assert.True(notFound);
        Assert.False(unauthorized);
        Assert.False(unprocessable);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Start_ClaimsTheReinspectionAndMovesToInProgress()
    {
        HayReinspeccion(Reinspection(ReinspectionStatus.Pending));
        TecnicoAutorizado();
        var technician = new Technician { Id = _userId, Specialty = "Mechanical" };
        _technicians.Setup(t => t.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(technician);

        var (notFound, unauthorized, unprocessable) =
            await _service.PutReinspectionStatus(_reinspectionId, ReinspectionStatus.InProgress);

        Assert.False(notFound);
        Assert.False(unauthorized);
        Assert.False(unprocessable);
        VerifySaved(ReinspectionStatus.InProgress, _userId);
    }

    [Fact]
    public async Task Start_Unauthorized_WhenTheTechnicianHasNoValidatePermissionOnTheLine()
    {
        HayReinspeccion(Reinspection(ReinspectionStatus.Pending));
        TecnicoAutorizado(autorizado: false);

        var (notFound, unauthorized, unprocessable) =
            await _service.PutReinspectionStatus(_reinspectionId, ReinspectionStatus.InProgress);

        Assert.False(notFound);
        Assert.True(unauthorized);
        Assert.False(unprocessable);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Complete_MovesToCompletedWithoutChangingTheSupportTechnician()
    {
        HayReinspeccion(Reinspection(ReinspectionStatus.InProgress, supportTechId: _supportTechId));
        _current.SetupGet(c => c.Id).Returns(_supportTechId);

        var (notFound, unauthorized, unprocessable) =
            await _service.PutReinspectionStatus(_reinspectionId, ReinspectionStatus.Completed);

        Assert.False(notFound);
        Assert.False(unauthorized);
        Assert.False(unprocessable);
        VerifySaved(ReinspectionStatus.Completed, _supportTechId);
    }

    [Fact]
    public async Task Complete_Unauthorized_WhenAnotherTechnicianIsTheSupportTechnician()
    {
        HayReinspeccion(Reinspection(ReinspectionStatus.InProgress, supportTechId: _supportTechId));

        var (notFound, unauthorized, unprocessable) =
            await _service.PutReinspectionStatus(_reinspectionId, ReinspectionStatus.Completed);

        Assert.False(notFound);
        Assert.True(unauthorized);
        Assert.False(unprocessable);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(ReinspectionStatus.Pending, ReinspectionStatus.Completed)] // Skips a step.
    [InlineData(ReinspectionStatus.Pending, ReinspectionStatus.Pending)] // No change.
    [InlineData(ReinspectionStatus.InProgress, ReinspectionStatus.Pending)] // Backwards.
    [InlineData(ReinspectionStatus.InProgress, ReinspectionStatus.InProgress)] // No change.
    [InlineData(ReinspectionStatus.Completed, ReinspectionStatus.InProgress)] // Backwards.
    [InlineData(ReinspectionStatus.Completed, ReinspectionStatus.Completed)] // Terminal.
    public async Task UnprocessableEntity_ForEveryTransitionThatIsNotOneStepForward(
        ReinspectionStatus current, ReinspectionStatus target)
    {
        HayReinspeccion(Reinspection(current));

        var (notFound, unauthorized, unprocessable) =
            await _service.PutReinspectionStatus(_reinspectionId, target);

        Assert.False(notFound);
        Assert.False(unauthorized);
        Assert.True(unprocessable);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
