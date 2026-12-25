using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DSA_Assignmnet.Models;

public sealed class ResourceItem
{
    public string ResourceId { get; init; } = string.Empty;
    public string ResourceType { get; init; } = string.Empty;
    public string ResourceName { get; init; } = string.Empty;
    public string CurrentGate { get; set; } = "DEPOT";
    public bool IsAvailable { get; set; } = true;
    public string? AssignedTaskId { get; set; }
    public double TotalBusyMinutes { get; set; }
    public int TasksCompleted { get; set; }
}