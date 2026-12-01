using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace Arboriculteur
{
    internal static class CropPlacement
    {
        private static readonly int CoverLayers = LayerMask.GetMask("Default", "static_solid",
            "Default_small", "piece", "terrain", "vehicle");
        private static readonly int TerrainLayer = LayerMask.GetMask("terrain");
        private static readonly RaycastHit[] RoofHits = new RaycastHit[16];
        private static readonly RaycastHit[] FloorHits = new RaycastHit[8];

        private static readonly AccessTools.FieldRef<Player, GameObject> Ghost =
            AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");
        private static readonly Action<Player, bool> UpdateGhost = AccessTools.MethodDelegate<Action<Player, bool>>(
            AccessTools.Method(typeof(Player), "UpdatePlacementGhost"));
        private static readonly Action<Player, bool> SetGhostValid = AccessTools.MethodDelegate<Action<Player, bool>>(
            AccessTools.Method(typeof(Player), "SetPlacementGhostValid"));

        internal static string SiteProblem(CropSpec spec, Vector3 position)
        {
            if (spec.IsMushroom)
            {
                bool inInterior = Character.InInterior(position);
                if (inInterior && !InMushroomCave(position))
                    return Plugin.Text(
                        "Choisis une grotte d’ours ou de troll.", "Choose a bear or troll cave.");

                if (!inInterior && !HasStoneShelter(position + Vector3.up * 0.35f))
                    return Plugin.Text("Abri de pierre requis.", "Stone shelter required.");
                return HasGround(position, CoverLayers) ? null : Plugin.Text(
                    "Une surface ferme est requise.", "A solid surface is required.");
            }

            Heightmap ground = Heightmap.FindHeightmap(position);
            if (!ground || Character.InInterior(position) || !HasGround(position, TerrainLayer))
                return Plugin.Text("Ce pied doit être planté en pleine terre.", "Plant this crop in the ground.");

            if (position.y < ZoneSystem.instance.m_waterLevel - 0.05f)
                return Plugin.Text("Le pied est sous l’eau.", "The plant is underwater.");

            if (spec.Habitat == Habitat.OpenSoil && Cover.IsUnderRoof(position + Vector3.up * 0.55f))
                return Plugin.Text("Ce pied a besoin de pousser à ciel ouvert.", "This plant needs open sky.");

            Heightmap.Biome biome = ground.GetBiome(position);
            if (spec.Habitat == Habitat.Ashlands && (biome != Heightmap.Biome.AshLands || ground.IsLava(position, 0.5f)))
                return Plugin.Text("Sol des Ashlands hors lave requis.", "Ashlands soil outside lava required.");
            if (spec.Habitat == Habitat.Cold && biome != Heightmap.Biome.Mountain && biome != Heightmap.Biome.DeepNorth)
                return Plugin.Text("Terrain des Montagnes ou du Grand Nord requis.", "Mountain or Deep North ground required.");

            return null;
        }

        private static bool HasGround(Vector3 position, int mask)
        {
            int hits = Physics.RaycastNonAlloc(position + Vector3.up * 0.1f, Vector3.down,
                FloorHits, 0.35f, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                RaycastHit hit = FloorHits[i];
                if (hit.normal.y >= 0.5f && hit.collider && !hit.collider.GetComponentInParent<PlantedCrop>())
                    return true;
            }
            return false;
        }

        private static bool HasStoneShelter(Vector3 point)
        {
            Cover.GetCoverForPoint(point, out float cover, out bool roof, 0.25f);
            if (!roof || cover < 0.8f)
                return false;

            int hits = Physics.SphereCastNonAlloc(point, 0.1f, Vector3.up, RoofHits, 100f,
                CoverLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                Collider collider = RoofHits[i].collider;
                if (!collider || collider.CompareTag("leaky"))
                    continue;

                var structure = collider.GetComponentInParent<WearNTear>();
                if (!structure)
                    continue;

                switch (structure.m_materialType)
                {
                    case WearNTear.MaterialType.Stone:
                    case WearNTear.MaterialType.Marble:
                    case WearNTear.MaterialType.Ashstone:
                        return true;
                }
            }
            return false;
        }

        private static bool InMushroomCave(Vector3 position)
        {
            if (!Character.InInterior(position))
                return false;
            Location location = Location.GetZoneLocation(position);
            if (!location)
                return false;
            string name = Utils.GetPrefabName(location.gameObject);
            return name == "BearCave" || name == "TrollCave02";
        }

        private static string SpacingProblem(CropSpec spec, Vector3 position)
        {
            foreach (PlantedCrop neighbour in PlantedCrop.ActiveCrops)
            {
                Vector3 delta = neighbour.transform.position - position;
                float spacing = Mathf.Max(spec.Spacing, neighbour.Spec.Spacing);
                if (Mathf.Abs(delta.y) <= 0.6f && delta.x * delta.x + delta.z * delta.z < spacing * spacing)
                    return Plugin.Text("Trop près d’un autre pied.", "Too close to another crop.");
            }
            return null;
        }

        private static string Problem(PlantedCrop ghost)
        {
            CropSpec spec = ghost.Spec;
            Vector3 position = ghost.transform.position;
            return BossProblem(spec) ?? SiteProblem(spec, position) ?? SpacingProblem(spec, position);
        }

        private static string BossProblem(CropSpec spec) => ZoneSystem.instance && ZoneSystem.instance.GetGlobalKey(spec.Key)
            ? null
            : Plugin.Text($"Boss à vaincre dans ce monde : {spec.Boss}.", $"Defeat {spec.Boss} in this world.");

        [HarmonyPatch(typeof(Hud), "SetupPieceInfo")]
        private static class ShowBossInCultivator
        {
            private static void Postfix(Hud __instance, Piece piece)
            {
                if (!piece || !piece.TryGetComponent(out PlantedCrop crop))
                    return;
                string problem = BossProblem(crop.Spec);
                if (problem != null)
                    __instance.m_pieceDescription.text += "\n" + problem;
            }
        }

        [HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
        private static class ValidatePreview
        {
            private static void Postfix(Player __instance, GameObject ___m_placementGhost, ref Player.PlacementStatus ___m_placementStatus)
            {
                if (___m_placementStatus != Player.PlacementStatus.Valid || !___m_placementGhost ||
                    !___m_placementGhost.TryGetComponent(out PlantedCrop crop) || Problem(crop) == null)
                    return;

                ___m_placementStatus = Player.PlacementStatus.Invalid;
                SetGhostValid(__instance, false);
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var noBuild = AccessTools.Method(typeof(Location), nameof(Location.IsInsideNoBuildLocation));
                var check = AccessTools.Method(typeof(CropPlacement), nameof(IsNoBuildLocation));
                foreach (CodeInstruction instruction in instructions)
                {
                    if (instruction.Calls(noBuild))
                    {
                        var loadPlayer = new CodeInstruction(OpCodes.Ldarg_0);
                        loadPlayer.labels.AddRange(instruction.labels);
                        instruction.labels.Clear();
                        yield return loadPlayer;
                        instruction.operand = check;
                    }
                    yield return instruction;
                }
            }
        }

        private static bool IsNoBuildLocation(Vector3 position, Player player)
        {
            var ghost = Ghost(player);
            if (ghost && ghost.TryGetComponent(out PlantedCrop crop) && crop.Spec.IsMushroom && InMushroomCave(position))
                return false;
            return Location.IsInsideNoBuildLocation(position);
        }

        [HarmonyPatch(typeof(Player), nameof(Player.TryPlacePiece))]
        private static class ExplainRejectedPlacement
        {
            private static bool Prefix(Player __instance, Piece piece, ref bool __result)
            {
                if (!piece.TryGetComponent(out PlantedCrop _))
                    return true;

                UpdateGhost(__instance, true);
                GameObject ghost = Ghost(__instance);
                Player.PlacementStatus status = __instance.GetPlacementStatus();
                if (!ghost || !ghost.TryGetComponent(out PlantedCrop crop) ||
                    status != Player.PlacementStatus.Valid && status != Player.PlacementStatus.Invalid &&
                    status != Player.PlacementStatus.NeedDirt && status != Player.PlacementStatus.WrongBiome)
                    return true;

                string problem = Problem(crop);
                if (problem == null)
                    return true;

                __instance.Message(MessageHud.MessageType.Center, problem);
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(Player), "RemovePiece")]
        private static class Uproot
        {
            private static bool Prefix(Player __instance, PieceTable ___m_buildPieces, ref bool __result)
            {
                if (!Plugin.IsCultivator(___m_buildPieces))
                    return true;

                Piece piece = __instance.GetHoveringPiece();
                if (piece && piece.TryGetComponent(out PlantedCrop crop))
                {
                    __result = crop.RequestUproot();
                    return false;
                }
                return Plugin.NativeCultivatorRemoval;
            }
        }
    }
}
