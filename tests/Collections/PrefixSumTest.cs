using System;
using Xunit;
using Xunit.Sdk;

namespace MMOR.NET.Collections {
/**
 * <summary>
 *  Prefix-sum algorithms checked against a scalar oracle.
 * </summary>
 */
public class PrefixSumTest {
  [Theory]
  [MemberData(nameof(Cases))]
  public void PrefixSumInPlace_MatchesOracle(int[] values) {
    int[] expected = Oracle(values);
    int[] actual   = (int[])values.Clone();
    actual.AsSpan().PrefixSumInPlace();
    AssertEqual(values, expected, actual);
  }

  [Theory]
  [MemberData(nameof(Cases))]
  public void PrefixSum_MatchesOracle(int[] values) {
    int[] expected = Oracle(values);
    int[] actual   = CollectionUtils.PrefixSum(values);
    AssertEqual(values, expected, actual);

    // Source must remain unchanged.
    Assert.Equal(values, values);
  }

  [Theory]
  [MemberData(nameof(Cases))]
  public void PrefixSum_DoesNotMutateSource(int[] values) {
    int[] source = (int[])values.Clone();
    int[] before = (int[])source.Clone();
    _            = CollectionUtils.PrefixSum(source);
    Assert.Equal(before, source);
  }

  public static TheoryData<int[]> Cases() {
    TheoryData<int[]> data = [];

    data.Add([]);
    data.Add([0]);
    data.Add([1]);
    data.Add([-1]);
    data.Add([1, 2, 3, 4]);
    data.Add([5, -2, 7, -4, 3]);

    // Lengths around SIMD boundaries / tails.
    foreach (int n in new[] { 2, 3, 4, 5, 7, 8, 9, 15, 16, 17, 31, 32, 33, 63, 64, 65, 127, 128,
               129, 255, 256, 257 }) {
      data.Add(Sequential(n));
      data.Add(Alternating(n));
      data.Add(Constant(n, 1));
      data.Add(Constant(n, -1));
    }

    // Randomized cases with fixed seed.
    System.Random rng = new(20261216);
    foreach (int n in new[] { 1, 3, 4, 7, 8, 15, 16, 31, 32, 64, 127, 128, 255, 256, 1024, 1025 }) {
      data.Add(RandomValues(rng, n, -1000, 1000));
      data.Add(RandomValues(rng, n, int.MinValue / 1024, int.MaxValue / 1024));
    }

    // All zeros / mixed zeros.
    data.Add(new int[128]);
    int[] with_zeros = Sequential(64);
    for (int i = 0; i < with_zeros.Length; i += 3) with_zeros[i] = 0;
    data.Add(with_zeros);

    return data;
  }

  static int[] Oracle(int[] values) {
    int[] result = new int[values.Length];
    int carry    = 0;
    for (int i = 0; i < values.Length; ++i) {
      carry += values[i];
      result[i] = carry;
    }
    return result;
  }

  static void AssertEqual(int[] source, int[] expected, int[] actual) {
    if (expected.Length != actual.Length) {
      throw new XunitException(
          string.Format("Length mismatch for source {0}: expected {1}, got {2}", Dump(source),
              expected.Length, actual.Length));
    }
    for (int i = 0; i < expected.Length; ++i) {
      if (expected[i] != actual[i]) {
        throw new XunitException(
            string.Format("Mismatch at index {0} for source {1}: expected {2}, got {3}", i,
                Dump(source), Dump(expected), Dump(actual)));
      }
    }
  }

  static int[] Sequential(int n) {
    int[] values = new int[n];
    for (int i = 0; i < n; ++i) values[i] = i + 1;
    return values;
  }

  static int[] Alternating(int n) {
    int[] values = new int[n];
    for (int i = 0; i < n; ++i) values[i] = (i % 2 == 0) ? 1 : -1;
    return values;
  }

  static int[] Constant(int n, int value) {
    int[] values = new int[n];
    Array.Fill(values, value);
    return values;
  }

  static int[] RandomValues(System.Random rng, int n, int min_inclusive, int max_inclusive) {
    int[] values = new int[n];
    for (int i = 0; i < n; ++i) values[i] = rng.Next(min_inclusive, max_inclusive);
    return values;
  }

  static string Dump(int[] values) {
    if (values.Length <= 32) return "[" + string.Join(",", values) + "]";
    return string.Format("[len={0} head={1},{2},{3},{4} tail={5},{6},{7},{8}]", values.Length,
        values[0], values[1], values[2], values[3], values[^4], values[^3], values[^2], values[^1]);
  }
}
}
