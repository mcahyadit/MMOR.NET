using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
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

  [Benchmark]
  public int PrefixSumInPlaceSse2() {
    Array.Copy(template_, work_, N);
    Sse2PrefixSum(work_);
    return work_[N - 1];
  }

  static void Sse2PrefixSum(Span<int> self) {
    int length = self.Length;
    int start  = 0;
    int carry  = 0;
    if (Sse2.IsSupported) {
      start = length & -4;
      if (start == 0) goto scalar_tail;

      Vector128<int> carry_epi = Vector128.Create(0);
      unsafe {
        fixed(int* p_self = self) {
          for (int i = 0; i < start; i += 4) {
            Vector128<int> val_epi = Vector128.Load(p_self + i);
            val_epi += Sse2.ShiftLeftLogical128BitLane(val_epi, 4);
            val_epi += Sse2.ShiftLeftLogical128BitLane(val_epi, 8);
            val_epi += carry_epi;
            Vector128.Store(val_epi, p_self + i);
            carry_epi = Sse2.Shuffle(val_epi, 0xFF);
          }
        }
      }
      carry = carry_epi.ToScalar();
    }
  scalar_tail:
    for (int i = start; i < self.Length; ++i) {
      carry += self[i];
      self[i] = carry;
    }
  }

#if NET10_0_OR_GREATER
  [Benchmark]
  public int PrefixSumInPlaceAvx2MaskLoad() {
    Array.Copy(template_, work_, N);
    Avx2PrefixSumMaskLoad(work_);
    return work_[N - 1];
  }

  static void Avx2PrefixSumMaskLoad(Span<int> self) {
    int length = self.Length;
    if (Avx2.IsSupported) {
      int blkend = length & -8;

      Vector256<int> carry_epi = Vector256.Create(0);
      unsafe {
        fixed(int* p_self = self) {
          for (int i = 0; i < blkend; i += 8) {
            Vector256<int> val_epi = Vector256.Load(p_self + i);
            val_epi += Avx2.ShiftLeftLogical128BitLane(val_epi, 4);
            val_epi += Avx2.ShiftLeftLogical128BitLane(val_epi, 8);
            val_epi += Avx2.Shuffle(Avx2.Permute2x128(val_epi, val_epi, 0x08), 0xFF);
            Vector256.Store(val_epi + carry_epi, p_self + i);
            carry_epi += Avx2.PermuteVar8x32(val_epi, Vector256.Create(7));
          }
          if (blkend < length) {
            Vector256<int> mask =
                Vector256.LessThan(Vector256<int>.Indices, Vector256.Create(length - blkend));
            Vector256<int> val_epi = Avx2.MaskLoad(p_self + blkend, mask);
            val_epi += Avx2.ShiftLeftLogical128BitLane(val_epi, 4);
            val_epi += Avx2.ShiftLeftLogical128BitLane(val_epi, 8);
            val_epi += Avx2.Shuffle(Avx2.Permute2x128(val_epi, val_epi, 0x08), 0xFF);
            Avx2.MaskStore(p_self + blkend, mask, val_epi + carry_epi);
          }
          return;
        }
      }
    }
  }
#endif

  [Benchmark]
  public int PrefixSumInPlaceAvx2ScalarTail() {
    Array.Copy(template_, work_, N);
    Avx2PrefixSumScalarTail(work_);
    return work_[N - 1];
  }

  static void Avx2PrefixSumScalarTail(Span<int> self) {
    int length = self.Length;
    int carry  = 0;
    int start  = 0;
    if (Avx2.IsSupported) {
      start = length & -8;
      if (start == 0) goto scalar_tail;

      Vector256<int> carry_epi = Vector256.Create(0);
      unsafe {
        fixed(int* p_self = self) {
          for (int i = 0; i < start; i += 8) {
            Vector256<int> val_epi = Vector256.Load(p_self + i);
            val_epi += Avx2.ShiftLeftLogical128BitLane(val_epi, 4);
            val_epi += Avx2.ShiftLeftLogical128BitLane(val_epi, 8);
            val_epi += Avx2.Shuffle(Avx2.Permute2x128(val_epi, val_epi, 0x08), 0xFF);
            Vector256.Store(val_epi + carry_epi, p_self + i);
            carry_epi += Avx2.PermuteVar8x32(val_epi, Vector256.Create(7));
          }
        }
      }
      carry = carry_epi.ToScalar();
    }
  scalar_tail:
    for (int i = start; i < self.Length; ++i) {
      carry += self[i];
      self[i] = carry;
    }
  }

  [Benchmark]
  public int PrefixSumInPlaceAvx2Cascade() {
    Array.Copy(template_, work_, N);
    Avx2PrefixSumCascade(work_);
    return work_[N - 1];
  }

  static void Avx2PrefixSumCascade(Span<int> self) {
    int length = self.Length;
    int carry  = 0;
    int start  = 0;
    if (Avx2.IsSupported) {
      int blkend = length & -8;
      if (blkend == start) goto sse2;

      Vector256<int> carry_epi = Vector256.Create(0);
      unsafe {
        fixed(int* p_self = self) {
          for (int i = start; i < blkend; i += 8) {
            Vector256<int> val_epi = Vector256.Load(p_self + i);
            val_epi += Avx2.ShiftLeftLogical128BitLane(val_epi, 4);
            val_epi += Avx2.ShiftLeftLogical128BitLane(val_epi, 8);
            val_epi += Avx2.Shuffle(Avx2.Permute2x128(val_epi, val_epi, 0x08), 0xFF);
            Vector256.Store(val_epi + carry_epi, p_self + i);
            carry_epi += Avx2.PermuteVar8x32(val_epi, Vector256.Create(7));
          }
        }
      }
      carry = carry_epi.ToScalar();
      start = blkend;
    }
  sse2:
    if (Sse2.IsSupported) {
      int blkend = length & -4;
      if (blkend == start) goto scalar_tail;

      Vector128<int> carry_epi = Vector128.Create(0);
      unsafe {
        fixed(int* p_self = self) {
          for (int i = start; i < blkend; i += 4) {
            Vector128<int> val_epi = Vector128.Load(p_self + i);
            val_epi += Sse2.ShiftLeftLogical128BitLane(val_epi, 4);
            val_epi += Sse2.ShiftLeftLogical128BitLane(val_epi, 8);
            val_epi += carry_epi;
            Vector128.Store(val_epi, p_self + i);
            carry_epi = Sse2.Shuffle(val_epi, 0xFF);
          }
        }
      }
      carry = carry_epi.ToScalar();
      start = blkend;
    }
  scalar_tail:
    for (int i = start; i < self.Length; ++i) {
      carry += self[i];
      self[i] = carry;
    }
  }
}
}
