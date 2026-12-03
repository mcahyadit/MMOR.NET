using System;
using System.Numerics;
using System.Runtime.Intrinsics;
using Xunit;

namespace MMOR.NET.Bits {
using Random = System.Random;
public partial class BitOpsTest {
  [Theory]
  [InlineData(0ul, 0ul)]
  [InlineData(1ul, 1ul)]
  [InlineData(2ul, 1ul)]
  [InlineData(3ul, 2ul)]
  [InlineData(0x0Ful, 4ul)]
  [InlineData(0xF0ul, 4ul)]
  [InlineData(0xAAul, 4ul)]
  [InlineData(0x55ul, 4ul)]
  [InlineData(0xFFul, 8ul)]
  [InlineData(0x8000000000000000ul, 1ul)]
  [InlineData(0x7FFFFFFFFFFFFFFFul, 63ul)]
  [InlineData(0xDEADBEEFCAFEBABEul, 46ul)]
  [InlineData(ulong.MaxValue, 64ul)]
  public void PopcntEpi64_KnownValues_AllWidths(ulong value, ulong expected) {
    ulong[] lanes = new ulong[8];
    Array.Fill(lanes, value);

    Vector<ulong> result_vector = BitOps.PopcntEpi64(new Vector<ulong>(lanes));
    for (int i = 0; i < Vector<ulong>.Count; ++i) {
      Assert.Equal(expected, result_vector[i]);
    }

    Vector128<ulong> result_128 = BitOps.PopcntEpi64(Vector128.Create(lanes));
    for (int i = 0; i < Vector128<ulong>.Count; ++i) {
      Assert.Equal(expected, result_128[i]);
    }

    Vector256<ulong> result_256 = BitOps.PopcntEpi64(Vector256.Create(lanes));
    for (int i = 0; i < Vector256<ulong>.Count; ++i) {
      Assert.Equal(expected, result_256[i]);
    }

    Vector512<ulong> result_512 = BitOps.PopcntEpi64(Vector512.Create(lanes));
    for (int i = 0; i < Vector512<ulong>.Count; ++i) {
      Assert.Equal(expected, result_512[i]);
    }
  }

  [Fact]
  public void PopcntEpi64_Vector_MatchesScalarReference() {
    Random rng = new(0x5EED);
    for (int iter = 0; iter < 512; ++iter) {
      ulong[] lanes = new ulong[Vector<ulong>.Count];
      for (int i = 0; i < lanes.Length; ++i) {
        lanes[i] = rng.NextU64();
      }

      Vector<ulong> result = BitOps.PopcntEpi64(new Vector<ulong>(lanes));
      ulong[] expected     = PopcountReference(lanes);
      for (int i = 0; i < lanes.Length; ++i) {
        Assert.Equal(expected[i], result[i]);
      }
    }
  }

  [Fact]
  public void PopcntEpi64_Vector128_MatchesScalarReference() {
    Random rng = new(0x128);
    for (int iter = 0; iter < 512; ++iter) {
      ulong[] lanes = new ulong[Vector128<ulong>.Count];
      for (int i = 0; i < lanes.Length; ++i) {
        lanes[i] = rng.NextU64();
      }

      Vector128<ulong> result = BitOps.PopcntEpi64(Vector128.Create(lanes));
      ulong[] expected        = PopcountReference(lanes);
      for (int i = 0; i < lanes.Length; ++i) {
        Assert.Equal(expected[i], result[i]);
      }
    }
  }

  [Fact]
  public void PopcntEpi64_Vector256_MatchesScalarReference() {
    Random rng = new(0x256);
    for (int iter = 0; iter < 512; ++iter) {
      ulong[] lanes = new ulong[Vector256<ulong>.Count];
      for (int i = 0; i < lanes.Length; ++i) {
        lanes[i] = rng.NextU64();
      }

      Vector256<ulong> result = BitOps.PopcntEpi64(Vector256.Create(lanes));
      ulong[] expected        = PopcountReference(lanes);
      for (int i = 0; i < lanes.Length; ++i) {
        Assert.Equal(expected[i], result[i]);
      }
    }
  }

  [Fact]
  public void PopcntEpi64_Vector512_MatchesScalarReference() {
    Random rng = new(0x512);
    for (int iter = 0; iter < 512; ++iter) {
      ulong[] lanes = new ulong[Vector512<ulong>.Count];
      for (int i = 0; i < lanes.Length; ++i) {
        lanes[i] = rng.NextU64();
      }

      Vector512<ulong> result = BitOps.PopcntEpi64(Vector512.Create(lanes));
      ulong[] expected        = PopcountReference(lanes);
      for (int i = 0; i < lanes.Length; ++i) {
        Assert.Equal(expected[i], result[i]);
      }
    }
  }

  [Fact]
  public void PopcntEpi64_LanesAreIndependent() {
    ulong[] lanes = new ulong[Vector512<ulong>.Count];
    for (int lane = 0; lane < lanes.Length; ++lane) {
      Array.Clear(lanes);
      lanes[lane]      = ulong.MaxValue;
      ulong[] expected = PopcountReference(lanes);

      Vector512<ulong> result_512 = BitOps.PopcntEpi64(Vector512.Create(lanes));
      for (int i = 0; i < lanes.Length; ++i) {
        Assert.Equal(expected[i], result_512[i]);
      }

      Vector256<ulong> result_256 = BitOps.PopcntEpi64(Vector256.Create(lanes.AsSpan(0, 4)));
      for (int i = 0; i < Vector256<ulong>.Count; ++i) {
        Assert.Equal(expected[i], result_256[i]);
      }

      Vector128<ulong> result_128 = BitOps.PopcntEpi64(Vector128.Create(lanes.AsSpan(0, 2)));
      for (int i = 0; i < Vector128<ulong>.Count; ++i) {
        Assert.Equal(expected[i], result_128[i]);
      }

      Vector<ulong> result_vector =
          BitOps.PopcntEpi64(new Vector<ulong>(lanes.AsSpan(0, Vector<ulong>.Count)));
      for (int i = 0; i < Vector<ulong>.Count; ++i) {
        Assert.Equal(expected[i], result_vector[i]);
      }
    }
  }
}
}
