using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.Contracts;
using System.Runtime.InteropServices;
using MMOR.Roslyn;

#if !NETSTANDARD
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;
#endif

namespace MMOR.NET.Collections {
public static partial class CollectionUtils {
  [TypeMarshalOverload(typeof(ReadOnlySpan<>), typeof(List<>), typeof(CollectionsMarshal),
      nameof(CollectionsMarshal.AsSpan))]
  [TypeMarshalOverload(typeof(ReadOnlySpan<>), typeof(ImmutableArray<>), typeof(ImmutableArray<>),
      "AsSpan()")]
  public static void PrefixSumInPlace(this Span<int> self) {
    int length = self.Length;

    int start = 0;
    int carry = 0;

#if !NETSTANDARD
#if NET9_0_OR_GREATER
    if (AdvSimd.Arm64.IsSupported) {
      int length_epi = length / 16;
      start          = length & -16;
      if (start == 0) goto scalar_tail;

      unsafe {
        fixed(int* p_self = self) {
          // https://lemire.me/blog/2026/03/08/prefix-sums-at-tens-of-gigabytes-per-second-with-arm-neon
          Vector128<int> prev = Vector128.Create(0);
          for (int i = 0; i < length_epi; ++i) {
            (Vector128<int> v0, Vector128<int> v1, Vector128<int> v2, Vector128<int> v3) =
                AdvSimd.Arm64.Load4xVector128AndUnzip(p_self + i * 16);

            v1 += v0;
            v2 += v1;
            v3 += v2;

            Vector128<int> off = AdvSimd.ExtractVector128(Vector128.Create(0), v3, 3);
            Vector128<int> ps  = v3 + off;

            off = AdvSimd.ExtractVector128(Vector128.Create(0), ps, 2);
            ps += off;
            ps += prev;
            prev = Vector128.Create(ps[3]);

            Vector128<int> add = AdvSimd.ExtractVector128(prev, ps, 3);

            v0 += add;
            v1 += add;
            v2 += add;
            v3 += add;

            AdvSimd.Arm64.StoreVectorAndZip(p_self + i * 16, (v0, v1, v2, v3));
          }
        }
      }
    }

#if NET10_0_OR_GREATER
    // TODO:
    // if (Avx512F.IsSupported) {
    //   int blkend = length & -16;
    //
    //   Vector512<int> carry_epi = Vector256.Create(0);
    //   unsafe {
    //     fixed(int* p_self = self) {
    //       for (int i = 0; i < blkend; i += 16) {
    //         Vector512<int> val_epi = Vector512.Load(p_self + i);
    //         val_epi += Avx512F.AlignRight32(val_epi, Vector512<int>.Zero, 16 - 1);
    //         val_epi += Avx512F.AlignRight32(val_epi, Vector512<int>.Zero, 16 - 2);
    //         val_epi += Avx512F.AlignRight32(val_epi, Vector512<int>.Zero, 16 - 4);
    //         val_epi += Avx512F.AlignRight32(val_epi, Vector512<int>.Zero, 16 - 8);
    //         Vector512.Store(val_epi + carry_epi, p_self + i);
    //         carry += Avx512F.PermuteVar16x32(val_epi, Vector512.Create(15));
    //       }
    //       if (blkend < length) {
    //         Vector512<int> mask =
    //             Vector512.LessThan(Vector512<int>.Indices, Vector512.Create(length - blkend));
    //         Vector512<int> val_epi = Avx512F.MaskLoad(p_self + blkend, mask,
    //         Vector512<int>.Zero); val_epi += Avx512F.AlignRight32(val_epi, Vector512<int>.Zero,
    //         16 - 1); val_epi += Avx512F.AlignRight32(val_epi, Vector512<int>.Zero, 16 - 2);
    //         val_epi += Avx512F.AlignRight32(val_epi, Vector512<int>.Zero, 16 - 4);
    //         val_epi += Avx512F.AlignRight32(val_epi, Vector512<int>.Zero, 16 - 8);
    //         Avx512F.MaskStore(p_self + blkend, mask, val_epi + carry_epi);
    //       }
    //     }
    //   }
    //   return;
    // }
#endif

    // NOTE:
    // Avx2 doesn't seem to be able to outperform
    // ..Sse2 enough that it's worth running
    // ..kept here as reference
    if (false && Avx2.IsSupported) {
      int blkend               = length & -8;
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
#endif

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
#endif
    for (int i = start; i < length; ++i) {
      carry += self[i];
      self[i] = carry;
    }
  }

  [Pure]
  [TypeMarshalOverload(typeof(ReadOnlySpan<>), typeof(List<>), typeof(CollectionsMarshal),
      nameof(CollectionsMarshal.AsSpan))]
  [TypeMarshalOverload(typeof(ReadOnlySpan<>), typeof(ImmutableArray<>), typeof(ImmutableArray<>),
      "AsSpan()")]
  public static int[] PrefixSum(this ReadOnlySpan<int> source) {
    int[] result = new int[source.Length];
    source.CopyTo(result);
    PrefixSumInPlace(result);
    return result;
  }
}
}
