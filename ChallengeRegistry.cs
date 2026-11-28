using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace UltrakillChaosMod
{
    public static class ChallengeRegistry
    {
        private static readonly MethodInfo SetPixelizationMethod = typeof(PostProcessV2_Handler).GetMethod(
            "SetPixelization",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        private static readonly MethodInfo StartSlideMethod = typeof(NewMovement).GetMethod(
            "StartSlide",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        public static void ApplyPixelization(PostProcessV2_Handler pp, int option)
        {
            if (pp != null && SetPixelizationMethod != null)
            {
                SetPixelizationMethod.Invoke(pp, new object[] { option });
            }
        }

        public static bool HasNormalShotgun()
        {
            GunControl gc = ChaosRuntime.GetSingleton<GunControl>();
            if (gc == null || gc.slot2 == null || gc.slot2.Count == 0) return false;
            for (int i = 0; i < gc.slot2.Count; i++)
            {
                if (gc.slot2[i] != null && gc.slot2[i].GetComponent<Shotgun>() != null)
                {
                    return true;
                }
            }
            return false;
        }

        public static List<ChallengeDef> BuildAll(Action<string> announce, Action triggerFastVote, Action<int> triggerMultiRoll)
        {
            Dictionary<string, EventLogic> logic = new Dictionary<string, EventLogic>(System.StringComparer.OrdinalIgnoreCase);

            // 1. NO ARMS
            logic["no_arms"] = new EventLogic(delegate(ChaosRuntime rt) { rt.NoArmsCount++; rt.ArmsWereBlockedByMod = true; EnforceNoArms(); },
                delegate(ChaosRuntime rt, float dt) { EnforceNoArms(); },
                delegate(ChaosRuntime rt) { rt.NoArmsCount = Mathf.Max(0, rt.NoArmsCount - 1); if (!rt.IsArmsBlocked) RestoreFistSafely(rt); }
            );

            // 2. NO GUNS
            logic["no_guns"] = new EventLogic(delegate(ChaosRuntime rt) { rt.NoGunsCount++; rt.GunsWereBlockedByMod = true; EnforceNoGuns(); },
                delegate(ChaosRuntime rt, float dt) { EnforceNoGuns(); },
                delegate(ChaosRuntime rt) { rt.NoGunsCount = Mathf.Max(0, rt.NoGunsCount - 1); if (!rt.IsGunsBlocked) RestoreGunsSafely(rt); }
            );

            // 3. NO HANDS & NO GUNS
            logic["fully_disarmed"] = new EventLogic(delegate(ChaosRuntime rt) { rt.NoArmsCount++; rt.NoGunsCount++; rt.ArmsWereBlockedByMod = true; rt.GunsWereBlockedByMod = true; EnforceNoArms(); EnforceNoGuns(); },
                delegate(ChaosRuntime rt, float dt) { EnforceNoArms(); EnforceNoGuns(); },
                delegate(ChaosRuntime rt)
                {
                    rt.NoArmsCount = Mathf.Max(0, rt.NoArmsCount - 1);
                    rt.NoGunsCount = Mathf.Max(0, rt.NoGunsCount - 1);
                    if (!rt.IsArmsBlocked) RestoreFistSafely(rt);
                    if (!rt.IsGunsBlocked) RestoreGunsSafely(rt);
                }
            );

            // 4. WEAPON ROULETTE
            logic["weapon_roulette"] = new EventLogic(delegate(ChaosRuntime rt) { rt.WeaponRouletteCount++; rt.WeaponRouletteTimer = 0.1f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    rt.WeaponRouletteTimer -= dt;
                    if (rt.WeaponRouletteTimer <= 0f)
                    {
                        rt.WeaponRouletteTimer = 2.5f;
                        SwitchToRandomWeapon(rt);
                    }
                },
                delegate(ChaosRuntime rt) { rt.WeaponRouletteCount = Mathf.Max(0, rt.WeaponRouletteCount - 1); }
            );

            // 5. REVOLVER ONLY
            logic["revolver_only"] = new EventLogic(delegate(ChaosRuntime rt) { rt.ForcedSlotIndex = 1; ForceSlot(rt, 1); },
                delegate(ChaosRuntime rt, float dt) { if (rt.ForcedSlotIndex == 1) ForceSlot(rt, 1); },
                delegate(ChaosRuntime rt) { if (rt.ForcedSlotIndex == 1) rt.ForcedSlotIndex = 0; }
            );

            // 6. SHOTGUN ONLY
            logic["shotgun_only"] = new EventLogic(delegate(ChaosRuntime rt) { rt.ForcedSlotIndex = 2; ForceSlot(rt, 2); },
                delegate(ChaosRuntime rt, float dt) { if (rt.ForcedSlotIndex == 2) ForceSlot(rt, 2); },
                delegate(ChaosRuntime rt) { if (rt.ForcedSlotIndex == 2) rt.ForcedSlotIndex = 0; }
            );

            // 7. NAILGUN / SAW ONLY
            logic["nailgun_only"] = new EventLogic(delegate(ChaosRuntime rt) { rt.ForcedSlotIndex = 3; ForceSlot(rt, 3); },
                delegate(ChaosRuntime rt, float dt) { if (rt.ForcedSlotIndex == 3) ForceSlot(rt, 3); },
                delegate(ChaosRuntime rt) { if (rt.ForcedSlotIndex == 3) rt.ForcedSlotIndex = 0; }
            );

            // 8. NO ALT-FIRE
            logic["no_alt_fire"] = new EventLogic(delegate(ChaosRuntime rt) { rt.NoAltFireCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.NoAltFireCount = Mathf.Max(0, rt.NoAltFireCount - 1); }
            );

            // 9. NO PRIMARY FIRE
            logic["no_primary_fire"] = new EventLogic(delegate(ChaosRuntime rt) { rt.NoPrimaryFireCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.NoPrimaryFireCount = Mathf.Max(0, rt.NoPrimaryFireCount - 1); }
            );

            // 10. AUTO FIRE
            logic["trigger_happy"] = new EventLogic(delegate(ChaosRuntime rt) { rt.TriggerHappyCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.TriggerHappyCount = Mathf.Max(0, rt.TriggerHappyCount - 1); }
            );

            // 11. MORE VARIANTS!
            logic["butterfingers"] = new EventLogic(delegate(ChaosRuntime rt) { rt.ButterfingersCount++; rt.ButterfingersTimer = 1.8f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    rt.ButterfingersTimer -= dt;
                    if (rt.ButterfingersTimer <= 0f)
                    {
                        rt.ButterfingersTimer = 1.8f;
                        GunControl gc = ChaosRuntime.GetSingleton<GunControl>();
                        if (gc != null && gc.activated && gc.slots != null && gc.currentSlotIndex >= 1 && gc.currentSlotIndex <= gc.slots.Count)
                        {
                            List<GameObject> curSlotList = gc.slots[gc.currentSlotIndex - 1];
                            if (curSlotList != null && curSlotList.Count > 1)
                            {
                                int nextVar = (gc.currentVariationIndex + 1) % curSlotList.Count;
                                rt.BypassWeaponSwitchLock = true;
                                try { gc.SwitchWeapon(gc.currentSlotIndex, nextVar, false, false, false); }
                                finally { rt.BypassWeaponSwitchLock = false; }
                            }
                            else
                            {
                                SwitchToRandomWeapon(rt);
                            }
                        }
                    }
                },
                delegate(ChaosRuntime rt) { rt.ButterfingersCount = Mathf.Max(0, rt.ButterfingersCount - 1); }
            );

            // 12. NO JUMPING
            logic["no_jump"] = new EventLogic(delegate(ChaosRuntime rt) { rt.NoJumpCount++; },
                delegate(ChaosRuntime rt, float dt) { NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>(); if (nm != null) nm.modNoJump = true; },
                delegate(ChaosRuntime rt)
                {
                    rt.NoJumpCount = Mathf.Max(0, rt.NoJumpCount - 1);
                    if (rt.NoJumpCount == 0) { NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>(); if (nm != null) nm.modNoJump = false; }
                }
            );

            // 13. NO DASH & SLIDE
            logic["no_dash_slide"] = new EventLogic(delegate(ChaosRuntime rt) { rt.NoDashSlideCount++; },
                delegate(ChaosRuntime rt, float dt)
                {
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm != null) { nm.modNoDashSlide = true; if (nm.sliding) nm.StopSlide(); }
                },
                delegate(ChaosRuntime rt)
                {
                    rt.NoDashSlideCount = Mathf.Max(0, rt.NoDashSlideCount - 1);
                    if (rt.NoDashSlideCount == 0) { NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>(); if (nm != null) nm.modNoDashSlide = false; }
                }
            );

            // 14. NO WALKING
            logic["no_walking"] = new EventLogic(delegate(ChaosRuntime rt) { EnsureBaseWalkSpeed(rt); rt.NoWalkCount++; ApplyCurrentWalkSpeed(rt); },
                delegate(ChaosRuntime rt, float dt) { ApplyCurrentWalkSpeed(rt); },
                delegate(ChaosRuntime rt) { rt.NoWalkCount = Mathf.Max(0, rt.NoWalkCount - 1); ApplyCurrentWalkSpeed(rt); }
            );

            // 15. ONLY SLIDE
            logic["perma_slide"] = new EventLogic(delegate(ChaosRuntime rt) { rt.PermaSlideCount++; },
                delegate(ChaosRuntime rt, float dt)
                {
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm != null && nm.activated && !nm.dead && !nm.sliding && !nm.modNoDashSlide && nm.gc != null && nm.gc.onGround && StartSlideMethod != null)
                    {
                        StartSlideMethod.Invoke(nm, null);
                    }
                },
                delegate(ChaosRuntime rt)
                {
                    rt.PermaSlideCount = Mathf.Max(0, rt.PermaSlideCount - 1);
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm != null && nm.sliding) nm.StopSlide();
                }
            );

            // 16. MOON GRAVITY
            logic["moon_gravity"] = new EventLogic(delegate(ChaosRuntime rt) { EnsureBaseGravity(rt); rt.LowGravityCount++; ApplyCurrentGravity(rt); },
                null,
                delegate(ChaosRuntime rt) { rt.LowGravityCount = Mathf.Max(0, rt.LowGravityCount - 1); ApplyCurrentGravity(rt); }
            );

            // 17. SONIC!!
            logic["sonic_speed"] = new EventLogic(delegate(ChaosRuntime rt) { EnsureBaseWalkSpeed(rt); rt.SonicSpeedCount++; ApplyCurrentWalkSpeed(rt); },
                delegate(ChaosRuntime rt, float dt) { ApplyCurrentWalkSpeed(rt); },
                delegate(ChaosRuntime rt) { rt.SonicSpeedCount = Mathf.Max(0, rt.SonicSpeedCount - 1); ApplyCurrentWalkSpeed(rt); }
            );

            // 18. BUNNYHOP
            logic["auto_bunnyhop"] = new EventLogic(delegate(ChaosRuntime rt) { rt.AutoBunnyhopCount++; },
                delegate(ChaosRuntime rt, float dt)
                {
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm != null && nm.activated && !nm.dead && !nm.modNoJump && nm.gc != null && nm.gc.onGround)
                    {
                        nm.Jump();
                    }
                },
                delegate(ChaosRuntime rt) { rt.AutoBunnyhopCount = Mathf.Max(0, rt.AutoBunnyhopCount - 1); }
            );

            // 19. UNCONTROLLABLE LAUNCHES
            logic["random_dashes"] = new EventLogic(delegate(ChaosRuntime rt) { rt.RandomDashCount++; rt.RandomDashTimer = 2f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    rt.RandomDashTimer -= dt;
                    if (rt.RandomDashTimer <= 0f)
                    {
                        rt.RandomDashTimer = 2.5f;
                        NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                        if (nm != null && !nm.dead)
                        {
                            Vector3 dir = new Vector3((float)(rt.Rng.NextDouble() * 2.0 - 1.0), 0.1f, (float)(rt.Rng.NextDouble() * 2.0 - 1.0)).normalized;
                            nm.Launch(dir * 55f, 1.4f, true);
                        }
                    }
                },
                delegate(ChaosRuntime rt) { rt.RandomDashCount = Mathf.Max(0, rt.RandomDashCount - 1); }
            );

            // 20. INVERTED WASD
            logic["invert_move"] = new EventLogic(delegate(ChaosRuntime rt) { rt.InvertMoveCount++; }, null,
                delegate(ChaosRuntime rt) { rt.InvertMoveCount = Mathf.Max(0, rt.InvertMoveCount - 1); }
            );

            // 21. INVERTED MOUSE AIM
            logic["invert_look"] = new EventLogic(delegate(ChaosRuntime rt) { rt.InvertLookCount++; }, null,
                delegate(ChaosRuntime rt) { rt.InvertLookCount = Mathf.Max(0, rt.InvertLookCount - 1); }
            );

            // 22. UPSIDE DOWN CAMERA
            logic["upside_down_cam"] = new EventLogic(delegate(ChaosRuntime rt) { rt.UpsideDownCamCount++; }, null,
                delegate(ChaosRuntime rt) { rt.UpsideDownCamCount = Mathf.Max(0, rt.UpsideDownCamCount - 1); }
            );

            // 23. BARREL ROLL CAMERA
            logic["camera_spin"] = new EventLogic(delegate(ChaosRuntime rt) { rt.CamSpinCount++; }, null,
                delegate(ChaosRuntime rt) { rt.CamSpinCount = Mathf.Max(0, rt.CamSpinCount - 1); }
            );

            // 24. DRUNK CAMERA
            logic["drunk_cam"] = new EventLogic(delegate(ChaosRuntime rt) { rt.DrunkCamCount++; }, null,
                delegate(ChaosRuntime rt) { rt.DrunkCamCount = Mathf.Max(0, rt.DrunkCamCount - 1); }
            );

            // 25. SHAKE!
            logic["earthquake"] = new EventLogic(delegate(ChaosRuntime rt) { rt.EarthquakeCount++; rt.QuakeTimer = 0.1f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    rt.QuakeTimer -= dt;
                    if (rt.QuakeTimer <= 0f)
                    {
                        rt.QuakeTimer = 0.45f;
                        CameraController cc = ChaosRuntime.GetSingleton<CameraController>();
                        if (cc != null) cc.CameraShake(0.65f);
                    }
                },
                delegate(ChaosRuntime rt) { rt.EarthquakeCount = Mathf.Max(0, rt.EarthquakeCount - 1); }
            );

            // 26. QUAKE PRO
            logic["quake_fov"] = new EventLogic(delegate(ChaosRuntime rt) { rt.QuakeFovCount++; }, null,
                delegate(ChaosRuntime rt) { rt.QuakeFovCount = Mathf.Max(0, rt.QuakeFovCount - 1); }
            );

            // 27. 144P GRAPHICS
            logic["potato_144"] = new EventLogic(delegate(ChaosRuntime rt) { SavePixel(rt); rt.Pixelation144Count++; ApplyCurrentPixel(rt); },
                null,
                delegate(ChaosRuntime rt) { rt.Pixelation144Count = Mathf.Max(0, rt.Pixelation144Count - 1); ApplyCurrentPixel(rt); }
            );

            // 28. NO HUD
            logic["no_hud"] = new EventLogic(delegate(ChaosRuntime rt) { rt.NoHudCount++; SetGameHudVisible(false); },
                delegate(ChaosRuntime rt, float dt) { SetGameHudVisible(false); },
                delegate(ChaosRuntime rt) { rt.NoHudCount = Mathf.Max(0, rt.NoHudCount - 1); if (rt.NoHudCount == 0) SetGameHudVisible(true); }
            );

            // 29. LOW PITCHED
            logic["low_pitched"] = new EventLogic(delegate(ChaosRuntime rt) { rt.LowPitchCount++; ApplyCurrentPitch(rt); },
                delegate(ChaosRuntime rt, float dt) { ApplyCurrentPitch(rt); },
                delegate(ChaosRuntime rt) { rt.LowPitchCount = Mathf.Max(0, rt.LowPitchCount - 1); ApplyCurrentPitch(rt); }
            );

            // 30. SLOW-MO
            logic["slow_mo"] = new EventLogic(delegate(ChaosRuntime rt) { rt.SlowMoCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.SlowMoCount = Mathf.Max(0, rt.SlowMoCount - 1); RestoreTimeSafely(); }
            );

            // 31. FASTERRR!!
            logic["turbo_time"] = new EventLogic(delegate(ChaosRuntime rt) { rt.TurboTimeCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.TurboTimeCount = Mathf.Max(0, rt.TurboTimeCount - 1); RestoreTimeSafely(); }
            );

            // 32. FAST VOTING
            logic["fast_voting"] = new EventLogic(delegate(ChaosRuntime rt) { rt.FastVotingNextDuration = 3f; if (triggerFastVote != null) triggerFastVote(); },
                null, null);

            // 33. 50% 1 HP / 50% FULL HEAL
            logic["coin_flip_hp"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm == null) return;
                    if (rt.Rng.Next(2) == 0) { nm.hp = 1; nm.FakeHurt(false); announce("UNLUCKY! HP SET TO 1!"); }
                    else { nm.ResetHardDamage(); nm.FullHeal(false); nm.FullStamina(); announce("LUCKY! FULL HEAL + STAMINA!"); }
                },
                null, null);

            // 34. 1 HP + NO HEAL
            logic["one_hp_no_heal"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    rt.NoHealCount++;
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm != null) { nm.hp = 1; nm.FakeHurt(false); }
                },
                delegate(ChaosRuntime rt, float dt)
                {
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm != null && nm.hp > 1) nm.hp = 1;
                },
                delegate(ChaosRuntime rt) { rt.NoHealCount = Mathf.Max(0, rt.NoHealCount - 1); }
            );

            // 35. ANTI-BLOOD
            logic["no_healing"] = new EventLogic(delegate(ChaosRuntime rt) { rt.NoHealCount++; }, null,
                delegate(ChaosRuntime rt) { rt.NoHealCount = Mathf.Max(0, rt.NoHealCount - 1); }
            );

            // 36. MORE DAMAGE
            logic["glass_cannon"] = new EventLogic(delegate(ChaosRuntime rt) { rt.GlassCannonCount++; rt.InfiniteStaminaCount++; },
                delegate(ChaosRuntime rt, float dt) { NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>(); if (nm != null) nm.boostCharge = 300f; },
                delegate(ChaosRuntime rt)
                {
                    rt.GlassCannonCount = Mathf.Max(0, rt.GlassCannonCount - 1);
                    rt.InfiniteStaminaCount = Mathf.Max(0, rt.InfiniteStaminaCount - 1);
                }
            );

            // 37. ULTRAPAINT
            logic["one_shot"] = new EventLogic(delegate(ChaosRuntime rt) { rt.OneShotDeathCount++; }, null,
                delegate(ChaosRuntime rt) { rt.OneShotDeathCount = Mathf.Max(0, rt.OneShotDeathCount - 1); }
            );

            // 38. HP DRAIN
            logic["blood_drain"] = new EventLogic(delegate(ChaosRuntime rt) { rt.BloodDrainCount++; rt.BloodDrainTimer = 0.5f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    rt.BloodDrainTimer -= dt;
                    if (rt.BloodDrainTimer <= 0f)
                    {
                        rt.BloodDrainTimer = 0.5f;
                        NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                        if (nm != null && nm.hp > 1) nm.hp = Mathf.Max(1, nm.hp - 2);
                    }
                },
                delegate(ChaosRuntime rt) { rt.BloodDrainCount = Mathf.Max(0, rt.BloodDrainCount - 1); }
            );

            // 39. INFINITE STAMINA
            logic["infinite_stamina"] = new EventLogic(delegate(ChaosRuntime rt) { rt.InfiniteStaminaCount++; },
                delegate(ChaosRuntime rt, float dt) { NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>(); if (nm != null) nm.boostCharge = 300f; },
                delegate(ChaosRuntime rt) { rt.InfiniteStaminaCount = Mathf.Max(0, rt.InfiniteStaminaCount - 1); }
            );

            // 40. ZERO WEAPON COOLDOWNS (5s)
            logic["no_cooldowns"] = new EventLogic(delegate(ChaosRuntime rt) { rt.NoCooldownsCount++; },
                delegate(ChaosRuntime rt, float dt) { WeaponCharges wc = ChaosRuntime.GetSingleton<WeaponCharges>(); if (wc != null) wc.MaxCharges(); },
                delegate(ChaosRuntime rt) { rt.NoCooldownsCount = Mathf.Max(0, rt.NoCooldownsCount - 1); }
            );

            // 41. OverHeal Orb
            logic["overheal"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm != null) { nm.ResetHardDamage(); nm.SuperCharge(); }
                    else { PlatformerMovement pm = ChaosRuntime.GetSingleton<PlatformerMovement>(); if (pm != null) pm.AddExtraHit(3); }
                    announce("OverHeal Orb: 200 HP!");
                },
                null, null);

            // 42. DUAL WIELD (15s)
            logic["dual_wield"] = new EventLogic(delegate(ChaosRuntime rt) { GrantDualWield(1, 15f); },
                null, null);

            // 43. MACHINE IS GOD (replaces QUAD WIELD - 4 weapons at once, 10s)
            logic["quad_wield"] = new EventLogic(delegate(ChaosRuntime rt) { GrantDualWield(3, 10f); announce("MACHINE IS GOD!"); },
                null, null);

            // 44. DOUBLE STYLE POINTS
            logic["double_style"] = new EventLogic(delegate(ChaosRuntime rt) { rt.DoubleStyleCount++; }, null,
                delegate(ChaosRuntime rt) { rt.DoubleStyleCount = Mathf.Max(0, rt.DoubleStyleCount - 1); }
            );

            // 45. ULTRA RADIANT ENEMIES
            logic["ultra_radiant"] = new EventLogic(delegate(ChaosRuntime rt) { EnableRadiance(rt, 3f); rt.UltraRadiantCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.UltraRadiantCount = Mathf.Max(0, rt.UltraRadiantCount - 1); RestoreRadianceIfDone(rt); });

            // 46. SANDIFY LIVE ENEMIES
            logic["sandify_enemies"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    EnemyTracker et = ChaosRuntime.GetSingleton<EnemyTracker>();
                    if (et == null) return;
                    List<EnemyIdentifier> enemies = et.GetCurrentEnemies();
                    if (enemies == null) return;
                    for (int i = 0; i < enemies.Count; i++) if (enemies[i] != null && !enemies[i].dead) enemies[i].Sandify(true);
                },
                null, null);

            // 47. NO KILLING ALLOWED (0 player damage)
            logic["bless_random_enemy"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    rt.NoPlayerDamageCount++;
                    announce("NO KILLS ALLOWED! 0 PLAYER DAMAGE!");
                },
                null,
                delegate(ChaosRuntime rt)
                {
                    rt.NoPlayerDamageCount = Mathf.Max(0, rt.NoPlayerDamageCount - 1);
                });

            // 48. AIRSTRIKE
            logic["bombardment"] = new EventLogic(delegate(ChaosRuntime rt) { rt.BombardmentCount++; rt.BombardTimer = 1.8f; announce("KEEP MOVING! AIRSTRIKES INCOMING!"); },
                delegate(ChaosRuntime rt, float dt)
                {
                    rt.BombardTimer -= dt;
                    if (rt.BombardTimer <= 0f)
                    {
                        rt.BombardTimer = 2.2f;
                        NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                        if (nm != null && !nm.dead)
                        {
                            Vector3 targetPos = nm.transform.position;
                            rt.DelayedActions.Add(new DelayedAction
                            {
                                Delay = 0.85f,
                                Callback = delegate
                                {
                                    DefaultReferenceManager drm = ChaosRuntime.GetSingleton<DefaultReferenceManager>();
                                    if (drm != null && drm.explosion != null)
                                    {
                                        UnityEngine.Object.Instantiate(drm.explosion, targetPos, Quaternion.identity);
                                    }
                                }
                            });
                        }
                    }
                },
                delegate(ChaosRuntime rt) { rt.BombardmentCount = Mathf.Max(0, rt.BombardmentCount - 1); }
            );

            // 49. 20 FILTH
            logic["spawn_filth"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Filth, 20, false, rt.Rng); }, null, null);

            // 50. 10 STRAYS
            logic["spawn_stray"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Stray, 10, false, rt.Rng); }, null, null);

            // 51. 15 DRONES
            logic["spawn_drones"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Drone, 15, true, rt.Rng); }, null, null);

            // 52. 5 MALICIOUS FACES
            logic["spawn_maurice"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.MaliciousFace, 5, true, rt.Rng); }, null, null);

            // 53. 4 CERBERS
            logic["spawn_cerberus"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Cerberus, 4, false, rt.Rng); }, null, null);

            // 54. SPAWN MINDFLAYER!!
            logic["spawn_mindflayer"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Mindflayer, 1, true, rt.Rng); announce("MINDFLAYER SPAWNED!"); }, null, null);

            // 55. 10 SOLDIERS
            logic["spawn_soldiers"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Soldier, 10, false, rt.Rng); }, null, null);

            // 56. 3 GUTTERMAN AND GUTTERTANK
            logic["spawn_gutter_combo"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    SpawnEnemies(EnemyType.Gutterman, 3, false, rt.Rng);
                    SpawnEnemies(EnemyType.Guttertank, 3, false, rt.Rng);
                    announce("3 GUTTERMEN + 3 GUTTERTANKS!");
                },
                null, null);

            // 57. SPAWN COMBO
            logic["spawn_combo_bosses"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    EnemyType[] bosses = new EnemyType[]
                    {
                        EnemyType.Cerberus, EnemyType.Swordsmachine, EnemyType.MaliciousFace,
                        EnemyType.Ferryman, EnemyType.HideousMass, EnemyType.Sisyphus,
                        EnemyType.Mindflayer, EnemyType.VeryCancerousRodent, EnemyType.Guttertank, EnemyType.V2
                    };
                    bool[] bossFly = new bool[] { false, false, true, false, false, false, true, false, false, false };

                    int bossCount = 5 + rt.Rng.Next(2);
                    for (int i = 0; i < bossCount; i++)
                    {
                        int pick = rt.Rng.Next(bosses.Length);
                        SpawnEnemies(bosses[pick], 1, bossFly[pick], rt.Rng);
                    }
                    SpawnEnemies(EnemyType.Filth, 6, false, rt.Rng);
                    SpawnEnemies(EnemyType.Drone, 4, true, rt.Rng);
                    announce("BOSS RUSH COMBO!");
                },
                null, null);

            // 58. SPAWN INSURRECTIONIST!!
            logic["spawn_insurrectionist"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Sisyphus, 1, false, rt.Rng); announce("SISYPHEAN INSURRECTIONIST!"); }, null, null);

            // 59. SPAWN HIDEOUS MASS!!
            logic["spawn_hideous_mass"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.HideousMass, 1, false, rt.Rng); announce("HIDEOUS MASS INBOUND!"); }, null, null);

            // 60. 5 STALKERS
            logic["spawn_stalkers"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Stalker, 5, false, rt.Rng); }, null, null);

            // 61. SPAWN IDOL + MAURICE
            logic["spawn_idol_maurice"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    SpawnEnemies(EnemyType.MaliciousFace, 1, true, rt.Rng);
                    SpawnEnemies(EnemyType.Idol, 1, false, rt.Rng);
                    announce("KILL THE IDOL FIRST!");
                },
                null, null);

            // 62. SPAWN VERY CANCEROUS RODENT
            logic["spawn_mega_rat"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.VeryCancerousRodent, 1, false, rt.Rng); announce("THE GIANT RAT!"); }, null, null);

            // 63. SPAWN BIG JOHNATOR!!
            logic["spawn_big_johnator"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.BigJohnator, 1, false, rt.Rng); }, null, null);

            // 64. DRONE INVASION
            logic["spawn_drone_wave"] = new EventLogic(delegate(ChaosRuntime rt) { rt.DroneWaveCount++; rt.DroneWaveTimer = 0.5f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    rt.DroneWaveTimer -= dt;
                    if (rt.DroneWaveTimer <= 0f)
                    {
                        rt.DroneWaveTimer = 4.0f;
                        SpawnEnemies(EnemyType.Drone, 2, true, rt.Rng);
                    }
                },
                delegate(ChaosRuntime rt) { rt.DroneWaveCount = Mathf.Max(0, rt.DroneWaveCount - 1); });

            // 65. FILTH APOCALYPSE
            logic["spawn_filth_wave"] = new EventLogic(delegate(ChaosRuntime rt) { rt.FilthWaveCount++; rt.FilthWaveTimer = 0.5f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    rt.FilthWaveTimer -= dt;
                    if (rt.FilthWaveTimer <= 0f)
                    {
                        rt.FilthWaveTimer = 3.5f;
                        SpawnEnemies(EnemyType.Filth, 3, false, rt.Rng);
                    }
                },
                delegate(ChaosRuntime rt) { rt.FilthWaveCount = Mathf.Max(0, rt.FilthWaveCount - 1); });

            // 66. RANDOM ENEMY PARTY
            logic["spawn_random_party"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    EnemyType[] pool = new EnemyType[] { EnemyType.Filth, EnemyType.Stray, EnemyType.Schism, EnemyType.Soldier, EnemyType.Drone, EnemyType.Streetcleaner, EnemyType.Virtue, EnemyType.Mannequin };
                    bool[] isFlying = new bool[] { false, false, false, false, true, false, true, false };
                    for (int i = 0; i < 4; i++)
                    {
                        int pick = rt.Rng.Next(pool.Length);
                        SpawnEnemies(pool[pick], 1, isFlying[pick], rt.Rng);
                    }
                },
                null, null);

            // 67. SPAWN V2
            logic["spawn_v2"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.V2, 1, false, rt.Rng); announce("V2 HAS ENTERED THE ARENA!"); }, null, null);

            // 68. MINOS PRIME (rare)
            logic["spawn_minos_prime"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.MinosPrime, 1, false, rt.Rng); announce("PREPARE THYSELF!"); }, null, null);

            // 69. FLIP HUD STATS UPSIDE DOWN
            logic["flip_hud_stats"] = new EventLogic(delegate(ChaosRuntime rt) { rt.FlipHudCount++; SetGameHudFlipped(rt, true); },
                delegate(ChaosRuntime rt, float dt) { SetGameHudFlipped(rt, true); },
                delegate(ChaosRuntime rt) { rt.FlipHudCount = Mathf.Max(0, rt.FlipHudCount - 1); if (rt.FlipHudCount == 0) SetGameHudFlipped(rt, false); }
            );

            // 70. LANDMINES EVERYWHERE!
            logic["landmines_everywhere"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    SpawnLandminesAroundPlayer(rt, 12);
                    announce("WATCH YOUR STEP! LANDMINES!");
                },
                null, null);

            // 71. SUPERHOT MODE
            logic["superhot_mode"] = new EventLogic(delegate(ChaosRuntime rt) { rt.SuperhotCount++; announce("TIME MOVES WHEN YOU MOVE!"); },
                null,
                delegate(ChaosRuntime rt) { rt.SuperhotCount = Mathf.Max(0, rt.SuperhotCount - 1); RestoreTimeSafely(); }
            );

            // 72. TRAMPOLINE FLOOR!
            logic["bouncy_floor"] = new EventLogic(delegate(ChaosRuntime rt) { rt.BouncyFloorCount++; },
                delegate(ChaosRuntime rt, float dt)
                {
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm != null && nm.activated && !nm.dead && nm.gc != null && nm.gc.onGround)
                    {
                        nm.LaunchUp(1.75f);
                    }
                },
                delegate(ChaosRuntime rt) { rt.BouncyFloorCount = Mathf.Max(0, rt.BouncyFloorCount - 1); }
            );

            // 73. GRAVITY PULSE SHOCKS
            logic["reverse_grav_pulse"] = new EventLogic(delegate(ChaosRuntime rt) { rt.ReverseGravPulseCount++; rt.GravPulseTimer = 3.2f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    rt.GravPulseTimer -= dt;
                    if (rt.GravPulseTimer <= 0f)
                    {
                        rt.GravPulseTimer = 3.8f;
                        NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                        if (nm != null && !nm.dead) nm.LaunchUp(2.1f);
                    }
                },
                delegate(ChaosRuntime rt) { rt.ReverseGravPulseCount = Mathf.Max(0, rt.ReverseGravPulseCount - 1); }
            );

            // 74. MEGA JUMP!!!!
            logic["mega_jump"] = new EventLogic(delegate(ChaosRuntime rt) { EnsureBaseJumpPower(rt); rt.MegaJumpCount++; ApplyCurrentJumpPower(rt); },
                null,
                delegate(ChaosRuntime rt) { rt.MegaJumpCount = Mathf.Max(0, rt.MegaJumpCount - 1); ApplyCurrentJumpPower(rt); }
            );

            // 75. FORCED GROUND SLAMS
            logic["slam_spam"] = new EventLogic(delegate(ChaosRuntime rt) { rt.SlamSpamCount++; rt.SlamSpamTimer = 2.5f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    rt.SlamSpamTimer -= dt;
                    if (rt.SlamSpamTimer <= 0f)
                    {
                        rt.SlamSpamTimer = 3.0f;
                        NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                        if (nm != null && !nm.dead && nm.gc != null && !nm.gc.onGround)
                        {
                            nm.Slamdown(1.2f);
                        }
                    }
                },
                delegate(ChaosRuntime rt) { rt.SlamSpamCount = Mathf.Max(0, rt.SlamSpamCount - 1); }
            );

            // 76. ENDERMAN BLINK
            logic["random_blink"] = new EventLogic(delegate(ChaosRuntime rt) { rt.RandomBlinkCount++; rt.BlinkTimer = 2.5f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    rt.BlinkTimer -= dt;
                    if (rt.BlinkTimer <= 0f)
                    {
                        rt.BlinkTimer = 3.8f;
                        NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                        if (nm != null && !nm.dead)
                        {
                            Vector3 blinkPos = FindSafeSpawnPos(nm.transform.position, nm.transform.forward, false, rt.Rng, 3.5f, 8.0f);
                            nm.transform.position = blinkPos + Vector3.up * 0.6f;
                        }
                    }
                },
                delegate(ChaosRuntime rt) { rt.RandomBlinkCount = Mathf.Max(0, rt.RandomBlinkCount - 1); }
            );

            // 77. WOBBLY DRUNK WALK
            logic["drunk_movement"] = new EventLogic(delegate(ChaosRuntime rt) { rt.DrunkMoveCount++; }, null,
                delegate(ChaosRuntime rt) { rt.DrunkMoveCount = Mathf.Max(0, rt.DrunkMoveCount - 1); }
            );

            // 78. RAILCANNON ONLY (3.2x charge speed)
            logic["railcannon_only"] = new EventLogic(delegate(ChaosRuntime rt) { rt.ForcedSlotIndex = 4; ForceSlot(rt, 4); },
                delegate(ChaosRuntime rt, float dt)
                {
                    if (rt.ForcedSlotIndex == 4) ForceSlot(rt, 4);
                    WeaponCharges wc = ChaosRuntime.GetSingleton<WeaponCharges>();
                    if (wc != null && wc.raicharge < 5f)
                    {
                        // Normal Charge adds 0.3125/sec (16s total); +2.2x extra = 3.2x speed
                        wc.raicharge = Mathf.Min(5f, wc.raicharge + dt * 0.3125f * 2.2f);
                    }
                },
                delegate(ChaosRuntime rt) { if (rt.ForcedSlotIndex == 4) rt.ForcedSlotIndex = 0; }
            );

            // 79. ROCKET LAUNCHER ONLY
            logic["rocket_only"] = new EventLogic(delegate(ChaosRuntime rt) { rt.ForcedSlotIndex = 5; ForceSlot(rt, 5); },
                delegate(ChaosRuntime rt, float dt) { if (rt.ForcedSlotIndex == 5) ForceSlot(rt, 5); },
                delegate(ChaosRuntime rt) { if (rt.ForcedSlotIndex == 5) rt.ForcedSlotIndex = 0; }
            );

            // 80. INFINITE COINS & SAWS
            logic["coin_rain_buff"] = new EventLogic(delegate(ChaosRuntime rt) { rt.CoinRainCount++; },
                delegate(ChaosRuntime rt, float dt)
                {
                    WeaponCharges wc = ChaosRuntime.GetSingleton<WeaponCharges>();
                    if (wc != null)
                    {
                        wc.rev1charge = 400f;
                        wc.shoSawCharge = 1f;
                        wc.shoSawAmount = 1;
                        wc.naiSaws = 10f;
                    }
                },
                delegate(ChaosRuntime rt) { rt.CoinRainCount = Mathf.Max(0, rt.CoinRainCount - 1); }
            );

            // 81. EACH KILL GIVE BLOOD (+25 HP per kill, 14s)
            logic["style_jackpot"] = new EventLogic(delegate(ChaosRuntime rt) { rt.StyleJackpotCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.StyleJackpotCount = Mathf.Max(0, rt.StyleJackpotCount - 1); }
            );

            // 82. NO KILLS FOR 10S BET
            logic["pacifist_bet"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    StatsManager sm = ChaosRuntime.GetSingleton<StatsManager>();
                    int startKills = sm != null ? sm.kills : 0;
                    announce("DON'T KILL FOR 10S!");
                    rt.DelayedActions.Add(new DelayedAction
                    {
                        Delay = 10f,
                        Callback = delegate
                        {
                            StatsManager smNow = ChaosRuntime.GetSingleton<StatsManager>();
                            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                            if (smNow == null || nm == null || nm.dead) return;
                            if (smNow.kills <= startKills)
                            {
                                nm.GetHealth(40, false, false, false);
                                announce("PACIFIST WON! +40 HP!");
                            }
                            else
                            {
                                ApplyNonLethalDrain(nm, 30, true);
                                announce("PACIFIST FAILED! -30 HP!");
                            }
                        }
                    });
                },
                null, null);

            // 83. STAMINA + HARD DMG REGEN
            logic["godlike_parry_heal"] = new EventLogic(delegate(ChaosRuntime rt) { rt.GodlikeParryHealCount++; rt.GodlikeTimer = 1.5f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    rt.GodlikeTimer -= dt;
                    if (rt.GodlikeTimer <= 0f)
                    {
                        rt.GodlikeTimer = 1.5f;
                        NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                        if (nm != null && !nm.dead)
                        {
                            nm.ResetHardDamage();
                            nm.boostCharge = Mathf.Min(300f, nm.boostCharge + 100f);
                        }
                    }
                },
                delegate(ChaosRuntime rt) { rt.GodlikeParryHealCount = Mathf.Max(0, rt.GodlikeParryHealCount - 1); }
            );

            // 84. 10 SCHISMS
            logic["spawn_10_schisms"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Schism, 10, false, rt.Rng); }, null, null);

            // 85. 6 STREETCLEANERS
            logic["spawn_6_streetcleaners"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Streetcleaner, 6, false, rt.Rng); }, null, null);

            // 86. 6 VIRTUES
            logic["spawn_6_virtues"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Virtue, 6, true, rt.Rng); }, null, null);

            // 87. 8 MANNEQUINS
            logic["spawn_8_mannequins"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Mannequin, 8, false, rt.Rng); }, null, null);

            // 88. 4 SENTRIES
            logic["spawn_4_sentries"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Turret, 4, false, rt.Rng); }, null, null);

            // 89. 3 SWORDSMACHINES!!
            logic["spawn_3_swordsmachines"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Swordsmachine, 3, false, rt.Rng); }, null, null);

            // 90. SISYPHUS PRIME (rare)
            logic["spawn_sisyphus_prime"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.SisyphusPrime, 1, false, rt.Rng); announce("THIS WILL HURT!"); }, null, null);

            // 91. GABRIEL
            logic["spawn_gabriel"] = new EventLogic(delegate(ChaosRuntime rt) { SpawnEnemies(EnemyType.Gabriel, 1, true, rt.Rng); announce("BEHOLD! THE POWER OF AN ANGEL!"); }, null, null);

            // 92. 10 PUPPETS + 10 FILTH
            logic["spawn_melee_apocalypse"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    SpawnEnemies(EnemyType.Puppet, 10, false, rt.Rng);
                    SpawnEnemies(EnemyType.Filth, 10, false, rt.Rng);
                },
                null, null);

            // 93. RADIANT SANDSTORM
            logic["sandstorm_radiant"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    EnableRadiance(rt, 1.5f);
                    rt.RadiantEnemiesCount++;
                    EnemyTracker et = ChaosRuntime.GetSingleton<EnemyTracker>();
                    if (et != null && et.GetCurrentEnemies() != null)
                    {
                        List<EnemyIdentifier> enemies = et.GetCurrentEnemies();
                        for (int i = 0; i < enemies.Count; i++) if (enemies[i] != null && !enemies[i].dead) enemies[i].Sandify(true);
                    }
                },
                null,
                delegate(ChaosRuntime rt) { rt.RadiantEnemiesCount = Mathf.Max(0, rt.RadiantEnemiesCount - 1); RestoreRadianceIfDone(rt); });

            // 94. MEGA NUKE IN 2.5S!
            logic["super_nuke_warning"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm == null) return;
                    Vector3 target = nm.transform.position;

                    // Sleek glowing LineRenderer danger ring on the ground
                    GameObject marker = new GameObject("MegaNukeMarker");
                    marker.transform.position = target;
                    LineRenderer lr = marker.AddComponent<LineRenderer>();
                    lr.useWorldSpace = false;
                    lr.loop = true;
                    int segs = 48;
                    lr.positionCount = segs;
                    lr.startWidth = 0.25f;
                    lr.endWidth = 0.25f;
                    Shader spr = Shader.Find("Sprites/Default");
                    if (spr == null) spr = Shader.Find("UI/Default");
                    if (spr != null) lr.material = new Material(spr);
                    lr.startColor = new Color(1f, 0.14f, 0.06f, 0.95f);
                    lr.endColor = new Color(1f, 0.14f, 0.06f, 0.95f);
                    float radius = 14f;
                    for (int i = 0; i < segs; i++)
                    {
                        float ang = (i / (float)segs) * Mathf.PI * 2f;
                        lr.SetPosition(i, new Vector3(Mathf.Cos(ang) * radius, 0.18f, Mathf.Sin(ang) * radius));
                    }

                    rt.DelayedActions.Add(new DelayedAction
                    {
                        Delay = 2.5f,
                        Callback = delegate
                        {
                            if (marker != null) UnityEngine.Object.Destroy(marker);
                            DefaultReferenceManager drm = ChaosRuntime.GetSingleton<DefaultReferenceManager>();
                            if (drm != null && drm.superExplosion != null)
                            {
                                GameObject nuke = UnityEngine.Object.Instantiate(drm.superExplosion, target, Quaternion.identity);
                                if (nuke != null)
                                {
                                    rt.NukeTargetPos = target;
                                    rt.NonLethalNukeUntil = Time.unscaledTime + 1.5f;
                                    nuke.transform.localScale = Vector3.one * 8.0f;
                                    Explosion[] exps = nuke.GetComponentsInChildren<Explosion>(true);
                                    for (int i = 0; i < exps.Length; i++)
                                    {
                                        if (exps[i] == null) continue;
                                        exps[i].maxSize = Mathf.Max(exps[i].maxSize * 5.0f, 150f);
                                        exps[i].speed = 4.0f;
                                        exps[i].damage = 65;
                                        exps[i].playerDamageOverride = 65;
                                    }
                                }
                            }
                        }
                    });
                },
                null, null);

            // 95. 2 GUTTERTANKS + 4 DRONES
            logic["spawn_2_guttertanks"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    SpawnEnemies(EnemyType.Guttertank, 2, false, rt.Rng);
                    SpawnEnemies(EnemyType.Drone, 4, true, rt.Rng);
                },
                null, null);

            // ==================== 96..107: NEW w1ckedoneshot EVENTS ====================

            // 96. 100 FILTH (rare!)
            logic["spawn_100_filth"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    SpawnEnemies(EnemyType.Filth, 100, false, rt.Rng);
                    announce("100 FILTH HAVE SPAWNED!!");
                },
                null, null);

            // 97. -50 HP
            logic["minus_50_hp"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    ApplyNonLethalDrain(nm, 50, true);
                    announce("-50 HP!");
                },
                null, null);

            // 98. FLASH (2x speed + bonus stamina & fast stamina regen)
            logic["flash_speed"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    EnsureBaseWalkSpeed(rt);
                    rt.FlashSpeedCount++;
                    ApplyCurrentWalkSpeed(rt);
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm != null) nm.boostCharge = 300f;
                },
                delegate(ChaosRuntime rt, float dt)
                {
                    ApplyCurrentWalkSpeed(rt);
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm != null && nm.boostCharge < 300f)
                    {
                        nm.boostCharge = Mathf.Min(300f, nm.boostCharge + dt * 130f);
                    }
                },
                delegate(ChaosRuntime rt)
                {
                    rt.FlashSpeedCount = Mathf.Max(0, rt.FlashSpeedCount - 1);
                    ApplyCurrentWalkSpeed(rt);
                }
            );

            // 99. BOOM! (only appears if normal shotgun is owned; 1 pellet per shot explodes on enemy hit)
            logic["shotgun_boom"] = new EventLogic(delegate(ChaosRuntime rt) { rt.ShotgunBoomCount++; announce("SHOTGUN PELLETS EXPLODE ON HIT!"); },
                null,
                delegate(ChaosRuntime rt) { rt.ShotgunBoomCount = Mathf.Max(0, rt.ShotgunBoomCount - 1); },
                HasNormalShotgun
            );

            // 100. ENRAGED (all enemies become enraged like Brutal)
            logic["enraged_enemies"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    rt.EnragedEnemiesCount++;
                    EnrageAllLiveEnemies(true);
                    announce("ALL ENEMIES ARE ENRAGED!");
                },
                delegate(ChaosRuntime rt, float dt)
                {
                    EnrageAllLiveEnemies(true);
                },
                delegate(ChaosRuntime rt)
                {
                    rt.EnragedEnemiesCount = Mathf.Max(0, rt.EnragedEnemiesCount - 1);
                    if (rt.EnragedEnemiesCount == 0) EnrageAllLiveEnemies(false);
                });

            // 101. BLOOD HUNTER (+30 HP per kill)
            logic["blood_hunter"] = new EventLogic(delegate(ChaosRuntime rt) { rt.BloodHunterCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.BloodHunterCount = Mathf.Max(0, rt.BloodHunterCount - 1); }
            );

            // 102. MINOTAUR
            logic["spawn_minotaur"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    SpawnEnemies(EnemyType.Minotaur, 1, false, rt.Rng);
                    announce("THE MINOTAUR HAS ARRIVED!");
                },
                null, null);

            // 103. SMALL
            logic["small_player"] = new EventLogic(delegate(ChaosRuntime rt) { rt.SmallPlayerCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.SmallPlayerCount = Mathf.Max(0, rt.SmallPlayerCount - 1); }
            );

            // 104. ROCKET RIDE!
            logic["rocket_ride"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    rt.RocketRideCount++;
                    WeaponCharges wc = ChaosRuntime.GetSingleton<WeaponCharges>();
                    if (wc != null) wc.infiniteRocketRide = true;
                },
                delegate(ChaosRuntime rt, float dt)
                {
                    WeaponCharges wc = ChaosRuntime.GetSingleton<WeaponCharges>();
                    if (wc != null) wc.infiniteRocketRide = true;
                },
                delegate(ChaosRuntime rt)
                {
                    rt.RocketRideCount = Mathf.Max(0, rt.RocketRideCount - 1);
                    if (rt.RocketRideCount == 0)
                    {
                        WeaponCharges wc = ChaosRuntime.GetSingleton<WeaponCharges>();
                        if (wc != null) wc.infiniteRocketRide = false;
                    }
                }
            );

            // 105. AUTO AIM
            logic["auto_aim"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    CameraFrustumTargeter cft = ChaosRuntime.GetSingleton<CameraFrustumTargeter>();
                    if (!rt.HasSavedAutoAim)
                    {
                        rt.SavedAutoAimEnabled = CameraFrustumTargeter.isEnabled;
                        rt.SavedMaxHorAim = cft != null ? cft.maxHorAim : 0f;
                        rt.HasSavedAutoAim = true;
                    }
                    rt.AutoAimCount++;
                    CameraFrustumTargeter.isEnabled = true;
                    if (cft != null) cft.maxHorAim = 1.0f;
                },
                delegate(ChaosRuntime rt, float dt)
                {
                    CameraFrustumTargeter.isEnabled = true;
                    CameraFrustumTargeter cft = ChaosRuntime.GetSingleton<CameraFrustumTargeter>();
                    if (cft != null) cft.maxHorAim = 1.0f;
                },
                delegate(ChaosRuntime rt)
                {
                    rt.AutoAimCount = Mathf.Max(0, rt.AutoAimCount - 1);
                    if (rt.AutoAimCount == 0 && rt.HasSavedAutoAim)
                    {
                        CameraFrustumTargeter.isEnabled = rt.SavedAutoAimEnabled;
                        CameraFrustumTargeter cft = ChaosRuntime.GetSingleton<CameraFrustumTargeter>();
                        if (cft != null) cft.maxHorAim = rt.SavedMaxHorAim;
                    }
                }
            );

            // 106. RAGED
            logic["v1_raged"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    EnsureBaseWalkSpeed(rt);
                    rt.V1RagedCount++;
                    ApplyCurrentWalkSpeed(rt);
                    announce("V1 ENRAGED!");
                },
                delegate(ChaosRuntime rt, float dt)
                {
                    ApplyCurrentWalkSpeed(rt);
                    WeaponCharges wc = ChaosRuntime.GetSingleton<WeaponCharges>();
                    if (wc != null) wc.Charge(dt * 2.5f);
                },
                delegate(ChaosRuntime rt)
                {
                    rt.V1RagedCount = Mathf.Max(0, rt.V1RagedCount - 1);
                    ApplyCurrentWalkSpeed(rt);
                }
            );

            // 107. BIRD!
            logic["bird_flight"] = new EventLogic(delegate(ChaosRuntime rt) { rt.BirdFlightCount++; announce("HOLD JUMP TO FLY LIKE A BIRD!"); },
                delegate(ChaosRuntime rt, float dt)
                {
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    InputManager im = ChaosRuntime.GetSingleton<InputManager>();
                    if (nm != null && !nm.dead && nm.rb != null && im != null && im.InputSource != null)
                    {
                        Vector3 vel = nm.rb.velocity;
                        if (im.InputSource.Jump.IsPressed)
                        {
                            vel.y = Mathf.MoveTowards(vel.y, 16f, dt * 80f);
                        }
                        else if (vel.y < -2.5f)
                        {
                            vel.y = -2.5f;
                        }
                        nm.rb.velocity = vel;
                    }
                },
                delegate(ChaosRuntime rt) { rt.BirdFlightCount = Mathf.Max(0, rt.BirdFlightCount - 1); }
            );

            // 108. MAGIC MUSHROOMS
            logic["magic_mushrooms"] = new EventLogic(delegate(ChaosRuntime rt) { rt.MagicMushroomsCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.MagicMushroomsCount = Mathf.Max(0, rt.MagicMushroomsCount - 1); }
            );

            // 109. CRISPY AUDIO
            logic["crispy_audio"] = new EventLogic(delegate(ChaosRuntime rt) { rt.CrispyAudioCount++; EnsureAudioBitcrusher(); },
                delegate(ChaosRuntime rt, float dt) { EnsureAudioBitcrusher(); },
                delegate(ChaosRuntime rt) { rt.CrispyAudioCount = Mathf.Max(0, rt.CrispyAudioCount - 1); }
            );

            // 110. I WANT COINS
            logic["coins_stream"] = new EventLogic(delegate(ChaosRuntime rt) { _coinsStreamTimer = 0f; SpawnLookCoin(); },
                delegate(ChaosRuntime rt, float dt)
                {
                    _coinsStreamTimer += dt;
                    while (_coinsStreamTimer >= 0.1f)
                    {
                        _coinsStreamTimer -= 0.1f;
                        SpawnLookCoin();
                    }
                },
                null
            );

            // 111. RANDOM PROJECTILES
            logic["random_projectiles"] = new EventLogic(delegate(ChaosRuntime rt) { rt.RandomProjectilesCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.RandomProjectilesCount = Mathf.Max(0, rt.RandomProjectilesCount - 1); }
            );

            // 112. AUTO PARRY
            logic["auto_parry"] = new EventLogic(delegate(ChaosRuntime rt) { rt.AutoParryCount++; _autoParryCooldown = 0f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    _autoParryCooldown -= dt;
                    if (_autoParryCooldown <= 0f)
                    {
                        RunAutoParry();
                        _autoParryCooldown = 0.08f;
                    }
                },
                delegate(ChaosRuntime rt) { rt.AutoParryCount = Mathf.Max(0, rt.AutoParryCount - 1); }
            );

            // 113. ROCKET TIME
            logic["rocket_fountain"] = new EventLogic(delegate(ChaosRuntime rt) { rt.RocketFountainCount++; _rocketFountainTimer = 0f; SpawnFountainRocket(); },
                delegate(ChaosRuntime rt, float dt)
                {
                    _rocketFountainTimer += dt;
                    while (_rocketFountainTimer >= 0.14f)
                    {
                        _rocketFountainTimer -= 0.14f;
                        SpawnFountainRocket();
                    }
                },
                delegate(ChaosRuntime rt) { rt.RocketFountainCount = Mathf.Max(0, rt.RocketFountainCount - 1); }
            );

            // 114. NO SELF DAMAGE
            logic["no_self_damage"] = new EventLogic(delegate(ChaosRuntime rt) { rt.NoSelfDamageCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.NoSelfDamageCount = Mathf.Max(0, rt.NoSelfDamageCount - 1); }
            );

            // 115. TINY ENEMIES
            logic["tiny_enemies"] = new EventLogic(delegate(ChaosRuntime rt) { rt.TinyEnemiesCount++; _tinyEnemiesTimer = 0f; ApplyTinyEnemies(); },
                delegate(ChaosRuntime rt, float dt)
                {
                    _tinyEnemiesTimer += dt;
                    if (_tinyEnemiesTimer >= 0.4f)
                    {
                        _tinyEnemiesTimer = 0f;
                        ApplyTinyEnemies();
                    }
                },
                delegate(ChaosRuntime rt)
                {
                    rt.TinyEnemiesCount = Mathf.Max(0, rt.TinyEnemiesCount - 1);
                    if (rt.TinyEnemiesCount == 0) RestoreTinyEnemies();
                }
            );

            // 116. ANGELS WANT YOU
            logic["angels_want_you"] = new EventLogic(delegate(ChaosRuntime rt) { rt.AngelsWantYouCount++; _angelsTimer = 0f; SpawnAngelBeam(); },
                delegate(ChaosRuntime rt, float dt)
                {
                    _angelsTimer += dt;
                    if (_angelsTimer >= 3f)
                    {
                        _angelsTimer -= 3f;
                        SpawnAngelBeam();
                    }
                },
                delegate(ChaosRuntime rt) { rt.AngelsWantYouCount = Mathf.Max(0, rt.AngelsWantYouCount - 1); }
            );

            // 117. PS1
            logic["ps1_mode"] = new EventLogic(delegate(ChaosRuntime rt) { SavePixel(rt); rt.Ps1ModeCount++; ApplyCurrentPixel(rt); ApplyActiveFog(rt); },
                delegate(ChaosRuntime rt, float dt) { ApplyActiveFog(rt); },
                delegate(ChaosRuntime rt)
                {
                    rt.Ps1ModeCount = Mathf.Max(0, rt.Ps1ModeCount - 1);
                    ApplyCurrentPixel(rt);
                    ApplyActiveFog(rt);
                }
            );

            // 118. 30 FPS
            logic["fps_30"] = new EventLogic(delegate(ChaosRuntime rt) { SaveFps(rt); rt.Fps30Count++; ApplyFps30(); },
                delegate(ChaosRuntime rt, float dt) { ApplyFps30(); },
                delegate(ChaosRuntime rt)
                {
                    rt.Fps30Count = Mathf.Max(0, rt.Fps30Count - 1);
                    if (rt.Fps30Count == 0) RestoreFps(rt);
                }
            );

            // 119. 2.5D
            logic["mode_25d"] = new EventLogic(delegate(ChaosRuntime rt) { rt.Mode25DCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.Mode25DCount = Mathf.Max(0, rt.Mode25DCount - 1); }
            );

            // 120. FAKE DEATHS (every 5s)
            logic["fake_deaths"] = new EventLogic(delegate(ChaosRuntime rt) { rt.FakeDeathsCount++; _fakeDeathEventTimer = 0.5f; },
                delegate(ChaosRuntime rt, float dt)
                {
                    float udt = Time.unscaledDeltaTime;
                    if (_fakeDeathRestoreTimer > 0f)
                    {
                        _fakeDeathRestoreTimer -= udt;
                        if (_fakeDeathRestoreTimer <= 0f)
                        {
                            Time.timeScale = 1f;
                            if (_activeFakeDeathObj != null && _activeFakeDeathObj.activeSelf)
                            {
                                _activeFakeDeathObj.SetActive(false);
                                _activeFakeDeathObj = null;
                            }
                        }
                    }
                    _fakeDeathEventTimer -= udt;
                    if (_fakeDeathEventTimer <= 0f)
                    {
                        _fakeDeathEventTimer = 5f;
                        TriggerFakeDeathOnce();
                    }
                },
                delegate(ChaosRuntime rt)
                {
                    rt.FakeDeathsCount = Mathf.Max(0, rt.FakeDeathsCount - 1);
                    if (rt.FakeDeathsCount == 0)
                    {
                        _fakeDeathRestoreTimer = 0f;
                        Time.timeScale = 1f;
                        if (_activeFakeDeathObj != null && _activeFakeDeathObj.activeSelf)
                        {
                            _activeFakeDeathObj.SetActive(false);
                            _activeFakeDeathObj = null;
                        }
                    }
                }
            );

            // 121. FLAME
            logic["flame_bullets"] = new EventLogic(delegate(ChaosRuntime rt) { rt.FlameCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.FlameCount = Mathf.Max(0, rt.FlameCount - 1); }
            );

            // 122. SLIPPERY FLOOR
            logic["slippery_floor"] = new EventLogic(delegate(ChaosRuntime rt) { rt.SlipperyFloorCount++; },
                null,
                delegate(ChaosRuntime rt) { rt.SlipperyFloorCount = Mathf.Max(0, rt.SlipperyFloorCount - 1); }
            );

            // 123. +2500 STYLE POINTS
            logic["bonus_style_2500"] = new EventLogic(delegate(ChaosRuntime rt)
                {
                    StyleHUD sh = ChaosRuntime.GetSingleton<StyleHUD>();
                    if (sh != null) sh.AddPoints(2500, "CHAOS_BONUS");
                    announce("+2500 STYLE POINTS!");
                },
                null, null);

            // 124. PIZZA FACE
            logic["pizza_face"] = new EventLogic(delegate(ChaosRuntime rt) { rt.PizzaFaceCount++; SpawnPizzaFace(); StartPizzaMusic(); },
                delegate(ChaosRuntime rt, float dt) { UpdatePizzaFace(dt); },
                delegate(ChaosRuntime rt)
                {
                    rt.PizzaFaceCount = Mathf.Max(0, rt.PizzaFaceCount - 1);
                    if (rt.PizzaFaceCount == 0)
                    {
                        DestroyPizzaFace();
                        StopPizzaMusic();
                    }
                }
            );

            // 125. BLOOD MOON (red fog + 1 HP drain every 0.5s, non-lethal, no screen text)
            logic["blood_moon"] = new EventLogic(
                delegate(ChaosRuntime rt)
                {
                    rt.BloodMoonCount++;
                    rt.BloodMoonTimer = 0.5f;
                    ApplyActiveFog(rt);
                },
                delegate(ChaosRuntime rt, float dt)
                {
                    ApplyActiveFog(rt);
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm == null || nm.dead) return;
                    rt.BloodMoonTimer -= Time.unscaledDeltaTime;
                    if (rt.BloodMoonTimer <= 0f)
                    {
                        rt.BloodMoonTimer += 0.5f;
                        ApplyNonLethalDrain(nm, 1, false);
                    }
                },
                delegate(ChaosRuntime rt)
                {
                    rt.BloodMoonCount = Mathf.Max(0, rt.BloodMoonCount - 1);
                    ApplyActiveFog(rt);
                }
            );

            // 126. FOG (very thick fog for 30s)
            logic["heavy_fog"] = new EventLogic(
                delegate(ChaosRuntime rt)
                {
                    rt.HeavyFogCount++;
                    ApplyActiveFog(rt);
                },
                delegate(ChaosRuntime rt, float dt)
                {
                    ApplyActiveFog(rt);
                },
                delegate(ChaosRuntime rt)
                {
                    rt.HeavyFogCount = Mathf.Max(0, rt.HeavyFogCount - 1);
                    ApplyActiveFog(rt);
                }
            );

            // 127. GOD HUSKS (spawns Corpse of King Minos)
            logic["spawn_corpse_minos"] = new EventLogic(
                delegate(ChaosRuntime rt)
                {
                    SpawnEnemies(EnemyType.Minos, 1, false, rt.Rng);
                    announce("THE CORPSE OF KING MINOS!");
                },
                null, null
            );

            // 129. WAR (8 Radiant Soldiers + 4 Guttermen + 4 Guttertanks, 60s, half HP)
            logic["war_gauntlet"] = new EventLogic(
                delegate(ChaosRuntime rt) { StartWar(rt); },
                delegate(ChaosRuntime rt, float dt) { UpdateWar(rt, dt); },
                delegate(ChaosRuntime rt) { EndWar(rt); }
            );

            // 130. SWORDMACHINE? (Agony & Tundra)
            logic["spawn_swordsmachine_duo"] = new EventLogic(
                delegate(ChaosRuntime rt) { SpawnAgonyAndTundra(rt); },
                null, null
            );

            // 131. GABRIEL EDIT (fullscreen MP4, Q to skip silently)
            logic["surprise_video"] = new EventLogic(
                delegate(ChaosRuntime rt) { PlayEmbeddedVideo(); },
                null, null
            );

            // 132. BIG HEAD (2.6x enemy heads & head hitboxes)
            logic["big_head"] = new EventLogic(
                delegate(ChaosRuntime rt) { rt.BigHeadCount++; _bigHeadTimer = 0f; ApplyBigHeads(); },
                delegate(ChaosRuntime rt, float dt)
                {
                    _bigHeadTimer += dt;
                    if (_bigHeadTimer >= 0.4f) { _bigHeadTimer = 0f; ApplyBigHeads(); }
                },
                delegate(ChaosRuntime rt)
                {
                    rt.BigHeadCount = Mathf.Max(0, rt.BigHeadCount - 1);
                    if (rt.BigHeadCount == 0) RestoreBigHeads();
                }
            );

            // 133. HULK (huge V1, no guns/arms, 4x ground slam damage)
            logic["hulk_mode"] = new EventLogic(
                delegate(ChaosRuntime rt)
                {
                    rt.HulkCount++;
                    rt.NoGunsCount++;
                    rt.NoArmsCount++;
                    ApplyCurrentWalkSpeed(rt);
                    ApplyCurrentJumpPower(rt);
                },
                delegate(ChaosRuntime rt, float dt)
                {
                    NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                    if (nm != null && rt.HasBaseWalkSpeed) nm.walkSpeed = rt.BaseWalkSpeed * 1.35f;
                    if (nm != null && rt.HasBaseJumpPower) nm.jumpPower = rt.BaseJumpPower * 1.25f;
                },
                delegate(ChaosRuntime rt)
                {
                    rt.HulkCount = Mathf.Max(0, rt.HulkCount - 1);
                    rt.NoGunsCount = Mathf.Max(0, rt.NoGunsCount - 1);
                    rt.NoArmsCount = Mathf.Max(0, rt.NoArmsCount - 1);
                    if (!rt.IsGunsBlocked)
                    {
                        GunControl gc = ChaosRuntime.GetSingleton<GunControl>();
                        if (gc != null) { gc.YesWeapon(); gc.activated = true; }
                    }
                    if (!rt.IsArmsBlocked)
                    {
                        FistControl fc = ChaosRuntime.GetSingleton<FistControl>();
                        if (fc != null) fc.YesFist();
                    }
                    ApplyCurrentWalkSpeed(rt);
                    ApplyCurrentJumpPower(rt);
                }
            );

            // 134. SPIDER MAN (Whiplash can grapple walls/surfaces for 60s)
            logic["spider_man"] = new EventLogic(
                delegate(ChaosRuntime rt) { rt.SpiderManCount++; _spiderActive = false; },
                delegate(ChaosRuntime rt, float dt) { UpdateSpiderManHook(dt); },
                delegate(ChaosRuntime rt) { rt.SpiderManCount = Mathf.Max(0, rt.SpiderManCount - 1); _spiderActive = false; }
            );

            // 135. EYE OF CTHULHU (infinite flying screen eye)
            logic["eye_of_cthulhu"] = new EventLogic(
                delegate(ChaosRuntime rt) { rt.EyeOfCthulhuActive = true; },
                null, null
            );

            return EventLoader.LoadFromJson(logic);
        }

        private static string _cachedVideoPath;

        private static void PlayEmbeddedVideo()
        {
            try
            {
                if (string.IsNullOrEmpty(_cachedVideoPath))
                {
                    string tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "uk_chaos_vid.mp4");
                    if (!System.IO.File.Exists(tempPath))
                    {
                        using (System.IO.Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("chaos_video.mp4"))
                        {
                            if (s == null) return;
                            using (System.IO.FileStream fs = System.IO.File.Create(tempPath))
                            {
                                byte[] buf = new byte[65536];
                                int read;
                                while ((read = s.Read(buf, 0, buf.Length)) > 0)
                                {
                                    fs.Write(buf, 0, read);
                                }
                            }
                        }
                    }
                    _cachedVideoPath = tempPath;
                }
                if (ChaosPlugin.Instance != null && ChaosPlugin.Instance.Hud != null)
                {
                    ChaosPlugin.Instance.Hud.PlayFullscreenVideo(_cachedVideoPath);
                }
            }
            catch { }
        }

        // --- HEROBRINE (Blockbench 6-cube mesh + herobrine_skin.png) ---
        private static GameObject _herobrineObj;
        private static Texture2D _herobrineTex;
        private static float _herobrineHitCd;
        private static float _herobrineTpTimer;

        private static Texture2D EnsureHerobrineTex()
        {
            if (_herobrineTex != null) return _herobrineTex;
            try
            {
                using (System.IO.Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("herobrine_skin.png"))
                {
                    if (s == null) return null;
                    byte[] bytes = new byte[s.Length];
                    int read = 0;
                    while (read < bytes.Length)
                    {
                        int n = s.Read(bytes, read, bytes.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (ImageConversion.LoadImage(tex, bytes))
                    {
                        tex.filterMode = FilterMode.Point;
                        tex.wrapMode = TextureWrapMode.Clamp;
                        _herobrineTex = tex;
                    }
                }
            }
            catch { }
            return _herobrineTex;
        }

        private static void AddMcBox(List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Color> cols,
            Vector3 from, Vector3 to,
            Vector4 uvNorth, Vector4 uvEast, Vector4 uvSouth, Vector4 uvWest, Vector4 uvUp, Vector4 uvDown)
        {
            // Scale Minecraft units (16 = 1 block, 32 units tall) -> ~2.0m tall, centered on X/Z=8, feet at Y=-15
            float s = 1f / 16f;
            Vector3 mn = new Vector3((from.x - 8f) * s, (from.y + 15f) * s, (from.z - 8f) * s);
            Vector3 mx = new Vector3((to.x - 8f) * s, (to.y + 15f) * s, (to.z - 8f) * s);

            // 6 faces with subtle directional shading so 3D cubes pop clearly
            AddQuad(verts, tris, uvs, cols, new Vector3(mn.x, mn.y, mn.z), new Vector3(mx.x, mn.y, mn.z), new Vector3(mx.x, mx.y, mn.z), new Vector3(mn.x, mx.y, mn.z), uvNorth, new Color(1.0f, 1.0f, 1.0f, 1f));
            AddQuad(verts, tris, uvs, cols, new Vector3(mx.x, mn.y, mx.z), new Vector3(mn.x, mn.y, mx.z), new Vector3(mn.x, mx.y, mx.z), new Vector3(mx.x, mx.y, mx.z), uvSouth, new Color(0.75f, 0.75f, 0.75f, 1f));
            AddQuad(verts, tris, uvs, cols, new Vector3(mx.x, mn.y, mn.z), new Vector3(mx.x, mn.y, mx.z), new Vector3(mx.x, mx.y, mx.z), new Vector3(mx.x, mx.y, mn.z), uvEast, new Color(0.86f, 0.86f, 0.86f, 1f));
            AddQuad(verts, tris, uvs, cols, new Vector3(mn.x, mn.y, mx.z), new Vector3(mn.x, mn.y, mn.z), new Vector3(mn.x, mx.y, mn.z), new Vector3(mn.x, mx.y, mx.z), uvWest, new Color(0.82f, 0.82f, 0.82f, 1f));
            AddQuad(verts, tris, uvs, cols, new Vector3(mn.x, mx.y, mn.z), new Vector3(mx.x, mx.y, mn.z), new Vector3(mx.x, mx.y, mx.z), new Vector3(mn.x, mx.y, mx.z), uvUp, new Color(0.95f, 0.95f, 0.95f, 1f));
            AddQuad(verts, tris, uvs, cols, new Vector3(mn.x, mn.y, mx.z), new Vector3(mx.x, mn.y, mx.z), new Vector3(mx.x, mn.y, mn.z), new Vector3(mn.x, mn.y, mn.z), uvDown, new Color(0.60f, 0.60f, 0.60f, 1f));
        }

        private static void AddQuad(List<Vector3> verts, List<int> tris, List<Vector2> uvs, List<Color> cols,
            Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl, Vector4 uv16, Color shade)
        {
            int idx = verts.Count;
            verts.Add(bl); verts.Add(br); verts.Add(tr); verts.Add(tl);
            cols.Add(shade); cols.Add(shade); cols.Add(shade); cols.Add(shade);
            tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
            tris.Add(idx); tris.Add(idx + 3); tris.Add(idx + 2);

            float u0 = uv16.x / 16f;
            float v1 = 1f - (uv16.y / 16f);
            float u1 = uv16.z / 16f;
            float v0 = 1f - (uv16.w / 16f);
            uvs.Add(new Vector2(u0, v0));
            uvs.Add(new Vector2(u1, v0));
            uvs.Add(new Vector2(u1, v1));
            uvs.Add(new Vector2(u0, v1));
        }

        private static Mesh BuildHerobrineMesh()
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector2> uvs = new List<Vector2>();
            List<Color> cols = new List<Color>();

            // Head
            AddMcBox(verts, tris, uvs, cols, new Vector3(4, 9, 4), new Vector3(12, 17, 12),
                new Vector4(2, 2, 4, 4), new Vector4(0, 2, 2, 4), new Vector4(6, 2, 8, 4), new Vector4(4, 2, 6, 4), new Vector4(4, 2, 2, 0), new Vector4(6, 0, 4, 2));
            // Left Arm
            AddMcBox(verts, tris, uvs, cols, new Vector3(0, -3, 6), new Vector3(4, 9, 10),
                new Vector4(9, 13, 10, 16), new Vector4(8, 13, 9, 16), new Vector4(11, 13, 12, 16), new Vector4(10, 13, 11, 16), new Vector4(10, 13, 9, 12), new Vector4(11, 12, 10, 13));
            // Right Arm
            AddMcBox(verts, tris, uvs, cols, new Vector3(12, -3, 6), new Vector3(16, 9, 10),
                new Vector4(11, 5, 12, 8), new Vector4(10, 5, 11, 8), new Vector4(13, 5, 14, 8), new Vector4(12, 5, 13, 8), new Vector4(12, 5, 11, 4), new Vector4(13, 4, 12, 5));
            // Torso
            AddMcBox(verts, tris, uvs, cols, new Vector3(4, -3, 6), new Vector3(12, 9, 10),
                new Vector4(5, 5, 7, 8), new Vector4(4, 5, 5, 8), new Vector4(8, 5, 10, 8), new Vector4(7, 5, 8, 8), new Vector4(7, 5, 5, 4), new Vector4(9, 4, 7, 5));
            // Left Leg
            AddMcBox(verts, tris, uvs, cols, new Vector3(4, -15, 6), new Vector3(8, -3, 10),
                new Vector4(5, 13, 6, 16), new Vector4(4, 13, 5, 16), new Vector4(7, 13, 8, 16), new Vector4(6, 13, 7, 16), new Vector4(6, 13, 5, 12), new Vector4(7, 12, 6, 13));
            // Right Leg
            AddMcBox(verts, tris, uvs, cols, new Vector3(8, -15, 6), new Vector3(12, -3, 10),
                new Vector4(1, 5, 2, 8), new Vector4(0, 5, 1, 8), new Vector4(3, 5, 4, 8), new Vector4(2, 5, 3, 8), new Vector4(2, 5, 1, 4), new Vector4(3, 4, 2, 5));

            Mesh m = new Mesh();
            m.vertices = verts.ToArray();
            m.triangles = tris.ToArray();
            m.uv = uvs.ToArray();
            m.colors = cols.ToArray();
            m.RecalculateNormals();
            return m;
        }

        private static void SpawnHerobrine()
        {
            if (_herobrineObj != null) return;
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            CameraController cc = ChaosRuntime.GetSingleton<CameraController>();
            if (nm == null) return;

            Vector3 fwd = cc != null ? cc.transform.forward : nm.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();

            _herobrineObj = new GameObject("ChaosHerobrine");
            _herobrineObj.transform.position = nm.transform.position + fwd * 11f;
            _herobrineObj.transform.localScale = Vector3.one * 1.15f;

            MeshFilter mf = _herobrineObj.AddComponent<MeshFilter>();
            mf.mesh = BuildHerobrineMesh();
            MeshRenderer mr = _herobrineObj.AddComponent<MeshRenderer>();
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("UI/Default");
            Material mat = new Material(sh);
            Texture2D tex = EnsureHerobrineTex();
            if (tex != null) mat.mainTexture = tex;
            mr.material = mat;

            // Add glowing white eyes on the front (-Z) face of the head
            for (int e = -1; e <= 1; e += 2)
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Collider ec = eye.GetComponent<Collider>();
                if (ec != null) UnityEngine.Object.Destroy(ec);
                eye.transform.SetParent(_herobrineObj.transform, false);
                eye.transform.localPosition = new Vector3(e * 0.125f, 1.75f, -0.258f);
                eye.transform.localScale = new Vector3(0.11f, 0.055f, 1f);
                Renderer er = eye.GetComponent<Renderer>();
                if (er != null)
                {
                    Material em = new Material(sh);
                    em.color = Color.white;
                    er.material = em;
                }
            }

            _herobrineHitCd = 0.8f;
            _herobrineTpTimer = 3.5f;
        }

        private static void UpdateHerobrine(float dt)
        {
            if (_herobrineObj == null) { SpawnHerobrine(); return; }
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (nm == null) return;

            Vector3 toPlayer = nm.transform.position - _herobrineObj.transform.position;
            float dist = toPlayer.magnitude;
            if (dist > 0.2f)
            {
                _herobrineObj.transform.position += (toPlayer / dist) * (7.5f * dt);
            }
            Vector3 lookAt = new Vector3(nm.transform.position.x, _herobrineObj.transform.position.y, nm.transform.position.z);
            _herobrineObj.transform.LookAt(lookAt);
            _herobrineObj.transform.Rotate(0f, 180f, 0f);

            _herobrineTpTimer -= dt;
            if (_herobrineTpTimer <= 0f)
            {
                _herobrineTpTimer = 4.0f;
                Vector3 randDir = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)).normalized;
                _herobrineObj.transform.position = nm.transform.position + randDir * UnityEngine.Random.Range(5.5f, 10f);
            }

            if (_herobrineHitCd > 0f) _herobrineHitCd -= dt;
            if (dist <= 2.2f && _herobrineHitCd <= 0f)
            {
                _herobrineHitCd = 2.0f;
                nm.GetHurt(30, true);
                DefaultReferenceManager drm = ChaosRuntime.GetSingleton<DefaultReferenceManager>();
                if (drm != null && drm.explosion != null)
                {
                    UnityEngine.Object.Instantiate(drm.explosion, _herobrineObj.transform.position + Vector3.up, Quaternion.identity);
                }
            }
        }

        private static float _bigHeadTimer;
        private static readonly Dictionary<int, Vector3> _savedHeadScales = new Dictionary<int, Vector3>();

        private static void ApplyBigHeads()
        {
            EnemyTracker et = ChaosRuntime.GetSingleton<EnemyTracker>();
            if (et == null) return;
            List<EnemyIdentifier> enemies = et.GetCurrentEnemies();
            if (enemies == null) return;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyIdentifier eid = enemies[i];
                if (eid == null || eid.dead) continue;
                EnemyIdentifierIdentifier[] parts = eid.GetComponentsInChildren<EnemyIdentifierIdentifier>(true);
                for (int p = 0; p < parts.Length; p++)
                {
                    EnemyIdentifierIdentifier part = parts[p];
                    if (part == null) continue;
                    string n = part.gameObject.name;
                    if (n.IndexOf("head", StringComparison.OrdinalIgnoreCase) >= 0 || (eid.weakPoint != null && part.gameObject == eid.weakPoint))
                    {
                        int id = part.transform.GetInstanceID();
                        if (!_savedHeadScales.ContainsKey(id)) _savedHeadScales[id] = part.transform.localScale;
                        part.transform.localScale = _savedHeadScales[id] * 2.6f;
                    }
                }
            }
        }

        private static void RestoreBigHeads()
        {
            EnemyTracker et = ChaosRuntime.GetSingleton<EnemyTracker>();
            List<EnemyIdentifier> enemies = et != null ? et.GetCurrentEnemies() : null;
            if (enemies != null)
            {
                for (int i = 0; i < enemies.Count; i++)
                {
                    EnemyIdentifier eid = enemies[i];
                    if (eid == null) continue;
                    EnemyIdentifierIdentifier[] parts = eid.GetComponentsInChildren<EnemyIdentifierIdentifier>(true);
                    for (int p = 0; p < parts.Length; p++)
                    {
                        if (parts[p] == null) continue;
                        Vector3 orig;
                        if (_savedHeadScales.TryGetValue(parts[p].transform.GetInstanceID(), out orig))
                        {
                            parts[p].transform.localScale = orig;
                        }
                    }
                }
            }
            _savedHeadScales.Clear();
        }

        private static bool _spiderActive;
        private static Vector3 _spiderTarget;
        private static float _spiderTimer;

        private static void UpdateSpiderManHook(float dt)
        {
            InputManager im = ChaosRuntime.GetSingleton<InputManager>();
            CameraController cc = ChaosRuntime.GetSingleton<CameraController>();
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            HookArm ha = ChaosRuntime.GetSingleton<HookArm>();
            if (im == null || im.InputSource == null || cc == null || nm == null) return;

            if (im.InputSource.Hook.WasPerformedThisFrame)
            {
                if (_spiderActive)
                {
                    _spiderActive = false;
                }
                else
                {
                    RaycastHit hit;
                    if (Physics.Raycast(cc.transform.position + cc.transform.forward * 0.8f, cc.transform.forward, out hit, 95f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider != null && hit.collider.GetComponentInParent<NewMovement>() == null)
                        {
                            _spiderActive = true;
                            _spiderTarget = hit.point;
                            _spiderTimer = 2.5f;
                        }
                    }
                }
            }

            if (_spiderActive)
            {
                _spiderTimer -= dt;
                if (im.InputSource.Jump.WasPerformedThisFrame || _spiderTimer <= 0f)
                {
                    _spiderActive = false;
                    return;
                }
                Vector3 toTarget = _spiderTarget - (nm.transform.position + Vector3.up * 1.0f);
                float dist = toTarget.magnitude;
                if (dist <= 2.2f)
                {
                    _spiderActive = false;
                    return;
                }
                if (nm.rb != null)
                {
                    nm.rb.velocity = (toTarget / dist) * 52f;
                }
                LineRenderer haLr = ha != null ? ha.GetComponent<LineRenderer>() : null;
                if (haLr != null)
                {
                    haLr.enabled = true;
                    haLr.positionCount = 2;
                    haLr.SetPosition(0, ha.hand != null ? ha.hand.position : nm.transform.position + Vector3.up);
                    haLr.SetPosition(1, _spiderTarget);
                }
            }
        }

        private static void DestroyHerobrine()
        {
            if (_herobrineObj != null)
            {
                UnityEngine.Object.Destroy(_herobrineObj);
                _herobrineObj = null;
            }
        }

        // --- WAR (8 Radiant Soldiers + 4 Guttermen + 4 Guttertanks, 60s timer) ---
        private static void StartWar(ChaosRuntime rt)
        {
            rt.WarCount++;
            rt.WarTimeRemaining = 60f;
            rt.WarEnemies.Clear();

            SpawnWarGroup(EnemyType.Soldier, 8, true, rt);
            SpawnWarGroup(EnemyType.Gutterman, 4, false, rt);
            SpawnWarGroup(EnemyType.Guttertank, 4, false, rt);
        }

        private static void SpawnWarGroup(EnemyType type, int count, bool radiant, ChaosRuntime rt)
        {
            DefaultReferenceManager drm = ChaosRuntime.GetSingleton<DefaultReferenceManager>();
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (drm == null || nm == null) return;
            GameObject prefab = drm.GetEnemyPrefab(type);
            if (prefab == null) return;

            Vector3 playerPos = nm.transform.position;
            for (int i = 0; i < count; i++)
            {
                Vector3 spawnPos = FindSafeSpawnPos(playerPos, nm.transform.forward, false, rt.Rng);
                Quaternion rot = Quaternion.Euler(0f, Quaternion.LookRotation((playerPos - spawnPos).normalized).eulerAngles.y, 0f);
                GameObject spawned = UnityEngine.Object.Instantiate(prefab, spawnPos, rot);
                if (spawned != null)
                {
                    spawned.SetActive(true);
                    EnemyIdentifier eid = spawned.GetComponentInChildren<EnemyIdentifier>();
                    if (eid != null)
                    {
                        eid.spawnIn = true;
                        if (radiant)
                        {
                            eid.radianceTier = 1.5f;
                            eid.BuffAll();
                        }
                        eid.health *= 0.5f;
                        rt.WarEnemies.Add(eid);
                    }
                }
            }
        }

        private static void UpdateWar(ChaosRuntime rt, float dt)
        {
            if (rt.WarCount <= 0) return;
            int alive = 0;
            for (int i = 0; i < rt.WarEnemies.Count; i++)
            {
                EnemyIdentifier eid = rt.WarEnemies[i];
                if (eid != null && !eid.dead) alive++;
            }

            if (alive == 0 && rt.WarEnemies.Count > 0)
            {
                rt.WarTimeRemaining = 0f;
                rt.WarEnemies.Clear();
                if (ChaosPlugin.Instance != null && ChaosPlugin.Instance.Hud != null)
                {
                    ChaosPlugin.Instance.Hud.SetWarTimer(false, 0f, 0);
                    ChaosPlugin.Instance.Hud.ShowBanner("WAR SURVIVED!", 2.5f);
                }
                return;
            }

            rt.WarTimeRemaining -= Time.unscaledDeltaTime;
            if (ChaosPlugin.Instance != null && ChaosPlugin.Instance.Hud != null)
            {
                ChaosPlugin.Instance.Hud.SetWarTimer(true, rt.WarTimeRemaining, alive);
            }

            if (rt.WarTimeRemaining <= 0f)
            {
                NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
                if (nm != null && !nm.dead)
                {
                    nm.GetHurt(999, true);
                }
                rt.WarEnemies.Clear();
                if (ChaosPlugin.Instance != null && ChaosPlugin.Instance.Hud != null)
                {
                    ChaosPlugin.Instance.Hud.SetWarTimer(false, 0f, 0);
                }
            }
        }

        private static void EndWar(ChaosRuntime rt)
        {
            rt.WarCount = Mathf.Max(0, rt.WarCount - 1);
            if (rt.WarCount == 0)
            {
                if (ChaosPlugin.Instance != null && ChaosPlugin.Instance.Hud != null)
                {
                    ChaosPlugin.Instance.Hud.SetWarTimer(false, 0f, 0);
                }
                rt.WarEnemies.Clear();
            }
        }

        // --- SWORDMACHINE? (Agony & Tundra) ---
        private static void SpawnAgonyAndTundra(ChaosRuntime rt)
        {
            DefaultReferenceManager drm = ChaosRuntime.GetSingleton<DefaultReferenceManager>();
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (drm == null || nm == null) return;
            GameObject prefab = drm.GetEnemyPrefab(EnemyType.Swordsmachine);
            if (prefab == null) return;

            string[] names = new string[] { "AGONY", "TUNDRA" };
            Color[] tints = new Color[] { new Color(1f, 0.22f, 0.22f, 1f), new Color(0.25f, 0.58f, 1f, 1f) };

            for (int i = 0; i < 2; i++)
            {
                Vector3 spawnPos = FindSafeSpawnPos(nm.transform.position, nm.transform.forward, false, rt.Rng);
                Quaternion rot = Quaternion.Euler(0f, Quaternion.LookRotation((nm.transform.position - spawnPos).normalized).eulerAngles.y, 0f);
                GameObject spawned = UnityEngine.Object.Instantiate(prefab, spawnPos, rot);
                if (spawned != null)
                {
                    spawned.SetActive(true);
                    EnemyIdentifier eid = spawned.GetComponentInChildren<EnemyIdentifier>();
                    if (eid != null) eid.spawnIn = true;

                    Renderer[] rends = spawned.GetComponentsInChildren<Renderer>(true);
                    for (int r = 0; r < rends.Length; r++)
                    {
                        if (rends[r] == null) continue;
                        Material[] mats = rends[r].materials;
                        for (int m = 0; m < mats.Length; m++)
                        {
                            if (mats[m] != null) mats[m].color = tints[i];
                        }
                        rends[r].materials = mats;
                    }

                    BossHealthBar bhb = spawned.GetComponentInChildren<BossHealthBar>(true);
                    if (bhb != null) bhb.bossName = names[i];
                }
            }
        }

        private static float _fakeDeathEventTimer;
        private static float _fakeDeathRestoreTimer;
        private static GameObject _activeFakeDeathObj;

        private static void TriggerFakeDeathOnce()
        {
            bool showedReal = false;
            DeathSequence[] all = Resources.FindObjectsOfTypeAll<DeathSequence>();
            if (all != null && all.Length > 0)
            {
                System.Reflection.FieldInfo fi = typeof(DeathSequence).GetField("deathScreen", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] == null || !all[i].gameObject.scene.IsValid()) continue;
                    GameObject candidate = fi != null ? fi.GetValue(all[i]) as GameObject : null;
                    if (candidate != null && candidate.scene.IsValid())
                    {
                        candidate.SetActive(true);
                        if (candidate.activeInHierarchy)
                        {
                            _activeFakeDeathObj = candidate;
                            showedReal = true;
                            break;
                        }
                    }
                }
            }
            if (!showedReal && ChaosPlugin.Instance != null && ChaosPlugin.Instance.Hud != null)
            {
                ChaosPlugin.Instance.Hud.ShowFakeDeathOverlay(1.6f);
            }
            Time.timeScale = 0.08f;
            _fakeDeathRestoreTimer = 1.6f;
        }

        private static GameObject _pizzaFaceObj;
        private static SpriteRenderer _pizzaFaceRenderer;
        private static Texture2D _pizzaFaceSheet;
        private static Sprite[] _pizzaSprites;
        private static AudioSource _pizzaAudioSource;
        private static AudioSource _pizzaSfxSource;
        private static AudioClip _pizzaMusicClip;
        private static AudioClip _pizzaLaughClip;
        private static float _pizzaAnimTimer;
        private static float _pizzaHitCooldown;
        private static float _pizzaMusicMuteTimer;
        private const int PizzaFrameCount = 16;

        private static AudioClip LoadEmbeddedWav(string resourceName, string clipName, float gain)
        {
            try
            {
                using (System.IO.Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
                {
                    if (s == null) return null;
                    using (System.IO.BinaryReader br = new System.IO.BinaryReader(s))
                    {
                        br.ReadBytes(12);
                        int ch = 1, sr = 22050, bps = 16;
                        byte[] pcm = null;
                        while (s.Position + 8 <= s.Length)
                        {
                            string id = new string(br.ReadChars(4));
                            int sz = br.ReadInt32();
                            if (id == "fmt ")
                            {
                                br.ReadInt16();
                                ch = br.ReadInt16();
                                sr = br.ReadInt32();
                                br.ReadInt32();
                                br.ReadInt16();
                                bps = br.ReadInt16();
                                if (sz > 16) br.ReadBytes(sz - 16);
                            }
                            else if (id == "data")
                            {
                                pcm = br.ReadBytes(sz);
                                break;
                            }
                            else br.ReadBytes(sz);
                        }
                        if (pcm == null || bps != 16 || ch <= 0) return null;
                        int total = pcm.Length / 2;
                        float[] samples = new float[total];
                        for (int i = 0; i < total; i++)
                        {
                            short v = (short)(pcm[i * 2] | (pcm[i * 2 + 1] << 8));
                            samples[i] = Mathf.Clamp((v / 32768f) * gain, -1f, 1f);
                        }
                        AudioClip clip = AudioClip.Create(clipName, total / ch, ch, sr, false);
                        clip.SetData(samples, 0);
                        return clip;
                    }
                }
            }
            catch { return null; }
        }

        private static void EnsurePizzaMusic()
        {
            if (ChaosPlugin.Instance != null)
            {
                if (_pizzaAudioSource == null)
                {
                    _pizzaAudioSource = ChaosPlugin.Instance.gameObject.AddComponent<AudioSource>();
                    _pizzaAudioSource.playOnAwake = false;
                    _pizzaAudioSource.loop = true;
                    _pizzaAudioSource.spatialBlend = 0f;
                    _pizzaAudioSource.volume = 0.9f;
                }
                if (_pizzaSfxSource == null)
                {
                    _pizzaSfxSource = ChaosPlugin.Instance.gameObject.AddComponent<AudioSource>();
                    _pizzaSfxSource.playOnAwake = false;
                    _pizzaSfxSource.loop = false;
                    _pizzaSfxSource.spatialBlend = 0f;
                    _pizzaSfxSource.volume = 1.0f;
                }
            }
            if (_pizzaMusicClip == null) _pizzaMusicClip = LoadEmbeddedWav("pizza_music.wav", "PillarJohnsRevenge", 1.4f);
            if (_pizzaLaughClip == null) _pizzaLaughClip = LoadEmbeddedWav("pizza_laugh.wav", "PizzaFaceLaugh", 1.5f);
        }

        private static void SetGameMusicMuted(bool muted)
        {
            MusicManager mm = ChaosRuntime.GetSingleton<MusicManager>();
            if (mm != null)
            {
                AudioSource[] srcs = mm.GetComponentsInChildren<AudioSource>(true);
                for (int i = 0; i < srcs.Length; i++)
                {
                    if (srcs[i] != null) srcs[i].mute = muted;
                }
                if (mm.cleanTheme != null) mm.cleanTheme.mute = muted;
                if (mm.battleTheme != null) mm.battleTheme.mute = muted;
                if (mm.bossTheme != null) mm.bossTheme.mute = muted;
            }
        }

        private static void StartPizzaMusic()
        {
            EnsurePizzaMusic();
            SetGameMusicMuted(true);
            _pizzaMusicMuteTimer = 0.5f;
            if (_pizzaAudioSource != null && _pizzaMusicClip != null)
            {
                _pizzaAudioSource.clip = _pizzaMusicClip;
                _pizzaAudioSource.loop = true;
                _pizzaAudioSource.Play();
            }
        }

        private static void StopPizzaMusic()
        {
            if (_pizzaAudioSource != null) _pizzaAudioSource.Stop();
            SetGameMusicMuted(false);
        }

        private static void EnsurePizzaFaceTexture()
        {
            if (_pizzaSprites != null) return;
            try
            {
                using (System.IO.Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("pizzaface_sheet.png"))
                {
                    if (s == null) return;
                    byte[] bytes = new byte[s.Length];
                    int read = 0;
                    while (read < bytes.Length)
                    {
                        int n = s.Read(bytes, read, bytes.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (ImageConversion.LoadImage(tex, bytes))
                    {
                        tex.filterMode = FilterMode.Point;
                        tex.wrapMode = TextureWrapMode.Clamp;
                        _pizzaFaceSheet = tex;
                        int frameW = tex.width / PizzaFrameCount;
                        int frameH = tex.height;
                        _pizzaSprites = new Sprite[PizzaFrameCount];
                        for (int i = 0; i < PizzaFrameCount; i++)
                        {
                            _pizzaSprites[i] = Sprite.Create(tex, new Rect(i * frameW, 0, frameW, frameH), new Vector2(0.5f, 0.5f), 85f);
                        }
                    }
                }
            }
            catch { }
        }

        private static void SpawnPizzaFace()
        {
            if (_pizzaFaceObj != null) return;
            EnsurePizzaFaceTexture();
            EnsurePizzaMusic();
            if (_pizzaSfxSource != null && _pizzaLaughClip != null)
            {
                _pizzaSfxSource.pitch = 1.0f;
                _pizzaSfxSource.PlayOneShot(_pizzaLaughClip, 1.0f);
            }
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            CameraController cc = ChaosRuntime.GetSingleton<CameraController>();
            if (nm == null && cc == null) return;

            Vector3 origin = nm != null ? nm.transform.position : cc.transform.position;
            Vector3 fwd = cc != null ? cc.transform.forward : nm.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();

            Vector3 spawnPos = origin + fwd * 14f + Vector3.up * 2.0f;
            _pizzaFaceObj = new GameObject("ChaosPizzaFace");
            _pizzaFaceObj.transform.position = spawnPos;
            _pizzaFaceRenderer = _pizzaFaceObj.AddComponent<SpriteRenderer>();
            if (_pizzaSprites != null && _pizzaSprites.Length > 0)
            {
                _pizzaFaceRenderer.sprite = _pizzaSprites[0];
            }
            _pizzaAnimTimer = 0f;
            _pizzaHitCooldown = 0.5f;
        }

        private static void UpdatePizzaFace(float dt)
        {
            _pizzaMusicMuteTimer -= dt;
            if (_pizzaMusicMuteTimer <= 0f)
            {
                _pizzaMusicMuteTimer = 0.5f;
                SetGameMusicMuted(true);
            }
            if (_pizzaFaceObj == null) { SpawnPizzaFace(); return; }
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            CameraController cc = ChaosRuntime.GetSingleton<CameraController>();
            if (nm == null) return;

            if (_pizzaFaceRenderer != null && _pizzaSprites != null && _pizzaSprites.Length == PizzaFrameCount)
            {
                _pizzaAnimTimer += dt * 16f;
                int frame = Mathf.FloorToInt(_pizzaAnimTimer) % PizzaFrameCount;
                _pizzaFaceRenderer.sprite = _pizzaSprites[frame];
            }

            Vector3 targetPos = nm.transform.position + Vector3.up * 1.3f;
            Vector3 toPlayer = targetPos - _pizzaFaceObj.transform.position;
            float dist = toPlayer.magnitude;
            if (dist > 0.05f)
            {
                // Speed scales with distance: slower than V1 nearby, much faster when far away
                float speed = Mathf.Clamp(10.0f + Mathf.Max(0f, dist - 10f) * 1.15f, 10.0f, 70f);
                _pizzaFaceObj.transform.position += (toPlayer / dist) * (speed * dt);
            }

            if (cc != null)
            {
                _pizzaFaceObj.transform.LookAt(cc.transform.position);
            }

            if (_pizzaHitCooldown > 0f) _pizzaHitCooldown -= dt;
            if (dist <= 1.75f && _pizzaHitCooldown <= 0f)
            {
                _pizzaHitCooldown = 1.6f;
                nm.GetHurt(50, true);
            }
        }

        private static void DestroyPizzaFace()
        {
            if (_pizzaFaceObj != null)
            {
                if (_pizzaSfxSource != null && _pizzaLaughClip != null)
                {
                    _pizzaSfxSource.pitch = 0.58f;
                    _pizzaSfxSource.PlayOneShot(_pizzaLaughClip, 1.0f);
                }
                UnityEngine.Object.Destroy(_pizzaFaceObj);
                _pizzaFaceObj = null;
            }
            _pizzaFaceRenderer = null;
        }

        private static float _randomProjCooldown;
        private static float _autoParryCooldown;
        private static float _rocketFountainTimer;
        private static float _angelsTimer;
        private static float _tinyEnemiesTimer;
        private static float _nextProjPrefabSearchTime;
        private static float _nextVirtueSearchTime;
        private static float _nextCoinSearchTime;
        private static float _nextListenerSearchTime;
        private static AudioListener _cachedListener;
        private static GameObject _cachedRocketPrefab;
        private static GameObject _cachedCannonballPrefab;
        private static GameObject _cachedNailPrefab;
        private static GameObject _cachedVirtueInsigniaPrefab;
        private static readonly Collider[] _parryCols = new Collider[64];
        private static readonly System.Collections.Generic.Dictionary<int, Vector3> _savedEnemyScales = new System.Collections.Generic.Dictionary<int, Vector3>();

        private static void EnsureProjectilePrefabs()
        {
            if (_cachedRocketPrefab != null && _cachedCannonballPrefab != null && _cachedNailPrefab != null) return;
            if (Time.unscaledTime < _nextProjPrefabSearchTime) return;
            _nextProjPrefabSearchTime = Time.unscaledTime + 4f;

            if (_cachedRocketPrefab == null || _cachedCannonballPrefab == null)
            {
                RocketLauncher[] rls = Resources.FindObjectsOfTypeAll<RocketLauncher>();
                for (int i = 0; i < rls.Length; i++)
                {
                    if (rls[i] == null) continue;
                    if (_cachedRocketPrefab == null && rls[i].rocket != null) _cachedRocketPrefab = rls[i].rocket;
                    if (_cachedCannonballPrefab == null && rls[i].cannonBall != null) _cachedCannonballPrefab = rls[i].cannonBall.gameObject;
                }
            }
            if (_cachedNailPrefab == null)
            {
                Nailgun[] ngs = Resources.FindObjectsOfTypeAll<Nailgun>();
                for (int i = 0; i < ngs.Length; i++)
                {
                    if (ngs[i] != null && ngs[i].nail != null)
                    {
                        _cachedNailPrefab = ngs[i].nail;
                        break;
                    }
                }
            }
        }

        public static void ReplaceWithRandomProjectile(GameObject original)
        {
            if (original == null) return;
            Vector3 pos = original.transform.position;
            Rigidbody origRb = original.GetComponent<Rigidbody>();
            Vector3 vel = origRb != null ? origRb.velocity : Vector3.zero;
            Vector3 dir = vel.sqrMagnitude > 0.25f ? vel.normalized : original.transform.forward;
            float speed = vel.magnitude > 5f ? vel.magnitude : 55f;
            UnityEngine.Object.Destroy(original);
            SpawnRandomAt(pos, dir, speed);
        }

        public static void SpawnRandomAt(Vector3 spawnPos, Vector3 forward, float baseSpeed)
        {
            EnsureProjectilePrefabs();
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();

            int pick = UnityEngine.Random.Range(0, 4);
            GameObject prefab = null;
            float speed = baseSpeed;
            if (pick == 0)
            {
                if (_cachedCoinPrefab == null && Time.unscaledTime >= _nextCoinSearchTime)
                {
                    _nextCoinSearchTime = Time.unscaledTime + 4f;
                    Revolver[] revs = Resources.FindObjectsOfTypeAll<Revolver>();
                    for (int i = 0; i < revs.Length; i++)
                    {
                        if (revs[i] != null && revs[i].coin != null) { _cachedCoinPrefab = revs[i].coin; break; }
                    }
                }
                prefab = _cachedCoinPrefab;
                speed = 28f;
            }
            else if (pick == 1) { prefab = _cachedRocketPrefab; speed = Mathf.Max(baseSpeed, 55f); }
            else if (pick == 2) { prefab = _cachedCannonballPrefab; speed = Mathf.Max(baseSpeed, 48f); }
            else { prefab = _cachedNailPrefab; speed = Mathf.Max(baseSpeed, 70f); }

            if (prefab == null) prefab = _cachedRocketPrefab != null ? _cachedRocketPrefab : (_cachedNailPrefab != null ? _cachedNailPrefab : _cachedCannonballPrefab);
            if (prefab == null) return;

            GameObject go = UnityEngine.Object.Instantiate(prefab, spawnPos, Quaternion.LookRotation(forward));
            if (go != null)
            {
                go.name = "ChaosRandProj";
                Rigidbody rb = go.GetComponent<Rigidbody>();
                if (rb != null) rb.velocity = forward * speed;
                if (ChaosPlugin.Instance != null && ChaosPlugin.Instance.Runtime != null && ChaosPlugin.Instance.Runtime.AutoAimCount > 0 && go.GetComponent<ChaosHoming>() == null)
                {
                    go.AddComponent<ChaosHoming>();
                }
            }
        }

        private static bool RunAutoParry()
        {
            CameraController cc = ChaosRuntime.GetSingleton<CameraController>();
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (cc == null && nm == null) return false;
            Transform viewTr = cc != null ? cc.transform : nm.transform;
            Vector3 origin = viewTr.position;

            int hitCount = Physics.OverlapSphereNonAlloc(origin, 5.0f, _parryCols, ~0, QueryTriggerInteraction.Collide);
            bool parriedAny = false;
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _parryCols[i];
                if (col == null) continue;
                Projectile p = col.GetComponent<Projectile>();
                if (p == null) p = col.GetComponentInParent<Projectile>();
                if (p == null || !p.gameObject.activeInHierarchy || p.friendly || p.undeflectable) continue;
                p.friendly = true;
                p.boosted = true;
                p.speed = Mathf.Max(p.speed * 2f, 65f);
                p.damage *= 2f;
                p.transform.forward = viewTr.forward;
                Rigidbody rb = p.GetComponent<Rigidbody>();
                if (rb != null) rb.velocity = viewTr.forward * p.speed;
                parriedAny = true;
            }
            if (parriedAny)
            {
                TimeController tc = ChaosRuntime.GetSingleton<TimeController>();
                if (tc != null) tc.ParryFlash();
            }
            return parriedAny;
        }

        private static void SpawnFountainRocket()
        {
            EnsureProjectilePrefabs();
            if (_cachedRocketPrefab == null) return;
            CameraController cc = ChaosRuntime.GetSingleton<CameraController>();
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (cc == null && nm == null) return;

            Transform viewTr = cc != null ? cc.transform : nm.transform;
            Vector3 dir = (viewTr.forward + UnityEngine.Random.insideUnitSphere * 0.14f).normalized;
            Vector3 spawnPos = viewTr.position + dir * 1.2f;
            GameObject go = UnityEngine.Object.Instantiate(_cachedRocketPrefab, spawnPos, Quaternion.LookRotation(dir));
            if (go != null)
            {
                Rigidbody rb = go.GetComponent<Rigidbody>();
                if (rb != null) rb.velocity = dir * 52f;
            }
        }

        private static void ApplyTinyEnemies()
        {
            EnemyTracker et = ChaosRuntime.GetSingleton<EnemyTracker>();
            if (et == null) return;
            System.Collections.Generic.List<EnemyIdentifier> enemies = et.GetCurrentEnemies();
            if (enemies == null) return;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyIdentifier eid = enemies[i];
                if (eid == null || eid.dead) continue;
                int id = eid.GetInstanceID();
                if (!_savedEnemyScales.ContainsKey(id))
                {
                    _savedEnemyScales[id] = eid.transform.localScale;
                }
                Vector3 baseScale = _savedEnemyScales[id];
                Vector3 target = baseScale * 0.45f;
                if ((eid.transform.localScale - target).sqrMagnitude > 0.001f)
                {
                    eid.transform.localScale = target;
                }
            }
        }

        private static void RestoreTinyEnemies()
        {
            EnemyTracker et = ChaosRuntime.GetSingleton<EnemyTracker>();
            System.Collections.Generic.List<EnemyIdentifier> enemies = et != null ? et.GetCurrentEnemies() : null;
            if (enemies != null)
            {
                for (int i = 0; i < enemies.Count; i++)
                {
                    EnemyIdentifier eid = enemies[i];
                    if (eid == null) continue;
                    int id = eid.GetInstanceID();
                    Vector3 orig;
                    if (_savedEnemyScales.TryGetValue(id, out orig))
                    {
                        eid.transform.localScale = orig;
                    }
                }
            }
            _savedEnemyScales.Clear();
        }

        private static void SpawnAngelBeam()
        {
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (nm == null) return;
            if (_cachedVirtueInsigniaPrefab == null && Time.unscaledTime >= _nextVirtueSearchTime)
            {
                _nextVirtueSearchTime = Time.unscaledTime + 5f;
                VirtueInsignia[] vis = Resources.FindObjectsOfTypeAll<VirtueInsignia>();
                for (int i = 0; i < vis.Length; i++)
                {
                    if (vis[i] != null)
                    {
                        _cachedVirtueInsigniaPrefab = vis[i].gameObject;
                        break;
                    }
                }
            }
            if (_cachedVirtueInsigniaPrefab != null)
            {
                GameObject go = UnityEngine.Object.Instantiate(_cachedVirtueInsigniaPrefab, nm.transform.position, Quaternion.identity);
                if (go != null) go.name = "ChaosAngelBeam";
                VirtueInsignia vi = go != null ? go.GetComponent<VirtueInsignia>() : null;
                if (vi != null)
                {
                    vi.target = new EnemyTarget(nm.transform);
                    vi.hadParent = false;
                    vi.parentEnemy = null;
                    vi.parentDrone = null;
                    vi.otherParent = null;
                    vi.damage = 30;
                    vi.windUpSpeedMultiplier = 1.2f;
                    vi.explosionLength = 1.2f;
                    vi.predictive = false;
                    vi.noTracking = true;
                }
                return;
            }
            // Fallback if VirtueInsignia isn't loaded on the current level
            DefaultReferenceManager drm = ChaosRuntime.GetSingleton<DefaultReferenceManager>();
            if (drm != null && drm.explosion != null)
            {
                Vector3 strikePos = nm.transform.position;
                ChaosRuntime.Instance.DelayedActions.Add(new DelayedAction
                {
                    Delay = 1.1f,
                    Callback = delegate
                    {
                        if (drm != null && drm.explosion != null)
                        {
                            UnityEngine.Object.Instantiate(drm.explosion, strikePos, Quaternion.identity);
                        }
                    }
                });
            }
        }

        private static void ApplyActiveFog(ChaosRuntime rt)
        {
            if (rt.BloodMoonCount > 0 || rt.HeavyFogCount > 0 || rt.Ps1ModeCount > 0)
            {
                if (!rt.HasSavedFog)
                {
                    rt.SavedFogEnabled = RenderSettings.fog;
                    rt.SavedFogMode = RenderSettings.fogMode;
                    rt.SavedFogColor = RenderSettings.fogColor;
                    rt.SavedFogDensity = RenderSettings.fogDensity;
                    rt.HasSavedFog = true;
                }
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                if (rt.BloodMoonCount > 0)
                {
                    RenderSettings.fogColor = new Color(0.45f, 0.02f, 0.02f, 1f);
                    RenderSettings.fogDensity = rt.HeavyFogCount > 0 ? 0.42f : 0.12f;
                }
                else if (rt.HeavyFogCount > 0)
                {
                    RenderSettings.fogColor = new Color(0.55f, 0.58f, 0.62f, 1f);
                    RenderSettings.fogDensity = 0.42f;
                }
                else
                {
                    RenderSettings.fogColor = new Color(0.18f, 0.2f, 0.22f, 1f);
                    RenderSettings.fogDensity = 0.085f;
                }
            }
            else if (rt.HasSavedFog)
            {
                RenderSettings.fog = rt.SavedFogEnabled;
                RenderSettings.fogMode = rt.SavedFogMode;
                RenderSettings.fogColor = rt.SavedFogColor;
                RenderSettings.fogDensity = rt.SavedFogDensity;
            }
        }

        private static void SaveFps(ChaosRuntime rt)
        {
            if (!rt.HasSavedFps)
            {
                rt.SavedTargetFps = Application.targetFrameRate;
                rt.SavedVSyncCount = QualitySettings.vSyncCount;
                rt.HasSavedFps = true;
            }
        }

        private static void ApplyFps30()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 30;
        }

        private static void RestoreFps(ChaosRuntime rt)
        {
            if (rt.HasSavedFps)
            {
                QualitySettings.vSyncCount = rt.SavedVSyncCount;
                Application.targetFrameRate = rt.SavedTargetFps;
            }
        }

        private static float _coinsStreamTimer;
        private static GameObject _cachedCoinPrefab;

        private static void SpawnLookCoin()
        {
            if (_cachedCoinPrefab == null && Time.unscaledTime >= _nextCoinSearchTime)
            {
                _nextCoinSearchTime = Time.unscaledTime + 4f;
                Revolver[] revs = Resources.FindObjectsOfTypeAll<Revolver>();
                for (int i = 0; i < revs.Length; i++)
                {
                    if (revs[i] != null && revs[i].coin != null)
                    {
                        _cachedCoinPrefab = revs[i].coin;
                        break;
                    }
                }
            }
            if (_cachedCoinPrefab == null) return;

            CameraController cc = ChaosRuntime.GetSingleton<CameraController>();
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (cc == null && nm == null) return;

            Transform viewTr = cc != null ? cc.transform : nm.transform;
            Vector3 forward = viewTr.forward;
            Vector3 spawnPos = viewTr.position + forward * 0.75f + viewTr.right * UnityEngine.Random.Range(-0.18f, 0.18f) + viewTr.up * UnityEngine.Random.Range(-0.1f, 0.1f);
            GameObject coinGo = UnityEngine.Object.Instantiate(_cachedCoinPrefab, spawnPos, Quaternion.identity);
            if (coinGo != null)
            {
                Rigidbody rb = coinGo.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    Vector3 spreadDir = (forward + UnityEngine.Random.insideUnitSphere * 0.12f).normalized;
                    Vector3 playerVel = (nm != null && nm.rb != null) ? nm.rb.velocity : Vector3.zero;
                    rb.velocity = spreadDir * 24f + Vector3.up * 5f + playerVel;
                }
            }
        }

        private static void EnsureAudioBitcrusher()
        {
            if (_cachedListener == null || !_cachedListener.isActiveAndEnabled)
            {
                if (Time.unscaledTime < _nextListenerSearchTime) return;
                _nextListenerSearchTime = Time.unscaledTime + 1f;
                _cachedListener = UnityEngine.Object.FindAnyObjectByType<AudioListener>();
            }
            if (_cachedListener != null && _cachedListener.gameObject.GetComponent<ChaosAudioBitcrusher>() == null)
            {
                _cachedListener.gameObject.AddComponent<ChaosAudioBitcrusher>();
            }
        }

        private static void EnrageAllLiveEnemies(bool enrage)
        {
            EnemyTracker et = ChaosRuntime.GetSingleton<EnemyTracker>();
            if (et == null) return;
            List<EnemyIdentifier> enemies = et.GetCurrentEnemies();
            if (enemies == null) return;
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyIdentifier eid = enemies[i];
                if (eid == null || eid.dead) continue;
                IEnrage[] comps = eid.GetComponentsInChildren<IEnrage>();
                if (comps == null) continue;
                for (int c = 0; c < comps.Length; c++)
                {
                    IEnrage enr = comps[c];
                    if (enr == null) continue;
                    if (enrage && !enr.isEnraged) enr.Enrage();
                    else if (!enrage && enr.isEnraged) enr.UnEnrage();
                }
            }
        }

        private static void ApplyNonLethalDrain(NewMovement nm, int amount, bool playSound)
        {
            if (nm == null || nm.dead || nm.hp <= 1) return;
            nm.hp = Mathf.Max(1, nm.hp - amount);
            if (playSound) nm.FakeHurt(true);
        }

        private static void EnforceNoArms()
        {
            FistControl fc = ChaosRuntime.GetSingleton<FistControl>();
            if (fc != null && fc.activated) fc.NoFist();
            HookArm ha = ChaosRuntime.GetSingleton<HookArm>();
            if (ha != null && ha.state != HookState.Ready) ha.Cancel();
        }

        private static void RestoreFistSafely(ChaosRuntime rt)
        {
            FistControl fc = ChaosRuntime.GetSingleton<FistControl>();
            if (fc != null) fc.YesFist();
            if (rt != null) rt.ArmsWereBlockedByMod = false;
        }

        private static void EnforceNoGuns()
        {
            GunControl gc = ChaosRuntime.GetSingleton<GunControl>();
            if (gc != null && (gc.activated || (gc.currentWeapon != null && gc.currentWeapon.activeSelf)))
            {
                gc.NoWeapon();
            }
        }

        private static void RestoreGunsSafely(ChaosRuntime rt)
        {
            GunControl gc = ChaosRuntime.GetSingleton<GunControl>();
            if (gc != null && !gc.noWeapons && !gc.stayUnarmed && gc.slots != null && gc.slots.Count > 0)
            {
                if (gc.currentSlotIndex < 1 || gc.currentSlotIndex > gc.slots.Count)
                {
                    gc.currentSlotIndex = 1;
                }
                gc.YesWeapon();
                gc.activated = true;
            }
            if (rt != null) rt.GunsWereBlockedByMod = false;
        }

        private static void ForceSlot(ChaosRuntime rt, int targetSlot)
        {
            GunControl gc = ChaosRuntime.GetSingleton<GunControl>();
            if (gc == null || !gc.activated || gc.slots == null) return;
            if (targetSlot < 1 || targetSlot > gc.slots.Count) return;
            if (gc.slots[targetSlot - 1] == null || gc.slots[targetSlot - 1].Count == 0) return;

            if (gc.currentSlotIndex != targetSlot)
            {
                rt.BypassWeaponSwitchLock = true;
                try { gc.SwitchWeapon(targetSlot, 0, true, false, false); }
                finally { rt.BypassWeaponSwitchLock = false; }
            }
        }

        private static void SwitchToRandomWeapon(ChaosRuntime rt)
        {
            GunControl gc = ChaosRuntime.GetSingleton<GunControl>();
            if (gc == null || !gc.activated || gc.slots == null) return;

            List<KeyValuePair<int, int>> options = new List<KeyValuePair<int, int>>();
            for (int i = 0; i < gc.slots.Count; i++)
            {
                if (gc.slots[i] == null) continue;
                for (int v = 0; v < gc.slots[i].Count; v++)
                {
                    if (gc.slots[i][v] != null) options.Add(new KeyValuePair<int, int>(i + 1, v));
                }
            }
            if (options.Count == 0) return;

            if (options.Count > 1)
            {
                for (int i = options.Count - 1; i >= 0; i--)
                {
                    if (options[i].Key == gc.currentSlotIndex && options[i].Value == gc.currentVariationIndex)
                    {
                        options.RemoveAt(i);
                        break;
                    }
                }
            }

            KeyValuePair<int, int> chosen = options[rt.Rng.Next(options.Count)];
            rt.BypassWeaponSwitchLock = true;
            try { gc.SwitchWeapon(chosen.Key, chosen.Value, false, false, false); }
            finally { rt.BypassWeaponSwitchLock = false; }
        }

        private static void EnsureBaseGravity(ChaosRuntime rt)
        {
            if (!rt.HasBaseGravity) { rt.BaseGravity = Physics.gravity; rt.HasBaseGravity = true; }
        }

        private static void ApplyCurrentGravity(ChaosRuntime rt)
        {
            if (!rt.HasBaseGravity) return;
            float mult = 1f;
            if (rt.LowGravityCount > 0) mult *= 0.35f;
            if (rt.ZeroGravityCount > 0) mult *= 0.12f;
            if (rt.HeavyGravityCount > 0) mult *= 2.2f;
            if (rt.CrushingGravityCount > 0) mult *= 3.5f;
            Physics.gravity = rt.BaseGravity * mult;
        }

        private static void EnsureBaseWalkSpeed(ChaosRuntime rt)
        {
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (nm != null && !rt.HasBaseWalkSpeed) { rt.BaseWalkSpeed = nm.walkSpeed; rt.HasBaseWalkSpeed = true; }
        }

        private static void ApplyCurrentWalkSpeed(ChaosRuntime rt)
        {
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (nm != null && rt.HasBaseWalkSpeed) nm.walkSpeed = rt.BaseWalkSpeed * rt.GetSpeedMultiplier();
        }

        private static void EnsureBaseJumpPower(ChaosRuntime rt)
        {
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (nm != null && !rt.HasBaseJumpPower) { rt.BaseJumpPower = nm.jumpPower; rt.HasBaseJumpPower = true; }
        }

        private static void ApplyCurrentJumpPower(ChaosRuntime rt)
        {
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (nm == null || !rt.HasBaseJumpPower) return;
            float mult = 1f;
            if (rt.MicroJumpCount > 0) mult *= 0.5f;
            if (rt.MegaJumpCount > 0) mult *= 2.2f;
            nm.jumpPower = rt.BaseJumpPower * mult;
        }

        private static void SavePixel(ChaosRuntime rt)
        {
            PrefsManager pm = ChaosRuntime.GetSingleton<PrefsManager>();
            if (!rt.HasSavedPixelization && pm != null)
            {
                rt.SavedPixelizationOption = pm.GetInt("pixelization", 0);
                rt.HasSavedPixelization = true;
            }
        }

        private static void ApplyCurrentPixel(ChaosRuntime rt)
        {
            PostProcessV2_Handler pp = ChaosRuntime.GetSingleton<PostProcessV2_Handler>();
            if (pp == null) return;
            if (rt.Pixelation144Count > 0 || rt.Ps1ModeCount > 0) ApplyPixelization(pp, 5);
            else ApplyPixelization(pp, rt.HasSavedPixelization ? rt.SavedPixelizationOption : 0);
        }

        private static void ApplyCurrentPitch(ChaosRuntime rt)
        {
            TimeController tc = ChaosRuntime.GetSingleton<TimeController>();
            if (tc != null)
            {
                tc.controlPitch = true;
                tc.SetAllPitch(tc.timeScale);
            }
        }

        private static void RestoreTimeSafely()
        {
            TimeController tc = ChaosRuntime.GetSingleton<TimeController>();
            if (tc != null) tc.RestoreTime();
        }

        private static void EnableRadiance(ChaosRuntime rt, float tier)
        {
            if (!rt.HasSavedRadiance)
            {
                rt.SavedForceRadiance = OptionsManager.forceRadiance;
                rt.SavedRadianceTier = OptionsManager.radianceTier;
                rt.HasSavedRadiance = true;
            }
            OptionsManager.forceRadiance = true;
            OptionsManager.radianceTier = Mathf.Max(OptionsManager.radianceTier, tier);
            EnemyTracker et = ChaosRuntime.GetSingleton<EnemyTracker>();
            if (et == null) return;
            List<EnemyIdentifier> enemies = et.GetCurrentEnemies();
            if (enemies == null) return;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] != null && !enemies[i].dead) enemies[i].BuffAll();
            }
        }

        private static void RestoreRadianceIfDone(ChaosRuntime rt)
        {
            if (rt.RadiantEnemiesCount == 0 && rt.UltraRadiantCount == 0 && rt.HasSavedRadiance)
            {
                OptionsManager.forceRadiance = rt.SavedForceRadiance;
                OptionsManager.radianceTier = rt.SavedRadianceTier;
            }
        }

        private static void SetGameHudVisible(bool visible)
        {
            if (HudController.Instance != null)
            {
                if (HudController.Instance.gunCanvas != null) HudController.Instance.gunCanvas.SetActive(visible);
                if (HudController.Instance.styleMeter != null) HudController.Instance.styleMeter.SetActive(visible);
                if (HudController.Instance.styleInfo != null) HudController.Instance.styleInfo.SetActive(visible);
            }
            StatsManager sm = ChaosRuntime.GetSingleton<StatsManager>();
            if (sm != null && sm.crosshair != null && sm.crosshair.transform.parent != null)
            {
                sm.crosshair.transform.parent.gameObject.SetActive(visible);
            }
        }

        private static void SetGameHudFlipped(ChaosRuntime rt, bool flipped)
        {
            if (HudController.Instance == null || rt == null) return;

            if (!rt.HasSavedHudScales)
            {
                if (HudController.Instance.gunCanvas != null) rt.OrigGunScale = HudController.Instance.gunCanvas.transform.localScale;
                if (HudController.Instance.styleMeter != null) rt.OrigStyleMeterScale = HudController.Instance.styleMeter.transform.localScale;
                if (HudController.Instance.styleInfo != null) rt.OrigStyleInfoScale = HudController.Instance.styleInfo.transform.localScale;
                rt.HasSavedHudScales = true;
            }

            if (HudController.Instance.gunCanvas != null)
            {
                Vector3 s = rt.OrigGunScale;
                HudController.Instance.gunCanvas.transform.localScale = flipped ? new Vector3(-s.x, -s.y, s.z) : s;
            }
            if (HudController.Instance.styleMeter != null)
            {
                Vector3 s = rt.OrigStyleMeterScale;
                HudController.Instance.styleMeter.transform.localScale = flipped ? new Vector3(-s.x, -s.y, s.z) : s;
            }
            if (HudController.Instance.styleInfo != null)
            {
                Vector3 s = rt.OrigStyleInfoScale;
                HudController.Instance.styleInfo.transform.localScale = flipped ? new Vector3(-s.x, -s.y, s.z) : s;
            }
        }

        private static void GrantDualWield(int copies, float duration)
        {
            GunControl gc = ChaosRuntime.GetSingleton<GunControl>();
            if (gc == null)
            {
                PlatformerMovement pm = ChaosRuntime.GetSingleton<PlatformerMovement>();
                if (pm != null) pm.AddExtraHit(3);
                return;
            }

            for (int c = 0; c < copies; c++)
            {
                GameObject dwObj = new GameObject("ChaosDualWield_" + c);
                dwObj.transform.SetParent(gc.transform, true);
                dwObj.transform.localRotation = Quaternion.identity;

                DualWield[] existing = gc.GetComponentsInChildren<DualWield>();
                int count = existing != null ? existing.Length : 0;

                dwObj.transform.localScale = (count % 2 == 0) ? new Vector3(-1f, 1f, 1f) : Vector3.one;
                if (count == 0) dwObj.transform.localPosition = Vector3.zero;
                else if (count % 2 == 0) dwObj.transform.localPosition = new Vector3((count / 2) * -1.5f, 0f, 0f);
                else dwObj.transform.localPosition = new Vector3(((count + 1) / 2) * 1.5f, 0f, 0f);

                DualWield dw = dwObj.AddComponent<DualWield>();
                dw.delay = 0.05f + (count > 0 ? count / 20f : 0f);
                dw.juiceAmount = duration;
            }
        }

        private static void SpawnLandminesAroundPlayer(ChaosRuntime rt, int count)
        {
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (nm == null) return;
            Vector3 playerPos = nm.transform.position;

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = FindSafeSpawnPos(playerPos, nm.transform.forward, false, rt.Rng, 4.5f, 15f);
                GameObject mineObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                mineObj.name = "ChaosLandmine";
                mineObj.transform.position = pos;
                mineObj.transform.localScale = new Vector3(1.1f, 0.14f, 1.1f);

                Collider col = mineObj.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.Destroy(col);

                Renderer rend = mineObj.GetComponent<Renderer>();
                if (rend != null)
                {
                    Material mat = new Material(Shader.Find("Standard"));
                    mat.color = new Color(0.85f, 0.08f, 0.08f, 1f);
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", new Color(1f, 0.1f, 0.1f, 1f) * 2.2f);
                    rend.material = mat;
                }

                ChaosLandmine mine = mineObj.AddComponent<ChaosLandmine>();
                mine.Runtime = rt;
                rt.SpawnedMines.Add(mineObj);
            }
        }

        private static void SpawnEnemies(EnemyType type, int count, bool flying, System.Random rng)
        {
            DefaultReferenceManager drm = ChaosRuntime.GetSingleton<DefaultReferenceManager>();
            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (drm == null || nm == null) return;

            GameObject prefab = drm.GetEnemyPrefab(type);
            if (prefab == null) return;

            Vector3 playerPos = nm.transform.position;

            for (int i = 0; i < count; i++)
            {
                Vector3 spawnPos = FindSafeSpawnPos(playerPos, nm.transform.forward, flying, rng);
                Quaternion rot = Quaternion.LookRotation((playerPos - spawnPos).normalized);
                Vector3 euler = rot.eulerAngles;
                rot = Quaternion.Euler(0f, euler.y, 0f);

                GameObject spawned = UnityEngine.Object.Instantiate(prefab, spawnPos, rot);
                if (spawned != null)
                {
                    spawned.SetActive(true);
                    EnemyIdentifier eid = spawned.GetComponentInChildren<EnemyIdentifier>();
                    if (eid != null) eid.spawnIn = true;
                }
            }
        }

        private static Vector3 FindSafeSpawnPos(Vector3 playerPos, Vector3 playerForward, bool flying, System.Random rng, float minDist = 5.5f, float maxDist = 14f)
        {
            Vector3 origin = playerPos + Vector3.up * 1.2f;

            for (int attempt = 0; attempt < 12; attempt++)
            {
                float angleDeg = (attempt < 3)
                    ? (float)(rng.NextDouble() * 140.0 - 70.0)
                    : (float)(rng.NextDouble() * 360.0);

                Vector3 flatFwd = new Vector3(playerForward.x, 0f, playerForward.z);
                if (flatFwd.sqrMagnitude < 0.01f) flatFwd = Vector3.forward;
                flatFwd.Normalize();

                Vector3 dir = Quaternion.Euler(0f, angleDeg, 0f) * flatFwd;
                float dist = minDist + (float)(rng.NextDouble() * (maxDist - minDist));

                RaycastHit wallHit;
                if (Physics.Raycast(origin, dir, out wallHit, dist, LayerMaskDefaults.Get(LMD.Environment)))
                {
                    if (wallHit.distance < 3.0f) continue;
                    dist = wallHit.distance - 1.5f;
                }

                Vector3 candidate = origin + dir * dist;

                if (flying)
                {
                    float upDist = 2.0f + (float)(rng.NextDouble() * 3.5);
                    RaycastHit ceilHit;
                    if (Physics.Raycast(candidate, Vector3.up, out ceilHit, upDist, LayerMaskDefaults.Get(LMD.Environment)))
                    {
                        upDist = Mathf.Max(0.2f, ceilHit.distance - 1.2f);
                    }
                    return candidate + Vector3.up * upDist;
                }

                RaycastHit floorHit;
                if (Physics.Raycast(candidate + Vector3.up * 3.5f, Vector3.down, out floorHit, 25f, LayerMaskDefaults.Get(LMD.Environment)))
                {
                    return floorHit.point + Vector3.up * 0.15f;
                }
            }

            return playerPos + Vector3.up * (flying ? 3f : 0.4f);
        }
    }

    public class ChaosBoomToken
    {
        public bool Used;
    }

    public class ChaosBoomPellet : MonoBehaviour
    {
        public ChaosBoomToken Token;
    }

    public class ChaosAudioBitcrusher : MonoBehaviour
    {
        private int _holdCounter;
        private float _heldSampleL;
        private float _heldSampleR;

        private void OnAudioFilterRead(float[] data, int channels)
        {
            ChaosRuntime rt = ChaosRuntime.Instance;
            if (rt == null || rt.CrispyAudioCount <= 0 || data == null) return;

            const int downsample = 11;
            const float quantLevels = 6f;

            for (int i = 0; i < data.Length; i += channels)
            {
                if (_holdCounter == 0)
                {
                    float sL = data[i];
                    sL = Mathf.Clamp(sL * 1.6f, -1f, 1f);
                    _heldSampleL = Mathf.Round(sL * quantLevels) / quantLevels;

                    if (channels > 1 && i + 1 < data.Length)
                    {
                        float sR = data[i + 1];
                        sR = Mathf.Clamp(sR * 1.6f, -1f, 1f);
                        _heldSampleR = Mathf.Round(sR * quantLevels) / quantLevels;
                    }
                }

                data[i] = _heldSampleL;
                if (channels > 1 && i + 1 < data.Length)
                {
                    data[i + 1] = _heldSampleR;
                }

                _holdCounter++;
                if (_holdCounter >= downsample) _holdCounter = 0;
            }
        }
    }

    public class ChaosLandmine : MonoBehaviour
    {
        public ChaosRuntime Runtime;
        private float _lifeTime = 24f;
        private bool _triggered;
        private float _fuseTimer = 0.35f;
        private Renderer _rend;

        private void Awake()
        {
            _rend = GetComponent<Renderer>();
        }

        private void Update()
        {
            _lifeTime -= Time.deltaTime;
            if (_lifeTime <= 0f)
            {
                Cleanup();
                return;
            }

            if (_rend != null && _rend.material != null)
            {
                float pulse = _triggered
                    ? (Mathf.PingPong(Time.time * 16f, 1f) * 4f)
                    : (0.8f + Mathf.Sin(Time.time * 6f) * 0.7f);
                _rend.material.SetColor("_EmissionColor", new Color(1f, 0.1f, 0.1f, 1f) * pulse);
            }

            if (_triggered)
            {
                _fuseTimer -= Time.deltaTime;
                if (_fuseTimer <= 0f) Detonate();
                return;
            }

            NewMovement nm = ChaosRuntime.GetSingleton<NewMovement>();
            if (nm != null && !nm.dead)
            {
                if (Vector3.Distance(transform.position, nm.transform.position) < 2.6f) _triggered = true;
            }
        }

        private void Detonate()
        {
            DefaultReferenceManager drm = ChaosRuntime.GetSingleton<DefaultReferenceManager>();
            if (drm != null && drm.explosion != null)
            {
                UnityEngine.Object.Instantiate(drm.explosion, transform.position + Vector3.up * 0.3f, Quaternion.identity);
            }
            Cleanup();
        }

        private void Cleanup()
        {
            if (Runtime != null) Runtime.SpawnedMines.Remove(gameObject);
            UnityEngine.Object.Destroy(gameObject);
        }
    }
}
