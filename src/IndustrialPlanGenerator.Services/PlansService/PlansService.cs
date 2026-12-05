using IndustrialPlanGenerator.Services.Contracts.Plans;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Repositories;

public class PlansServiceStub : IPlansService
{
    IMaintenancePlanRepository planRepository;
    IProductionLineRepository lineRepository;
    IMaintenanceTaskRepository taskRepository;
    ITechnicianRepository technicianRepository;
    IOperatorRepository operatorRepository;
    SelectFactory factory;
    double epsilon;

    public PlansServiceStub(IMaintenancePlanRepository planRepository, IProductionLineRepository lineRepository, IMaintenanceTaskRepository taskRepository, ITechnicianRepository technicianRepository, IOperatorRepository operatorRepository, IEnumerable<ISelectionTask> selectionTasks)
    {
        this.planRepository = planRepository;
        this.lineRepository = lineRepository;
        this.taskRepository = taskRepository;
        this.technicianRepository = technicianRepository;
        this.operatorRepository = operatorRepository;
        factory = new SelectFactory(selectionTasks);
        epsilon = Math.Pow(10, -3);
    }


    public async Task<(GetPreviewInfo? info, bool notAuth, bool noTasks, bool badrequest)> PreviewPlan(PlanUserTechInfo techInfo, PlanPrevDto planPrev)
    {

        if (techInfo.isTech && ! await technicianRepository.IsAuthorizedInLineAsync(techInfo.techId, planPrev.lineId, TechnicianPermission.Generate))
        {
            return (null, true, false, false);
        }

        // Parameters are not corrects
        if(planPrev.parameters.TotalTasks <= 0 || Math.Abs(planPrev.parameters.CorrectiveProportion +
        planPrev.parameters.PredictiveProportion + planPrev.parameters.PreventiveProportion - 100) < epsilon )
        {
            return (null, false, false, true);
        }

        // All Tasks in a line (candidates)
        List<MaintenanceTask> candidates = (await taskRepository.FindAsync(null, planPrev.lineId, null, null)).ToList();

        if(candidates.Count == 0)
        {
            return (null, false, true, false);
        }

        List<MaintenanceTask> selectedTasks = new List<MaintenanceTask>();
        if (planPrev.tasks != null && planPrev.tasks.Count > 0)         // Transform Dto -> Maintenance Tasks
        {
            var allTasks = (await taskRepository.FindAsync(null, null, null, null)).ToList();
            selectedTasks = allTasks.Where(t => planPrev.tasks.Any(pt => pt.id == t.Id)).ToList();
        }

        ISelectionTask selectionMethod = factory.MakeFactory(planPrev.strategy);
        List<MaintenanceTask> sortedTasks = selectionMethod.SelectTasks(candidates, selectedTasks, planPrev.parameters);

        CriteriaCheck criterias = new CriteriaCheck();
        criterias.Analize(sortedTasks, planPrev.parameters);

        List<PlanTasksinOrderDto> results = new List<PlanTasksinOrderDto>();
        int order = 1;
        
        foreach (MaintenanceTask task in sortedTasks)
        {
            PlanTasksinOrderDto taskinOrder = new PlanTasksinOrderDto(
                order,
                new PlanTaskDto(task.Id, task.Description, task.Type, task.Criticality, task.SystemId));
        }

        return (new GetPreviewInfo(results, criterias), false, false, false);
    }

    public async Task<(PlanDto? plan, bool notAuth, bool noTasks, bool badrequest)> CreatePlan(PlanUserTechInfo techInfo, PlanPrevDto planPrev)
    {
        Technician userTech = (await technicianRepository.GetByIdAsync(techInfo.techId))!;

        if (techInfo.isTech && ! await technicianRepository.IsAuthorizedInLineAsync(techInfo.techId, planPrev.lineId, TechnicianPermission.Generate))
        {
            return (null, true, false, false);
        }

        // Parameters are not corrects
        if(planPrev.parameters.TotalTasks <= 0 || Math.Abs(planPrev.parameters.CorrectiveProportion +
        planPrev.parameters.PredictiveProportion + planPrev.parameters.PreventiveProportion - 100) < epsilon )
        {
            return (null, false, false, true);
        }

        // All Tasks in a line (candidates)
        List<MaintenanceTask> candidates = (await taskRepository.FindAsync(null, planPrev.lineId, null, null)).ToList();

        if(candidates.Count == 0)
        {
            return (null, false, true, false);
        }

        List<MaintenanceTask> selectedTasks = new List<MaintenanceTask>();
        if (planPrev.tasks != null && planPrev.tasks.Count > 0)         // Transform Dto -> Maintenance Tasks
        {
            var allTasks = (await taskRepository.FindAsync(null, null, null, null)).ToList();
            selectedTasks = allTasks.Where(t => planPrev.tasks.Any(pt => pt.id == t.Id)).ToList();
        }

        ISelectionTask selectionMethod = factory.MakeFactory(planPrev.strategy);
        List<MaintenanceTask> sortedTasks = selectionMethod.SelectTasks(candidates, selectedTasks, planPrev.parameters);

        CriteriaCheck criterias = new CriteriaCheck();
        criterias.Analize(sortedTasks, planPrev.parameters);

        // Create a new Plan
        Guid newPlanId = Guid.CreateVersion7();     // Plan Id

        MaintenancePlan newPlan = new MaintenancePlan
        {
            Id = newPlanId,
            LineId = planPrev.lineId,
            TechnicianCreatorId = techInfo.techId,
            CreationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = PlanStatus.Generated,
            AllCriteriaMet = criterias.insuficientTasks && criterias.minCriticality && criterias.minSysCoverage,
            Line = (await lineRepository.GetByIdAsync(planPrev.lineId))!,
            Technician = userTech,
            PlanParameters = new PlanParameters
            {
                Id = Guid.CreateVersion7(),
                PlanId = newPlanId,
                PreventiveProportion = criterias.typeCounter[MaintenanceType.Preventive] / criterias.totalTasks * 100,
                CorrectiveProportion = criterias.typeCounter[MaintenanceType.Corrective] / criterias.totalTasks * 100,
                PredictiveProportion = criterias.typeCounter[MaintenanceType.Predictive] / criterias.totalTasks * 100,
                TotalTasks = criterias.totalTasks,
                SystemCoverage = criterias.systemCoverage,
                MaintenancePlan = null!      // Temporaly null (need the plan to create the instance)
            },
            PlanTasks = null!,               // Temporaly null (need the plan to create the instance)
            PlanValidations = new List<PlanValidation>(),
            PlanAssignments = new List<PlanAssignment>()
        };

        List<PlanTask> planTasks = new List<PlanTask>();
        int counter = 1;

        foreach (MaintenanceTask task in sortedTasks)
        {
            PlanTask planTask = new PlanTask
            {
                PlanId = newPlanId,
                TaskId = task.Id,
                Order = counter,
                MaintenancePlan = newPlan,
                MaintenanceTask = task
            };
            planTasks.Add(planTask);
            counter++;
        }

        newPlan.PlanParameters.MaintenancePlan = newPlan;
        newPlan.PlanTasks = planTasks;

        await planRepository.AddAsync(newPlan);

        // Return info of the plan
        PlanDto result = new PlanDto(newPlan.Id, newPlan.LineId, userTech.Id, newPlan.CreationDate, newPlan.Status, newPlan.AllCriteriaMet);

        return (result, false, false, false);
    }

    public async Task<(List<PlanDto>? Plans, bool Unauthorized)> FilterPlans(PlanUserTechInfo techInfo, PlanFilterDto filter)
    {
        Technician userTech;
        List<Guid> techLineIds = new List<Guid>();
        if (techInfo.isTech)
        {
            userTech = (await technicianRepository.GetByIdAsync(techInfo.techId))!;
            techLineIds = userTech.Lines.Select(line => line.LineId).ToList();
        }

        if(filter.LineId == null && techInfo.isTech)
        {
            List<MaintenancePlan> filteredPlans = new List<MaintenancePlan>();
            foreach (Guid lineId in techLineIds)
            {
                var PlansbyLine = await planRepository.GetByLineAsync(lineId);
                var filtered = PlansbyLine.Where(p => p.Status == filter.Status && p.TechnicianCreatorId == filter.CreatorId && p.CreationDate == filter.CreationDate).ToList();

                filteredPlans.Concat(filtered);
            }

            return (filteredPlans.Select(p => new PlanDto(p.Id, p.LineId, p.TechnicianCreatorId, p.CreationDate, p.Status, p.AllCriteriaMet)).ToList(), false);
        }
        else if(filter.LineId == null && !techInfo.isTech)
        {
            var filteredPlans = await planRepository.FindAsync(null, filter.Status, filter.CreatorId, filter.CreationDate);
            return (filteredPlans.Select(p => new PlanDto(p.Id, p.LineId, p.TechnicianCreatorId, p.CreationDate, p.Status, p.AllCriteriaMet)).ToList(), false);
        }
        else if(techInfo.isTech && filter.LineId != null && !techLineIds.Any(l => l == filter.LineId))
        {
            return (new List<PlanDto>(), true);
        }
        else
        {
            var filteredPlans = await planRepository.FindAsync(filter.LineId, filter.Status, filter.CreatorId, filter.CreationDate);
            return (filteredPlans.Select(p => new PlanDto(p.Id, p.LineId, p.TechnicianCreatorId, p.CreationDate, p.Status, p.AllCriteriaMet)).ToList(), false);
        }
    }

    public async Task<(PlanViewDto? result, bool notFound, bool Unauthorized)> ViewPlan(Guid id, PlanViewUserInfo userInfo)
    {
        MaintenancePlan? plan = await planRepository.GetByIdAsync(id);
        if(plan == null)
        {
            return (null, true, false);
        }

        if (userInfo.isTech)
        {
            Technician userTech = (await technicianRepository.GetByIdAsync(userInfo.userId))!;
            List<Guid> techLines = userTech.Lines.Select(l => l.LineId).ToList();
            if (!techLines.Contains(plan.LineId))
            {
                return (null, false, true);
            }
        }

        if (userInfo.isOperator)
        {
            Operator userOperator = (await operatorRepository.GetByIdAsync(userInfo.userId))!;
            List<Guid> assigs = userOperator.Plans.Select(assigs => assigs.PlanId).ToList();
            if (!assigs.Contains(plan.Id))
            {
                return (null, false, true);
            }
        }

        PlanParameters? parameters = plan.PlanParameters;
        PlanParametersDto? parametersDto = null;
        if(parameters != null)
        {
            parametersDto = new PlanParametersDto(parameters.PreventiveProportion, parameters.CorrectiveProportion, parameters.PredictiveProportion, parameters.TotalTasks, parameters.SystemCoverage);
        }

        List<PlanTasksinOrderDto> tasks = plan.PlanTasks.Select(pt => new PlanTasksinOrderDto(
            pt.Order,
            new PlanTaskDto(
                pt.MaintenanceTask.Id,
                pt.MaintenanceTask.Description,
                pt.MaintenanceTask.Type,
                pt.MaintenanceTask.Criticality,
                pt.MaintenanceTask.SystemId
            ))).ToList();

        PlanValidation? validation = plan.PlanValidations.OrderByDescending(pv => pv.ValidationDate).FirstOrDefault();
        PlanValidDto? validationDto = null;

        if (validation != null)
        {
            validationDto = new PlanValidDto(validation.Id, validation.PlantManagerId, validation.ValidationDate, validation.Observations, validation.Result);
        }

        PlanViewDto newView = new PlanViewDto(
        new PlanDto(plan.Id, plan.LineId, plan.TechnicianCreatorId, plan.CreationDate, plan.Status, plan.AllCriteriaMet),
            parametersDto,
            tasks,
            validationDto
            );

        return (newView, false, false);
    }

    public async Task<(PlanTrazabilityDto? result, bool notFound)> TrazabilityPlan(Guid id)
    {
        MaintenancePlan? plan = await planRepository.GetByIdAsync(id);
        if(plan == null)
        {
            return (null, true);
        }

        PlanValidation? validation = plan.PlanValidations.OrderByDescending(pv => pv.ValidationDate).FirstOrDefault();
        PlanValidDto? validationDto = null;

        if (validation != null)
        {
            validationDto = new PlanValidDto(validation.Id, validation.PlantManagerId, validation.ValidationDate, validation.Observations, validation.Result);
        }

        
        List<PlanAssigDto> planAssigs = new List<PlanAssigDto>();
        List<PlanExecDto> planExecs = new List<PlanExecDto>();
        List<PlanReinspDto> reinspDtos = new List<PlanReinspDto>();

        foreach (PlanAssignment assig in plan.PlanAssignments)
        {
            planAssigs.Add(new PlanAssigDto(assig.Id, assig.OperatorId));
            planExecs.Concat(assig.TaskExecutions.Select(te => new PlanExecDto(
                te.Id,
                new PlanTaskDto(te.Id, te.MaintenanceTask.Description, te.MaintenanceTask.Type, te.MaintenanceTask.Criticality, te.MaintenanceTask.SystemId),
                te.Date,
                te.Completed,
                te.Observations)
                )).ToList();
            foreach(TaskExecution execution in assig.TaskExecutions)
            {
                reinspDtos.Concat(execution.ReinspectionRequests.Select(r => new PlanReinspDto(r.Id, r.ExecutionId, r.SupportTechnicianId, r.Status, r.ManualResult)).ToList());
            }
        }

        PlanTrazabilityDto trazability = new PlanTrazabilityDto(
            validationDto,
            planAssigs,
            planExecs,
            reinspDtos
        );
        return (trazability, false);
    }

}