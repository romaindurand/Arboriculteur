using System;

namespace Arboriculteur
{
    internal static class CropCycle
    {
        internal const int Finished = -1;

        internal static int ReadyMask(int count) => (1 << count) - 1;

        internal static bool CanPick(int mask, int slot) =>
            mask > 0 && slot >= 0 && slot < 3 && (mask & (1 << slot)) != 0;

        internal static int Pick(int mask, int slot) => mask & ~(1 << slot);

        internal static long TimeLeft(long due, long now, long pausedAt) =>
            Math.Max(0, due - (pausedAt > 0 ? pausedAt : now));

        internal static long Resume(long due, long now, long pausedAt) =>
            now + TimeLeft(due, now, pausedAt);
    }
}
