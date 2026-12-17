using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using System.Runtime.InteropServices;
using MMOR.Roslyn;

#if !NETSTANDARD
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
#endif

namespace MMOR.NET.Collections {
public static partial class CollectionUtils {
  [TypeMarshalOverload(typeof(Span<>), typeof(List<>), typeof(CollectionsMarshal),
      nameof(CollectionsMarshal.AsSpan))]
  [TypeMarshalOverload(typeof(ReadOnlySpan<>), typeof(List<>), typeof(CollectionsMarshal),
      nameof(CollectionsMarshal.AsSpan))]
  [TypeMarshalOverload(typeof(ReadOnlySpan<>), typeof(ImmutableArray<>), typeof(ImmutableArray<>),
      "AsSpan()")]
  public static void SubAssign(this Span<ulong> self, ReadOnlySpan<ulong> other) {
    int length = self.Length;
    int start  = 0;

#if NET10_0_OR_GREATER
    if (Avx512F.IsSupported && length > 8) {
      unsafe {
        fixed(ulong* p_self = self, p_other = other) {
          int blklen = length & -Vector512<ulong>.Count;
          for (int i = 0; i < blklen; i += Vector512<ulong>.Count) {
            Vector512<ulong> self_epi = Vector512.Load(p_self + i);
            self_epi -= Vector512.Load(p_other + i);
            Vector512.Store(self_epi, p_self + i);
          }
          if (blklen < length) {
            Vector512<ulong> mask = Vector512.LessThan(Vector512<ulong>.Indices,
                Vector512.Create((ulong)(length - blklen)));
            Vector512<ulong> self_epi =
                Avx512F.MaskLoad(p_self + blklen, mask, Vector512.Create((ulong)0));
            self_epi -= Avx512F.MaskLoad(p_other + blklen, mask, Vector512.Create((ulong)0));
            Avx512F.MaskStore(p_self + blklen, mask, self_epi);
          }
          return;
        }
      }
    }
    if (Avx2.IsSupported) {
      unsafe {
        fixed(ulong* p_self = self, p_other = other) {
          int blklen = length & -Vector256<ulong>.Count;
          for (int i = 0; i < blklen; i += Vector256<ulong>.Count) {
            Vector256<ulong> self_epi = Vector256.Load(p_self + i);
            self_epi -= Vector256.Load(p_other + i);
            Vector256.Store(self_epi, p_self + i);
          }
          if (blklen < length) {
            Vector256<ulong> mask     = Vector256.LessThan(Vector256<ulong>.Indices,
                    Vector256.Create((ulong)(length - blklen)));
            Vector256<ulong> self_epi = Avx2.MaskLoad(p_self + blklen, mask);
            self_epi -= Avx2.MaskLoad(p_other + blklen, mask);
            Avx2.MaskStore(p_self + blklen, mask, self_epi);
          }
          return;
        }
      }
    }
#endif

    if (Vector.IsHardwareAccelerated) {
      start = length & -Vector<ulong>.Count;
      if (start == 0) goto scalar_tail;

      Span<Vector<ulong>> self_epi          = self.AsVectorSpan();
      ReadOnlySpan<Vector<ulong>> other_epi = other.AsVectorSpan();
      int length_epi                        = self_epi.Length;
      for (int i = 0; i < length_epi; ++i) {
        self_epi[i] -= other_epi[i];
      }
    }
  scalar_tail:
    for (int i = start; i < length; ++i) {
      self[i] -= other[i];
    }
  }

  [TypeMarshalOverload(typeof(Span<>), typeof(List<>), typeof(CollectionsMarshal),
      nameof(CollectionsMarshal.AsSpan))]
  public static void SubAssign(this Span<ulong> self, ulong value) {
    int length = self.Length;
    int start  = 0;

#if NET10_0_OR_GREATER
    if (Avx512F.IsSupported) {
      unsafe {
        fixed(ulong* p_self = self) {
          int blklen = length & -Vector512<ulong>.Count;
          for (int i = 0; i < blklen; i += Vector512<ulong>.Count) {
            Vector512<ulong> self_epi = Vector512.Load(p_self + i);
            self_epi -= Vector512.Create(value);
            Vector512.Store(self_epi, p_self + i);
          }
          if (blklen < length) {
            Vector512<ulong> mask = Vector512.LessThan(Vector512<ulong>.Indices,
                Vector512.Create((ulong)(length - blklen)));
            Vector512<ulong> self_epi =
                Avx512F.MaskLoad(p_self + blklen, mask, Vector512.Create((ulong)0));
            self_epi -= Vector512.Create(value);
            Avx512F.MaskStore(p_self + blklen, mask, self_epi);
          }
          return;
        }
      }
    }
    if (Avx2.IsSupported) {
      unsafe {
        fixed(ulong* p_self = self) {
          int blklen = length & -Vector256<ulong>.Count;
          for (int i = 0; i < blklen; i += Vector256<ulong>.Count) {
            Vector256<ulong> self_epi = Vector256.Load(p_self + i);
            self_epi -= Vector256.Create(value);
            Vector256.Store(self_epi, p_self + i);
          }
          if (blklen < length) {
            Vector256<ulong> mask     = Vector256.LessThan(Vector256<ulong>.Indices,
                    Vector256.Create((ulong)(length - blklen)));
            Vector256<ulong> self_epi = Avx2.MaskLoad(p_self + blklen, mask);
            self_epi -= Vector256.Create(value);
            Avx2.MaskStore(p_self + blklen, mask, self_epi);
          }
          return;
        }
      }
    }
#endif

    if (Vector.IsHardwareAccelerated) {
      start = length & -Vector<ulong>.Count;
      if (start == 0) goto scalar_tail;

      Span<Vector<ulong>> self_epi = self.AsVectorSpan();
      Vector<ulong> value_epi      = new(value);
      int length_epi               = self_epi.Length;
      for (int i = 0; i < length_epi; ++i) {
        self_epi[i] -= value_epi;
      }
    }
  scalar_tail:
    for (int i = start; i < length; ++i) {
      self[i] -= value;
    }
  }
}
}
