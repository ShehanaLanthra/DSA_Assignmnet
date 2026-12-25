using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DSA_Assignmnet.DataStructures;
using DSA_Assignmnet.Models;

namespace DSA_Assignmnet.Services;

public sealed class TurnaroundSchedulerEngine
{
    private readonly PriorityCalculator _calculator;
    private readonly double _starvationThresholdMinutes;

    public TurnaroundSchedulerEngine(
        PriorityCalculator calculator,
        double starvationThresholdMinutes = 35.0)
    {
        _calculator = calculator;
        _starvationThresholdMinutes = starvationThresholdMinutes;
    }

    public SimulationReport Run(
        string datasetName,
        List<TurnaroundTask> inputTasks,
        List<ResourceItem> resources,
        bool printLiveCompletionLog = true,
        Action<double, BinaryHeapPriorityQueue, List<ExecutionLogEntry>>? dynamicEventHook = null)
    {
        var pendingArrivals = inputTasks
            .Select(CloneTask)
            .OrderBy(t => t.ArrivalMinutes)
            .ToList();

        // ArrayList-equivalent List<ResourceItem>
        var resourcePool = resources
            .Select(r => new ResourceItem
            {
                ResourceId = r.ResourceId,
                ResourceType = r.ResourceType,
                ResourceName = r.ResourceName,
                CurrentGate = r.CurrentGate,
                IsAvailable = r.IsAvailable
            })
            .ToList();

        var readyHeap = new BinaryHeapPriorityQueue();
        var activeTasks = new List<(TurnaroundTask Task, List<ResourceItem> Allocated, double EndTime)>();
        var completedTasks = new List<TurnaroundTask>();
        var logs = new List<ExecutionLogEntry>();

        int arrivalIndex = 0;
        double currentTime = pendingArrivals.Count > 0 ? pendingArrivals[0].ArrivalMinutes : 0.0;
        bool eventFired = false;

        while (arrivalIndex < pendingArrivals.Count || readyHeap.Count > 0 || activeTasks.Count > 0)
        {
            while (arrivalIndex < pendingArrivals.Count && pendingArrivals[arrivalIndex].ArrivalMinutes <= currentTime)
            {
                var task = pendingArrivals[arrivalIndex++];
                task.EffectivePriority = _calculator.Compute(task, currentTime);
                readyHeap.Enqueue(task);

                logs.Add(new ExecutionLogEntry(
                    currentTime, "ARRIVAL", task.TaskId, null,
                    $"Flight {task.FlightId} @ {task.Gate} ({task.TaskType}, dur={task.DurationMinutes}m, deadline={task.DeadlineMinutes}m)"));
            }

            if (!eventFired && dynamicEventHook != null && currentTime >= 20.0)
            {
                eventFired = true;
                dynamicEventHook(currentTime, readyHeap, logs);
            }

            // Complete finished tasks and release ALL allocated resources
            var finished = activeTasks.Where(a => a.EndTime <= currentTime + 1e-9).ToList();
            foreach (var item in finished)
            {
                activeTasks.Remove(item);
                item.Task.CompletionMinutes = currentTime;
                item.Task.MissedDeadline = currentTime > item.Task.DeadlineMinutes + 1e-9;

                foreach (var res in item.Allocated)
                {
                    res.IsAvailable = true;
                    res.AssignedTaskId = null;
                    res.CurrentGate = item.Task.Gate;
                    res.TasksCompleted++;
                }

                completedTasks.Add(item.Task);
                string resSummary = string.Join(", ", item.Allocated.Select(r => r.ResourceId));
                string status = item.Task.MissedDeadline ? "MISSED DEADLINE" : "ON TIME";

                logs.Add(new ExecutionLogEntry(
                    currentTime, "COMPLETE", item.Task.TaskId, resSummary,
                    $"Completed {item.Task.TaskType} @ {item.Task.Gate} | Wait={item.Task.WaitMinutes(currentTime):F1}m | {status}"));

                if (printLiveCompletionLog)
                {
                    Console.WriteLine($"[t={currentTime,6:F1}m] COMPLETED {item.Task.TaskId} ({item.Task.TaskType}) -> Released [{resSummary}] | {status}");
                }
            }

            // Aging & starvation check
            foreach (var queued in readyHeap.Snapshot())
            {
                double wait = currentTime - queued.ArrivalMinutes;
                if (wait >= _starvationThresholdMinutes && !queued.StarvationFlagged)
                {
                    queued.StarvationFlagged = true;
                    logs.Add(new ExecutionLogEntry(
                        currentTime, "STARVATION_WARN", queued.TaskId, null,
                        $"Waited {wait:F1}m (>= {_starvationThresholdMinutes}m); aging boosted priority."));
                }
                queued.EffectivePriority = _calculator.Compute(queued, currentTime);
            }
            RebuildHeap(readyHeap);

            // Dispatch tasks whose full multi-resource bundle can be allocated atomically
            var deferred = new List<TurnaroundTask>();
            while (readyHeap.Count > 0)
            {
                TurnaroundTask candidate = readyHeap.Dequeue();
                var allocated = TryAllocateResources(resourcePool, candidate);

                if (allocated == null)
                {
                    deferred.Add(candidate);
                    continue;
                }

                candidate.DispatchMinutes = currentTime;
                candidate.AssignedResourceIds.AddRange(allocated.Select(r => r.ResourceId));
                candidate.EffectivePriority = _calculator.Compute(candidate, currentTime);

                double endTime = currentTime + candidate.DurationMinutes;
                activeTasks.Add((candidate, allocated, endTime));

                string resSummary = string.Join(", ", allocated.Select(r => r.ResourceId));
                logs.Add(new ExecutionLogEntry(
                    currentTime, "DISPATCH", candidate.TaskId, resSummary,
                    $"Dispatched {candidate.TaskType} (prio={candidate.EffectivePriority:F2}, ends={endTime:F1}m)"));

                if (printLiveCompletionLog)
                {
                    Console.WriteLine($"[t={currentTime,6:F1}m] DISPATCHED {candidate.TaskId} ({candidate.TaskType}, prio={candidate.EffectivePriority:F2}) using [{resSummary}] (ETA {endTime:F1}m)");
                }
            }

            foreach (var t in deferred)
                readyHeap.Enqueue(t);

            double nextCompletion = activeTasks.Count > 0 ? activeTasks.Min(a => a.EndTime) : double.PositiveInfinity;
            double nextArrival = arrivalIndex < pendingArrivals.Count ? pendingArrivals[arrivalIndex].ArrivalMinutes : double.PositiveInfinity;
            double nextTime = Math.Min(nextCompletion, nextArrival);

            if (double.IsInfinity(nextTime)) break;
            currentTime = Math.Max(currentTime + 0.001, nextTime);
            if (Math.Abs(nextTime - currentTime) < 0.01) currentTime = nextTime;
        }

        double totalWait = completedTasks.Sum(t => t.WaitMinutes(currentTime));
        int missedCount = completedTasks.Count(t => t.MissedDeadline);
        double simSpan = Math.Max(1.0, currentTime - (inputTasks.Count > 0 ? inputTasks.Min(t => t.ArrivalMinutes) : 0.0));
        double avgUtil = resourcePool.Count > 0
            ? resourcePool.Average(r => Math.Min(100.0, (r.TotalBusyMinutes / simSpan) * 100.0))
            : 0.0;

        return new SimulationReport
        {
            DatasetName = datasetName,
            TotalTasks = inputTasks.Count,
            TasksProcessed = completedTasks.Count,
            SimulationEndMinutes = currentTime,
            AverageWaitMinutes = completedTasks.Count > 0 ? totalWait / completedTasks.Count : 0.0,
            DeadlineMissCount = missedCount,
            DeadlineMissRatePercent = completedTasks.Count > 0 ? (missedCount * 100.0) / completedTasks.Count : 0.0,
            StarvationFlagCount = completedTasks.Count(t => t.StarvationFlagged),
            AverageResourceUtilizationPercent = avgUtil,
            Logs = logs
        };
    }

    private static List<ResourceItem>? TryAllocateResources(List<ResourceItem> pool, TurnaroundTask task)
    {
        var chosen = new List<ResourceItem>();

        foreach (var req in task.RequiredResources)
        {
            var matches = pool
                .Where(r => r.IsAvailable &&
                           !chosen.Contains(r) &&
                           r.ResourceType.Equals(req.ResourceType, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(r => r.CurrentGate.Equals(task.Gate, StringComparison.OrdinalIgnoreCase))
                .Take(req.Count)
                .ToList();

            if (matches.Count < req.Count)
                return null; // Atomic rollback: do not partial-lock resources

            chosen.AddRange(matches);
        }

        foreach (var r in chosen)
        {
            r.IsAvailable = false;
            r.AssignedTaskId = task.TaskId;
            r.TotalBusyMinutes += task.DurationMinutes;
        }

        return chosen;
    }

    private static void RebuildHeap(BinaryHeapPriorityQueue heap)
    {
        var items = heap.Snapshot().ToList();
        if (items.Count <= 1) return;
        while (heap.Count > 0) heap.Dequeue();
        foreach (var item in items) heap.Enqueue(item);
    }

    private static TurnaroundTask CloneTask(TurnaroundTask t) => new()
    {
        TaskId = t.TaskId,
        FlightId = t.FlightId,
        Gate = t.Gate,
        TaskType = t.TaskType,
        InitialStatus = t.InitialStatus,
        RequiredResources = t.RequiredResources.ToList(),
        ArrivalMinutes = t.ArrivalMinutes,
        DurationMinutes = t.DurationMinutes,
        DeadlineMinutes = t.DeadlineMinutes,
        UrgencyLevel = t.UrgencyLevel
    };
}