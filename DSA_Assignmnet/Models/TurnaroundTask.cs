using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DSA_Assignmnet.Models;

public sealed class TurnaroundTask
{
    public string TaskId { get; init; } = string.Empty;
    public string FlightId { get; init; } = string.Empty;
    public string Gate { get; init; } = string.Empty;
    public string TaskType { get; init; } = string.Empty;
    public string InitialStatus { get; init; } = "Pending";

    public List<ResourceRequirement> RequiredResources { get; init; } = new();

    /// <summary>Arrival time in minutes from simulation start (e.g., 10 = 10 min, NOT 10:00 AM).</summary>
    public double ArrivalMinutes { get; set; }

    /// <summary>Estimated duration in minutes.</summary>
    public double DurationMinutes { get; set; }

    /// <summary>Deadline in minutes from simulation start.</summary>
    public double DeadlineMinutes { get; set; }

    /// <summary>Base urgency level (1–5).</summary>
    public int UrgencyLevel { get; set; }

    public double EffectivePriority { get; set; }
    public int HeapIndex { get; set; } = -1;
    public bool IsEnqueued { get; set; }

    public double? DispatchMinutes { get; set; }
    public double? CompletionMinutes { get; set; }
    public List<string> AssignedResourceIds { get; } = new();
    public bool MissedDeadline { get; set; }
    public bool StarvationFlagged { get; set; }

    public double WaitMinutes(double currentTime) =>
        DispatchMinutes.HasValue
            ? Math.Max(0, DispatchMinutes.Value - ArrivalMinutes)
            : Math.Max(0, currentTime - ArrivalMinutes);
}