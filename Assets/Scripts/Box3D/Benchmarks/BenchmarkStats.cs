using System;
using System.Diagnostics;

namespace Box3DUnity.Benchmarks
{
    internal readonly struct BenchmarkMemoryStats
    {
        public readonly int ManagedBytesBefore;
        public readonly int ManagedBytesAfter;
        public readonly int GcCountBefore;
        public readonly int GcCountAfter;

        public BenchmarkMemoryStats(int managedBytesBefore, int managedBytesAfter, int gcCountBefore, int gcCountAfter)
        {
            ManagedBytesBefore = managedBytesBefore;
            ManagedBytesAfter = managedBytesAfter;
            GcCountBefore = gcCountBefore;
            GcCountAfter = gcCountAfter;
        }
    }

    internal sealed class StepTimingStats
    {
        private readonly double[] _stepMilliseconds;
        private int _count;

        public StepTimingStats(int capacity)
        {
            _stepMilliseconds = new double[Math.Max(1, capacity)];
        }

        public int Count => _count;

        public void Measure(Action action)
        {
            long start = Stopwatch.GetTimestamp();
            action();
            long end = Stopwatch.GetTimestamp();

            if (_count < _stepMilliseconds.Length)
            {
                _stepMilliseconds[_count] = (end - start) * 1000.0 / Stopwatch.Frequency;
                _count++;
            }
        }

        public double TotalMilliseconds()
        {
            double total = 0.0;

            for (int i = 0; i < _count; i++)
            {
                total += _stepMilliseconds[i];
            }

            return total;
        }

        public double AverageMilliseconds()
        {
            return _count == 0 ? 0.0 : TotalMilliseconds() / _count;
        }

        public double MinMilliseconds()
        {
            if (_count == 0)
            {
                return 0.0;
            }

            double value = _stepMilliseconds[0];

            for (int i = 1; i < _count; i++)
            {
                value = Math.Min(value, _stepMilliseconds[i]);
            }

            return value;
        }

        public double MaxMilliseconds()
        {
            if (_count == 0)
            {
                return 0.0;
            }

            double value = _stepMilliseconds[0];

            for (int i = 1; i < _count; i++)
            {
                value = Math.Max(value, _stepMilliseconds[i]);
            }

            return value;
        }

        public double PercentileMilliseconds(double percentile)
        {
            if (_count == 0)
            {
                return 0.0;
            }

            double[] copy = new double[_count];
            Array.Copy(_stepMilliseconds, copy, _count);
            Array.Sort(copy);

            int index = (int)Math.Ceiling((percentile / 100.0) * _count) - 1;
            index = Math.Max(0, Math.Min(copy.Length - 1, index));
            return copy[index];
        }
    }
}
