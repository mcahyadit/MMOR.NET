using System;
using System.Numerics;

#if !NETSTANDARD
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
#endif

namespace MMOR.NET.Collections {

public static partial class CollectionUtils {
  public static uint HorizontalBitwiseOr(this Vector<uint> self) {
#if !NETSTANDARD
    if (Vector<uint>.Count == Vector512<uint>.Count)
      return self.AsVector512().HorizontalBitwiseOr();
    else if (Vector<uint>.Count == Vector256<uint>.Count)
      return self.AsVector256().HorizontalBitwiseOr();
    else if (Vector<uint>.Count == Vector128<uint>.Count)
      return self.AsVector128().HorizontalBitwiseOr();
#endif

    uint result = self[0];
    for (int i = 1; i < Vector<uint>.Count; ++i) {
      result |= self[i];
    }
    return result;
  }

  public static ulong HorizontalBitwiseOr(this Vector<ulong> self) {
#if !NETSTANDARD
    if (Vector<ulong>.Count == Vector512<ulong>.Count)
      return self.AsVector512().HorizontalBitwiseOr();
    else if (Vector<ulong>.Count == Vector256<ulong>.Count)
      return self.AsVector256().HorizontalBitwiseOr();
    else if (Vector<ulong>.Count == Vector128<ulong>.Count)
      return self.AsVector128().HorizontalBitwiseOr();
#endif

    ulong result = self[0];
    for (int i = 1; i < Vector<ulong>.Count; ++i) {
      result |= self[i];
    }
    return result;
  }

#if !NETSTANDARD
  public static uint HorizontalBitwiseOr(this Vector512<uint> self) {
    return HorizontalBitwiseOr(Vector256.BitwiseOr(self.GetUpper(), self.GetLower()));
  }
  public static uint HorizontalBitwiseOr(this Vector256<uint> self) {
    return HorizontalBitwiseOr(Vector128.BitwiseOr(self.GetUpper(), self.GetLower()));
  }

  public static uint HorizontalBitwiseOr(this Vector128<uint> self) {
    Vector128<uint> vpshuf = Sse2.Shuffle(self, (1 << 6) | (0 << 4) | (3 << 2) | 2);
    self                   = Vector128.BitwiseOr(self, vpshuf);
    vpshuf                 = Sse2.Shuffle(self, (2 << 6) | (3 << 4) | (0 << 2) | 1);
    self                   = Vector128.BitwiseOr(self, vpshuf);
    return self.ToScalar();
  }

  public static ulong HorizontalBitwiseOr(this Vector512<ulong> self) {
    return HorizontalBitwiseOr(Vector256.BitwiseOr(self.GetUpper(), self.GetLower()));
  }
  public static ulong HorizontalBitwiseOr(this Vector256<ulong> self) {
    return HorizontalBitwiseOr(Vector128.BitwiseOr(self.GetUpper(), self.GetLower()));
  }

  public static ulong HorizontalBitwiseOr(this Vector128<ulong> self) {
    if (!Sse2.IsSupported) throw new NotSupportedException();
    self = Vector128.BitwiseOr(self, Sse2.UnpackHigh(self, self));
    return self.ToScalar();
  }
#endif
}
}
