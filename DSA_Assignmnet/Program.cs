using System.Diagnostics;
using DSA_Assignmnet.Models;
using DSA_Assignmnet.Services;

var loader = new ExcelDatasetLoader();
var calculator = new PriorityCalculator();
var engine = new TurnaroundSchedulerEngine(calculator, starvationThresholdMinutes: 35.0);

string baseDir = AppContext.BaseDirectory;
var resources = loader.LoadResources(Path.Combine(baseDir, "Resources.xlsx"));

var datasets = new[]
{
    (Name: "Tasks50",  File: Path.Combine(baseDir, "Tasks50.xlsx"),  Count: 50),
    (Name: "Tasks100", File: Path.Combine(baseDir, "Tasks100.xlsx"), Count: 100),
    (Name: "Tasks150", File: Path.Combine(baseDir, "Tasks150.xlsx"), Count: 150)
};

var reports = new List<(SimulationReport Report, double ElapsedMs)>();

foreach (var ds in datasets)
{
    var tasks = loader.LoadTasks(ds.File, ds.Count);
    bool detailedLog = true;

    Console.WriteLine($"\n================ {ds.Name} ({tasks.Count} tasks) ================");

    var sw = Stopwatch.StartNew();
    var report = engine.Run(
        ds.Name,
        tasks,
        resources,
        printLiveCompletionLog: detailedLog,
        dynamicEventHook: (t, heap, logs) =>
        {
            var target = heap.Snapshot().FirstOrDefault();
            if (target != null)
            {
                target.UrgencyLevel = 5;
                target.DeadlineMinutes = Math.Min(target.DeadlineMinutes, t + 10);
                target.EffectivePriority = calculator.Compute(target, t);
                heap.UpdatePriority(target);

                logs.Add(new ExecutionLogEntry(
                    t, "PRIORITY_UPDATE", target.TaskId, null,
                    $"Escalated to Urgency=5 & re-heapified at t={t:F1}m (new prio={target.EffectivePriority:F2})"));

                if (detailedLog)
                    Console.WriteLine($"[t={t,6:F1}m] PRIORITY UPDATE: {target.TaskId} escalated to Urgency=5, new prio={target.EffectivePriority:F2}");
            }
        });
    sw.Stop();

    reports.Add((report, sw.Elapsed.TotalMilliseconds));
    File.WriteAllLines(
    Path.Combine(baseDir, $"{ds.Name}_log.txt"),
    report.Logs.Select(l => $"[t={l.TimeMinutes,6:F1}m] {l.EventType,-15} {l.TaskId,-6} [{l.ResourceIds}] {l.Details}"));
}

Console.WriteLine("\n==================== SCALING SUMMARY ====================");
Console.WriteLine($"{"Dataset",-10} {"Processed",10} {"AvgWait(m)",11} {"Misses",8} {"Miss%",8} {"Starved",8} {"Util%",8} {"Time(ms)",10}");
foreach (var (r, ms) in reports)
{
    Console.WriteLine(
        $"{r.DatasetName,-10} {r.TasksProcessed,10} {r.AverageWaitMinutes,11:F2} {r.DeadlineMissCount,8} " +
        $"{r.DeadlineMissRatePercent,7:F1}% {r.StarvationFlagCount,8} {r.AverageResourceUtilizationPercent,7:F1}% {ms,10:F2}");
}