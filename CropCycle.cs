using System;

namespace Arboriculteur
{
    internal static class CropCycle
    {
        internal const int Finished = -1;
        internal const float SeedlingScale = 0.55f;

        internal static int ReadyMask(int count) => (1 << count) - 1;

        internal static bool CanPick(int mask, int slot) =>
            mask > 0 && slot >= 0 && slot < 3 && (mask & (1 << slot)) != 0;

        internal static int Pick(int mask, int slot) => mask & ~(1 << slot);

        internal static long TimeLeft(long due, long now, long pausedAt) =>
            Math.Max(0, due - (pausedAt > 0 ? pausedAt : now));

        internal static long Resume(long due, long now, long pausedAt) =>
            now + TimeLeft(due, now, pausedAt);

        internal static float GrowthScale(long due, long duration, long now, long pausedAt)
        {
            if (due == 0)
                return SeedlingScale;

            float progress = Math.Max(0f, 1f - (float)TimeLeft(due, now, pausedAt) / duration);
            float easedProgress = progress * (0.85f + 0.15f * progress);
            return SeedlingScale + (1f - SeedlingScale) * easedProgress;
        }
    }
}
