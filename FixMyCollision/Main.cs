using System;
using ABI_RC.Core.Player;
using ABI_RC.Systems.Movement;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(FixMyCollision.FixMyCollisionMod), "FixMyCollision", "0.1.1", "Inazumanotenshi")]
[assembly: MelonGame("ChilloutVR", "ChilloutVR")]

namespace FixMyCollision
{
    public enum AnchorMode
    {
        /// <summary>Use the avatar's hips bone (IK result). Falls back to Estimated when no humanoid avatar is loaded.</summary>
        Hips = 0,
        /// <summary>Estimate the body pivot from the head pose (head tilt = upper body lean).</summary>
        Estimated = 1,
    }

    public class FixMyCollisionMod : MelonMod
    {
        internal static MelonPreferences_Entry<bool> Enabled;
        internal static MelonPreferences_Entry<AnchorMode> Anchor;
        internal static MelonPreferences_Entry<float> MaxLeanDistance;
        internal static MelonPreferences_Entry<float> HeadRadius;
        internal static MelonPreferences_Entry<float> EstimatedTorsoLength;
        internal static MelonPreferences_Entry<bool> DebugLog;

        internal static MelonLogger.Instance Log;

        public override void OnInitializeMelon()
        {
            Log = LoggerInstance;

            var category = MelonPreferences.CreateCategory("FixMyCollision", "FixMyCollision");
            Enabled = category.CreateEntry("Enabled", true, "Enabled",
                "Keep the player collision capsule at your body instead of your head, so leaning over objects no longer pushes you away or makes you climb onto them.");
            Anchor = category.CreateEntry("AnchorMode", AnchorMode.Hips, "Body anchor",
                "Where the collision capsule stays: Hips (avatar hips from IK, best with full body tracking) or Estimated (derived from head tilt).");
            MaxLeanDistance = category.CreateEntry("MaxLeanDistance", 0.65f, "Max lean distance (m)",
                "How far (in meters, scaled with your playspace) your head may lean away from the collision capsule before you get pushed back. Vanilla: 0.65");
            HeadRadius = category.CreateEntry("HeadRadius", 0.1f, "Head collision radius (m)",
                "Radius of the head sphere that stops your view from leaning through walls. Vanilla: 0.1");
            EstimatedTorsoLength = category.CreateEntry("EstimatedTorsoLength", 0.45f, "Estimated torso length (m)",
                "Only for AnchorMode Estimated (or as fallback): distance from the hips to the head used to estimate the lean.");
            DebugLog = category.CreateEntry("DebugLog", false, "Debug log",
                "Log anchor and lean values once per second.");

            if (!PlayspacePatch.Init())
                LoggerInstance.Error("Could not find the ChilloutVR playspace members. The game was probably updated - FixMyCollision is disabled.");
            else
                LoggerInstance.Msg("FixMyCollision ready.");
        }
    }

    [HarmonyPatch(typeof(BetterBetterCharacterController), "ConstrainPlayspace")]
    internal static class PlayspacePatch
    {
        private delegate bool BoolGetter(BetterBetterCharacterController instance);
        private delegate Vector3 VectorGetter(BetterBetterCharacterController instance);
        private delegate Vector3 SweepDelegate(BetterBetterCharacterController instance, Vector3 from, Vector3 to);

        private static BoolGetter _usePlayspaceCollision;
        private static VectorGetter _playspaceBody;
        private static VectorGetter _playspaceView;
        private static SweepDelegate _sweepCharacter;
        private static System.Reflection.FieldInfo _settledTime;
        private static bool _ready;

        private static readonly Collider[] Overlaps = new Collider[16];
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        private const int LocalPlayerLayer = 8;

        private static Animator _cachedAnimator;
        private static Transform _cachedHips;
        private static GameObject _cachedAvatarParentChild;
        private static float _nextDebugTime;

        internal static bool Init()
        {
            try
            {
                var type = typeof(BetterBetterCharacterController);
                _usePlayspaceCollision = AccessTools.MethodDelegate<BoolGetter>(AccessTools.PropertyGetter(type, "UsePlayspaceCollision"));
                _playspaceBody = AccessTools.MethodDelegate<VectorGetter>(AccessTools.PropertyGetter(type, "PlayspaceBody"));
                _playspaceView = AccessTools.MethodDelegate<VectorGetter>(AccessTools.PropertyGetter(type, "PlayspaceView"));
                _sweepCharacter = AccessTools.MethodDelegate<SweepDelegate>(AccessTools.Method(type, "SweepCharacter"));
                _settledTime = AccessTools.Field(type, "_playspaceSettledTime");
                _ready = _usePlayspaceCollision != null && _playspaceBody != null && _playspaceView != null
                         && _sweepCharacter != null && _settledTime != null;
            }
            catch (Exception e)
            {
                FixMyCollisionMod.Log?.Error(e);
                _ready = false;
            }
            return _ready;
        }

        // Original signature: void ConstrainPlayspace(Vector3 headPosition, float minElapsedTime, out Vector3 bodyPosition, out Vector3 viewPosition)
        // Vanilla moves the collision capsule towards the head (projected to the floor). When you lean over a table
        // the capsule follows your head: low objects get stepped onto, everything else pushes the whole playspace back.
        // Here the capsule follows the body anchor (hips) instead and only the view leans towards the head.
        private static bool Prefix(BetterBetterCharacterController __instance, Vector3 __0, float __1, ref Vector3 __2, ref Vector3 __3)
        {
            if (!_ready || !FixMyCollisionMod.Enabled.Value)
                return true;

            // Only take over in the vanilla default "Lean" mode; PushBack/Free keep their original behaviour.
            if (__instance.worldPlayspaceCollisionMode != BetterBetterCharacterController.PlayspaceCollisionMode.Lean)
                return true;

            // Noclip, sitting or paused: vanilla turns collision off there, so leave it alone
            if (!__instance.CanCollide())
                return true;

            try
            {
                Vector3 headPosition = __0;
                __2 = headPosition;
                __3 = headPosition;

                if (!_usePlayspaceCollision(__instance))
                    return false; // same as vanilla: no playspace collision (desktop, holoport, not settled)

                PlayerSetup playerSetup = PlayerSetup.Instance;
                if (playerSetup == null)
                    return true;

                Vector3 prevView = _playspaceView(__instance);
                Vector3 prevBody = _playspaceBody(__instance);
                Vector3 up = __instance.transform.up;

                float scale = playerSetup.GetPlaySpaceScale();
                float elapsed = Mathf.Clamp((float)(Time.realtimeSinceStartupAsDouble - (double)_settledTime.GetValue(__instance)), __1, 0.25f);
                float maxStep = 8f * scale * elapsed; // vanilla speed limit
                float maxLean = Mathf.Max(0.05f, FixMyCollisionMod.MaxLeanDistance.Value) * scale;

                // Where the head wants to be (speed limited like vanilla)
                Vector3 viewTarget = prevView + Vector3.ClampMagnitude(headPosition - prevView, maxStep);

                // Where the body (collision capsule) should be: the anchor, projected to the head's floor plane
                Vector3 anchor = GetAnchor(playerSetup, headPosition, up, scale);

                // The anchor may never be further away from the head than the allowed lean
                Vector3 headFromAnchor = Vector3.ProjectOnPlane(viewTarget - anchor, up);
                float leanLimit = maxLean * 0.95f;
                if (headFromAnchor.sqrMagnitude > leanLimit * leanLimit)
                    anchor = viewTarget - headFromAnchor.normalized * leanLimit;

                Vector3 bodyTarget = prevBody + Vector3.ClampMagnitude(anchor - prevBody, maxStep);

                Vector3 body = _sweepCharacter(__instance, prevBody, bodyTarget);
                Vector3 view = GetLeanedView(__instance, playerSetup, body, viewTarget, scale, maxLean, up);

                __2 = body;
                __3 = view;

                if (FixMyCollisionMod.DebugLog.Value && Time.unscaledTime >= _nextDebugTime)
                {
                    _nextDebugTime = Time.unscaledTime + 1f;
                    FixMyCollisionMod.Log.Msg($"lean={(Vector3.ProjectOnPlane(viewTarget - body, up)).magnitude:F2}m  viewLean={(Vector3.ProjectOnPlane(view - body, up)).magnitude:F2}m  anchor={(_cachedHips != null ? "hips" : "estimated")}");
                }

                return false;
            }
            catch (Exception e)
            {
                FixMyCollisionMod.Log.Error("ConstrainPlayspace failed, falling back to vanilla: " + e);
                FixMyCollisionMod.Enabled.Value = false;
                return true;
            }
        }

        private static Vector3 GetAnchor(PlayerSetup playerSetup, Vector3 headFloorPosition, Vector3 up, float scale)
        {
            Vector3 pivot;

            Transform hips = FixMyCollisionMod.Anchor.Value == AnchorMode.Hips ? GetHips(playerSetup) : null;
            if (hips != null)
            {
                pivot = hips.position;
            }
            else
            {
                // Head up vector tilts forward when bending over -> estimate where the hips are
                Transform head = playerSetup.vrCamera != null ? playerSetup.vrCamera.transform : null;
                if (head == null)
                    return headFloorPosition;
                float torso = Mathf.Max(0f, FixMyCollisionMod.EstimatedTorsoLength.Value) * scale;
                pivot = head.position - head.up * torso;
            }

            return headFloorPosition + Vector3.ProjectOnPlane(pivot - headFloorPosition, up);
        }

        private static Transform GetHips(PlayerSetup playerSetup)
        {
            if (playerSetup.PlayerAvatarParent == null)
                return null;

            // Re-cache when the avatar changed
            GameObject current = playerSetup.PlayerAvatarParent.transform.childCount > 0
                ? playerSetup.PlayerAvatarParent.transform.GetChild(0).gameObject
                : null;

            if (current != _cachedAvatarParentChild || _cachedAnimator == null)
            {
                _cachedAvatarParentChild = current;
                _cachedAnimator = current != null ? current.GetComponentInChildren<Animator>() : null;
                _cachedHips = _cachedAnimator != null && _cachedAnimator.isHuman
                    ? _cachedAnimator.GetBoneTransform(HumanBodyBones.Hips)
                    : null;
            }

            return _cachedHips;
        }

        // Same idea as vanilla GetLeanedView, but with configurable lean distance and head radius
        private static Vector3 GetLeanedView(BetterBetterCharacterController controller, PlayerSetup playerSetup,
            Vector3 body, Vector3 target, float scale, float maxLean, Vector3 up)
        {
            Vector3 offset = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(target - body, up), maxLean);
            float distance = offset.magnitude;
            if (distance < 0.0001f)
                return body;

            float headHeight = Vector3.Dot(playerSetup.vrCamera.transform.position - controller.transform.position, up);
            Vector3 origin = body + up * headHeight;
            float radius = Mathf.Max(0.01f, FixMyCollisionMod.HeadRadius.Value) * scale;
            int layers = controller.CharacterMovement.collisionLayers;

            // Head is already inside something above the capsule -> don't lean at all
            int overlapCount = Physics.OverlapSphereNonAlloc(origin, radius, Overlaps, layers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlapCount; i++)
                if (Overlaps[i] != null && Overlaps[i].gameObject.layer != LocalPlayerLayer)
                    return body;

            // Stop the head at the first wall between the capsule and the real head position
            int hitCount = Physics.SphereCastNonAlloc(origin, radius, offset / distance, Hits, distance, layers, QueryTriggerInteraction.Ignore);
            float allowed = distance;
            for (int i = 0; i < hitCount; i++)
                if (Hits[i].collider != null && Hits[i].collider.gameObject.layer != LocalPlayerLayer)
                    allowed = Mathf.Min(allowed, Hits[i].distance);

            return body + offset * (allowed / distance);
        }
    }
}
