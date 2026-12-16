using System;
using BenchmarkDotNet.Attributes;
using MMOR.NET.Collections;

namespace MMOR.NET.Benchmarks.Collections {
public class PrefixSumBench {
  [Params(4, 6, 8, 10, 32, 54, 64, 128, 1024, 65536, 1048576)]
  public int N;

  private int[] template_ = null!;
  private int[] work_     = null!;

  [GlobalSetup]
  public void Setup() {
    template_ = new int[N];
    work_     = new int[N];
    var rng   = new System.Random(42);
    for (int i = 0; i < N; ++i) {
      template_[i] = rng.Next(-1000, 1000);
    }
  }

  [Benchmark(Baseline = true)]
  public int Scalar() {
    Array.Copy(template_, work_, N);
    ScalarPrefixSum(work_);
    return work_[N - 1];
  }

  static void ScalarPrefixSum(Span<int> x) {
    int carry = 0;
    for (int i = 0; i < x.Length; ++i) {
      carry += x[i];
      x[i] = carry;
    }
  }

  [Benchmark]
  public int PrefixSumInPlace() {
    Array.Copy(template_, work_, N);
    CollectionUtils.PrefixSumInPlace(work_);
    return work_[N - 1];
  }
}
}
