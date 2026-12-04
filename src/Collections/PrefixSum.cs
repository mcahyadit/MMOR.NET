using System;
using System.Runtime.InteropServices;

#if !NETSTANDARD
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
#endif

namespace MMOR.NET.Collections {
public static partial class CollectionUtils {
  public static void PrefixSumInPlace(this Span<int> self) {
    int length = self.Length;

    int start = 0;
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
  scalar_tail:
#endif

    int carry = 0;
    for (int i = start; i < length; ++i) {
      carry += self[i];
      self[i] = carry;
    }
  }

  public static int[] PrefixSum(this ReadOnlySpan<int> source) {
    int[] result = new int[source.Length];
    source.CopyTo(result);
    PrefixSumInPlace(result);
    return result;
  }
}
}
