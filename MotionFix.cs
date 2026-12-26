// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 yuriyuri-unoffical
using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace RavenfieldMotionFix
{
    [BepInPlugin("local.ravenfield.motionfix", "Ravenfield Motion Fix", "1.1.0")]
    public sealed class MotionFix : BaseUnityPlugin
    {
        // Instance IDs are unique while a body is alive. Keep the reference too
        // so recycling an ID across maps never changes an unrelated vehicle.
        private sealed class Entry
        {
            public Rigidbody Body;
            public bool Owned;
            public bool Seen;
        }
        private readonly Dictionary<int, Entry> tracked = new Dictionary<int, Entry>();
        private readonly List<int> retired = new List<int>();
        private readonly HashSet<string> excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private ConfigEntry<bool> enabledInGame, spectatorOnly, infantry, vehiclesEnabled;
        private ConfigEntry<string> exclude;
        private float nextCheck;
        private int reported;

        internal bool FixInfantry
        {
            get { return enabledInGame.Value && infantry.Value && (!spectatorOnly.Value ||
               (GameManager.instance && GameManager.IsSpectating())); }
        }

        private void Awake()
        {
            enabledInGame = Config.Bind("Main", "Enabled", true, "Enable motion fixes.");
            spectatorOnly = Config.Bind("Main", "SpectatorOnly", false, "Apply only in spectator mode.");
            infantry = Config.Bind("Main", "Infantry", true,
                "Handle stale route starts for on-foot AI.");
            vehiclesEnabled = Config.Bind("Main", "Vehicles", true,
                "Interpolate mobile vehicles whose dynamic body has no interpolation.");
            exclude = Config.Bind("Main", "ExcludeVehicles", "",
                "Comma-separated exact vehicle names. Case is ignored.");
            ReadExclusions();
            exclude.SettingChanged += OnExclusionsChanged;
            try { Infantry.Install(this); }
            catch (Exception ex)
            {
                Logger.LogWarning("Infantry fix unavailable. Vehicle fix still active. " + ex);
            }
        }

        private void OnExclusionsChanged(object sender, EventArgs args)
        {
            ReadExclusions();
            nextCheck = 0f;
        }

        private void ReadExclusions()
        {
            excluded.Clear();
            foreach (string part in exclude.Value.Split(','))
            {
                string name = part.Trim();
                if (name.Length > 0) excluded.Add(name);
            }
        }

        private bool Excluded(Vehicle v)
        {
            if (excluded.Count == 0) return false;
            VehicleInfo info = v.vehicleInfo;
            if (info != null && excluded.Contains(info.name)) return true;
            string name = v.name;
            if (String.IsNullOrEmpty(name)) return false;
            const string suffix = "(Clone)";
            if (name.EndsWith(suffix, StringComparison.Ordinal))
                name = name.Substring(0, name.Length - suffix.Length).TrimEnd();
            return excluded.Contains(name);
        }

        private void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (now < nextCheck) return;
            nextCheck = now + 0.25f;
            var manager = ActorManager.instance;
            if (!enabledInGame.Value || !vehiclesEnabled.Value || !manager || !manager.isInitialized ||
                manager.vehicles == null || (spectatorOnly.Value &&
                (!GameManager.instance || !GameManager.IsSpectating())))
            {
                Restore();
                return;
            }
            foreach (var entry in tracked.Values) entry.Seen = false;
            var vehicles = manager.vehicles;
            for (int i = 0; i < vehicles.Count; ++i)
            {
                Vehicle v = vehicles[i];
                if (!v || v.dead || v.isTurret || !v.gameObject.activeInHierarchy) continue;
                Rigidbody rb = v.rigidbody;
                if (!rb || rb.isKinematic || Excluded(v)) continue;
                int id = rb.GetInstanceID();
                Entry entry;
                if (tracked.TryGetValue(id, out entry) && entry.Body == rb)
                {
                    entry.Seen = true;
                    // A script changed this mode. Yield until the vehicle leaves service.
                    if (rb.interpolation != RigidbodyInterpolation.Interpolate) entry.Owned = false;
                    continue;
                }
                if (rb.interpolation != RigidbodyInterpolation.None) continue;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                tracked[id] = new Entry { Body = rb, Owned = true, Seen = true };
                if (reported++ < 12) Logger.LogInfo("Interpolate: " + v.name + " (" + id + ")");
            }
            foreach (var pair in tracked)
            {
                if (pair.Value.Seen) continue;
                Release(pair.Value);
                retired.Add(pair.Key);
            }
            foreach (int id in retired) tracked.Remove(id);
            retired.Clear();
        }

        private static void Release(Entry entry)
        {
            if (entry.Owned && entry.Body && entry.Body.interpolation == RigidbodyInterpolation.Interpolate)
                entry.Body.interpolation = RigidbodyInterpolation.None;
        }

        private void Restore()
        {
            foreach (var entry in tracked.Values) Release(entry);
            tracked.Clear();
        }

        private void OnDisable() { Restore(); nextCheck = 0f; }
        private void OnDestroy()
        {
            Restore();
            if (exclude != null) exclude.SettingChanged -= OnExclusionsChanged;
            Infantry.Remove();
        }
    }
}
