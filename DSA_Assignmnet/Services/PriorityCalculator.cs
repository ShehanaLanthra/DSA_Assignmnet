using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DSA_Assignmnet.Models;

namespace DSA_Assignmnet.Services;

public sealed class PriorityCalculator
{
    private readonly double _urgencyWeight;
    private readonly double _agingRatePerMinute;
    private readonly double _deadlineWeight;

    public PriorityCalculator(
        double urgencyWeight = 25.0,
        double agingRatePerMinute = 1.25,
        double deadlineWeight = 120.0)
    {
        _urgencyWeight = urgencyWeight;
        _agingRatePerMinute = agingRatePerMinute;
        _deadlineWeight = deadlineWeight;
    }

    public double Compute(TurnaroundTask task, double currentTimeMinutes)
    {
        double waitMinutes = Math.Max(0.0, currentTimeMinutes - task.ArrivalMinutes);
        double slackMinutes = task.DeadlineMinutes - currentTimeMinutes - task.DurationMinutes;

        double urgencyScore = task.UrgencyLevel * _urgencyWeight;
        double agingScore = waitMinutes * _agingRatePerMinute;

        double deadlineScore = slackMinutes <= 0
            ? _deadlineWeight + Math.Min(100.0, Math.Abs(slackMinutes) * 2.0)
            : _deadlineWeight / (1.0 + (slackMinutes / 15.0));

        return Math.Round(urgencyScore + agingScore + deadlineScore, 4);
    }
}