using System;
using System.Numerics;

namespace MMOR.NET.Bits {
public partial class BitOpsTest {
  private static ulong[] PopcountReference(ReadOnlySpan<ulong> lanes) {
    ulong[] result = new ulong[lanes.Length];
    for (int i = 0; i < lanes.Length; ++i) {
      result[i] = (ulong)BitOperations.PopCount(lanes[i]);
    }
    return result;
  }
}
}
