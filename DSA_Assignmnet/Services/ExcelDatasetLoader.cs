using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using ClosedXML.Excel;
using DSA_Assignmnet.Models;

namespace DSA_Assignmnet.Services;

public sealed class ExcelDatasetLoader
{
    public List<TurnaroundTask> LoadTasks(string filePath, int fallbackCount)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Task dataset not found: {filePath}");

        using var workbook = new XLWorkbook(filePath);
        var ws = workbook.Worksheets.First();

        var headerMap = BuildHeaderMap(ws.Row(1));
        var tasks = new List<TurnaroundTask>();

        foreach (var row in ws.RowsUsed().Skip(1))
        {
            string taskId = GetString(row, headerMap, "taskid");
            if (string.IsNullOrWhiteSpace(taskId)) continue;

            double arrival = GetDouble(row, headerMap, 0, "arrivaltime");
            double deadline = GetDouble(row, headerMap, arrival + 30, "deadline");
            double duration = Math.Max(1.0, GetDouble(row, headerMap, 10, "estimatedduration"));
            int urgency = Math.Clamp((int)GetDouble(row, headerMap, 2, "urgencylevel"), 1, 5);

            string reqRaw = GetString(row, headerMap, "requiredresources");
            var requirements = ParseRequiredResources(reqRaw);

            tasks.Add(new TurnaroundTask
            {
                TaskId = taskId.Trim(),
                FlightId = GetString(row, headerMap, "flightnumber"),
                Gate = GetString(row, headerMap, "gatenumber"),
                TaskType = GetString(row, headerMap, "tasktype"),
                InitialStatus = GetString(row, headerMap, "status"),
                RequiredResources = requirements,
                ArrivalMinutes = arrival,
                DeadlineMinutes = deadline,
                DurationMinutes = duration,
                UrgencyLevel = urgency
            });
        }

        return tasks.OrderBy(t => t.ArrivalMinutes).ToList();
    }

    public List<ResourceItem> LoadResources(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Resource dataset not found: {filePath}");

        using var workbook = new XLWorkbook(filePath);
        var ws = workbook.Worksheets.First();

        var headerMap = BuildHeaderMap(ws.Row(1));
        var resources = new List<ResourceItem>();

        foreach (var row in ws.RowsUsed().Skip(1))
        {
            string resId = GetString(row, headerMap, "resourceid");
            if (string.IsNullOrWhiteSpace(resId)) continue;

            string status = GetString(row, headerMap, "status");
            bool isAvailable = string.IsNullOrWhiteSpace(status) ||
                               status.Equals("Available", StringComparison.OrdinalIgnoreCase);

            resources.Add(new ResourceItem
            {
                ResourceId = resId.Trim(),
                ResourceType = NormalizeType(GetString(row, headerMap, "resourcetype")),
                ResourceName = GetString(row, headerMap, "resourcename"),
                CurrentGate = GetString(row, headerMap, "gatenumber"),
                IsAvailable = isAvailable
            });
        }

        return resources;
    }

    public static List<ResourceRequirement> ParseRequiredResources(string raw)
    {
        var result = new List<ResourceRequirement>();
        if (string.IsNullOrWhiteSpace(raw)) return result;

        foreach (string part in raw.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] tokens = part.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            string type = NormalizeType(tokens[0]);
            int count = (tokens.Length > 1 && int.TryParse(tokens[1], out int c)) ? Math.Max(1, c) : 1;
            result.Add(new ResourceRequirement(type, count));
        }
        return result;
    }

    private static string NormalizeType(string raw) =>
        new string(raw.Trim().Where(char.IsLetterOrDigit).ToArray());

    private static Dictionary<string, int> BuildHeaderMap(IXLRow headerRow)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in headerRow.CellsUsed())
        {
            string key = NormalizeType(cell.GetString().ToLowerInvariant());
            if (!string.IsNullOrEmpty(key) && !map.ContainsKey(key))
                map[key] = cell.Address.ColumnNumber;
        }
        return map;
    }

    private static string GetString(IXLRow row, Dictionary<string, int> map, string key) =>
        map.TryGetValue(key, out int col) ? row.Cell(col).GetString().Trim() : string.Empty;

    private static double GetDouble(IXLRow row, Dictionary<string, int> map, double fallback, string key)
    {
        if (!map.TryGetValue(key, out int col)) return fallback;
        var cell = row.Cell(col);
        if (cell.TryGetValue(out double d)) return d;
        return double.TryParse(cell.GetString(), out double parsed) ? parsed : fallback;
    }
}