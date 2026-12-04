using System;
using System.Collections.Generic;
using MMOR.NET.Collections;
using Xunit;

namespace MMOR.NET.Utilities {
/*
 * Pins the historical (pre-221ee77) behaviour of SafeGetFlag.
 *
 * Old contract: the exact key wins; otherwise the first entry whose key is a *submask* of the
 * queried flag wins (`flag.HasFlag(key)`), i.e. every bit of the key must be present in the
 * query; finally the default key is used. An entry that merely *overlaps* the query must never
 * be picked. FrozenFlagDictionary implements the same submask rule through
 * CollectionUtils.FirstSubmask, so it doubles as the oracle. Its zero key must be registered
 * last, which is why every dictionary here ends with Tri.None.
 */
public partial class BitFlaggingTest {
  [Flags]
  public enum Tri {
    None = 0,
    A    = 1,
    B    = 2,
    C    = 4,
    AB   = A | B,
    All  = -1,
  }

  static Dictionary<Tri, int> Dict(params(Tri, int)[] entries) {
    Dictionary<Tri, int> dict = new(entries.Length);
    foreach ((Tri key, int value) in entries) dict.Add(key, value);
    return dict;
  }

  static FrozenFlagDictionary<Tri, int> Freeze(params(Tri, int)[] entries) {
    KeyValuePair<Tri, int>[] source = new KeyValuePair<Tri, int>[entries.Length];
    for (int i = 0; i < entries.Length; ++i) {
      (Tri key, int value) = entries[i];
      source[i]            = new KeyValuePair<Tri, int>(key, value);
    }
    return FrozenFlagDictionary.Create<Tri, int>(source);
  }

  static void AssertAgrees(IReadOnlyDictionary<Tri, int> dict,
      FrozenFlagDictionary<Tri, int> frozen, params Tri[] queries) {
    foreach (Tri query in queries) Assert.Equal(frozen[query], dict.SafeGetFlag(query));
  }

  [Fact]
  public void SafeGetFlag_ExactKey_WinsOverOverlappingCompositeEntry() {
    Dictionary<Tri, int> dict = Dict((Tri.AB, 30), (Tri.A, 10), (Tri.None, 7));
    Assert.Equal(10, dict.SafeGetFlag(Tri.A));
    Assert.Equal(30, dict.SafeGetFlag(Tri.AB));
  }

  /*
   * The regression: an overlap test (EnumOps.ContainsFlag's `... != 0`) returns the AB entry for
   * a single-bit query. HasFlag semantics reject AB because it is not fully contained in A or B.
   */
  [Fact]
  public void SafeGetFlag_CompositeEntry_DoesNotMatchPartialOverlap() {
    Dictionary<Tri, int> dict = Dict((Tri.AB, 30), (Tri.None, 7));
    Assert.Equal(7, dict.SafeGetFlag(Tri.A));
    Assert.Equal(7, dict.SafeGetFlag(Tri.B));
  }

  [Fact]
  public void SafeGetFlag_CompositeEntry_MatchesWhenFullyContained() {
    Dictionary<Tri, int> dict = Dict((Tri.AB, 30), (Tri.None, 7));
    Assert.Equal(30, dict.SafeGetFlag(Tri.AB | Tri.C));
  }

  /* `All = -1` is only a submask of the full mask, never of an individual flag. */
  [Fact]
  public void SafeGetFlag_AllBitsEntry_DoesNotMatchSingleBitQuery() {
    Dictionary<Tri, int> dict = Dict((Tri.All, 99), (Tri.None, 0));
    Assert.Equal(0, dict.SafeGetFlag(Tri.A));
    Assert.Equal(0, dict.SafeGetFlag(Tri.B));
    Assert.Equal(99, dict.SafeGetFlag(Tri.All));
  }

  /* The zero key is only selected when the query itself is zero (not merely for any query). */
  [Fact]
  public void SafeGetFlag_ZeroEntry_IsOnlyFallbackForZeroQuery() {
    Dictionary<Tri, int> dict = Dict((Tri.A, 10), (Tri.AB, 30), (Tri.None, 7));
    Assert.Equal(7, dict.SafeGetFlag(Tri.None));
    Assert.Equal(7, dict.SafeGetFlag(Tri.B));
  }

  /* Single-bit flags are unaffected by the semantics change; guard the untouched path. */
  [Fact]
  public void SafeGetFlag_SingleBitFallback_IsUnchanged() {
    Dictionary<Tri, int> dict = Dict((Tri.A, 10), (Tri.None, 0));
    Assert.Equal(10, dict.SafeGetFlag(Tri.A | Tri.B));
  }

  [Fact]
  public void SafeGetFlag_AgreesWithFrozenFlagDictionary_ForEveryQuery() {
    (Tri key, int value)[] entries = {
      (Tri.A, 10),
      (Tri.B, 20),
      (Tri.AB, 30),
      (Tri.All, 99),
      (Tri.None, -1),
    };
    Dictionary<Tri, int> dict             = Dict(entries);
    FrozenFlagDictionary<Tri, int> frozen = Freeze(entries);

    AssertAgrees(dict, frozen, Tri.None, Tri.A, Tri.B, Tri.C, Tri.AB, Tri.A | Tri.C, Tri.B | Tri.C,
        Tri.AB | Tri.C, Tri.All);
  }

  [Fact]
  public void SafeGetFlag_AgreesWithFrozenFlagDictionary_AcrossInsertionOrders() {
    (Tri key, int value)[][] orders = {
      new[] {(Tri.AB, 30), (Tri.A, 10), (Tri.B, 20), (Tri.None, 7)},
      new[] {(Tri.AB, 30), (Tri.B, 20), (Tri.A, 10), (Tri.None, 7)},
    };

    foreach ((Tri key, int value)[] entries in orders) {
      Dictionary<Tri, int> dict             = Dict(entries);
      FrozenFlagDictionary<Tri, int> frozen = Freeze(entries);
      AssertAgrees(dict, frozen, Tri.None, Tri.A, Tri.B, Tri.C, Tri.AB, Tri.A | Tri.C,
          Tri.B | Tri.C, Tri.AB | Tri.C, Tri.All);
    }
  }
}
}
