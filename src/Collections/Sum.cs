using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using System.Runtime.InteropServices;
using MMOR.NET.Mathematics;
using MMOR.Roslyn;

#if NET10_0_OR_GREATER
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
#endif

namespace MMOR.NET.Collections {
public static partial class CollectionUtils {
  [TypeMarshalOverload(typeof(ReadOnlySpan<>), typeof(List<>), typeof(CollectionsMarshal),
      nameof(CollectionsMarshal.AsSpan))]
  [TypeMarshalOverload(typeof(ReadOnlySpan<>), typeof(ImmutableArray<>), typeof(ImmutableArray<>),
      "AsSpan()")]
  public static ulong Sum(this ReadOnlySpan<ulong> self) {
    int length = self.Length;
    int start  = 0;

    ulong result = 0;
#if NET10_0_OR_GREATER
    if (Avx512F.IsSupported) {
      start = length & -Vector512<ulong>.Count;
      unsafe {
        Vector512<ulong> result_epi = Vector512.Create((ulong)0);
        fixed(ulong* p_self = self) {
          for (int i = 0; i < start; i += Vector512<ulong>.Count) {
            result_epi += Vector512.Load(p_self + i);
          }
          if (start < length) {
            result_epi += Avx512F.MaskLoad(p_self + start,
                Vector512.LessThan(Vector512<ulong>.Indices,
                    Vector512.Create((ulong)(length - start))),
                Vector512<ulong>.Zero);
          }
          return Vector512.Sum(result_epi);
        }
      }
    }
    if (Avx2.IsSupported) {
      start = length & -Vector256<ulong>.Count;
      unsafe {
        Vector256<ulong> result_epi = Vector256.Create((ulong)0);
        fixed(ulong* p_self = self) {
          for (int i = 0; i < start; i += Vector256<ulong>.Count) {
            result_epi += Vector256.Load(p_self + i);
          }
          if (start < length) {
            result_epi += Avx2.MaskLoad(p_self + start,  //
                Vector256.LessThan(Vector256<ulong>.Indices,
                    Vector256.Create((ulong)(length - start))));
          }
          return Vector256.Sum(result_epi);
        }
      }
    }
#endif
    if (Vector.IsHardwareAccelerated) {
      start = length & -Vector<ulong>.Count;
      if (start == 0) goto scalar_tail;

      Vector<ulong> result_epi             = Vector<ulong>.Zero;
      ReadOnlySpan<Vector<ulong>> self_epi = self.AsVectorSpan();

      int length_epi = self_epi.Length;
      for (int i = 0; i < length_epi; ++i) {
        result_epi += self_epi[i];
      }
      result = MathExt.SumElements(result_epi);
    }
  scalar_tail:
    for (int i = start; i < length; ++i) {
      result += self[i];
    }
    return result;
  }
}
}
