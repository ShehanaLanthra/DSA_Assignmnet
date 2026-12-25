using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DSA_Assignmnet.Models;

public sealed class SimulationReport
{
    public string DatasetName { get; init; } = string.Empty;
    public int TotalTasks { get; init; }
    public int TasksProcessed { get; init; }
    public double SimulationEndMinutes { get; init; }
    public double AverageWaitMinutes { get; init; }
    public int DeadlineMissCount { get; init; }
    public double DeadlineMissRatePercent { get; init; }
    public int StarvationFlagCount { get; init; }
    public double AverageResourceUtilizationPercent { get; init; }
    public List<ExecutionLogEntry> Logs { get; init; } = new();
}