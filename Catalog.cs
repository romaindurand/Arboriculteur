namespace Arboriculteur
{
    internal enum Habitat
    {
        Soil,
        OpenSoil,
        StoneShelter,
        Ashlands,
        Cold
    }

    internal sealed class CropSpec
    {
        internal CropSpec(string source, string boss, GlobalKeys key, Habitat habitat, float spacing,
            int cost, int yield, int firstDays, int regrowDays)
        {
            Source = source;
            Boss = boss;
            Key = key;
            Habitat = habitat;
            Spacing = spacing;
            Cost = cost;
            Yield = yield;
            FirstDays = firstDays;
            RegrowDays = regrowDays;
        }

        internal string Source { get; }
        internal string Boss { get; }
        internal GlobalKeys Key { get; }
        internal Habitat Habitat { get; }
        internal float Spacing { get; }
        internal int Cost { get; }
        internal int Yield { get; }
        internal int FirstDays { get; }
        internal int RegrowDays { get; }
        internal bool IsMushroom => Habitat == Habitat.StoneShelter;
        internal bool IsBush => Source.EndsWith("Bush", System.StringComparison.Ordinal);
        internal bool IsUnlocked => ZoneSystem.instance && ZoneSystem.instance.GetGlobalKey(Key);
    }

    internal static class Catalog
    {
        internal static readonly CropSpec[] Crops =
        {
            new CropSpec("RaspberryBush", "Eikthyr", GlobalKeys.defeated_eikthyr, Habitat.OpenSoil, 1.5f, 3, 2, 3, 4),
            new CropSpec("Pickable_Mushroom", "Eikthyr", GlobalKeys.defeated_eikthyr, Habitat.StoneShelter, 0.8f, 1, 1, 2, 0),
            new CropSpec("Pickable_Dandelion", "Eikthyr", GlobalKeys.defeated_eikthyr, Habitat.Soil, 0.6f, 2, 1, 2, 2),
            new CropSpec("BlueberryBush", "The Elder", GlobalKeys.defeated_gdking, Habitat.Soil, 1.5f, 3, 2, 3, 4),
            new CropSpec("Pickable_Mushroom_yellow", "The Elder", GlobalKeys.defeated_gdking, Habitat.StoneShelter, 0.8f, 1, 1, 3, 0),
            new CropSpec("Pickable_Thistle", "The Elder", GlobalKeys.defeated_gdking, Habitat.Soil, 0.8f, 2, 1, 3, 3),
            new CropSpec("CloudberryBush", "Yagluth", GlobalKeys.defeated_goblinking, Habitat.OpenSoil, 1.2f, 3, 2, 3, 4),
            new CropSpec("Pickable_Fiddlehead", "Fader", GlobalKeys.defeated_fader, Habitat.Ashlands, 1f, 2, 1, 3, 3),
            new CropSpec("Pickable_SmokePuff", "Fader", GlobalKeys.defeated_fader, Habitat.StoneShelter, 0.8f, 1, 1, 3, 0),
            new CropSpec("LingonberryBush", "Kall Fimbulbringer", GlobalKeys.defeated_frozenking, Habitat.Cold, 1.2f, 3, 2, 4, 5)
        };
    }
}
