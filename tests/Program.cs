using System;
using Arboriculteur;

static void Equal<T>(T expected, T actual)
{
    if (!Equals(expected, actual))
        throw new Exception($"Expected {expected}, got {actual}");
}

for (int count = 1; count <= 3; count++)
{
    int remaining = CropCycle.ReadyMask(count);
    for (int slot = 0; slot < count; slot++)
    {
        Equal(true, CropCycle.CanPick(remaining, slot));
        remaining = CropCycle.Pick(remaining, slot);
        Equal(false, CropCycle.CanPick(remaining, slot));
    }
    Equal(0, remaining);
}

int partial = CropCycle.Pick(CropCycle.ReadyMask(3), 1);
Equal(true, CropCycle.CanPick(partial, 0));
Equal(false, CropCycle.CanPick(partial, 1));
Equal(true, CropCycle.CanPick(partial, 2));
Equal(false, CropCycle.CanPick(partial, -1));
Equal(false, CropCycle.CanPick(partial, 3));
Equal(false, CropCycle.CanPick(CropCycle.Finished, 0));

Equal(50L, CropCycle.TimeLeft(100, 50, 0));
Equal(40L, CropCycle.TimeLeft(100, 500, 60));
Equal(0L, CropCycle.TimeLeft(100, 110, 0));
Equal(540L, CropCycle.Resume(100, 500, 60));
Equal(500L, CropCycle.Resume(100, 500, 110));

Equal(CropCycle.SeedlingScale, CropCycle.GrowthScale(0, 100, 50, 0));
Equal(CropCycle.SeedlingScale, CropCycle.GrowthScale(100, 100, -10, 0));
Equal(1f, CropCycle.GrowthScale(100, 100, 110, 0));
float start = CropCycle.GrowthScale(100, 100, 0, 0);
float middle = CropCycle.GrowthScale(100, 100, 50, 0);
float end = CropCycle.GrowthScale(100, 100, 100, 0);
Equal(true, middle - start > 0);
Equal(true, end - middle > middle - start);
Equal(true, end - middle < 1.25f * (middle - start));
Equal(middle, CropCycle.GrowthScale(100, 100, 500, 50));
Equal(middle, CropCycle.GrowthScale(CropCycle.Resume(100, 500, 50), 100, 500, 0));
Console.WriteLine("Crop cycle checks passed.");
