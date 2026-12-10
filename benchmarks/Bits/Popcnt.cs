using System;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
// using System.Runtime.Intrinsics.X86;
using BenchmarkDotNet.Attributes;
using MMOR.NET.Bits;
using MMOR.NET.Random;

namespace MMOR.NET.Benchmarks.Bits {
public class PopcntBench {
  [Params(32, 1024, 65536, 1048576)]
  public int kVecCount;
  private const int kLaneCount = 8;

  private ulong[] data_ = null!;

  [GlobalSetup]
  public void Setup() {
    MT19937u64 rng = new(42);
    data_          = new ulong[kVecCount * kLaneCount];
    for (int i = 0; i < data_.Length; ++i) {
      data_[i] = rng.NextUInt64();
    }
  }

  [Benchmark(Baseline = true)]
  public ulong Scalar() {
    ReadOnlySpan<ulong> data_span = data_;
    ulong result                  = 0;
    for (int i = 0; i < data_span.Length; ++i) {
      result += (ulong)BitOperations.PopCount(data_span[i]);
    }
    return result;
  }

  [Benchmark]
  public ulong PopcntEpi64_Vector128() {
    // if (!Ssse3.IsSupported) throw new PlatformNotSupportedException();
    ReadOnlySpan<Vector128<ulong>> data_epi = MemoryMarshal.Cast<ulong, Vector128<ulong>>(data_);
    Vector128<ulong> result                 = Vector128.Create(0ul);
    for (int i = 0; i < data_epi.Length; ++i) {
      result += BitOps.PopcntEpi64(data_epi[i]);
    }
    return Vector128.Sum(result);
  }

  [Benchmark]
  public ulong PopcntEpi64_Vector256() {
    // if (!Avx2.IsSupported) throw new PlatformNotSupportedException();
    ReadOnlySpan<Vector256<ulong>> data_epi = MemoryMarshal.Cast<ulong, Vector256<ulong>>(data_);
    Vector256<ulong> result                 = Vector256.Create(0ul);
    for (int i = 0; i < data_epi.Length; ++i) {
      result += BitOps.PopcntEpi64(data_epi[i]);
    }
    return Vector256.Sum(result);
  }

  [Benchmark]
  public ulong PopcntEpi64_Vector512() {
    // if (!Avx512BW.IsSupported) throw new PlatformNotSupportedException();
    ReadOnlySpan<Vector512<ulong>> data_epi = MemoryMarshal.Cast<ulong, Vector512<ulong>>(data_);
    Vector512<ulong> result                 = Vector512.Create(0ul);
    for (int i = 0; i < data_epi.Length; ++i) {
      result += BitOps.PopcntEpi64(data_epi[i]);
    }
    return Vector512.Sum(result);
  }
}
}
