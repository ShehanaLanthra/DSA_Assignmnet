# Airport Ground Operations & Turnaround Task Scheduling System (Scenario 2)

A C# console application for **Scenario 2: Airport Ground Operations and Turnaround Task Scheduling**, implementing **Priority Scheduling with Aging**, a custom max-heap (`BinaryHeapPriorityQueue`), and array-backed resource tracking (`List<ResourceItem>`).

## Requirements
- **Language:** C#
- **Runtime:** .NET 9 (`net9.0`)
- **IDE / CLI:** Visual Studio 2022+ or `dotnet` CLI
- **NuGet Package:** `ClosedXML` (`0.105.1`)

## Project Structure
- `DSA_Assignmnet/Program.cs` — Entry point, benchmark runner, dynamic priority escalation hook, and log exporter
- `DSA_Assignmnet/Models/` — `TurnaroundTask`, `ResourceItem`, `ResourceRequirement`, `ExecutionLogEntry`, `SimulationReport`
- `DSA_Assignmnet/DataStructures/` — `BinaryHeapPriorityQueue` (max-heap with `HeapIndex` tracking for in-place priority updates)
- `DSA_Assignmnet/Services/` — `ExcelDatasetLoader`, `PriorityCalculator`, `TurnaroundSchedulerEngine`
- `DSA_Assignmnet/Resources.xlsx`, `Tasks50.xlsx`, `Tasks100.xlsx`, `Tasks150.xlsx` — Input datasets (`Copy to Output Directory` set to `Copy if newer`)

## Time Units & Dataset Notes
- `ArrivalTime`, `EstimatedDuration`, and `Deadline` are in **minutes from simulation start** (not clock times).
- `RequiredResources` supports semicolon-separated `Type:Count` bundles.

## How to Run

### Visual Studio
1. Open `DSA_Assignmnet.sln` and restore NuGet packages (`ClosedXML`).
2. Confirm `Resources.xlsx`, `Tasks50.xlsx`, `Tasks100.xlsx`, and `Tasks150.xlsx` have **Copy to Output Directory** set to **Copy if newer**.
3. Press **Ctrl + F5** to run without debugging.

### .NET CLI
```bash
dotnet restore
dotnet build -c Debug
dotnet run --project DSA_Assignmnet/DSA_Assignmnet.csproj
```

## Outputs & Results Summary
Running the app prints dispatch/completion logs, writes `Tasks50_log.txt`, `Tasks100_log.txt`, and `Tasks150_log.txt` to `bin/Debug/net9.0/`, and prints the scaling summary:

| Dataset | Processed | Avg Wait (m) | Misses | Miss % | Starved | Util % | Time (ms) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Tasks50 | 50 | 77.56 | 38 | 76.0% | 34 | 34.9% | 42.17 |
| Tasks100 | 100 | 143.18 | 88 | 88.0% | 81 | 38.5% | 21.91 |
| Tasks150 | 150 | 253.42 | 133 | 88.7% | 127 | 41.7% | 38.40 |

## Worst-Case & Edge-Case Handling
- **Missing multi-resource bundles:** Atomic rollback prevents partial locks; tasks stay queued until all required counts are free.
- **Mid-simulation escalations:** `UpdatePriority` re-heapifies tasks after urgency/deadline updates.
- **Starvation prevention:** Aging increases `EffectivePriority` with wait time and flags tasks crossing the starvation threshold.
- **Tie-breaking:** Deterministic ordering on priority, deadline, arrival time, and `TaskId`.