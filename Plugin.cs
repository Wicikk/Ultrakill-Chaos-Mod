using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

namespace UltrakillChaosMod
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class ChaosPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.pampers228.ultrakill.chaosmod";
        public const string PluginName = "Ultrakill:Chaos Mod";
        public const string PluginVersion = "1.2.0";

        public static ChaosPlugin Instance;
        public static ManualLogSource Log;

        internal ChaosRuntime Runtime;
        internal ChaosHud Hud;
        private ChaosRunner _runner;
        private Harmony _harmony;

        internal ConfigEntry<bool> ModEnabled;
        internal ConfigEntry<float> EventInterval;
        internal ConfigEntry<float> FirstEventDelay;
        internal ConfigEntry<float> RollDuration;
        internal ConfigEntry<bool> AllowExtreme;
        internal ConfigEntry<bool> AllowEnemySpawns;
        internal ConfigEntry<bool> AllowBuffs;
        internal ConfigEntry<bool> AllowNumpadVote;
        internal ConfigEntry<bool> ShowActiveChallenges;
        internal ConfigEntry<bool> ShowNextEventTimer;
        internal ConfigEntry<float> HudSoundVolume;
        internal ConfigEntry<Key> OpenWindowKey;
        internal ConfigEntry<Key> AltOpenWindowKey;
        internal ConfigEntry<Key> InstantChaosKey;
        internal ConfigEntry<Key> SelectorMenuKey;

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            ModEnabled = Config.Bind("General", "Enabled", true, "Enable or disable ULTRAKILL DOORS Chaos.");
            EventInterval = Config.Bind("Timings", "EventIntervalSeconds", 26f, "Seconds between random event windows.");
            FirstEventDelay = Config.Bind("Timings", "FirstEventDelaySeconds", 8f, "Seconds after entering a level before the first event window appears.");
            RollDuration = Config.Bind("Timings", "RollDurationSeconds", 8f, "How many seconds the 4-option DOORS window stays open before choosing.");
            AllowExtreme = Config.Bind("Challenges", "AllowExtremeChallenges", true, "Allow Extreme difficulty challenges.");
            AllowEnemySpawns = Config.Bind("Challenges", "AllowEnemySpawns", true, "Allow challenges that spawn enemies.");
            AllowBuffs = Config.Bind("Challenges", "AllowBuffs", true, "Allow positive buff challenges.");
            AllowNumpadVote = Config.Bind("Controls", "AllowNumpadPick", true, "Allow pressing Numpad 1-4 while the window is open to pick one of the 4 challenges early.");
            OpenWindowKey = Config.Bind("Controls", "OpenWindowKey", Key.B, "Keybind to immediately open the DOORS Random Event window.");
            AltOpenWindowKey = Config.Bind("Controls", "AltOpenWindowKey", Key.F8, "Alternative keybind to immediately open the Random Event window.");
            InstantChaosKey = Config.Bind("Controls", "InstantChaosKey", Key.N, "Keybind to immediately activate a random challenge right away.");
            SelectorMenuKey = Config.Bind("Controls", "SelectorMenuKey", Key.F7, "Keybind to open/close the Challenge Selector Menu to pick and activate any challenge.");
            ShowActiveChallenges = Config.Bind("UI", "ShowActiveChallenges", true, "Show active timed challenges list on the HUD.");
            ShowNextEventTimer = Config.Bind("UI", "ShowNextEventTimer", true, "Show small NEXT EVENT countdown in the top right.");
            HudSoundVolume = Config.Bind("Audio", "HudSoundVolume", 0.7f, "Volume of the DOORS roulette/selection sound effects (0.0 to 1.0).");

            Runtime = new ChaosRuntime();
            ChaosRuntime.Instance = Runtime;

            GameObject host = new GameObject("UltrakillChaosMod_Host");
            host.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(host);

            GameObject hudHost = new GameObject("UltrakillChaosMod_Canvas");
            DontDestroyOnLoad(hudHost);
            Hud = hudHost.AddComponent<ChaosHud>();

            _runner = host.AddComponent<ChaosRunner>();
            _runner.Init(this, Runtime, Hud);

            _harmony = new Harmony(PluginGuid);
            ApplyHarmonyPatches();

            Logger.LogInfo(string.Format("{0} v{1} loaded with {2} challenges!",
                PluginName, PluginVersion, _runner.ChallengeCount));
        }

        private void OnDestroy()
        {
            if (_runner != null) _runner.CleanupAll();
            if (_harmony != null) _harmony.UnpatchSelf();
        }

        private void ApplyHarmonyPatches()
        {
            _harmony.PatchAll(typeof(ChaosPatches));

            MethodInfo readVec2 = typeof(InputActionState).GetMethod("ReadValue", BindingFlags.Instance | BindingFlags.Public);
            if (readVec2 != null && readVec2.IsGenericMethodDefinition)
            {
                MethodInfo closed = readVec2.MakeGenericMethod(typeof(Vector2));
                MethodInfo postfix = typeof(ChaosPatches).GetMethod("ReadValueVector2Postfix", BindingFlags.Static | BindingFlags.NonPublic);
                if (closed != null && postfix != null)
                {
                    _harmony.Patch(closed, null, new HarmonyMethod(postfix));
                }
            }
        }

        private static class ChaosPatches
        {
            private static ChaosBoomToken _activeBoomToken;

            [HarmonyPatch(typeof(Shotgun), "Shoot")]
            [HarmonyPrefix]
            private static void ShotgunShootPrefix()
            {
                if (Instance != null && Instance.Runtime != null && Instance.Runtime.ShotgunBoomCount > 0)
                {
                    _activeBoomToken = new ChaosBoomToken();
                }
            }

            [HarmonyPatch(typeof(Shotgun), "Shoot")]
            [HarmonyPostfix]
            private static void ShotgunShootPostfix()
            {
                _activeBoomToken = null;
            }

            [HarmonyPatch(typeof(Projectile), "Awake")]
            [HarmonyPostfix]
            private static void ProjectileAwakePostfix(Projectile __instance)
            {
                if (_activeBoomToken != null && __instance != null)
                {
                    ChaosBoomPellet pellet = __instance.gameObject.AddComponent<ChaosBoomPellet>();
                    pellet.Token = _activeBoomToken;
                }
            }

            [HarmonyPatch(typeof(Projectile), "Collided")]
            [HarmonyPrefix]
            private static void ProjectileCollidedPrefix(Projectile __instance, Collider other)
            {
                if (__instance == null || other == null) return;
                ChaosBoomPellet pellet = __instance.GetComponent<ChaosBoomPellet>();
                if (pellet == null || pellet.Token == null || pellet.Token.Used) return;

                EnemyIdentifier eid = other.GetComponent<EnemyIdentifier>();
                if (eid == null)
                {
                    EnemyIdentifierIdentifier eii = other.GetComponent<EnemyIdentifierIdentifier>();
                    if (eii != null) eid = eii.eid;
                }
                if (eid != null && !eid.dead)
                {
                    pellet.Token.Used = true;
                    DefaultReferenceManager drm = ChaosRuntime.GetSingleton<DefaultReferenceManager>();
                    if (drm != null && drm.explosion != null)
                    {
                        UnityEngine.Object.Instantiate(drm.explosion, __instance.transform.position, Quaternion.identity);
                    }
                }
            }

            [HarmonyPatch(typeof(TimeController), "Update")]
            [HarmonyPostfix]
            private static void TimeUpdatePostfix(TimeController __instance)
            {
                if (Instance == null || Instance.Runtime == null || __instance == null) return;
                OptionsManager om = ChaosRuntime.GetSingleton<OptionsManager>();
                if (om != null && (om.paused || om.mainMenu)) return;

                float mult = Instance.Runtime.GetTimeScaleMultiplier();
                if (Instance.Runtime.SuperhotCount > 0)
                {
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm != null && nm.rb != null && !nm.dead)
                    {
                        float speed = nm.rb.velocity.magnitude;
                        float shMult = speed < 2.2f ? 0.25f : 1.0f;
                        mult *= shMult;
                    }
                }

                if (Mathf.Abs(mult - 1f) > 0.01f)
                {
                    float baseScale = __instance.timeScale * __instance.timeScaleModifier;
                    if (baseScale > 0.001f)
                    {
                        Time.timeScale = Mathf.Clamp(baseScale * mult, 0.05f, 3f);
                    }
                }
            }

            [HarmonyPatch(typeof(TimeController), "SetAllPitch")]
            [HarmonyPrefix]
            private static void SetAllPitchPrefix(TimeController __instance, ref float pitch)
            {
                if (Instance == null || Instance.Runtime == null || Instance.Runtime.BypassPitchMod) return;
                float mult = Instance.Runtime.GetPitchMultiplier();
                if (Mathf.Abs(mult - 1f) > 0.01f && __instance != null)
                {
                    __instance.controlPitch = true;
                }
                pitch *= mult;
            }

            [HarmonyPatch(typeof(CameraController), "LateUpdate")]
            [HarmonyPrefix]
            private static bool CameraLateUpdatePrefix()
            {
                if (Instance != null && Instance._runner != null && Instance._runner.SelectorMenuOpen)
                {
                    return false;
                }
                return true;
            }

            [HarmonyPatch(typeof(CameraController), "LateUpdate")]
            [HarmonyPostfix]
            private static void CameraLateUpdatePostfix(CameraController __instance)
            {
                if (Instance == null || Instance.Runtime == null || __instance == null) return;
                OptionsManager om = ChaosRuntime.GetSingleton<OptionsManager>();
                if (om != null && (om.paused || om.mainMenu)) return;

                ChaosRuntime rt = Instance.Runtime;

                if (rt.SmallPlayerCount > 0)
                {
                    __instance.transform.localPosition = __instance.defaultPos - Vector3.up * 0.85f;
                }
                else if (rt.HulkCount > 0)
                {
                    __instance.transform.localPosition = __instance.defaultPos + Vector3.up * 1.35f;
                }

                if (__instance.cam != null)
                {
                    if (rt.SniperFovCount > 0) __instance.cam.fieldOfView = 30f;
                    else if (rt.TinyFovCount > 0) __instance.cam.fieldOfView = 48f;
                    else if (rt.FisheyeFovCount > 0) __instance.cam.fieldOfView = 160f;
                    else if (rt.QuakeFovCount > 0) __instance.cam.fieldOfView = 145f;
                    else if (rt.MagicMushroomsCount > 0) __instance.cam.fieldOfView = __instance.defaultFov + Mathf.Sin(Time.unscaledTime * 3.2f) * 32f;
                    else if (rt.DrunkCamCount > 0) __instance.cam.fieldOfView = __instance.defaultFov + Mathf.Sin(Time.unscaledTime * 2.2f) * 14f;
                }

                float extraRoll = 0f;
                if (rt.UpsideDownCamCount > 0) extraRoll += 180f;
                if (rt.DutchAngleCount > 0) extraRoll += 45f;
                if (rt.CamSpinCount > 0) extraRoll += (Time.unscaledTime * 95f) % 360f;
                if (rt.DrunkCamCount > 0) extraRoll += Mathf.Sin(Time.unscaledTime * 1.9f) * 18f;
                if (rt.MagicMushroomsCount > 0) extraRoll += Mathf.Sin(Time.unscaledTime * 2.5f) * 28f;

                if (rt.Mode25DCount > 0)
                {
                    __instance.rotationX = 0f;
                    __instance.transform.localRotation = Quaternion.Euler(0f, 0f, extraRoll);
                }
                else if (Mathf.Abs(extraRoll) > 0.01f)
                {
                    __instance.transform.localRotation = __instance.transform.localRotation * Quaternion.Euler(0f, 0f, extraRoll);
                }
            }

            [HarmonyPatch(typeof(CameraController), "ApplyRotations")]
            [HarmonyPostfix]
            private static void CameraApplyRotationsPostfix(CameraController __instance)
            {
                if (Instance == null || Instance.Runtime == null || __instance == null) return;
                if (Instance.Runtime.Mode25DCount > 0)
                {
                    __instance.rotationX = 0f;
                    Vector3 le = __instance.transform.localEulerAngles;
                    __instance.transform.localRotation = Quaternion.Euler(0f, 0f, le.z);
                }
            }

            [HarmonyPatch(typeof(VirtueInsignia), "Explode")]
            [HarmonyPostfix]
            private static void VirtueInsigniaExplodePostfix(VirtueInsignia __instance)
            {
                if (__instance == null || !__instance.gameObject.name.StartsWith("ChaosAngelBeam")) return;
                NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                if (nm == null || nm.dead) return;
                Vector2 p = new Vector2(nm.transform.position.x, nm.transform.position.z);
                Vector2 b = new Vector2(__instance.transform.position.x, __instance.transform.position.z);
                if (Vector2.Distance(p, b) <= 2.75f)
                {
                    nm.GetHurt(30, true);
                }
            }

            [HarmonyPatch(typeof(NewMovement), "CheckForGasoline")]
            [HarmonyPostfix]
            private static void CheckForGasolinePostfix(NewMovement __instance)
            {
                if (Instance == null || Instance.Runtime == null || __instance == null) return;
                if (Instance.Runtime.SlipperyFloorCount > 0)
                {
                    __instance.modForcedFrictionMultip = 0.015f;
                }
            }

            [HarmonyPatch(typeof(EnemyIdentifier), "DeliverDamage")]
            [HarmonyPrefix]
            private static bool EnemyDeliverDamagePrefix(ref float multiplier)
            {
                if (Instance != null && Instance.Runtime != null && Instance.Runtime.NoPlayerDamageCount > 0)
                {
                    multiplier = 0f;
                    return false;
                }
                return true;
            }

            [HarmonyPatch(typeof(EnemyIdentifier), "DeliverDamage")]
            [HarmonyPostfix]
            private static void EnemyDeliverDamagePostfix(EnemyIdentifier __instance)
            {
                if (Instance == null || Instance.Runtime == null || __instance == null || __instance.dead) return;
                if (Instance.Runtime.FlameCount > 0 && __instance.hitter != "fire")
                {
                    __instance.StartBurning(8f);
                    Flammable[] flams = __instance.GetComponentsInChildren<Flammable>(true);
                    if (flams == null || flams.Length == 0)
                    {
                        Flammable added = __instance.gameObject.AddComponent<Flammable>();
                        added.fuel = 5f;
                        added.Burn(8f, true);
                    }
                    else
                    {
                        for (int i = 0; i < flams.Length; i++)
                        {
                            if (flams[i] != null)
                            {
                                flams[i].wet = false;
                                flams[i].fuel = Mathf.Max(flams[i].fuel, 5f);
                                flams[i].Burn(8f, true);
                            }
                        }
                    }
                }
            }

            private static int _lastRandomBeamFrame = -1;

            [HarmonyPatch(typeof(RevolverBeam), "Start")]
            [HarmonyPostfix]
            private static void RevolverBeamStartPostfix(RevolverBeam __instance)
            {
                if (Instance == null || Instance.Runtime == null || __instance == null) return;
                if (Instance.Runtime.RandomProjectilesCount > 0 && __instance.beamType != BeamType.Enemy && Time.frameCount != _lastRandomBeamFrame)
                {
                    _lastRandomBeamFrame = Time.frameCount;
                    ChallengeRegistry.SpawnRandomAt(__instance.transform.position + __instance.transform.forward * 0.8f, __instance.transform.forward, 60f);
                }
            }

            [HarmonyPatch(typeof(Projectile), "Start")]
            [HarmonyPostfix]
            private static void ProjectileStartPostfix(Projectile __instance)
            {
                if (Instance == null || Instance.Runtime == null || __instance == null) return;
                if (Instance.Runtime.RandomProjectilesCount > 0 && __instance.friendly && !__instance.gameObject.name.StartsWith("ChaosRandProj"))
                {
                    ChallengeRegistry.ReplaceWithRandomProjectile(__instance.gameObject);
                    return;
                }
                if (Instance.Runtime.AutoAimCount > 0 && __instance.friendly && __instance.GetComponent<ChaosHoming>() == null)
                {
                    __instance.gameObject.AddComponent<ChaosHoming>();
                }
            }

            [HarmonyPatch(typeof(Nail), "Start")]
            [HarmonyPostfix]
            private static void NailStartPostfix(Nail __instance)
            {
                if (Instance == null || Instance.Runtime == null || __instance == null) return;
                if (Instance.Runtime.RandomProjectilesCount > 0 && !__instance.gameObject.name.StartsWith("ChaosRandProj"))
                {
                    ChallengeRegistry.ReplaceWithRandomProjectile(__instance.gameObject);
                    return;
                }
                if (Instance.Runtime.AutoAimCount > 0 && __instance.GetComponent<ChaosHoming>() == null)
                {
                    __instance.gameObject.AddComponent<ChaosHoming>();
                }
            }

            [HarmonyPatch(typeof(Grenade), "Start")]
            [HarmonyPostfix]
            private static void GrenadeStartPostfix(Grenade __instance)
            {
                if (Instance == null || Instance.Runtime == null || __instance == null) return;
                if (Instance.Runtime.RandomProjectilesCount > 0 && !__instance.enemy && !__instance.gameObject.name.StartsWith("ChaosRandProj"))
                {
                    ChallengeRegistry.ReplaceWithRandomProjectile(__instance.gameObject);
                    return;
                }
                if (Instance.Runtime.AutoAimCount > 0 && !__instance.enemy && __instance.GetComponent<ChaosHoming>() == null)
                {
                    __instance.gameObject.AddComponent<ChaosHoming>();
                }
            }

            [HarmonyPatch(typeof(PhysicalShockwave), "Start")]
            [HarmonyPostfix]
            private static void ShockwaveStartPostfix(PhysicalShockwave __instance)
            {
                if (Instance != null && Instance.Runtime != null && Instance.Runtime.HulkCount > 0 && __instance != null && !__instance.enemy)
                {
                    __instance.damage = Mathf.Max(__instance.damage * 4, 80);
                    __instance.maxSize *= 2.2f;
                    __instance.force *= 2f;
                }
            }

            [HarmonyPatch(typeof(Explosion), "Start")]
            [HarmonyPrefix]
            private static void ExplosionStartPrefix(Explosion __instance)
            {
                if (Instance != null && Instance.Runtime != null && Instance.Runtime.NoSelfDamageCount > 0 && __instance != null && !__instance.enemy)
                {
                    __instance.canHit = AffectedSubjects.EnemiesOnly;
                    __instance.friendlyFire = false;
                }
            }

            [HarmonyPatch(typeof(NewMovement), "GetHurt")]
            [HarmonyPrefix]
            private static bool GetHurtPrefix(NewMovement __instance, ref int damage)
            {
                if (Instance == null || Instance.Runtime == null || damage <= 0) return true;
                float mult = Instance.Runtime.GetDamageTakenMultiplier();
                if (Mathf.Abs(mult - 1f) > 0.01f)
                {
                    damage = Mathf.Max(1, Mathf.RoundToInt(damage * mult));
                }
                if (Instance.Runtime.WarCount > 0)
                {
                    damage = Mathf.Max(1, Mathf.RoundToInt(damage * 0.5f));
                }
                if (Time.unscaledTime <= Instance.Runtime.NonLethalNukeUntil && __instance != null)
                {
                    float distFromCore = Vector3.Distance(__instance.transform.position, Instance.Runtime.NukeTargetPos);
                    if (distFromCore > 14.5f)
                    {
                        // Outer shockwave: 25 damage and non-lethal
                        damage = 25;
                        if (__instance.hp <= 1) return false;
                        if (damage >= __instance.hp) damage = __instance.hp - 1;
                    }
                    // Inner blast (<= 14.5m): keeps full 65 lethal damage
                }
                return true;
            }

            [HarmonyPatch(typeof(NewMovement), "GetHealth")]
            [HarmonyPrefix]
            private static bool GetHealthPrefix()
            {
                if (Instance != null && Instance.Runtime != null && Instance.Runtime.NoHealCount > 0)
                {
                    return false;
                }
                return true;
            }

            [HarmonyPatch(typeof(StyleHUD), "AddPoints")]
            [HarmonyPrefix]
            private static void StyleAddPointsPrefix(ref int points)
            {
                if (Instance != null && Instance.Runtime != null && Instance.Runtime.DoubleStyleCount > 0 && points > 0)
                {
                    points *= 2;
                }
            }

            [HarmonyPatch(typeof(NewMovement), "Respawn")]
            [HarmonyPostfix]
            private static void RespawnPostfix()
            {
                if (Instance != null && Instance._runner != null) Instance._runner.HandlePlayerRespawnOrRestart();
            }

            [HarmonyPatch(typeof(StatsManager), "Restart")]
            [HarmonyPostfix]
            private static void StatsRestartPostfix()
            {
                if (Instance != null && Instance._runner != null) Instance._runner.HandlePlayerRespawnOrRestart();
            }

            [HarmonyPatch(typeof(GunControl), "Update")]
            [HarmonyPrefix]
            private static bool GunControlUpdatePrefix(GunControl __instance)
            {
                if (Instance != null && Instance.Runtime != null && Instance.Runtime.IsGunsBlocked)
                {
                    if (__instance.activated || (__instance.currentWeapon != null && __instance.currentWeapon.activeSelf))
                    {
                        __instance.NoWeapon();
                    }
                    return false;
                }
                return true;
            }

            [HarmonyPatch(typeof(GunControl), "YesWeapon")]
            [HarmonyPrefix]
            private static bool GunControlYesWeaponPrefix()
            {
                if (Instance != null && Instance.Runtime != null && Instance.Runtime.IsGunsBlocked) return false;
                return true;
            }

            [HarmonyPatch(typeof(GunControl), "SwitchWeapon")]
            [HarmonyPrefix]
            private static bool GunControlSwitchWeaponPrefix()
            {
                if (Instance == null || Instance.Runtime == null) return true;
                if (Instance.Runtime.BypassWeaponSwitchLock) return true;
                if (Instance.Runtime.IsGunsBlocked || Instance.Runtime.NoWeaponSwitchCount > 0 || Instance.Runtime.ForcedSlotIndex > 0)
                {
                    return false;
                }
                return true;
            }

            [HarmonyPatch(typeof(FistControl), "Update")]
            [HarmonyPrefix]
            private static bool FistControlUpdatePrefix(FistControl __instance)
            {
                if (Instance != null && Instance.Runtime != null && Instance.Runtime.IsArmsBlocked)
                {
                    if (__instance.activated) __instance.NoFist();
                    return false;
                }
                return true;
            }

            [HarmonyPatch(typeof(FistControl), "YesFist")]
            [HarmonyPrefix]
            private static bool FistControlYesFistPrefix()
            {
                if (Instance != null && Instance.Runtime != null && Instance.Runtime.IsArmsBlocked) return false;
                return true;
            }

            [HarmonyPatch(typeof(Punch), "PunchStart")]
            [HarmonyPrefix]
            private static bool PunchStartPrefix()
            {
                if (Instance != null && Instance.Runtime != null && Instance.Runtime.IsArmsBlocked) return false;
                return true;
            }

            [HarmonyPatch(typeof(HookArm), "Update")]
            [HarmonyPrefix]
            private static bool HookArmUpdatePrefix(HookArm __instance)
            {
                if (Instance != null && Instance.Runtime != null && Instance.Runtime.IsArmsBlocked)
                {
                    if (__instance.state != HookState.Ready) __instance.Cancel();
                    return false;
                }
                return true;
            }

            [HarmonyPatch(typeof(OptionsManager), "UnPause")]
            [HarmonyPostfix]
            private static void UnPausePostfix()
            {
                if (Instance == null || Instance.Runtime == null) return;
                if (Instance.Runtime.IsGunsBlocked)
                {
                    GunControl gc = ChaosRuntime.GetSingleton<GunControl>();
                    if (gc != null) gc.NoWeapon();
                }
                if (Instance.Runtime.IsArmsBlocked)
                {
                    FistControl fc = ChaosRuntime.GetSingleton<FistControl>();
                    if (fc != null) fc.NoFist();
                }
            }

            [HarmonyPatch(typeof(InputActionState), "get_IsPressed")]
            [HarmonyPostfix]
            private static void IsPressedPostfix(InputActionState __instance, ref bool __result)
            {
                if (Instance == null || Instance.Runtime == null || __instance == null) return;

                if (Instance.Runtime.TriggerHappyCount > 0 || Instance.Runtime.ChainsawSpamCount > 0)
                {
                    InputManager im = ChaosRuntime.GetSingleton<InputManager>();
                    OptionsManager om = ChaosRuntime.GetSingleton<OptionsManager>();
                    if (im != null && im.InputSource != null && (om == null || (!om.paused && !om.mainMenu)))
                    {
                        if (Instance.Runtime.TriggerHappyCount > 0 && __instance == im.InputSource.Fire1 && !Instance.Runtime.IsGunsBlocked && Instance.Runtime.NoPrimaryFireCount == 0)
                        {
                            __result = true;
                            return;
                        }
                        if (Instance.Runtime.ChainsawSpamCount > 0 && __instance == im.InputSource.Fire2 && !Instance.Runtime.IsGunsBlocked && Instance.Runtime.NoAltFireCount == 0)
                        {
                            __result = true;
                            return;
                        }
                    }
                }

                if (__result && ShouldBlockAction(__instance)) __result = false;
            }

            [HarmonyPatch(typeof(InputActionState), "get_WasPerformedThisFrame")]
            [HarmonyPostfix]
            private static void WasPerformedPostfix(InputActionState __instance, ref bool __result)
            {
                if (Instance == null || Instance.Runtime == null || __instance == null) return;
                if (Instance.Runtime.TriggerHappyCount > 0 && (Time.frameCount % 6 == 0))
                {
                    InputManager im = ChaosRuntime.GetSingleton<InputManager>();
                    OptionsManager om = ChaosRuntime.GetSingleton<OptionsManager>();
                    if (im != null && im.InputSource != null && (om == null || (!om.paused && !om.mainMenu)) &&
                        __instance == im.InputSource.Fire1 && !Instance.Runtime.IsGunsBlocked && Instance.Runtime.NoPrimaryFireCount == 0)
                    {
                        __result = true;
                        return;
                    }
                }
                if (__result && ShouldBlockAction(__instance)) __result = false;
            }

            private static bool ShouldBlockAction(InputActionState state)
            {
                if (state == null) return false;
                InputManager im = ChaosRuntime.GetSingleton<InputManager>();
                if (im == null || im.InputSource == null) return false;
                OptionsManager om = ChaosRuntime.GetSingleton<OptionsManager>();
                if (om != null && (om.paused || om.mainMenu)) return false;

                PlayerInput src = im.InputSource;
                if (Instance != null && Instance._runner != null && Instance._runner.SelectorMenuOpen)
                {
                    if (state == src.Fire1 || state == src.Fire2 || state == src.Punch || state == src.Hook) return true;
                }

                ChaosRuntime rt = Instance.Runtime;

                if (rt.NoAltFireCount > 0 && state == src.Fire2) return true;
                if (rt.NoPrimaryFireCount > 0 && state == src.Fire1) return true;
                if (rt.IsArmsBlocked && (state == src.Punch || state == src.Hook || state == src.ChangeFist)) return true;
                if ((rt.ForceFeedbackerCount > 0 || rt.ForceKnuckleblasterCount > 0) && state == src.ChangeFist) return true;
                if ((rt.NoWeaponSwitchCount > 0 || rt.ForcedSlotIndex > 0) && (
                    state == src.NextWeapon || state == src.PrevWeapon || state == src.LastWeapon ||
                    state == src.NextVariation || state == src.PreviousVariation ||
                    state == src.Slot1 || state == src.Slot2 || state == src.Slot3 ||
                    state == src.Slot4 || state == src.Slot5 || state == src.Slot6 ||
                    state == src.SelectVariant1 || state == src.SelectVariant2 || state == src.SelectVariant3))
                {
                    return true;
                }
                return false;
            }

            private static void ReadValueVector2Postfix(InputActionState __instance, ref Vector2 __result)
            {
                if (Instance == null || Instance.Runtime == null || __instance == null) return;
                OptionsManager om = ChaosRuntime.GetSingleton<OptionsManager>();
                if (om != null && (om.paused || om.mainMenu)) return;

                InputManager im = ChaosRuntime.GetSingleton<InputManager>();
                if (im == null || im.InputSource == null) return;

                ChaosRuntime rt = Instance.Runtime;
                if (__instance == im.InputSource.Move)
                {
                    if (rt.InvertMoveCount > 0) __result = -__result;
                    if (rt.DrunkMoveCount > 0) __result += new Vector2(Mathf.Sin(Time.time * 3.1f) * 0.65f, 0f);
                }
                if (__instance == im.InputSource.Look)
                {
                    if (rt.InvertLookCount > 0) __result = -__result;
                    if (rt.HighSensCount > 0) __result *= 3f;
                    if (rt.LowSensCount > 0) __result *= 0.3f;
                }
            }
        }
    }

    public class ChaosHoming : MonoBehaviour
    {
        private Rigidbody _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            if (_rb == null || ChaosPlugin.Instance == null || ChaosPlugin.Instance.Runtime == null || ChaosPlugin.Instance.Runtime.AutoAimCount <= 0)
            {
                return;
            }
            EnemyTracker et = ChaosRuntime.GetSingleton<EnemyTracker>();
            if (et == null) return;
            List<EnemyIdentifier> enemies = et.GetCurrentEnemies();
            if (enemies == null || enemies.Count == 0) return;

            Vector3 pos = transform.position;
            EnemyIdentifier best = null;
            float bestDistSq = 9000f;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyIdentifier eid = enemies[i];
                if (eid == null || eid.dead) continue;
                float d = (eid.transform.position - pos).sqrMagnitude;
                if (d < bestDistSq)
                {
                    bestDistSq = d;
                    best = eid;
                }
            }
            if (best == null) return;

            Vector3 targetPos = best.transform.position + Vector3.up * 1.1f;
            Vector3 toTarget = (targetPos - pos).normalized;
            float speed = Mathf.Max(_rb.velocity.magnitude, 35f);
            Vector3 newDir = Vector3.RotateTowards(_rb.velocity.sqrMagnitude > 0.1f ? _rb.velocity.normalized : transform.forward, toTarget, Time.fixedDeltaTime * 14f, 0f);
            _rb.velocity = newDir * speed;
            transform.forward = newDir;
        }
    }

    public class ChaosRunner : MonoBehaviour
    {
        private enum VotePhase
        {
            Idle,
            Rolling,
            ShowingResult
        }

        private ChaosPlugin _plugin;
        private ChaosRuntime _runtime;
        private ChaosHud _hud;

        private List<ChallengeDef> _allChallenges;
        private readonly List<ActiveChallenge> _activeChallenges = new List<ActiveChallenge>();
        private readonly Dictionary<string, int> _pickedCounts = new Dictionary<string, int>();

        private VotePhase _phase = VotePhase.Idle;
        private readonly ChallengeDef[] _candidates = new ChallengeDef[4];
        private float _nextEventTimer;
        private float _phaseTimer;
        private int _winnerIndex = -1;
        private int _plannedWinner = -1;
        private int _rouletteCursor;
        private int _rouletteStepsDone;
        private int _rouletteTotalSteps = 12;
        private float _rouletteStepTimer;
        private int _lastKnownKills;

        public bool SelectorMenuOpen { get; private set; }
        public int ChallengeCount { get { return _allChallenges != null ? _allChallenges.Count : 0; } }

        public void Init(ChaosPlugin plugin, ChaosRuntime runtime, ChaosHud hud)
        {
            _plugin = plugin;
            _runtime = runtime;
            _hud = hud;

            _allChallenges = ChallengeRegistry.BuildAll(
                delegate(string msg)
                {
                    if (_hud != null) _hud.ShowBanner(msg, 2.8f);
                },
                delegate
                {
                    _nextEventTimer = Mathf.Min(_nextEventTimer, 4f);
                    if (_hud != null) _hud.ShowBanner("FAST VOTING! NEXT EVENT IN 4S!", 2.4f);
                },
                delegate(int count)
                {
                    if (_hud != null) _hud.ShowBanner(string.Format("CHAOS MULTIPLIER! +{0} RANDOM CHALLENGES!", count), 2.8f);
                    TriggerBonusRandomChallenge(count);
                }
            );

            WireSelectorMenu();

            SceneManager.sceneLoaded += OnSceneLoaded;
            ResetLevelState(true);
        }

        private void WireSelectorMenu()
        {
            if (_hud == null) return;
            _hud.ConfigureSelector(
                _allChallenges,
                delegate(ChallengeDef chosen)
                {
                    if (chosen != null)
                    {
                        _hud.PlaySelectSound(_plugin.HudSoundVolume.Value);
                        _hud.ShowBanner("ACTIVATED: " + chosen.DisplayName, 2.2f);
                        ActivateChallenge(chosen);
                    }
                },
                delegate
                {
                    TriggerInstantChallenge();
                },
                delegate
                {
                    ClearAllChallengesAndState();
                    if (_hud != null) _hud.ShowBanner("CLEARED ALL ACTIVE CHALLENGES!", 2.0f);
                },
                delegate
                {
                    SetSelectorMenuOpen(false);
                }
            );
        }

        private void SetSelectorMenuOpen(bool open)
        {
            SelectorMenuOpen = open;
            if (_hud != null) _hud.SetSelectorOpen(open);
            if (open)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                OptionsManager om = ChaosRuntime.GetSingleton<OptionsManager>();
                if (om == null || (!om.paused && !om.mainMenu))
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            CleanupAll();
        }

        public void CleanupAll()
        {
            ClearAllChallengesAndState();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ResetLevelState(true);
        }

        private void ResetLevelState(bool isNewScene)
        {
            if (SelectorMenuOpen) SetSelectorMenuOpen(false);
            ClearAllChallengesAndState();
            _phase = VotePhase.Idle;
            _winnerIndex = -1;
            _plannedWinner = -1;
            _runtime.HasBaseGravity = false;
            _runtime.HasBaseWalkSpeed = false;
            _runtime.HasBaseJumpPower = false;
            _runtime.HasBasePlayerScale = false;
            _runtime.HasSavedAutoAim = false;
            _runtime.HasSavedPixelization = false;
            _runtime.HasSavedRadiance = false;
            _runtime.HasSavedHudScales = false;
            _runtime.HasSavedAudioVol = false;
            _runtime.FastVotingNextDuration = -1f;
            _lastKnownKills = 0;
            _nextEventTimer = isNewScene ? _plugin.FirstEventDelay.Value : _plugin.EventInterval.Value;
        }

        private void ClearAllChallengesAndState()
        {
            for (int i = _activeChallenges.Count - 1; i >= 0; i--)
            {
                ActiveChallenge ac = _activeChallenges[i];
                try
                {
                    if (ac != null && ac.Def != null && ac.Def.OnEnd != null)
                    {
                        ac.Def.OnEnd(_runtime);
                    }
                }
                catch (Exception ex)
                {
                    if (ChaosPlugin.Log != null) ChaosPlugin.Log.LogWarning("Error ending challenge: " + ex.Message);
                }
            }
            _activeChallenges.Clear();
            if (_runtime != null) _runtime.ResetAllFlagsAndRestore();
        }

        public void HandlePlayerRespawnOrRestart()
        {
            if (_activeChallenges.Count > 0 || _phase != VotePhase.Idle)
            {
                ClearAllChallengesAndState();
                _phase = VotePhase.Idle;
                _nextEventTimer = _plugin.EventInterval.Value * 0.5f;
            }
        }

        private bool IsInPlayableLevel()
        {
            if (_plugin == null || !_plugin.ModEnabled.Value) return false;

            string sceneName = SceneHelper.CurrentScene;
            if (string.IsNullOrEmpty(sceneName)) sceneName = SceneManager.GetActiveScene().name;

            if (string.IsNullOrEmpty(sceneName) ||
                sceneName == "Main Menu" ||
                sceneName == "Intro" ||
                sceneName == "Bootstrap" ||
                sceneName == "Empty")
            {
                return false;
            }

            OptionsManager om = ChaosRuntime.GetSingleton<OptionsManager>();
            if (om == null) om = UnityEngine.Object.FindAnyObjectByType<OptionsManager>();
            if (om == null || om.mainMenu || om.paused || om.frozen) return false;

            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (nm == null) nm = UnityEngine.Object.FindAnyObjectByType<NewMovement>();
            PlatformerMovement pm = ChaosRuntime.GetSingleton<PlatformerMovement>();
            if (pm == null) pm = UnityEngine.Object.FindAnyObjectByType<PlatformerMovement>();

            if (nm == null && pm == null) return false;
            if (nm != null && (nm.dead || nm.levelOver)) return false;

            return true;
        }

        private bool IsInCombatOrArena()
        {
            StatsManager sm = ChaosRuntime.GetSingleton<StatsManager>();
            string sceneName = SceneHelper.CurrentScene;
            if (sceneName == "uk_construct" || sceneName == "Endless") return true;
            if (sm != null && sm.timer) return true;
            EnemyTracker et = ChaosRuntime.GetSingleton<EnemyTracker>();
            if (et != null && et.GetCurrentEnemies() != null && et.GetCurrentEnemies().Count > 0) return true;
            GunControl gc = ChaosRuntime.GetSingleton<GunControl>();
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (gc != null && gc.slots != null && gc.slots.Count > 0 && nm != null && nm.activated) return true;
            return false;
        }

        private static bool WasKeyJustPressed(Key key)
        {
            if (key == Key.None || Keyboard.current == null) return false;
            try
            {
                KeyControl ctrl = Keyboard.current[key];
                return ctrl != null && ctrl.wasPressedThisFrame;
            }
            catch
            {
                return false;
            }
        }

        private void Update()
        {
            if (_plugin == null) return;
            if (_hud == null)
            {
                GameObject hudHost = new GameObject("UltrakillChaosMod_Canvas");
                DontDestroyOnLoad(hudHost);
                _hud = hudHost.AddComponent<ChaosHud>();
                _plugin.Hud = _hud;
                WireSelectorMenu();
            }

            bool inLevel = IsInPlayableLevel();
            string openKeyName = _plugin.OpenWindowKey.Value.ToString().ToUpperInvariant();
            string instantKeyName = _plugin.InstantChaosKey.Value.ToString().ToUpperInvariant();
            string hintLabel = string.Format("[{0}: WINDOW | {1}: INSTANT]", openKeyName, instantKeyName);

            if (!inLevel)
            {
                OptionsManager om = ChaosRuntime.GetSingleton<OptionsManager>();
                if (om != null && om.mainMenu && (_activeChallenges.Count > 0 || _phase != VotePhase.Idle))
                {
                    ResetLevelState(true);
                }
                _hud.UpdateActiveHud(_activeChallenges, -1f, false, false, false, false, hintLabel);
                return;
            }

            if (!_runtime.HasBaseGravity)
            {
                _runtime.BaseGravity = Physics.gravity;
                _runtime.HasBaseGravity = true;
            }
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (nm != null && !_runtime.HasBaseWalkSpeed)
            {
                _runtime.BaseWalkSpeed = nm.walkSpeed;
                _runtime.HasBaseWalkSpeed = true;
            }

            // Track enemy kills for EACH KILL GIVE BLOOD (+25 HP) and BLOOD HUNTER (+30 HP)
            StatsManager smKills = ChaosRuntime.GetSingleton<StatsManager>();
            if (smKills != null)
            {
                if (smKills.kills > _lastKnownKills)
                {
                    int delta = smKills.kills - _lastKnownKills;
                    int healPerKill = 0;
                    if (_runtime.StyleJackpotCount > 0) healPerKill += 25;
                    if (_runtime.BloodHunterCount > 0) healPerKill += 30;
                    if (healPerKill > 0 && nm != null && !nm.dead)
                    {
                        nm.GetHealth(healPerKill * delta, false, false, true);
                    }
                }
                _lastKnownKills = smKills.kills;
            }

            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;

            for (int i = _runtime.DelayedActions.Count - 1; i >= 0; i--)
            {
                DelayedAction da = _runtime.DelayedActions[i];
                da.Delay -= dt;
                if (da.Delay <= 0f)
                {
                    _runtime.DelayedActions.RemoveAt(i);
                    try { if (da.Callback != null) da.Callback(); }
                    catch (Exception ex) { if (ChaosPlugin.Log != null) ChaosPlugin.Log.LogWarning("DelayedAction error: " + ex.Message); }
                }
            }

            for (int i = _activeChallenges.Count - 1; i >= 0; i--)
            {
                ActiveChallenge ac = _activeChallenges[i];
                ac.Remaining -= udt;
                if (ac.Def.OnTick != null)
                {
                    try { ac.Def.OnTick(_runtime, dt); }
                    catch (Exception ex) { if (ChaosPlugin.Log != null) ChaosPlugin.Log.LogWarning("Tick error in " + ac.Def.Id + ": " + ex.Message); }
                }

                if (ac.Remaining <= 0f)
                {
                    _activeChallenges.RemoveAt(i);
                    try { if (ac.Def.OnEnd != null) ac.Def.OnEnd(_runtime); }
                    catch (Exception ex) { if (ChaosPlugin.Log != null) ChaosPlugin.Log.LogWarning("End error in " + ac.Def.Id + ": " + ex.Message); }
                }
            }

            // Guarantee weapons and arms never stay stuck disabled after challenges expire
            if (_activeChallenges.Count == 0 && (
                _runtime.IsGunsBlocked || _runtime.IsArmsBlocked ||
                _runtime.NoPrimaryFireCount > 0 || _runtime.NoAltFireCount > 0 ||
                _runtime.ForcedSlotIndex > 0 || _runtime.NoWeaponSwitchCount > 0 ||
                _runtime.TriggerHappyCount > 0 || _runtime.NoHealCount > 0))
            {
                _runtime.ResetAllFlagsAndRestore();
            }

            if (!_runtime.IsGunsBlocked && _runtime.GunsWereBlockedByMod)
            {
                GunControl gc = ChaosRuntime.GetSingleton<GunControl>();
                if (gc != null && !gc.noWeapons && !gc.stayUnarmed && gc.slots != null && gc.slots.Count > 0)
                {
                    if (gc.currentSlotIndex < 1 || gc.currentSlotIndex > gc.slots.Count) gc.currentSlotIndex = 1;
                    if (!gc.activated || gc.currentWeapon == null || !gc.currentWeapon.activeSelf)
                    {
                        gc.YesWeapon();
                        gc.activated = true;
                    }
                    _runtime.GunsWereBlockedByMod = false;
                }
            }

            if (!_runtime.IsArmsBlocked && _runtime.ArmsWereBlockedByMod)
            {
                FistControl fc = ChaosRuntime.GetSingleton<FistControl>();
                if (fc != null)
                {
                    if (!fc.activated) fc.YesFist();
                    _runtime.ArmsWereBlockedByMod = false;
                }
            }

            bool openPressed = WasKeyJustPressed(_plugin.OpenWindowKey.Value) || WasKeyJustPressed(_plugin.AltOpenWindowKey.Value);
            bool instantPressed = WasKeyJustPressed(_plugin.InstantChaosKey.Value);
            bool menuPressed = WasKeyJustPressed(_plugin.SelectorMenuKey.Value);

            if (menuPressed)
            {
                SetSelectorMenuOpen(!SelectorMenuOpen);
            }

            if (SelectorMenuOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (instantPressed && !SelectorMenuOpen) TriggerInstantChallenge();

            switch (_phase)
            {
                case VotePhase.Idle:
                {
                    _nextEventTimer -= udt;
                    if (_nextEventTimer <= 0f || openPressed)
                    {
                        StartNewVoteWindow();
                        break;
                    }
                    _hud.SetVoteVisible(false, null, 0f, -1, false, openKeyName);
                    break;
                }
                case VotePhase.Rolling:
                {
                    _phaseTimer -= udt;

                    if (openPressed)
                    {
                        FinalizeVote(_plannedWinner >= 0 ? _plannedWinner : _runtime.Rng.Next(4));
                        break;
                    }

                    if (_plugin.AllowNumpadVote.Value && Keyboard.current != null)
                    {
                        int picked = -1;
                        if (Keyboard.current.numpad1Key != null && Keyboard.current.numpad1Key.wasPressedThisFrame) picked = 0;
                        else if (Keyboard.current.numpad2Key != null && Keyboard.current.numpad2Key.wasPressedThisFrame) picked = 1;
                        else if (Keyboard.current.numpad3Key != null && Keyboard.current.numpad3Key.wasPressedThisFrame) picked = 2;
                        else if (Keyboard.current.numpad4Key != null && Keyboard.current.numpad4Key.wasPressedThisFrame) picked = 3;

                        if (picked >= 0)
                        {
                            FinalizeVote(picked);
                            break;
                        }
                    }

                    // Synced roulette animation: lands EXACTLY on _plannedWinner!
                    if (_phaseTimer <= 1.6f && _phaseTimer > 0f)
                    {
                        if (_rouletteCursor < 0)
                        {
                            _rouletteStepsDone = 0;
                            _rouletteCursor = ((_plannedWinner - (_rouletteTotalSteps - 1)) % 4 + 4) % 4;
                            _rouletteStepTimer = 0.08f;
                            _hud.PlayTickSound(_plugin.HudSoundVolume.Value);
                        }
                        else if (_rouletteStepsDone < _rouletteTotalSteps - 1)
                        {
                            _rouletteStepTimer -= udt;
                            if (_rouletteStepTimer <= 0f)
                            {
                                _rouletteStepsDone++;
                                _rouletteCursor = (_rouletteCursor + 1) % 4;
                                float progress = (float)_rouletteStepsDone / _rouletteTotalSteps;
                                _rouletteStepTimer = Mathf.Lerp(0.07f, 0.19f, progress);
                                _hud.PlayTickSound(_plugin.HudSoundVolume.Value);
                            }
                        }
                        else
                        {
                            _rouletteCursor = _plannedWinner;
                        }
                    }
                    else
                    {
                        _rouletteCursor = -1;
                    }

                    if (_phaseTimer <= 0f)
                    {
                        FinalizeVote(_plannedWinner);
                    }
                    else
                    {
                        _hud.SetVoteVisible(true, _candidates, _phaseTimer, _rouletteCursor, false, openKeyName);
                    }
                    break;
                }
                case VotePhase.ShowingResult:
                {
                    _phaseTimer -= udt;
                    _hud.SetVoteVisible(true, _candidates, 0f, _winnerIndex, true, openKeyName);
                    if (_phaseTimer <= 0f || openPressed)
                    {
                        _phase = VotePhase.Idle;
                        _nextEventTimer = _plugin.EventInterval.Value;
                        if (_runtime.FastVotingNextDuration > 0f) _nextEventTimer = Mathf.Min(_nextEventTimer, 4f);
                        if (openPressed) StartNewVoteWindow();
                    }
                    break;
                }
            }

            _hud.UpdateActiveHud(
                _activeChallenges,
                _nextEventTimer,
                _plugin.ShowNextEventTimer.Value,
                _plugin.ShowActiveChallenges.Value,
                _phase != VotePhase.Idle,
                true,
                hintLabel,
                _runtime.V1RagedCount > 0,
                _runtime.MagicMushroomsCount > 0,
                _runtime.EyeOfCthulhuActive
            );
        }

        private bool IsActiveId(string id)
        {
            for (int i = 0; i < _activeChallenges.Count; i++)
            {
                if (_activeChallenges[i].Def.Id == id) return true;
            }
            return false;
        }

        private bool HasConflictWithActive(ChallengeDef def)
        {
            string id = def.Id;
            bool hasNoGuns = IsActiveId("no_guns") || IsActiveId("fully_disarmed") || IsActiveId("feedbacker_only") || IsActiveId("knuckle_only");
            bool hasNoArms = IsActiveId("no_arms") || IsActiveId("fully_disarmed");
            bool hasSlotLock = IsActiveId("revolver_only") || IsActiveId("shotgun_only") || IsActiveId("nailgun_only") || IsActiveId("railcannon_only") || IsActiveId("rocket_only") || IsActiveId("lock_weapon") || IsActiveId("weapon_roulette") || IsActiveId("hyper_roulette") || IsActiveId("butterfingers");

            bool defIsNoGuns = (id == "no_guns" || id == "fully_disarmed" || id == "feedbacker_only" || id == "knuckle_only");
            bool defIsNoArms = (id == "no_arms" || id == "fully_disarmed");
            bool defIsSlotLock = (id == "revolver_only" || id == "shotgun_only" || id == "nailgun_only" || id == "railcannon_only" || id == "rocket_only" || id == "lock_weapon" || id == "weapon_roulette" || id == "hyper_roulette" || id == "butterfingers");
            bool defIsGunFireMod = (id == "no_primary_fire" || id == "no_alt_fire" || id == "trigger_happy" || id == "chainsaw_madness");

            if (defIsNoGuns && (hasNoGuns || hasNoArms || hasSlotLock || IsActiveId("no_primary_fire") || IsActiveId("no_alt_fire") || IsActiveId("trigger_happy") || IsActiveId("chainsaw_madness"))) return true;
            if (defIsNoArms && (hasNoArms || hasNoGuns)) return true;
            if (defIsSlotLock && (hasSlotLock || hasNoGuns)) return true;
            if (defIsGunFireMod && hasNoGuns) return true;

            // Never disable both LMB and RMB at the same time
            if (id == "no_primary_fire" && (IsActiveId("no_alt_fire") || IsActiveId("trigger_happy"))) return true;
            if (id == "no_alt_fire" && (IsActiveId("no_primary_fire") || IsActiveId("chainsaw_madness"))) return true;
            if (id == "trigger_happy" && IsActiveId("no_primary_fire")) return true;
            if (id == "chainsaw_madness" && IsActiveId("no_alt_fire")) return true;

            // Never stack conflicting gravity/speed/FOV/time/pitch/jump extremes
            if ((id == "moon_gravity" || id == "zero_gravity" || id == "heavy_gravity" || id == "crushing_gravity") &&
                (IsActiveId("moon_gravity") || IsActiveId("zero_gravity") || IsActiveId("heavy_gravity") || IsActiveId("crushing_gravity"))) return true;

            if ((id == "tiny_fov" || id == "quake_fov" || id == "fisheye_fov" || id == "sniper_fov") &&
                (IsActiveId("tiny_fov") || IsActiveId("quake_fov") || IsActiveId("fisheye_fov") || IsActiveId("sniper_fov"))) return true;
            if ((id == "low_pitched" || id == "high_pitched" || id == "super_low_pitch" || id == "chipmunk_pitch") &&
                (IsActiveId("low_pitched") || IsActiveId("high_pitched") || IsActiveId("super_low_pitch") || IsActiveId("chipmunk_pitch"))) return true;
            if ((id == "slow_mo" || id == "turbo_time" || id == "hyper_time" || id == "superhot_mode") &&
                (IsActiveId("slow_mo") || IsActiveId("turbo_time") || IsActiveId("hyper_time") || IsActiveId("superhot_mode"))) return true;
            if ((id == "no_jump" || id == "micro_jump" || id == "mega_jump") &&
                (IsActiveId("no_jump") || IsActiveId("micro_jump") || IsActiveId("mega_jump"))) return true;

            if (id == "shotgun_boom" && hasNoGuns) return true;
            if (id == "bird_flight" && IsActiveId("no_jump")) return true;
            if (id == "no_jump" && IsActiveId("bird_flight")) return true;

            // Avoid stacking 2+ timed challenges when 5 are already active
            if (_activeChallenges.Count >= 5 && def.Duration > 0.01f) return true;

            return false;
        }

        private List<ChallengeDef> GetEligiblePool()
        {
            bool combatReady = IsInCombatOrArena();
            List<ChallengeDef> pool = new List<ChallengeDef>();
            for (int i = 0; i < _allChallenges.Count; i++)
            {
                ChallengeDef def = _allChallenges[i];
                if (!_plugin.AllowExtreme.Value && def.Tier == ChallengeTier.Extreme) continue;
                if (!_plugin.AllowEnemySpawns.Value && def.Id.StartsWith("spawn_")) continue;
                if (!_plugin.AllowBuffs.Value && def.Tier == ChallengeTier.Buff) continue;
                if (def.RequiresActiveCombat && !combatReady) continue;
                if (def.CustomCondition != null && !def.CustomCondition()) continue;
                if (def.Id == "surprise_video" && _pickedCounts.ContainsKey(def.Id)) continue;
                if (def.Id == "eye_of_cthulhu" && _runtime.EyeOfCthulhuActive) continue;
                if (IsActiveId(def.Id)) continue;
                if (HasConflictWithActive(def)) continue;

                pool.Add(def);
            }

            if (pool.Count < 4)
            {
                for (int i = 0; i < _allChallenges.Count; i++)
                {
                    ChallengeDef def = _allChallenges[i];
                    if (!pool.Contains(def) && (!def.RequiresActiveCombat || combatReady) && (def.CustomCondition == null || def.CustomCondition()) && !IsActiveId(def.Id) && !HasConflictWithActive(def))
                    {
                        pool.Add(def);
                    }
                }
            }

            if (pool.Count < 4)
            {
                for (int i = 0; i < _allChallenges.Count; i++)
                {
                    ChallengeDef def = _allChallenges[i];
                    if (!pool.Contains(def) && (!def.RequiresActiveCombat || combatReady) && (def.CustomCondition == null || def.CustomCondition()) && def.Duration <= 0.01f)
                    {
                        pool.Add(def);
                    }
                }
            }

            return pool;
        }

        private ChallengeDef PickWeightedAndRemove(List<ChallengeDef> pool)
        {
            if (pool == null || pool.Count == 0) return null;

            double totalWeight = 0.0;
            double[] weights = new double[pool.Count];
            for (int i = 0; i < pool.Count; i++)
            {
                int times;
                _pickedCounts.TryGetValue(pool[i].Id, out times);
                double repeatBase = (pool[i].Id == "super_nuke_warning") ? 5.0 : 3.0;
                double w = (1.0 / Math.Pow(repeatBase, times)) * pool[i].WeightMultiplier;
                weights[i] = w;
                totalWeight += w;
            }

            double roll = _runtime.Rng.NextDouble() * totalWeight;
            double acc = 0.0;
            int chosenIdx = pool.Count - 1;
            for (int i = 0; i < pool.Count; i++)
            {
                acc += weights[i];
                if (roll <= acc)
                {
                    chosenIdx = i;
                    break;
                }
            }

            ChallengeDef chosen = pool[chosenIdx];
            pool.RemoveAt(chosenIdx);
            return chosen;
        }

        private void StartNewVoteWindow()
        {
            List<ChallengeDef> pool = GetEligiblePool();
            if (pool.Count < 4) return;

            for (int i = 0; i < 4; i++)
            {
                _candidates[i] = PickWeightedAndRemove(pool);
            }

            _phase = VotePhase.Rolling;
            _plannedWinner = _runtime.Rng.Next(4);
            _winnerIndex = -1;
            _rouletteCursor = -1;
            _rouletteStepsDone = 0;
            _rouletteTotalSteps = 12;
            _rouletteStepTimer = 0f;

            if (_runtime.FastVotingNextDuration > 0f)
            {
                _phaseTimer = _runtime.FastVotingNextDuration;
                _runtime.FastVotingNextDuration = -1f;
            }
            else
            {
                _phaseTimer = Mathf.Max(2f, _plugin.RollDuration.Value);
            }

            _hud.PlayAppearSound(_plugin.HudSoundVolume.Value);
            _hud.SetVoteVisible(true, _candidates, _phaseTimer, -1, false, _plugin.OpenWindowKey.Value.ToString().ToUpperInvariant());
        }

        private void FinalizeVote(int index)
        {
            _winnerIndex = Mathf.Clamp(index, 0, 3);
            _phase = VotePhase.ShowingResult;
            _phaseTimer = 2.0f;

            _hud.PlaySelectSound(_plugin.HudSoundVolume.Value);
            ActivateChallenge(_candidates[_winnerIndex]);
        }

        private void TriggerInstantChallenge()
        {
            List<ChallengeDef> pool = GetEligiblePool();
            if (pool.Count == 0) return;
            ChallengeDef chosen = PickWeightedAndRemove(pool);
            _hud.PlaySelectSound(_plugin.HudSoundVolume.Value);
            _hud.ShowBanner("INSTANT CHAOS: " + chosen.DisplayName, 2.5f);
            ActivateChallenge(chosen);
        }

        private void ActivateChallenge(ChallengeDef def)
        {
            if (def == null) return;
            if (ChaosPlugin.Log != null) ChaosPlugin.Log.LogInfo("Activating challenge: " + def.DisplayName);

            int curCount;
            _pickedCounts.TryGetValue(def.Id, out curCount);
            _pickedCounts[def.Id] = curCount + 1;

            try
            {
                if (def.OnStart != null) def.OnStart(_runtime);

                if (def.Duration > 0.01f)
                {
                    _activeChallenges.Add(new ActiveChallenge
                    {
                        Def = def,
                        Remaining = def.Duration,
                        TotalDuration = def.Duration
                    });
                }
            }
            catch (Exception ex)
            {
                if (ChaosPlugin.Log != null) ChaosPlugin.Log.LogError("Error activating challenge " + def.Id + ": " + ex);
            }
        }

        private void TriggerBonusRandomChallenge(int count)
        {
            for (int i = 0; i < count; i++)
            {
                List<ChallengeDef> pool = GetEligiblePool();
                for (int p = pool.Count - 1; p >= 0; p--)
                {
                    if (pool[p].Id == "double_trouble" || pool[p].Id == "triple_chaos") pool.RemoveAt(p);
                }
                if (pool.Count == 0) break;
                ChallengeDef def = PickWeightedAndRemove(pool);
                ActivateChallenge(def);
            }
        }
    }
}
