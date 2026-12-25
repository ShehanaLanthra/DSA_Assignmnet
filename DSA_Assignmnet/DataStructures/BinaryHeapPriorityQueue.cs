using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DSA_Assignmnet.Models;

namespace DSA_Assignmnet.DataStructures;

public sealed class BinaryHeapPriorityQueue
{
    private readonly List<TurnaroundTask> _heap = new();

    public int Count => _heap.Count;
    public TurnaroundTask? Peek() => _heap.Count > 0 ? _heap[0] : null;

    public void Enqueue(TurnaroundTask task)
    {
        if (task.IsEnqueued)
        {
            UpdatePriority(task);
            return;
        }

        task.HeapIndex = _heap.Count;
        task.IsEnqueued = true;
        _heap.Add(task);
        SiftUp(_heap.Count - 1);
    }

    public TurnaroundTask Dequeue()
    {
        if (_heap.Count == 0)
            throw new InvalidOperationException("Priority queue is empty.");

        TurnaroundTask top = _heap[0];
        int lastIndex = _heap.Count - 1;

        if (lastIndex > 0)
        {
            TurnaroundTask last = _heap[lastIndex];
            _heap[0] = last;
            last.HeapIndex = 0;
        }

        _heap.RemoveAt(lastIndex);
        top.HeapIndex = -1;
        top.IsEnqueued = false;

        if (_heap.Count > 0)
            SiftDown(0);

        return top;
    }

    public void UpdatePriority(TurnaroundTask task)
    {
        if (!task.IsEnqueued || task.HeapIndex < 0 || task.HeapIndex >= _heap.Count)
            return;

        SiftUp(task.HeapIndex);
        SiftDown(task.HeapIndex);
    }

    public IReadOnlyList<TurnaroundTask> Snapshot() => _heap;

    private void SiftUp(int index)
    {
        while (index > 0)
        {
            int parent = (index - 1) / 2;
            if (Compare(_heap[index], _heap[parent]) <= 0)
                break;

            Swap(index, parent);
            index = parent;
        }
    }

    private void SiftDown(int index)
    {
        int count = _heap.Count;
        while (true)
        {
            int left = 2 * index + 1;
            int right = 2 * index + 2;
            int largest = index;

            if (left < count && Compare(_heap[left], _heap[largest]) > 0)
                largest = left;
            if (right < count && Compare(_heap[right], _heap[largest]) > 0)
                largest = right;

            if (largest == index)
                break;

            Swap(index, largest);
            index = largest;
        }
    }

    private void Swap(int i, int j)
    {
        (_heap[i], _heap[j]) = (_heap[j], _heap[i]);
        _heap[i].HeapIndex = i;
        _heap[j].HeapIndex = j;
    }

    private static int Compare(TurnaroundTask a, TurnaroundTask b)
    {
        int prio = a.EffectivePriority.CompareTo(b.EffectivePriority);
        if (prio != 0) return prio;

        int deadline = b.DeadlineMinutes.CompareTo(a.DeadlineMinutes);
        if (deadline != 0) return deadline;

        int arrival = b.ArrivalMinutes.CompareTo(a.ArrivalMinutes);
        if (arrival != 0) return arrival;

        return string.Compare(b.TaskId, a.TaskId, StringComparison.OrdinalIgnoreCase);
    }
}