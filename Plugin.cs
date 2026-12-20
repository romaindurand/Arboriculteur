using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace Arboriculteur
{
    [BepInPlugin(Guid, "Arboriculteur", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Guid = "fr.romaindurand.arboriculteur";
        internal const string Version = "1.0.6";
        private static readonly Action<Player> UpdateKnownRecipes = AccessTools.MethodDelegate<Action<Player>>(
            AccessTools.Method(typeof(Player), "UpdateKnownRecipesList"));
        private static readonly Action<Player> UpdateAvailablePieces = AccessTools.MethodDelegate<Action<Player>>(
            AccessTools.Method(typeof(Player), "UpdateAvailablePiecesList"));
        private static readonly GameObject[] CropPrefabs = new GameObject[Catalog.Crops.Length];
        private static Plugin instance;
        private Harmony harmony;
        private static GameObject templates;
        private static ZNetScene cropScene;
        private static PieceTable cultivator;
        private static bool nativeRemoval;
        private static bool cultivatorNeedsRefresh;

        private void Awake()
        {
            instance = this;
            harmony = new Harmony(Guid);
            harmony.PatchAll();
            Logger.LogInfo($"Arboriculteur {Version} loaded.");
        }

        private void OnDestroy()
        {
            RestoreCultivator();
            harmony?.UnpatchSelf();
        }

        private void Update()
        {
            if (cultivatorNeedsRefresh)
                RefreshCultivator();
        }

        internal static bool IsCultivator(PieceTable table) => cultivator && table == cultivator;

        internal static bool NativeCultivatorRemoval => nativeRemoval;

        internal static string Text(string french, string english) =>
            Localization.instance?.GetSelectedLanguage() == "French" ? french : english;

        internal static string Localize(string text) => Localization.instance?.Localize(text) ?? text;

        [HarmonyPatch(typeof(ZNetScene), "Awake")]
        private static class RegisterCrops
        {
            private static void Postfix(ZNetScene __instance, Dictionary<int, GameObject> ___m_namedPrefabs)
            {
                RestoreCultivator();

                cultivator = __instance.GetPrefab("Cultivator")?.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_buildPieces;
                if (!cultivator)
                {
                    instance.Logger.LogError("Cultivator piece table is missing.");
                    return;
                }

                cultivator.m_pieces.RemoveAll(piece => !piece || piece.name.StartsWith("Arboriculteur_", System.StringComparison.Ordinal));
                nativeRemoval = cultivator.m_canRemovePieces;
                cultivator.m_canRemovePieces = true;
                cropScene = __instance;

                templates = new GameObject("Arboriculteur crop prefabs");
                templates.transform.SetParent(__instance.transform, false);
                templates.SetActive(false);

                var sowingEffect = cultivator.m_pieces.Find(piece => piece.name == "cultivate_v2")?.GetComponent<Piece>().m_placeEffect;
                int registered = 0;
                for (int index = 0; index < Catalog.Crops.Length; index++)
                {
                    CropSpec spec = Catalog.Crops[index];
                    Pickable wild = __instance.GetPrefab(spec.Source)?.GetComponent<Pickable>();
                    if (!wild || !wild.m_itemPrefab || !wild.m_itemPrefab.TryGetComponent(out ItemDrop item))
                    {
                        instance.Logger.LogError($"Missing wild crop or harvest item: {spec.Source}");
                        continue;
                    }

                    GameObject prefab = MakePrefab(index, wild, item, sowingEffect);
                    ___m_namedPrefabs.Add(prefab.name.GetStableHashCode(), prefab);
                    __instance.m_prefabs.Add(prefab);
                    CropPrefabs[index] = prefab;
                    registered++;
                }
                RefreshCultivator();
                instance.Logger.LogInfo($"Registered {registered}/{Catalog.Crops.Length} Arboriculteur crops.");
            }
        }

        [HarmonyPatch]
        private static class RefreshOnWorldKeysChanged
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(ZoneSystem), "GlobalKeyAdd");
                yield return AccessTools.Method(typeof(ZoneSystem), "GlobalKeyRemove");
                yield return AccessTools.Method(typeof(ZoneSystem), "ClearGlobalKeys");
            }

            // The client replaces its keys in a batch. Read them after the batch completes.
            private static void Postfix() => cultivatorNeedsRefresh = true;
        }

        private static void RefreshCultivator()
        {
            cultivatorNeedsRefresh = false;
            if (!cultivator)
                return;

            bool recipesChanged = false;
            for (int index = 0; index < CropPrefabs.Length; index++)
            {
                GameObject prefab = CropPrefabs[index];
                if (!prefab)
                    continue;

                if (!Catalog.Crops[index].IsUnlocked)
                    recipesChanged |= cultivator.m_pieces.Remove(prefab);
                else if (!cultivator.m_pieces.Contains(prefab))
                {
                    cultivator.m_pieces.Add(prefab);
                    recipesChanged = true;
                }
            }

            Player player = Player.m_localPlayer;
            if (!recipesChanged || !player)
                return;

            bool usingCultivator = IsCultivator(player.GetBuildTool());
            Piece selected = usingCultivator ? player.GetSelectedPiece() : null;
            UpdateKnownRecipes(player);
            if (!usingCultivator)
                return;

            UpdateAvailablePieces(player);
            if (selected && selected != player.GetSelectedPiece() &&
                cultivator.GetPieceIndex(selected, out Vector2Int selection, out Piece.PieceCategory category) &&
                category == cultivator.GetSelectedCategory())
                player.SetSelectedPiece(selection);
        }

        [HarmonyPatch(typeof(ZNetScene), "OnDestroy")]
        private static class RestoreCultivatorOnExit
        {
            private static void Prefix(ZNetScene __instance)
            {
                if (cropScene == __instance)
                    RestoreCultivator();
            }
        }

        private static void RestoreCultivator()
        {
            if (cultivator)
            {
                cultivator.m_canRemovePieces = nativeRemoval;
                cultivator.m_pieces.RemoveAll(piece => !piece || piece.name.StartsWith("Arboriculteur_", System.StringComparison.Ordinal));
            }
            if (templates)
                Destroy(templates);

            Array.Clear(CropPrefabs, 0, CropPrefabs.Length);
            cultivatorNeedsRefresh = false;
            cropScene = null;
            cultivator = null;
            templates = null;
        }

        private static GameObject MakePrefab(int index, Pickable wild, ItemDrop item, EffectList sowingEffect)
        {
            CropSpec spec = Catalog.Crops[index];
            var prefab = new GameObject("Arboriculteur_" + spec.Source);
            prefab.transform.SetParent(templates.transform, false);
            var view = prefab.AddComponent<ZNetView>();
            view.m_persistent = true;
            prefab.AddComponent<Destructible>();

            var piece = prefab.AddComponent<Piece>();
            piece.m_name = item.m_itemData.m_shared.m_name;
            piece.m_description = item.m_itemData.m_shared.m_description;
            piece.m_icon = item.m_itemData.GetIcon();
            piece.m_category = Piece.PieceCategory.Misc;
            piece.m_enabled = true;
            piece.m_randomTarget = false;
            piece.m_allowedInDungeons = spec.IsMushroom;
            piece.m_allowedInDeepSnow = spec.Habitat == Habitat.Cold || spec.IsMushroom;
            piece.m_groundOnly = !spec.IsMushroom;
            piece.m_clipGround = true;
            piece.m_noInWater = true;
            piece.m_canBeRemoved = false;
            piece.m_canRotate = !spec.IsMushroom;
            piece.m_resources = new[]
            {
                new Piece.Requirement { m_resItem = item, m_amount = spec.Cost, m_recover = false }
            };
            if (sowingEffect != null)
                piece.m_placeEffect = sowingEffect;

            var crop = prefab.AddComponent<PlantedCrop>();
            crop.CropIndex = index;
            crop.HarvestItem = item;
            crop.HarvestEffect = wild.m_pickEffector;
            crop.Targets = new CropTarget[spec.IsMushroom ? 3 : 1];

            crop.Targets[0] = CreateTarget(crop, wild, 0, Vector3.zero);
            if (spec.IsMushroom)
            {
                crop.Targets[1] = CreateTarget(crop, wild, 1, new Vector3(0.26f, 0f, 0.09f));
                crop.Targets[2] = CreateTarget(crop, wild, 2, new Vector3(-0.15f, 0f, 0.25f));
                crop.Targets[1].gameObject.SetActive(false);
                crop.Targets[2].gameObject.SetActive(false);
            }
            return prefab;
        }

        private static CropTarget CreateTarget(PlantedCrop crop, Pickable wild, int slot, Vector3 offset)
        {
            var targetObject = new GameObject($"Pick {slot + 1}") { layer = LayerMask.NameToLayer("piece") };
            // Valheim's roof checks must ignore the crop's interaction collider.
            targetObject.tag = "leaky";
            targetObject.transform.SetParent(crop.transform, false);
            targetObject.transform.localPosition = offset;
            var target = targetObject.AddComponent<CropTarget>();
            target.Crop = crop;
            target.Slot = slot;

            GameObject visual = Instantiate(wild.gameObject, targetObject.transform, false);
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Pickable clonedPickable = visual.GetComponent<Pickable>();
            target.Visual = visual.transform;
            if (crop.Spec.IsBush && clonedPickable.m_hideWhenPicked != visual)
                target.Fruit = clonedPickable.m_hideWhenPicked;
            target.Visual.localScale = Vector3.one * CropCycle.SeedlingScale;
            if (target.Fruit)
                target.Fruit.SetActive(false);

            foreach (var behaviour in visual.GetComponentsInChildren<MonoBehaviour>(true))
                DestroyImmediate(behaviour);
            foreach (var collider in visual.GetComponentsInChildren<Collider>(true))
                DestroyImmediate(collider);
            foreach (var body in visual.GetComponentsInChildren<Rigidbody>(true))
                DestroyImmediate(body);

            var hitbox = targetObject.AddComponent<BoxCollider>();
            float height = crop.Spec.IsBush ? 0.75f : 0.32f;
            float width = crop.Spec.IsBush ? 0.65f : crop.Spec.IsMushroom ? 0.18f : 0.32f;
            hitbox.center = Vector3.up * (height / 2);
            hitbox.size = new Vector3(width, height, width);
            return target;
        }
    }
}
