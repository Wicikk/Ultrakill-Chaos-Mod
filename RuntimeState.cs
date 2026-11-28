using System;
using System.Collections.Generic;
using UnityEngine;

namespace UltrakillChaosMod
{
    public enum ChallengeTier
    {
        Fun,
        Buff,
        Easy,
        Medium,
        Hard,
        Extreme,
        Chaos
    }

    public class ChallengeDef
    {
        public string Id;
        public string DisplayName;
        public string ShortTag;
        public ChallengeTier Tier;
        public float Duration;
        public float WeightMultiplier = 1f;
        public bool RequiresActiveCombat;
        public Func<bool> CustomCondition;
        public Action<ChaosRuntime> OnStart;
        public Action<ChaosRuntime, float> OnTick;
        public Action<ChaosRuntime> OnEnd;

        public ChallengeDef(
            string id,
            string displayName,
            ChallengeTier tier,
            float duration,
            Action<ChaosRuntime> onStart,
            Action<ChaosRuntime, float> onTick = null,
            Action<ChaosRuntime> onEnd = null,
            bool requiresActiveCombat = false,
            string shortTag = null,
            float weightMultiplier = 1f,
            Func<bool> customCondition = null)
        {
            Id = id;
            DisplayName = displayName;
            Tier = tier;
            Duration = duration;
            OnStart = onStart;
            OnTick = onTick;
            OnEnd = onEnd;
            RequiresActiveCombat = requiresActiveCombat;
            ShortTag = shortTag;
            WeightMultiplier = weightMultiplier;
            CustomCondition = customCondition;
        }

        public string GetRightLabel()
        {
            if (!string.IsNullOrEmpty(ShortTag))
            {
                return ShortTag;
            }
            if (Duration > 0.01f)
            {
                return string.Format("{0}s", Mathf.RoundToInt(Duration));
            }
            return Tier.ToString().ToUpperInvariant();
        }
    }

    public class ActiveChallenge
    {
        public ChallengeDef Def;
        public float Remaining;
        public float TotalDuration;
    }

    public class DelayedAction
    {
        public float Delay;
        public Action Callback;
    }

    public class ChaosRuntime
    {
        public static ChaosRuntime Instance;

        // Combat & Weapons
        public int NoArmsCount;
        public int NoGunsCount;
        public int ForceFeedbackerCount;
        public int ForceKnuckleblasterCount;
        public int NoWeaponSwitchCount;
        public int ForcedSlotIndex; // 0 = none, 1..6 = forced weapon slot
        public int NoAltFireCount;
        public int NoPrimaryFireCount;
        public int TriggerHappyCount;
        public int AltFireSpamCount;
        public int ChainsawSpamCount;
        public int WeaponRouletteCount;
        public int HyperRouletteCount;
        public int ButterfingersCount;

        // Movement & Physics
        public int NoJumpCount;
        public int MicroJumpCount;
        public int MegaJumpCount;
        public int NoWalljumpCount;
        public int InfWalljumpCount;
        public int NoDashSlideCount;
        public int NoWalkCount;
        public int SlipperyFloorCount;
        public int PermaSlideCount;
        public int AutoBunnyhopCount;
        public int BouncyFloorCount;
        public int JetpackCount;
        public int ReverseGravPulseCount;
        public int SlamSpamCount;
        public int RandomBlinkCount;
        public int DrunkMoveCount;
        public int FloorIsLavaCount;
        public int RandomYeetCount;
        public int RandomDashCount;
        public int LowGravityCount;
        public int ZeroGravityCount;
        public int HeavyGravityCount;
        public int CrushingGravityCount;
        public int TurboSpeedCount;
        public int SonicSpeedCount;
        public int SnailSpeedCount;
        public int FlashSpeedCount;
        public int BirdFlightCount;
        public int SmallPlayerCount;
        public int RocketRideCount;
        public int AutoAimCount;
        public int V1RagedCount;
        public int MagicMushroomsCount;
        public int CrispyAudioCount;
        public int RandomProjectilesCount;
        public int AutoParryCount;
        public int RocketFountainCount;
        public int NoSelfDamageCount;
        public int TinyEnemiesCount;
        public int AngelsWantYouCount;
        public int Ps1ModeCount;
        public int Fps30Count;
        public int Mode25DCount;
        public int FakeDeathsCount;
        public int FlameCount;
        public int PizzaFaceCount;
        public int NoPlayerDamageCount;
        public int BloodMoonCount;
        public float BloodMoonTimer;
        public int HeavyFogCount;
        public float NonLethalNukeUntil;
        public Vector3 NukeTargetPos;
        public int BigHeadCount;
        public int HulkCount;
        public int SpiderManCount;
        public bool EyeOfCthulhuActive;
        public int WarCount;
        public float WarTimeRemaining;
        public readonly List<EnemyIdentifier> WarEnemies = new List<EnemyIdentifier>();
        public int ShotgunBoomCount;
        public int BloodHunterCount;
        public int EnragedEnemiesCount;

        // Input & Camera & Visuals
        public int InvertMoveCount;
        public int InvertLookCount;
        public int HighSensCount;
        public int LowSensCount;
        public int UpsideDownCamCount;
        public int DutchAngleCount;
        public int CamSpinCount;
        public int DrunkCamCount;
        public int EarthquakeCount;
        public int TinyFovCount;
        public int QuakeFovCount;
        public int FisheyeFovCount;
        public int SniperFovCount;
        public int Pixelation144Count;
        public int Pixelation36Count;
        public int WickedVisionCount;
        public int FooledFilterCount;
        public int NoHudCount;
        public int NoCrosshairCount;
        public int FlipHudCount;

        // Audio & Time
        public int LowPitchCount;
        public int HighPitchCount;
        public int SuperLowPitchCount;
        public int ChipmunkPitchCount;
        public int MuteAudioCount;
        public int SlowMoCount;
        public int TurboTimeCount;
        public int HyperTimeCount;
        public int SuperhotCount;

        // Health, Stamina & Style
        public int NoHealCount;
        public int Fragile25HpCount;
        public int GlassCannonCount;
        public int PaperArmorCount;
        public int OneShotDeathCount;
        public int IronSkinCount;
        public int BloodDrainCount;
        public int NoHardDamageCount;
        public int LockHardDamageCount;
        public int InfiniteStaminaCount;
        public int SlowStaminaCount;
        public int NoCooldownsCount;
        public int CoinRainCount;
        public int DoubleStyleCount;
        public int StyleTaxCount;
        public int StyleJackpotCount;
        public int GodlikeParryHealCount;
        public int UltraComboBuffCount;

        // World / Enemies
        public int RadiantEnemiesCount;
        public int UltraRadiantCount;
        public int BombardmentCount;
        public int MeteorShowerCount;
        public int BulletHellSelfCount;
        public int DroneWaveCount;
        public int FilthWaveCount;
        public List<EnemyIdentifier> BlessedByMod = new List<EnemyIdentifier>();
        public List<GameObject> SpawnedMines = new List<GameObject>();

        // Recovery guards so weapons/arms can never stay stuck disabled
        public bool GunsWereBlockedByMod;
        public bool ArmsWereBlockedByMod;

        // Cached baseline values
        public bool HasBaseGravity;
        public Vector3 BaseGravity = new Vector3(0f, -40f, 0f);
        public bool HasBaseWalkSpeed;
        public float BaseWalkSpeed = 1f;
        public bool HasBaseJumpPower;
        public float BaseJumpPower = 1f;
        public bool HasBasePlayerScale;
        public Vector3 BasePlayerScale = Vector3.one;
        public bool HasSavedAutoAim;
        public bool SavedAutoAimEnabled;
        public float SavedMaxHorAim;
        public bool HasSavedAudioVol;
        public float SavedAudioVol = 1f;
        public bool HasSavedPixelization;
        public int SavedPixelizationOption;
        public bool HasSavedFog;
        public bool SavedFogEnabled;
        public FogMode SavedFogMode;
        public Color SavedFogColor;
        public float SavedFogDensity;
        public bool HasSavedFps;
        public int SavedTargetFps = -1;
        public int SavedVSyncCount;
        public bool HasSavedRadiance;
        public bool SavedForceRadiance;
        public float SavedRadianceTier;
        public float LockedAntiHpValue;
        public bool HasSavedHudScales;
        public Vector3 OrigGunScale = Vector3.one;
        public Vector3 OrigStyleMeterScale = Vector3.one;
        public Vector3 OrigStyleInfoScale = Vector3.one;

        // Sub-timers
        public float FastVotingNextDuration = -1f;
        public float WeaponRouletteTimer;
        public float BloodDrainTimer;
        public float LavaGroundedTime;
        public float LavaDamageTimer;
        public float YeetTimer;
        public float RandomDashTimer;
        public float AltSpamTimer;
        public float QuakeTimer;
        public float StyleTaxTimer;
        public float BombardTimer;
        public float GodlikeTimer;
        public float ButterfingersTimer;
        public float BulletSelfTimer;
        public float DroneWaveTimer;
        public float FilthWaveTimer;
        public float GravPulseTimer;
        public float SlamSpamTimer;
        public float BlinkTimer;
        public float StyleJackpotTimer;
        public float MeteorTimer;

        public bool BypassWeaponSwitchLock;
        public bool BypassPitchMod;
        public System.Random Rng = new System.Random();
        public readonly List<DelayedAction> DelayedActions = new List<DelayedAction>();

        public bool IsArmsBlocked { get { return NoArmsCount > 0; } }
        public bool IsGunsBlocked { get { return NoGunsCount > 0; } }

        public float GetPitchMultiplier()
        {
            float mult = 1f;
            if (LowPitchCount > 0) mult *= 0.62f;
            if (HighPitchCount > 0) mult *= 1.48f;
            if (SuperLowPitchCount > 0) mult *= 0.45f;
            if (ChipmunkPitchCount > 0) mult *= 1.80f;
            return mult;
        }

        public float GetTimeScaleMultiplier()
        {
            float mult = 1f;
            if (SlowMoCount > 0) mult *= 0.60f;
            if (TurboTimeCount > 0) mult *= 1.35f;
            if (HyperTimeCount > 0) mult *= 1.65f;
            return mult;
        }

        public float GetSpeedMultiplier()
        {
            if (NoWalkCount > 0) return 0f;
            float mult = 1f;
            if (TurboSpeedCount > 0) mult *= 1.9f;
            if (SonicSpeedCount > 0) mult *= 3.0f;
            if (FlashSpeedCount > 0) mult *= 2.0f;
            if (V1RagedCount > 0) mult *= 1.5f;
            if (UltraComboBuffCount > 0) mult *= 1.5f;
            if (SnailSpeedCount > 0) mult *= 0.45f;
            return mult;
        }

        public float GetDamageTakenMultiplier()
        {
            float mult = 1f;
            if (GlassCannonCount > 0) mult *= 2f;
            if (PaperArmorCount > 0) mult *= 3f;
            if (OneShotDeathCount > 0) mult *= 10f;
            if (IronSkinCount > 0) mult *= 0.5f;
            if (V1RagedCount > 0) mult *= 0.5f;
            return mult;
        }

        public void ResetAllFlagsAndRestore()
        {
            NoArmsCount = 0;
            NoGunsCount = 0;
            ForceFeedbackerCount = 0;
            ForceKnuckleblasterCount = 0;
            NoWeaponSwitchCount = 0;
            ForcedSlotIndex = 0;
            NoAltFireCount = 0;
            NoPrimaryFireCount = 0;
            TriggerHappyCount = 0;
            AltFireSpamCount = 0;
            ChainsawSpamCount = 0;
            WeaponRouletteCount = 0;
            HyperRouletteCount = 0;
            ButterfingersCount = 0;

            NoJumpCount = 0;
            MicroJumpCount = 0;
            MegaJumpCount = 0;
            NoWalljumpCount = 0;
            InfWalljumpCount = 0;
            NoDashSlideCount = 0;
            NoWalkCount = 0;
            SlipperyFloorCount = 0;
            PermaSlideCount = 0;
            AutoBunnyhopCount = 0;
            BouncyFloorCount = 0;
            JetpackCount = 0;
            ReverseGravPulseCount = 0;
            SlamSpamCount = 0;
            RandomBlinkCount = 0;
            DrunkMoveCount = 0;
            FloorIsLavaCount = 0;
            RandomYeetCount = 0;
            RandomDashCount = 0;
            LowGravityCount = 0;
            ZeroGravityCount = 0;
            HeavyGravityCount = 0;
            CrushingGravityCount = 0;
            TurboSpeedCount = 0;
            SonicSpeedCount = 0;
            SnailSpeedCount = 0;
            FlashSpeedCount = 0;
            BirdFlightCount = 0;
            SmallPlayerCount = 0;
            RocketRideCount = 0;
            AutoAimCount = 0;
            V1RagedCount = 0;
            MagicMushroomsCount = 0;
            CrispyAudioCount = 0;
            RandomProjectilesCount = 0;
            AutoParryCount = 0;
            RocketFountainCount = 0;
            NoSelfDamageCount = 0;
            TinyEnemiesCount = 0;
            AngelsWantYouCount = 0;
            Ps1ModeCount = 0;
            Fps30Count = 0;
            Mode25DCount = 0;
            FakeDeathsCount = 0;
            FlameCount = 0;
            PizzaFaceCount = 0;
            NoPlayerDamageCount = 0;
            BloodMoonCount = 0;
            BloodMoonTimer = 0f;
            HeavyFogCount = 0;
            NonLethalNukeUntil = 0f;
            BigHeadCount = 0;
            HulkCount = 0;
            SpiderManCount = 0;
            EyeOfCthulhuActive = false;
            WarCount = 0;
            WarTimeRemaining = 0f;
            WarEnemies.Clear();
            ShotgunBoomCount = 0;
            BloodHunterCount = 0;
            EnragedEnemiesCount = 0;

            InvertMoveCount = 0;
            InvertLookCount = 0;
            HighSensCount = 0;
            LowSensCount = 0;
            UpsideDownCamCount = 0;
            DutchAngleCount = 0;
            CamSpinCount = 0;
            DrunkCamCount = 0;
            EarthquakeCount = 0;
            TinyFovCount = 0;
            QuakeFovCount = 0;
            FisheyeFovCount = 0;
            SniperFovCount = 0;
            Pixelation144Count = 0;
            Pixelation36Count = 0;
            WickedVisionCount = 0;
            FooledFilterCount = 0;
            NoHudCount = 0;
            NoCrosshairCount = 0;
            FlipHudCount = 0;

            LowPitchCount = 0;
            HighPitchCount = 0;
            SuperLowPitchCount = 0;
            ChipmunkPitchCount = 0;
            MuteAudioCount = 0;
            SlowMoCount = 0;
            TurboTimeCount = 0;
            HyperTimeCount = 0;
            SuperhotCount = 0;

            NoHealCount = 0;
            Fragile25HpCount = 0;
            GlassCannonCount = 0;
            PaperArmorCount = 0;
            OneShotDeathCount = 0;
            IronSkinCount = 0;
            BloodDrainCount = 0;
            NoHardDamageCount = 0;
            LockHardDamageCount = 0;
            InfiniteStaminaCount = 0;
            SlowStaminaCount = 0;
            NoCooldownsCount = 0;
            CoinRainCount = 0;
            DoubleStyleCount = 0;
            StyleTaxCount = 0;
            StyleJackpotCount = 0;
            GodlikeParryHealCount = 0;
            UltraComboBuffCount = 0;

            RadiantEnemiesCount = 0;
            UltraRadiantCount = 0;
            BombardmentCount = 0;
            MeteorShowerCount = 0;
            BulletHellSelfCount = 0;
            DroneWaveCount = 0;
            FilthWaveCount = 0;

            WeaponRouletteTimer = 0f;
            BloodDrainTimer = 0f;
            LavaGroundedTime = 0f;
            LavaDamageTimer = 0f;
            YeetTimer = 0f;
            RandomDashTimer = 0f;
            AltSpamTimer = 0f;
            QuakeTimer = 0f;
            StyleTaxTimer = 0f;
            BombardTimer = 0f;
            GodlikeTimer = 0f;
            ButterfingersTimer = 0f;
            BulletSelfTimer = 0f;
            DroneWaveTimer = 0f;
            FilthWaveTimer = 0f;
            DelayedActions.Clear();

            RestoreWorldDefaults();
        }

        public void RestoreWorldDefaults()
        {
            if (HasBaseGravity)
            {
                Physics.gravity = BaseGravity;
            }

            NewMovement nm = GetSingleton<NewMovement>();
            if (nm != null)
            {
                if (HasBaseWalkSpeed) nm.walkSpeed = BaseWalkSpeed;
                if (HasBaseJumpPower) nm.jumpPower = BaseJumpPower;
                if (HasBasePlayerScale) nm.transform.localScale = BasePlayerScale;
                nm.modNoJump = false;
                nm.modNoDashSlide = false;
                nm.modForcedFrictionMultip = 1f;
            }
            WeaponCharges wc = GetSingleton<WeaponCharges>();
            if (wc != null)
            {
                wc.infiniteRocketRide = false;
            }
            if (HasSavedAutoAim)
            {
                CameraFrustumTargeter.isEnabled = SavedAutoAimEnabled;
                CameraFrustumTargeter cft = GetSingleton<CameraFrustumTargeter>();
                if (cft != null) cft.maxHorAim = SavedMaxHorAim;
            }
            if (HasSavedAudioVol)
            {
                AudioListener.volume = SavedAudioVol;
            }
            if (HasSavedFog)
            {
                RenderSettings.fog = SavedFogEnabled;
                RenderSettings.fogMode = SavedFogMode;
                RenderSettings.fogColor = SavedFogColor;
                RenderSettings.fogDensity = SavedFogDensity;
            }
            if (HasSavedFps)
            {
                QualitySettings.vSyncCount = SavedVSyncCount;
                Application.targetFrameRate = SavedTargetFps;
            }

            GunControl gc = GetSingleton<GunControl>();
            if (gc != null && !gc.noWeapons && !gc.stayUnarmed && gc.slots != null && gc.slots.Count > 0)
            {
                if (gc.currentSlotIndex < 1 || gc.currentSlotIndex > gc.slots.Count)
                {
                    gc.currentSlotIndex = 1;
                }
                gc.YesWeapon();
                gc.activated = true;
            }
            GunsWereBlockedByMod = false;

            FistControl fc = GetSingleton<FistControl>();
            if (fc != null)
            {
                fc.YesFist();
            }
            ArmsWereBlockedByMod = false;

            TimeController tc = GetSingleton<TimeController>();
            if (tc != null)
            {
                tc.RestoreTime();
                tc.SetAllPitch(tc.timeScale);
            }

            PostProcessV2_Handler pp = GetSingleton<PostProcessV2_Handler>();
            if (pp != null)
            {
                pp.WickedEffect(false);
                pp.Vignette(false);
                pp.Fooled(false);
                if (HasSavedPixelization)
                {
                    ChallengeRegistry.ApplyPixelization(pp, SavedPixelizationOption);
                }
            }

            if (HasSavedRadiance)
            {
                OptionsManager.forceRadiance = SavedForceRadiance;
                OptionsManager.radianceTier = SavedRadianceTier;
            }

            for (int i = 0; i < BlessedByMod.Count; i++)
            {
                EnemyIdentifier eid = BlessedByMod[i];
                if (eid != null && !eid.dead)
                {
                    eid.Unbless(false);
                }
            }
            BlessedByMod.Clear();

            for (int i = 0; i < SpawnedMines.Count; i++)
            {
                if (SpawnedMines[i] != null) UnityEngine.Object.Destroy(SpawnedMines[i]);
            }
            SpawnedMines.Clear();

            if (HudController.Instance != null)
            {
                if (HudController.Instance.gunCanvas != null)
                {
                    HudController.Instance.gunCanvas.SetActive(true);
                    if (HasSavedHudScales) HudController.Instance.gunCanvas.transform.localScale = OrigGunScale;
                }
                if (HudController.Instance.styleMeter != null)
                {
                    HudController.Instance.styleMeter.SetActive(true);
                    if (HasSavedHudScales) HudController.Instance.styleMeter.transform.localScale = OrigStyleMeterScale;
                }
                if (HudController.Instance.styleInfo != null)
                {
                    HudController.Instance.styleInfo.SetActive(true);
                    if (HasSavedHudScales) HudController.Instance.styleInfo.transform.localScale = OrigStyleInfoScale;
                }
            }
            StatsManager sm = GetSingleton<StatsManager>();
            if (sm != null && sm.crosshair != null && sm.crosshair.transform.parent != null)
            {
                sm.crosshair.transform.parent.gameObject.SetActive(true);
            }
        }

        public static T GetSingleton<T>() where T : MonoSingleton
        {
            return MonoSingleton.GetInstance(typeof(T)) as T;
        }
    }
}
