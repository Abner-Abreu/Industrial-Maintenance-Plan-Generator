using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Reports;
using IndustrialPlanGenerator.Domain.Persistence;

namespace IndustrialPlanGenerator.Services.Report;

/// <inheritdoc cref="IReportService"/>
public sealed class ReportService(
    IUnitOfWork uow) : IReportService
{
    public async Task<(List<ReportPlanParametersDto> report, bool techNoAuth)> GetGeneratedPlans(Guid lineId, ReportUserInfoDto user)
    {
        var report = new List<ReportPlanParametersDto>();

        if (user.isTech)
        {
            var technician = await uow.Technicians.GetWithLineAsync(user.userId);
            if (technician == null || !technician.Lines.Select(l => l.LineId).Contains(lineId))
            {
                return (report, true);
            }
        }

        var plans = (await uow.Plans.GetByLineAsync(lineId)).ToList();

        foreach (var plan in plans)
        {
            var reportPlan = new ReportPlanDto(plan.Id, plan.TechnicianCreatorId, plan.CreationDate);
            
            if (plan.PlanParameters != null)
            {
                var reportParameters = new ReportParametersDto(
                    plan.PlanParameters.PreventiveProportion,
                    plan.PlanParameters.CorrectiveProportion,
                    plan.PlanParameters.PredictiveProportion
                );
                report.Add(new ReportPlanParametersDto(reportPlan, reportParameters));
            }
        }
        return (report, false);
    }

    public async Task<(List<ReportTasksDto> report, bool techNoAuth)> GetMoreExecTasks(Guid lineId, int top, ReportUserInfoDto user)
    {
        var report = new List<ReportTasksDto>();

        if (user.isTech)
        {
            var technician = await uow.Technicians.GetWithLineAsync(user.userId);
            if (technician == null || !technician.Lines.Select(l => l.LineId).Contains(lineId))
            {
                return (report, true);
            }
        }

        var executions = (await uow.TaskExecutions.GetByLineAsync(lineId)).ToList();
        
        var moreExecTasks = executions
            .GroupBy(t => t.TaskId)
            .Select(t => new 
            { 
                TaskId = t.Key, 
                TotalExec = t.Count() 
            })
            .OrderByDescending(x => x.TotalExec)
            .Take(top)
            .ToList();

        var topTaskIds = moreExecTasks.Select(t => t.TaskId).ToHashSet();
        
        var reportItems = executions
            .Where(e => topTaskIds.Contains(e.TaskId))
            .OrderByDescending(e => moreExecTasks.First(t => t.TaskId == e.TaskId).TotalExec)
            .Select(e => new ReportTasksDto(e.MaintenanceTask.Id, e.MaintenanceTask.Description, e.MaintenanceTask.Criticality, e.MaintenanceTask.SystemId))
            .ToList();

        return (reportItems, false);
    }

    public async Task<List<ReportPlanValidationDto>> GetValidPlans(Guid reviewerId, ReportUserInfoDto user)
    {
        var report = new List<ReportPlanValidationDto>();
        var technician = await uow.Technicians.GetWithLineAsync(user.userId);

        var plans = (await uow.Plans.FindAsync(null, null, null, null)).ToList();
        
        if (user.isTech && technician != null)
        {
            var techLineIds = technician.Lines.Select(l => l.LineId).ToHashSet();
            var plansInLines = plans.Where(p => techLineIds.Contains(p.LineId)).ToList();
            
            foreach (var plan in plansInLines)
            {
                var validation = plan.PlanValidations.OrderByDescending(pv => pv.ValidationDate).FirstOrDefault();
                if (validation?.PlantManagerId == reviewerId)
                {
                    var planDto = new ReportPlanDto(plan.Id, plan.TechnicianCreatorId, plan.CreationDate);
                    var validationDto = new ReportValidationDto(validation.Id, validation.Result, validation.ValidationDate, validation.Observations);
                    report.Add(new ReportPlanValidationDto(planDto, validationDto));
                }
            }
        }
        else
        {
            foreach (var plan in plans)
            {
                var validation = plan.PlanValidations.OrderByDescending(pv => pv.ValidationDate).FirstOrDefault();
                if (validation?.PlantManagerId == reviewerId)
                {
                    var planDto = new ReportPlanDto(plan.Id, plan.TechnicianCreatorId, plan.CreationDate);
                    var validationDto = new ReportValidationDto(validation.Id, validation.Result, validation.ValidationDate, validation.Observations);
                    report.Add(new ReportPlanValidationDto(planDto, validationDto));
                }
            }
        }

        return report;
    }

    public async Task<(List<ReportOperatorPerformanceDto> report, bool techNoAuth)> GetPerformance(Guid planId, ReportUserInfoDto user)
    {
        var report = new List<ReportOperatorPerformanceDto>();
        var technician = await uow.Technicians.GetWithLineAsync(user.userId);
        var plan = await uow.Plans.GetByIdAsync(planId);

        if (plan == null)
        {
            return (report, true);
        }

        if (user.isTech && (technician == null || plan == null || !technician.Lines.Select(l => l.LineId).Contains(plan.LineId)))
        {
            return (report, true);
        }

        var planAssignments = (await uow.PlanAssignments.GetByPlanAsync(planId)).ToList();

        foreach (var assignment in planAssignments)
        {
            var performanceDto = new List<ReportPerformanceDto>();

            foreach (var execution in assignment.TaskExecutions)
            {
                performanceDto.Add(new ReportPerformanceDto(execution.TaskId, execution.MaintenanceTask.Criticality, execution.Completed));
            }

            report.Add(new ReportOperatorPerformanceDto(assignment.OperatorId, performanceDto));
        }

        return (report, false);
    }

    public async Task<(List<ReportComparativaPlanDto> report, bool techNoAuth)> GetPlansinLines(List<Guid> lineIds, ReportUserInfoDto user)
    {
        var report = new List<ReportComparativaPlanDto>();
        var technician = await uow.Technicians.GetWithLineAsync(user.userId);

        if (user.isTech && (technician == null || lineIds.Any(rl => !technician.Lines.Select(l => l.LineId).Contains(rl))))
        {
            return (report, true);
        }

        foreach (var lineId in lineIds)
        {
            var plans = (await uow.Plans.GetByLineAsync(lineId)).ToList();
            var comparative = new List<ReportPlanCompDto>();

            foreach (var plan in plans)
            {
                var distribution = new List<ReportDistribDto>();
                foreach (var task in plan.PlanTasks.Select(pt => pt.MaintenanceTask))
                {
                    distribution.Add(new ReportDistribDto(task.SystemId, task.EquipmentSystem.Name, task.Criticality));
                }
                comparative.Add(new ReportPlanCompDto(distribution, plan.AllCriteriaMet));
            }

            report.Add(new ReportComparativaPlanDto(lineId, comparative));
        }

        return (report, false);
    }

    public async Task<(List<ReportLineAvgPerfDto> report, bool techNoAuth)> GetCorrelation(Guid lineId, ReportUserInfoDto user)
    {
        var report = new List<ReportLineAvgPerfDto>();
        var technician = await uow.Technicians.GetWithLineAsync(user.userId);

        if (user.isTech && (technician == null || !technician.Lines.Select(l => l.LineId).Contains(lineId)))
        {
            return (report, true);
        }

        var executions = (await uow.TaskExecutions.GetByLineAsync(lineId)).ToList();

        var dictionary = new Dictionary<Criticality, List<ReportAveragePerformanceDto>>
        {
            [Criticality.Low] = new List<ReportAveragePerformanceDto>(),
            [Criticality.Medium] = new List<ReportAveragePerformanceDto>(),
            [Criticality.High] = new List<ReportAveragePerformanceDto>(),
        };

        foreach (var execution in executions)
        {
            var reportAverage = new ReportAveragePerformanceDto(
                new ReportTasksDto(execution.MaintenanceTask.Id, execution.MaintenanceTask.Description, execution.MaintenanceTask.Criticality, execution.MaintenanceTask.SystemId),
                execution.Completed,
                execution.Observations);
            dictionary[execution.MaintenanceTask.Criticality].Add(reportAverage);
        }

        report.Add(new ReportLineAvgPerfDto(Criticality.High, dictionary[Criticality.High]));
        report.Add(new ReportLineAvgPerfDto(Criticality.Medium, dictionary[Criticality.Medium]));
        report.Add(new ReportLineAvgPerfDto(Criticality.Low, dictionary[Criticality.Low]));

        return (report, false);
    }

    public async Task<(List<ReportNonComplianceTasksDto> report, bool techNoAuth)> GetNonComplianceTasks(Guid lineId, ReportUserInfoDto user)
    {
        var report = new List<ReportNonComplianceTasksDto>();
        var technician = await uow.Technicians.GetWithLineAsync(user.userId);

        if (user.isTech && (technician == null || !technician.Lines.Select(l => l.LineId).Contains(lineId)))
        {
            return (report, true);
        }

        var tasks = (await uow.Tasks.FindAsync(null, lineId, null, null)).ToList();

        var incompTasks = tasks
            .Select(t => new
            {
                TaskId = t.Id,
                Count = t.TaskExecutions.Count(e => !e.Completed)
            })
            .OrderByDescending(t => t.Count)
            .Take(10)
            .ToList();

        var result = tasks.Where(t => incompTasks.Any(it => it.TaskId == t.Id)).ToList();

        report = result
            .Select(t => new ReportNonComplianceTasksDto(
                t.EquipmentSystem.LineId,
                new ReportTasksDto(t.Id, t.Description, t.Criticality, t.SystemId),
                t.TechnicianCreatorId))
            .ToList();

        return (report, false);
    }

    public async Task<(List<ReportReinspection> report, bool techNoAuth)> GetReinspVsTurn(Guid lineId, ReportUserInfoDto user)
    {
        var report = new List<ReportReinspection>();
        var technician = await uow.Technicians.GetWithLineAsync(user.userId);

        if (user.isTech && (technician == null || !technician.Lines.Select(l => l.LineId).Contains(lineId)))
        {
            return (report, true);
        }

        var operators = (await uow.Operators.GetByLineAsync(lineId)).ToList();
        var diccionary = new Dictionary<Guid, (List<Operator>, List<Operator>)>();

        foreach (var op in operators)
        {
            if (!diccionary.ContainsKey(op.ShiftId))
            {
                diccionary[op.ShiftId] = (new List<Operator>(), new List<Operator>());
            }

            if (op.ReinspectionRequests.Count > 0)
            {
                diccionary[op.ShiftId].Item1.Add(op);
            }
            else
            {
                diccionary[op.ShiftId].Item2.Add(op);
            }
        }

        foreach (var shiftId in diccionary.Keys)
        {
            var op1 = diccionary[shiftId].Item1;
            var op2 = diccionary[shiftId].Item2;
            var total = op1.Count + op2.Count;
            var percentage = total > 0 ? (double)op1.Count / total * 100 : 0;

            report.Add(new ReportReinspection(
                shiftId,
                new ReinspectionVsTurnDto(op1.Select(op => op.Id).ToList(), op2.Select(op => op.Id).ToList(), percentage)
            ));
        }

        return (report, false);
    }
}