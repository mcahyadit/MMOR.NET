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
  [TypeMarshalOverload(typeof(Vector<uint>), typeof(Vector<int>), typeof(Vector),
      nameof(Vector.AsVectorUInt32))]
  public static Vector<uint> PopcntEpi32(this Vector<uint> value) {
#if !NETSTANDARD
    if (Vector512<uint>.IsSupported && Vector<uint>.Count == Vector512<uint>.Count) {
      return PopcntEpi32(value.AsVector512()).AsVector();
    } else if (Vector256<uint>.IsSupported && Vector<uint>.Count == Vector256<uint>.Count) {
      return PopcntEpi32(value.AsVector256()).AsVector();
    } else if (Vector128<uint>.IsSupported && Vector<uint>.Count == Vector128<uint>.Count) {
      return PopcntEpi32(value.AsVector128()).AsVector();
    }
#endif
    Span<Vector<uint>> tmp = MemoryMarshal.CreateSpan(ref value, 1);
    Span<uint> result      = MemoryMarshal.Cast<Vector<uint>, uint>(tmp);
    for (int i = 0; i < result.Length; ++i) {
      result[i] = (uint)BitOperations.PopCount(result[i]);
    }
    return new Vector<uint>(result);
  }

#if !NETSTANDARD
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  [TypeMarshalOverload(typeof(Vector512<uint>), typeof(Vector512<int>), typeof(Vector512),
      nameof(Vector512.AsUInt32))]
  public static Vector512<uint> PopcntEpi32(this Vector512<uint> value) {
    if (Avx512BW.IsSupported) {
      Vector512<byte> lut = Vector512.Create(Vector256.Create(kPopcntByteLut, kPopcntByteLut),
          Vector256.Create(kPopcntByteLut, kPopcntByteLut));
      Vector512<byte> m   = Vector512.Create((byte)0x0F);

      Vector512<byte> lo = value.AsByte() & m;
      Vector512<byte> hi = (value >> 4).AsByte() & m;

      Vector512<byte> cnt    = Avx512BW.Shuffle(lut, lo) + Avx512BW.Shuffle(lut, hi);
      Vector512<short> pairs = Avx512BW.MultiplyAddAdjacent(cnt, Vector512<sbyte>.One);
      return Avx512BW.MultiplyAddAdjacent(pairs, Vector512<short>.One).AsUInt32();
    }
    Vector512<uint> c1 = Vector512.Create(0x55555555u);
    Vector512<uint> c2 = Vector512.Create(0x33333333u);
    Vector512<uint> c3 = Vector512.Create(0x0F0F0F0Fu);

    value -= (value >> 1) & c1;
    value = (value & c2) + ((value >> 2) & c2);
    value = (value + (value >> 4)) & c3;
    value += value >> 8;
    value += value >> 16;
    return value & Vector512.Create(0x7Fu);
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  [TypeMarshalOverload(typeof(Vector256<uint>), typeof(Vector256<int>), typeof(Vector256),
      nameof(Vector256.AsUInt32))]
  public static Vector256<uint> PopcntEpi32(this Vector256<uint> value) {
    if (Avx2.IsSupported) {
      Vector256<byte> lut = Vector256.Create(kPopcntByteLut, kPopcntByteLut);
      Vector256<byte> m   = Vector256.Create((byte)0x0F);

      Vector256<byte> lo = value.AsByte() & m;
      Vector256<byte> hi = (value >> 4).AsByte() & m;

      Vector256<byte> cnt    = Avx2.Shuffle(lut, lo) + Avx2.Shuffle(lut, hi);
      Vector256<short> pairs = Avx2.MultiplyAddAdjacent(cnt, Vector256<sbyte>.One);
      return Avx2.MultiplyAddAdjacent(pairs, Vector256<short>.One).AsUInt32();
    }
    Vector256<uint> c1 = Vector256.Create(0x55555555u);
    Vector256<uint> c2 = Vector256.Create(0x33333333u);
    Vector256<uint> c3 = Vector256.Create(0x0F0F0F0Fu);

    value -= (value >> 1) & c1;
    value = (value & c2) + ((value >> 2) & c2);
    value = (value + (value >> 4)) & c3;
    value += value >> 8;
    value += value >> 16;
    return value & Vector256.Create(0x7Fu);
  }

  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  [TypeMarshalOverload(typeof(Vector128<uint>), typeof(Vector128<int>), typeof(Vector128),
      nameof(Vector128.AsUInt32))]
  public static Vector128<uint> PopcntEpi32(this Vector128<uint> value) {
    if (AdvSimd.IsSupported) {
      Vector128<byte> cnt = AdvSimd.PopCount(value.AsByte());
      return AdvSimd.AddPairwiseWidening(AdvSimd.AddPairwiseWidening(cnt));
    }
    if (Ssse3.IsSupported) {
      Vector128<byte> lut = kPopcntByteLut;
      Vector128<byte> m   = Vector128.Create((byte)0x0F);

      Vector128<byte> lo = value.AsByte() & m;
      Vector128<byte> hi = (value >> 4).AsByte() & m;

      Vector128<byte> cnt    = Ssse3.Shuffle(lut, lo) + Ssse3.Shuffle(lut, hi);
      Vector128<short> pairs = Ssse3.MultiplyAddAdjacent(cnt, Vector128<sbyte>.One);
      return Sse2.MultiplyAddAdjacent(pairs, Vector128<short>.One).AsUInt32();
    }
    Vector128<uint> c1 = Vector128.Create(0x55555555u);
    Vector128<uint> c2 = Vector128.Create(0x33333333u);
    Vector128<uint> c3 = Vector128.Create(0x0F0F0F0Fu);

    value -= (value >> 1) & c1;
    value = (value & c2) + ((value >> 2) & c2);
    value = (value + (value >> 4)) & c3;
    value += value >> 8;
    value += value >> 16;
    return value & Vector128.Create(0x7Fu);
  }
#endif
}
}
