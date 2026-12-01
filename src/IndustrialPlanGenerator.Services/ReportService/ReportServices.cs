using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Services.Contracts.Reports;
using System.Security.Claims;

public class ReportServiceStub : IReportService
{
    IMaintenancePlanRepository planRepository;
    ITaskExecutionRepository executionRepository;
    IPlanAssignmentRepository assignmentRepository;
    IMaintenanceTaskRepository taskRepository;
    ITechnicianRepository technicianRepository;
    IOperatorRepository operatorRepository;
    public ReportServiceStub(IMaintenancePlanRepository planRepository, ITaskExecutionRepository executionRepository, IPlanAssignmentRepository assignmentRepository, IMaintenanceTaskRepository taskRepository, ITechnicianRepository technicianRepository, IOperatorRepository operatorRepository)
    {
        this.planRepository = planRepository;
        this.executionRepository = executionRepository;
        this.assignmentRepository = assignmentRepository;
        this.taskRepository = taskRepository;
        this.technicianRepository = technicianRepository;
        this.operatorRepository = operatorRepository;
    }

    public async Task<(List<ReportPlanParametersDto> report, bool techNoAuth)> GetGeneratedPlans(Guid lineId, ReportUserInfoDto user)
    {
        List<ReportPlanParametersDto> report = new List<ReportPlanParametersDto>();
        
        if (user.isTech)
        {
            Technician? technician = await technicianRepository.GetByIdAsync(user.userId);
            if(technician == null || !technician.Lines.Select(l => l.LineId).Contains(lineId))
            {
                return (report, true);
            }
        }
        
        List<MaintenancePlan> plans = (await planRepository.GetByLineAsync(lineId)).ToList();

        foreach (MaintenancePlan plan in plans)
        {
            ReportPlanDto reportPlan = new ReportPlanDto(plan.Id, plan.TechnicianCreatorId, plan.CreationDate);
            ReportParametersDto reportParameters = new ReportParametersDto(
                plan.PlanParameters!.PreventiveProportion,
                plan.PlanParameters!.CorrectiveProportion,
                plan.PlanParameters!.PredictiveProportion
                );
            report.Add(new ReportPlanParametersDto(reportPlan, reportParameters));
        }
        return (report, false);
    }

    public async Task<(List<ReportTasksDto> report, bool techNoAuth)> GetMoreExecTasks(Guid lineId, int top, ReportUserInfoDto user)
    {
        List<ReportTasksDto> report = new List<ReportTasksDto>();

        if (user.isTech)
        {
            Technician? technician = await technicianRepository.GetByIdAsync(user.userId);
            if(technician == null || !technician.Lines.Select(l => l.LineId).Contains(lineId))
            {
                return (report, true);
            }
        }

        List<TaskExecution> executions = (await executionRepository.GetbyLine(lineId)).ToList();
        var moreExecTasks = executions
        .GroupBy(t => t.TaskId)
        .Select(
            t => new {
                TaskId = t.Key,
                TotalExec = t.Count()
                })
        .OrderByDescending(x => x.TotalExec)
        .Take(top)
        .ToList();

        report = executions
        .Where(e => moreExecTasks.Any(task => task.TaskId == e.TaskId))
        .OrderByDescending(e => moreExecTasks.FirstOrDefault(t => t.TaskId == e.TaskId)!.TotalExec)
        .Select(e => new ReportTasksDto(e.MaintenanceTask.Id, e.MaintenanceTask.Description, e.MaintenanceTask.Criticality, e.MaintenanceTask.SystemId))
        .ToList();

        return (report, false);
    }

    public async Task<List<ReportPlanValidationDto>> GetValidPlans(Guid reviewerid, ReportUserInfoDto user)
    {
        List<ReportPlanValidationDto> report = new List<ReportPlanValidationDto>();
        Technician? technician = await technicianRepository.GetByIdAsync(user.userId);

        List<MaintenancePlan> plans = (await planRepository.FindAsync(null, null, null, null)).ToList();
        var validatesPlans = plans
        .Where(p => p.PlanValidations.OrderByDescending(pv => pv.ValidationDate).FirstOrDefault()!.PlantManagerId == reviewerid)
        .ToList();

        foreach (MaintenancePlan plan in plans)
        {
            if (user.isTech && (technician == null || !technician.Lines.Select(l => l.LineId).Contains(plan.LineId)))
            {
                continue;
            }

            ReportPlanDto planDto = new ReportPlanDto(plan.Id, plan.TechnicianCreatorId, plan.CreationDate);
            PlanValidation lastvalidation = plan.PlanValidations.OrderByDescending(pv => pv.ValidationDate).FirstOrDefault()!;
            ReportValidationDto validationDto = new ReportValidationDto(lastvalidation.Id, lastvalidation.Result, lastvalidation.ValidationDate, lastvalidation.Observations);
            report.Add(new ReportPlanValidationDto(planDto, validationDto));
        }

        return report;
    }

    public async Task<(List<ReportOperatorPerformanceDto> report, bool techNoAuth)> GetPerformance(Guid planId, ReportUserInfoDto user)
    {
        List<ReportOperatorPerformanceDto> report = new List<ReportOperatorPerformanceDto>();
        Technician? technician = await technicianRepository.GetByIdAsync(user.userId);
        MaintenancePlan? plan = await planRepository.GetByIdAsync(planId);

        if(user.isTech && (technician == null || plan == null || !technician.Lines.Select(l => l.LineId).Contains(plan.LineId)))
        {
            return (report, true);
        }

        List<PlanAssignment> planAssignment = (await assignmentRepository.GetByPlanAsync(planId)).ToList();


        foreach (PlanAssignment assignment in planAssignment)
        {
            List<ReportPerformanceDto> performanceDto = new List<ReportPerformanceDto>();

            foreach(TaskExecution execution in assignment.TaskExecutions)
            {
                performanceDto.Add(new ReportPerformanceDto(execution.TaskId, execution.MaintenanceTask.Criticality, execution.Completed));
            }

            report.Add(new ReportOperatorPerformanceDto(assignment.OperatorId,performanceDto));
        }

        return (report, false);
    }

    public async Task<(List<ReportComparativaPlanDto> report, bool techNoAuth)> GetPlansinLines(List<Guid> lineIds, ReportUserInfoDto user)
    {
        List<ReportComparativaPlanDto> report = new List<ReportComparativaPlanDto>();
        Technician? technician = await technicianRepository.GetByIdAsync(user.userId);

        if(user.isTech && (technician == null || lineIds.Any(rl => !technician.Lines.Select(l => l.LineId).Contains(rl))))
        {
            return (report, true);
        }

        foreach(Guid lineId in lineIds)
        {
            List<MaintenancePlan> plans = (await planRepository.GetByLineAsync(lineId)).ToList();
            List<ReportPlanCompDto> comparative = new List<ReportPlanCompDto>();

            foreach(MaintenancePlan plan in plans)
            {
                List<ReportDistribDto> distribution = new List<ReportDistribDto>();
                foreach(MaintenanceTask task in plan.PlanTasks.Select(pt => pt.MaintenanceTask))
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
        List<ReportLineAvgPerfDto> report = new List<ReportLineAvgPerfDto>();
        Technician? technician = await technicianRepository.GetByIdAsync(user.userId);
        if(user.isTech && (technician == null || !technician.Lines.Select(l => l.LineId).Contains(lineId)))
        {
            return (report, true);
        }
        
        List<TaskExecution> executions = (await executionRepository.GetbyLine(lineId)).ToList();

        Dictionary<Criticality, List<ReportAveragePerformanceDto>> dictionary = new Dictionary<Criticality, List<ReportAveragePerformanceDto>>{
            [Criticality.Low] = new List<ReportAveragePerformanceDto>(),
            [Criticality.Medium] = new List<ReportAveragePerformanceDto>(),
            [Criticality.High] = new List<ReportAveragePerformanceDto>(),
        };

        foreach(TaskExecution execution in executions)
        {
            ReportAveragePerformanceDto reportAverage = new ReportAveragePerformanceDto(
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
        List<ReportNonComplianceTasksDto> report = new List<ReportNonComplianceTasksDto>();
        Technician? technician = await technicianRepository.GetByIdAsync(user.userId);
        if(user.isTech && (technician == null || !technician.Lines.Select(l => l.LineId).Contains(lineId)))
        {
            return (report, true);
        }

        List<MaintenanceTask> tasks = (await taskRepository.FindAsync(null, null, null, null)).ToList();

        var IncompTasks = tasks
        .Select(t => new
        {
            TaskId = t.Id,
            Count = t.TaskExecutions.Select(e => e.Completed == false).ToList().Count
        })
        .OrderByDescending(t => t.Count)
        .Take(10)
        .ToList();

        List<MaintenanceTask> result = tasks.Where(t => IncompTasks.Any(it => it.TaskId == t.Id)).ToList();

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
        List<ReportReinspection> report = new List<ReportReinspection>();
        Technician? technician = await technicianRepository.GetByIdAsync(user.userId);
        if(user.isTech && (technician == null || !technician.Lines.Select(l => l.LineId).Contains(lineId)))
        {
            return (report, true);
        }
        
        Dictionary<Guid, (List<Operator>, List<Operator>) > diccionary = new Dictionary<Guid, (List<Operator>, List<Operator>)>();
        List<Operator> operators = (await operatorRepository.GetByLineAsync(lineId)).ToList();

        foreach (Operator op in operators)
        {
            if (!diccionary.ContainsKey(op.ShiftId))
            {
                List<Operator> reinspectOp = new List<Operator>();
                List<Operator> nonReinspectOp = new List<Operator>();
                if(op.ReinspectionRequests.Count > 0)
                {
                    reinspectOp.Add(op);
                }
                else
                {
                    nonReinspectOp.Add(op);
                }
                diccionary.Add(op.ShiftId, (reinspectOp, nonReinspectOp));
            }
            else
            {
                if(op.ReinspectionRequests.Count > 0)
                {
                    diccionary[op.ShiftId].Item1.Add(op);
                }
                else
                {
                    diccionary[op.ShiftId].Item2.Add(op);
                }
            }
        }

        foreach(Guid shiftId in diccionary.Keys)
        {
            var op1 = diccionary[shiftId].Item1;
            var op2 = diccionary[shiftId].Item2;
            report.Add(
                new ReportReinspection(
                    shiftId,
                    new ReinspectionVsTurnDto(op1.Select(op => op.Id).ToList(), op2.Select(op => op.Id).ToList(), op1.Count / (op1.Count + op2.Count) * 100)
                )
            );
        }

        return (report, false);
    }

}