using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DSA_Assignmnet.Models;

public sealed record ExecutionLogEntry(
    double TimeMinutes,
    string EventType,
    string TaskId,
    string? ResourceIds,
    string Details
);