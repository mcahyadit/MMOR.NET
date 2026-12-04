using System;
using System.Numerics;
using System.Runtime.Intrinsics;
using Xunit;

namespace MMOR.NET.Bits {
using Random = System.Random;
public partial class BitOpsTest {
  [Theory]
  [InlineData(0u, 0u)]
  [InlineData(1u, 1u)]
  [InlineData(2u, 1u)]
  [InlineData(3u, 2u)]
  [InlineData(0x0Fu, 4u)]
  [InlineData(0xF0u, 4u)]
  [InlineData(0xAAu, 4u)]
  [InlineData(0x55u, 4u)]
  [InlineData(0xFFu, 8u)]
  [InlineData(0x80000000u, 1u)]
  [InlineData(0x7FFFFFFFu, 31u)]
  [InlineData(0xDEADBEEFu, 24u)]
  [InlineData(uint.MaxValue, 32u)]
  public void PopcntEpi32_KnownValues_AllWidths(uint value, uint expected) {
    uint[] lanes = new uint[16];
    Array.Fill(lanes, value);

    Vector<uint> result_vector = BitOps.PopcntEpi32(new Vector<uint>(lanes));
    for (int i = 0; i < Vector<uint>.Count; ++i) {
      Assert.Equal(expected, result_vector[i]);
    }

    Vector128<uint> result_128 = BitOps.PopcntEpi32(Vector128.Create(lanes));
    for (int i = 0; i < Vector128<uint>.Count; ++i) {
      Assert.Equal(expected, result_128[i]);
    }

    Vector256<uint> result_256 = BitOps.PopcntEpi32(Vector256.Create(lanes));
    for (int i = 0; i < Vector256<uint>.Count; ++i) {
      Assert.Equal(expected, result_256[i]);
    }

    Vector512<uint> result_512 = BitOps.PopcntEpi32(Vector512.Create(lanes));
    for (int i = 0; i < Vector512<uint>.Count; ++i) {
      Assert.Equal(expected, result_512[i]);
    }
  }

  [Fact]
  public void PopcntEpi32_Vector_MatchesScalarReference() {
    Random rng = new(0x32);
    for (int iter = 0; iter < 512; ++iter) {
      uint[] lanes = new uint[Vector<uint>.Count];
      for (int i = 0; i < lanes.Length; ++i) {
        lanes[i] = rng.NextU32();
      }

      Vector<uint> result = BitOps.PopcntEpi32(new Vector<uint>(lanes));
      uint[] expected     = PopcountReference32(lanes);
      for (int i = 0; i < lanes.Length; ++i) {
        Assert.Equal(expected[i], result[i]);
      }
    }
  }

  [Fact]
  public void PopcntEpi32_Vector128_MatchesScalarReference() {
    Random rng = new(0x132);
    for (int iter = 0; iter < 512; ++iter) {
      uint[] lanes = new uint[Vector128<uint>.Count];
      for (int i = 0; i < lanes.Length; ++i) {
        lanes[i] = rng.NextU32();
      }

      Vector128<uint> result = BitOps.PopcntEpi32(Vector128.Create(lanes));
      uint[] expected        = PopcountReference32(lanes);
      for (int i = 0; i < lanes.Length; ++i) {
        Assert.Equal(expected[i], result[i]);
      }
    }
  }

  [Fact]
  public void PopcntEpi32_Vector256_MatchesScalarReference() {
    Random rng = new(0x232);
    for (int iter = 0; iter < 512; ++iter) {
      uint[] lanes = new uint[Vector256<uint>.Count];
      for (int i = 0; i < lanes.Length; ++i) {
        lanes[i] = rng.NextU32();
      }

      Vector256<uint> result = BitOps.PopcntEpi32(Vector256.Create(lanes));
      uint[] expected        = PopcountReference32(lanes);
      for (int i = 0; i < lanes.Length; ++i) {
        Assert.Equal(expected[i], result[i]);
      }
    }
  }

  [Fact]
  public void PopcntEpi32_Vector512_MatchesScalarReference() {
    Random rng = new(0x332);
    for (int iter = 0; iter < 512; ++iter) {
      uint[] lanes = new uint[Vector512<uint>.Count];
      for (int i = 0; i < lanes.Length; ++i) {
        lanes[i] = rng.NextU32();
      }

      Vector512<uint> result = BitOps.PopcntEpi32(Vector512.Create(lanes));
      uint[] expected        = PopcountReference32(lanes);
      for (int i = 0; i < lanes.Length; ++i) {
        Assert.Equal(expected[i], result[i]);
      }
    }
  }

  [Fact]
  public void PopcntEpi32_LanesAreIndependent() {
    uint[] lanes = new uint[16];
    for (int lane = 0; lane < lanes.Length; ++lane) {
      Array.Clear(lanes);
      lanes[lane]     = uint.MaxValue;
      uint[] expected = PopcountReference32(lanes);

      Vector512<uint> result_512 = BitOps.PopcntEpi32(Vector512.Create(lanes));
      for (int i = 0; i < lanes.Length; ++i) {
        Assert.Equal(expected[i], result_512[i]);
      }

      Vector256<uint> result_256 = BitOps.PopcntEpi32(Vector256.Create(lanes.AsSpan(0, 8)));
      for (int i = 0; i < Vector256<uint>.Count; ++i) {
        Assert.Equal(expected[i], result_256[i]);
      }

      Vector128<uint> result_128 = BitOps.PopcntEpi32(Vector128.Create(lanes.AsSpan(0, 4)));
      for (int i = 0; i < Vector128<uint>.Count; ++i) {
        Assert.Equal(expected[i], result_128[i]);
      }

      Vector<uint> result_vector =
          BitOps.PopcntEpi32(new Vector<uint>(lanes.AsSpan(0, Vector<uint>.Count)));
      for (int i = 0; i < Vector<uint>.Count; ++i) {
        Assert.Equal(expected[i], result_vector[i]);
      }
    }
  }
}
}
