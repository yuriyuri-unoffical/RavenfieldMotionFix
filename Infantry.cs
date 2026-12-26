// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 yuriyuri-unoffical
// Harmony patch for on-foot AI when a new route begins just behind the runner.
using System;
using HarmonyLib;
using UnityEngine;

namespace RavenfieldMotionFix
{
    internal static class Infantry
    {
        private static MotionFix owner;
        private static Harmony patcher;
        private const string Key = "local.ravenfield.motionfix.infantry";

        internal static void Install(MotionFix instance)
        {
            var method = AccessTools.Method(typeof(AiActorController), "GetWaypointDelta", Type.EmptyTypes);
            var index = AccessTools.Field(typeof(AiActorController), "waypoint");
            var avoiding = AccessTools.Field(typeof(AiActorController), "isOnAvoidancePath");
            if (method == null || method.ReturnType != typeof(Vector3) ||
                index == null || index.FieldType != typeof(int) ||
                avoiding == null || avoiding.FieldType != typeof(bool))
                throw new MissingMethodException("Unknown Ravenfield infantry path API");
            owner = instance;
            patcher = new Harmony(Key);
            patcher.Patch(method, new HarmonyMethod(typeof(Infantry), "Before"),
                                  new HarmonyMethod(typeof(Infantry), "After"));
        }

        internal static void Remove()
        {
            owner = null;
            if (patcher != null) patcher.UnpatchSelf();
            patcher = null;
        }

        private static void Before(AiActorController __instance, int ___waypoint,
            bool ___isOnAvoidancePath, out bool __state)
        {
            __state = false;
            if (___waypoint != 0 || ___isOnAvoidancePath || !owner ||
                !owner.isActiveAndEnabled || !owner.FixInfantry) return;
            AiActorController ai = __instance;
            Actor actor = ai.actor;
            if (!actor || !actor.aiControlled || actor.dead || !actor.autoMoveActor ||
                actor.IsSeated() || actor.fallenOver || actor.parachuteDeployed ||
                actor.IsOnLadder() || actor.IsSwimming() || ai.isDefaultMovementOverridden ||
                ai.IsFollowingScriptedPath() || !ai.OnGround() || !ai.HasPath()) return;
            var path = ai.vectorPath;
            if (path == null || path.Count < 2) return;
            var links = ai.isLinkNode;
            if (links != null && ((links.Length > 0 && links[0]) ||
                (links.Length > 1 && links[1]))) return;

            Vector3 pos = actor.Position();
            Vector3 offset = pos - path[0];
            if (Mathf.Abs(offset.y) > 0.65f) return;
            offset.y = 0f;
            if (offset.sqrMagnitude > 1f) return;
            Vector3 segment = path[1] - path[0];
            if (Mathf.Abs(segment.y) > 1f && segment.y * segment.y >
                segment.x * segment.x + segment.z * segment.z) return;
            segment.y = 0f;
            float len = segment.magnitude;
            if (len < 0.15f) return;
            Vector3 axis = segment / len;
            float along = Vector3.Dot(offset, axis);
            // A new A* path can start at the soldier's position several frames ago.
            // Leave genuine turns, short links and large off-path corrections alone.
            if (along < -0.08f || along > len - 0.05f ||
                (offset - axis * along).sqrMagnitude > 0.0625f) return;
            Vector3 forward = segment - offset;
            Vector3 test = Vector3.ClampMagnitude(forward, 0.7f);
            int mask = Actor.PROJECT_TO_GROUND_MASK & ~(1 << Actor.ACTOR_COLLISION_LAYER);
            Vector3 lo = pos + Vector3.up * 0.42f, hi = pos + Vector3.up * 1.2f;
            if (Physics.Linecast(lo, lo + test, mask, QueryTriggerInteraction.Ignore) ||
                Physics.Linecast(hi, hi + test, mask, QueryTriggerInteraction.Ignore)) return;

            __state = true;
            // Keep the game's normal transition and path callbacks.
            if (along >= 0f) ai.MarkReachedWaypoint();
        }

        private static void After(AiActorController __instance, int ___waypoint,
            bool __state, ref Vector3 __result)
        {
            // The game can advance its index but return the former direction for this tick.
            if (!__state || ___waypoint != 1 || !__instance.HasPath() ||
                __instance.IsTraversingPathfindingLink()) return;
            __result = __instance.currentWaypoint - __instance.actor.Position();
        }
    }
}
