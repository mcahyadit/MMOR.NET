// C# Port of github:komrad36/popcount

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MMOR.Roslyn;

#if !NETSTANDARD
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;
#endif

namespace MMOR.NET.Bits {
public static partial class BitOps {
  [TypeMarshalOverload(typeof(Vector<ulong>), typeof(Vector<long>), typeof(Vector),
      nameof(Vector.AsVectorUInt64))]
  public static Vector<ulong> PopcntEpi64(this Vector<ulong> value) {
#if !NETSTANDARD
    if (Vector512<ulong>.IsSupported && Vector<ulong>.Count == Vector512<ulong>.Count) {
      return PopcntEpi64(value.AsVector512()).AsVector();
    } else if (Vector256<ulong>.IsSupported && Vector<ulong>.Count == Vector256<ulong>.Count) {
      return PopcntEpi64(value.AsVector256()).AsVector();
    } else if (Vector128<ulong>.IsSupported && Vector<ulong>.Count == Vector128<ulong>.Count) {
      return PopcntEpi64(value.AsVector128()).AsVector();
    }
#endif
    Span<Vector<ulong>> tmp = MemoryMarshal.CreateSpan(ref value, 1);
    Span<ulong> result      = MemoryMarshal.Cast<Vector<ulong>, ulong>(tmp);
    for (int i = 0; i < result.Length; ++i) {
      result[i] = (ulong)BitOperations.PopCount(result[i]);
    }
    return new Vector<ulong>(result);
  }

#if !NETSTANDARD
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  [TypeMarshalOverload(typeof(Vector512<ulong>), typeof(Vector512<long>), typeof(Vector512),
      nameof(Vector512.AsUInt64))]
  public static Vector512<ulong> PopcntEpi64(this Vector512<ulong> value) {
    if (Avx512BW.IsSupported) {
      Vector512<byte> lut = Vector512.Create(Vector256.Create(kPopcntByteLut, kPopcntByteLut),
          Vector256.Create(kPopcntByteLut, kPopcntByteLut));
      Vector512<byte> m   = Vector512.Create((byte)0x0F);

      Vector512<byte> lo = value.AsByte() & m;
      // NOTE: operator Vector256<T>.ShiftRight does not lower into Avx2 ins in dotnet-8
      Vector512<byte> hi = Avx512F.ShiftRightLogical(value, 4).AsByte() & m;

      Vector512<byte> cnt = Avx512BW.Shuffle(lut, lo) + Avx512BW.Shuffle(lut, hi);
      return Avx512BW.SumAbsoluteDifferences(cnt, Vector512<byte>.Zero).AsUInt64();
    }
    Vector512<ulong> c1 = Vector512.Create(0x5555555555555555ul);
    Vector512<ulong> c2 = Vector512.Create(0x3333333333333333ul);
    Vector512<ulong> c3 = Vector512.Create(0x0F0F0F0F0F0F0F0Ful);

    value -= (value >> 1) & c1;
    value = (value & c2) + ((value >> 2) & c2);
    value = (value + (value >> 4)) & c3;
    value += value >> 8;
    value += value >> 16;
    value += value >> 32;
    return value & Vector512.Create(0x7Ful);
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  [TypeMarshalOverload(typeof(Vector256<ulong>), typeof(Vector256<long>), typeof(Vector256),
      nameof(Vector256.AsUInt64))]
  public static Vector256<ulong> PopcntEpi64(this Vector256<ulong> value) {
    if (Avx2.IsSupported) {
      Vector256<byte> lut = Vector256.Create(kPopcntByteLut, kPopcntByteLut);
      Vector256<byte> m   = Vector256.Create((byte)0x0F);

      Vector256<byte> lo = value.AsByte() & m;
      // NOTE: operator Vector256<T>.ShiftRight does not lower into Avx2 ins in dotnet-8
      Vector256<byte> hi = Avx2.ShiftRightLogical(value, 4).AsByte() & m;

      Vector256<byte> cnt = Avx2.Shuffle(lut, lo) + Avx2.Shuffle(lut, hi);
      return Avx2.SumAbsoluteDifferences(cnt, Vector256<byte>.Zero).AsUInt64();
    }
    Vector256<ulong> c1 = Vector256.Create(0x5555555555555555ul);
    Vector256<ulong> c2 = Vector256.Create(0x3333333333333333ul);
    Vector256<ulong> c3 = Vector256.Create(0x0F0F0F0F0F0F0F0Ful);

    value -= (value >> 1) & c1;
    value = (value & c2) + ((value >> 2) & c2);
    value = (value + (value >> 4)) & c3;
    value += value >> 8;
    value += value >> 16;
    value += value >> 32;
    return value & Vector256.Create(0x7Ful);
  }

  public static readonly Vector128<byte> kPopcntByteLut =
      Vector128.Create((byte)0, 1, 1, 2, 1, 2, 2, 3, 1, 2, 2, 3, 2, 3, 3, 4);

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  [TypeMarshalOverload(typeof(Vector128<ulong>), typeof(Vector128<long>), typeof(Vector128),
      nameof(Vector128.AsUInt64))]
  public static Vector128<ulong> PopcntEpi64(this Vector128<ulong> value) {
    if (AdvSimd.IsSupported) {
      Vector128<byte> cnt = AdvSimd.PopCount(value.AsByte());
      return AdvSimd.AddPairwiseWidening(
          AdvSimd.AddPairwiseWidening(AdvSimd.AddPairwiseWidening(cnt)));
    }
    if (Ssse3.IsSupported) {
      Vector128<byte> lut = kPopcntByteLut;
      Vector128<byte> m   = Vector128.Create((byte)0x0F);

      Vector128<byte> lo = value.AsByte() & m;
      // NOTE: operator Vector128<T>.ShiftRight does not lower into Sse2 ins in dotnet-8
      Vector128<byte> hi = Sse2.ShiftRightLogical(value, 4).AsByte() & m;

      Vector128<byte> cnt = Ssse3.Shuffle(lut, lo) + Ssse3.Shuffle(lut, hi);
      return Sse2.SumAbsoluteDifferences(cnt, Vector128<byte>.Zero).AsUInt64();
    }
    Vector128<ulong> c1 = Vector128.Create(0x5555555555555555ul);
    Vector128<ulong> c2 = Vector128.Create(0x3333333333333333ul);
    Vector128<ulong> c3 = Vector128.Create(0x0F0F0F0F0F0F0F0Ful);

    value -= (value >> 1) & c1;
    value = (value & c2) + ((value >> 2) & c2);
    value = (value + (value >> 4)) & c3;
    value += value >> 8;
    value += value >> 16;
    value += value >> 32;
    return value & Vector128.Create(0x7Ful);
  }
#endif
}
}
