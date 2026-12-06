using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arboriculteur
{
    internal sealed class PlantedCrop : MonoBehaviour
    {
        internal static readonly HashSet<PlantedCrop> ActiveCrops = new HashSet<PlantedCrop>();

        private const string MaskKey = "arboriculteur.mask";
        private const string DueKey = "arboriculteur.due";
        private const string PauseKey = "arboriculteur.pause";
        private const string PickRpc = "Arboriculteur_Pick";
        private const string UprootRpc = "Arboriculteur_Uproot";

        public int CropIndex;
        public ItemDrop HarvestItem;
        public EffectList HarvestEffect;
        public CropTarget[] Targets;
        private ZNetView view;
        private int displayedMask = int.MinValue;

        internal CropSpec Spec => Catalog.Crops[CropIndex];

        private void Start()
        {
            view = GetComponent<ZNetView>();
            if (!view || !view.IsValid())
                return;

            view.Register<int>(PickRpc, OnPick);
            view.Register(UprootRpc, OnUproot);
            ActiveCrops.Add(this);
            ShowMask(view.GetZDO().GetInt(MaskKey));
            InvokeRepeating(nameof(Tick), UnityEngine.Random.Range(0.1f, 0.9f), 1f);
        }

        private void OnDestroy() => ActiveCrops.Remove(this);

        private void Tick()
        {
            if (!view.IsValid() || !ZNet.instance || !EnvMan.instance)
                return;

            ZDO zdo = view.GetZDO();
            if (view.IsOwner())
                UpdateGrowth(zdo, ZNet.instance.GetTime().Ticks);
            if (view.IsValid())
                ShowMask(zdo.GetInt(MaskKey));
        }

        private void UpdateGrowth(ZDO zdo, long now)
        {
            int mask = zdo.GetInt(MaskKey);
            if (mask == CropCycle.Finished)
            {
                view.Destroy();
                return;
            }

            long due = zdo.GetLong(DueKey);
            if (due == 0)
            {
                due = now + Days(Spec.FirstDays);
                zdo.Set(DueKey, due);
            }

            long paused = zdo.GetLong(PauseKey);
            if (CropPlacement.SiteProblem(Spec, transform.position) != null)
            {
                if (paused == 0)
                    zdo.Set(PauseKey, now);
                return;
            }

            if (paused > 0)
            {
                due = CropCycle.Resume(due, now, paused);
                zdo.Set(DueKey, due);
                zdo.Set(PauseKey, 0L);
            }

            if (mask == 0 && now >= due)
            {
                int count = Spec.IsMushroom ? UnityEngine.Random.Range(1, Targets.Length + 1) : 1;
                zdo.Set(MaskKey, CropCycle.ReadyMask(count));
            }
        }

        private void ShowMask(int mask)
        {
            if (mask == displayedMask)
                return;

            displayedMask = mask;
            for (int slot = 0; slot < Targets.Length; slot++)
            {
                bool ready = CropCycle.CanPick(mask, slot);
                Targets[slot].gameObject.SetActive(ready || slot == 0 && mask == 0);
                Targets[slot].SetMature(ready, Spec.IsBush);
            }
        }

        private static long Days(int days) => TimeSpan.FromSeconds(EnvMan.instance.m_dayLengthSec * days).Ticks;

        internal string HoverText(int slot)
        {
            if (!view || !view.IsValid() || !ZNet.instance || !EnvMan.instance)
                return string.Empty;

            ZDO zdo = view.GetZDO();
            bool paused = zdo.GetLong(PauseKey) > 0;
            int mask = zdo.GetInt(MaskKey);
            bool canHarvest = !paused && CropCycle.CanPick(mask, slot);
            string state;
            if (paused)
                state = Plugin.Text("En dormance", "Dormant");
            else if (canHarvest)
                state = Plugin.Text("Prêt à récolter", "Ready to harvest");
            else if (mask == 0)
                state = "$piece_plant_healthy";
            else
                return string.Empty;

            string text = $"{HarvestItem.m_itemData.m_shared.m_name} ( {state} )";
            if (canHarvest)
                text += "\n[<color=yellow><b>$KEY_Use</b></color>] $inventory_pickup";
            return Plugin.Localize(text);
        }

        internal bool RequestPick(int slot, Humanoid user, bool hold)
        {
            if (hold || !(user is Player) || !view || !view.IsValid())
                return false;
            ZDO zdo = view.GetZDO();
            if (!CropCycle.CanPick(zdo.GetInt(MaskKey), slot) || zdo.GetLong(PauseKey) != 0)
                return false;

            view.InvokeRPC(PickRpc, slot);
            return true;
        }

        internal bool RequestUproot()
        {
            if (!view || !view.IsValid() || !PrivateArea.CheckAccess(transform.position, 0f, true, false))
                return false;
            view.InvokeRPC(UprootRpc);
            return true;
        }

        private void OnPick(long sender, int slot)
        {
            if (!view.IsValid() || !view.IsOwner())
                return;

            ZDO zdo = view.GetZDO();
            int mask = zdo.GetInt(MaskKey);
            if (!CropCycle.CanPick(mask, slot) || CropPlacement.SiteProblem(Spec, transform.position) != null)
                return;

            Vector3 position = Targets[slot].transform.position;
            int remaining = CropCycle.Pick(mask, slot);
            if (remaining == 0 && !Spec.IsMushroom)
                zdo.Set(DueKey, ZNet.instance.GetTime().Ticks + Days(Spec.RegrowDays));
            zdo.Set(MaskKey, remaining == 0 && Spec.IsMushroom ? CropCycle.Finished : remaining);

            GameObject drop = Instantiate(HarvestItem.gameObject, position + Vector3.up * 0.22f, Quaternion.identity);
            drop.GetComponent<ItemDrop>().m_itemData.m_stack = Spec.Yield;
            HarvestEffect?.Create(position, Quaternion.identity);
            if (remaining == 0 && Spec.IsMushroom)
                view.Destroy();
            else
                ShowMask(remaining);
        }

        private void OnUproot(long sender)
        {
            if (!view.IsValid() || !view.IsOwner())
                return;
            view.GetZDO().Set(MaskKey, CropCycle.Finished);
            view.Destroy();
        }
    }

    internal sealed class CropTarget : MonoBehaviour, Hoverable, Interactable
    {
        public PlantedCrop Crop;
        public int Slot;
        public Transform Visual;
        public GameObject Fruit;

        internal void SetMature(bool mature, bool bush)
        {
            Visual.localScale = Vector3.one * (mature || bush ? 1f : 0.65f);
            if (Fruit)
                Fruit.SetActive(mature);
        }

        public string GetHoverName() => Plugin.Localize(Crop.HarvestItem.m_itemData.m_shared.m_name);

        public string GetHoverText() => Crop.HoverText(Slot);

        public float GetHoverOffset() => 0f;

        public bool Interact(Humanoid user, bool hold, bool alt) => Crop.RequestPick(Slot, user, hold);

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;
    }
}
