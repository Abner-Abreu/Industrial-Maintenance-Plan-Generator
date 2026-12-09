using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;
using IndustrialPlanGenerator.Web.Client.Services.TaskBankService;

namespace IndustrialPlanGenerator.Tests.Web.Client.Services.TaskBank;

public sealed class TaskDuplicatesTests
{
    private static readonly Guid SystemA = new("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid SystemB = new("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private static TaskDto Task(
        int n,
        string description = "Check oil",
        Guid? systemId = null,
        MaintenanceType type = MaintenanceType.Preventive,
        Criticality criticality = Criticality.High) =>
        new(new Guid(n, 0, 0, new byte[8]), description, type, criticality, systemId ?? SystemA);

    // ---------- Normalize ----------

    [Theory]
    [InlineData("check oil", "CHECK OIL")]
    [InlineData("  Check Oil  ", "CHECK OIL")]
    [InlineData("CHECK OIL", "CHECK OIL")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void Normalize_TrimsAndUppercases(string input, string expected) =>
        Assert.Equal(expected, TaskDuplicates.Normalize(input));

    [Fact]
    public void Normalize_KeepsInnerSpaces() =>
        Assert.Equal("CHECK  OIL", TaskDuplicates.Normalize("check  oil"));

    // ---------- Group ----------

    [Fact]
    public void Group_EmptyInput_ReturnsEmptyList() =>
        Assert.Empty(TaskDuplicates.Group([]));

    [Fact]
    public void Group_SingleTask_ReturnsOneGroupWithIt()
    {
        var groups = TaskDuplicates.Group([Task(1)]);

        var group = Assert.Single(groups);
        Assert.Single(group);
    }

    [Fact]
    public void Group_IgnoresCaseAndOuterSpacesInDescription()
    {
        var groups = TaskDuplicates.Group([Task(1, "Check oil"), Task(2, "  CHECK OIL "), Task(3, "check oil")]);

        var group = Assert.Single(groups);
        Assert.Equal(3, group.Count);
    }

    [Fact]
    public void Group_DifferentDescription_SplitsGroups()
    {
        var groups = TaskDuplicates.Group([Task(1, "Check oil"), Task(2, "Check belt")]);

        Assert.Equal(2, groups.Count);
    }

    [Fact]
    public void Group_DifferentSystem_SplitsGroups()
    {
        var groups = TaskDuplicates.Group([Task(1, systemId: SystemA), Task(2, systemId: SystemB)]);

        Assert.Equal(2, groups.Count);
    }

    [Fact]
    public void Group_DifferentType_SplitsGroups()
    {
        var groups = TaskDuplicates.Group(
            [Task(1, type: MaintenanceType.Preventive), Task(2, type: MaintenanceType.Corrective)]);

        Assert.Equal(2, groups.Count);
    }

    [Fact]
    public void Group_DifferentCriticality_SplitsGroups()
    {
        var groups = TaskDuplicates.Group(
            [Task(1, criticality: Criticality.High), Task(2, criticality: Criticality.Low)]);

        Assert.Equal(2, groups.Count);
    }

    [Fact]
    public void Group_KeepsOrderOfFirstAppearance()
    {
        var first = Task(1, "Check oil");
        var second = Task(2, "Check belt");
        var third = Task(3, "check OIL");

        var groups = TaskDuplicates.Group([first, second, third]);

        Assert.Equal(2, groups.Count);
        Assert.Equal([first, third], groups[0]);
        Assert.Equal([second], groups[1]);
    }
}