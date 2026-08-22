using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;

namespace AotForms
{
    internal static class SilentAim2
    {
        #region Fields
        private static Thread? _thread;
        private static bool _isRunning = false;
        private static bool _cancelRequested = false;

        // Target tracking
        public static Entity? CurrentTarget = null;
        public static Entity? BestTarget = null;
        public static int TotalDamage = 0;
        public static short LastTargetHealth = 0;

        // Shot tracking
        private static int _shotCounter = 0;
        private static bool _wasFiring = false;

        // Sleep intervals
        private const int SleepNoWorkMs = 100;
        private const int SleepNoTargetMs = 10;
        private const int SleepMicroDelay = 1;

        // WRITE_COUNT - Minimal writes to avoid affecting other values
        private const int WRITE_COUNT = 35;

        // Cache for weapon data
        private static uint _cachedWeaponData = 0;
        private static Vector3 _cachedDirection = Vector3.Zero;
        private static bool _cacheValid = false;

        // Frame skipping
        private static int _frameCounter = 0;
        private const int PROCESS_EVERY_N_FRAMES = 2;

        // Entity cache
        private static List<Entity>? _entityCache = null;
        private static DateTime _entityCacheTime = DateTime.MinValue;
        private static readonly TimeSpan _entityCacheDuration = TimeSpan.FromMilliseconds(50);

        // Firing state tracking
        private static bool _hasWrittenThisShot = false;
        #endregion

        #region Public Methods
        public static void Start()
        {
            if (!Config.SilentAim)
            {
                Stop();
                return;
            }

            if (_isRunning) return;

            _isRunning = true;
            _cancelRequested = false;
            ResetState();

            _thread = new Thread(SilentAimWorker)
            {
                IsBackground = true,
                Priority = ThreadPriority.AboveNormal,
                Name = "SilentAimThread"
            };
            _thread.Start();
        }

        private static void SilentAimWorker()
        {
            try
            {
                while (!_cancelRequested && _isRunning)
                {
                    try
                    {
                        if (!Config.SilentAim)
                        {
                            Thread.Sleep(SleepNoWorkMs);
                            continue;
                        }

                        ulong localPlayer = Core.LocalPlayer;
                        if (localPlayer == 0 || localPlayer < 0x10000)
                        {
                            Thread.Sleep(SleepNoTargetMs);
                            continue;
                        }

                        // Check if firing - using sAim1
                        if (!InternalMemory.Read<bool>(localPlayer + Offsets.sAim1, out bool isFiring))
                        {
                            Thread.Sleep(SleepMicroDelay);
                            continue;
                        }

                        // Reset when not firing
                        if (!isFiring)
                        {
                            _wasFiring = false;
                            _cacheValid = false;
                            _hasWrittenThisShot = false;
                            ClearSilentAim();
                            Thread.Sleep(SleepMicroDelay);
                            continue;
                        }

                        // Only write on new shot
                        bool isNewShot = isFiring && !_wasFiring;
                        _wasFiring = isFiring;

                        if (isNewShot)
                            _hasWrittenThisShot = false;

                        if (_hasWrittenThisShot)
                        {
                            Thread.Sleep(SleepMicroDelay);
                            continue;
                        }

                        _frameCounter++;
                        if (_frameCounter % PROCESS_EVERY_N_FRAMES != 0)
                        {
                            Thread.Sleep(SleepMicroDelay);
                            continue;
                        }

                        // Get target - Closest to Crosshair
                        Entity? target = GetTargetClosestToCrosshair();
                        BestTarget = target;

                        if (target == null)
                        {
                            CurrentTarget = null;
                            _cacheValid = false;
                            ClearSilentAim();
                            Thread.Sleep(SleepNoTargetMs);
                            continue;
                        }

                        if (isNewShot)
                            _shotCounter++;

                        if (target != CurrentTarget)
                        {
                            _shotCounter = 0;
                            CurrentTarget = target;
                            LastTargetHealth = target.Health;
                            _cacheValid = false;
                            _hasWrittenThisShot = false;
                        }

                        if (target.Health > 0 && target.Health != LastTargetHealth)
                        {
                            short currentHealth = target.Health;
                            if (currentHealth < LastTargetHealth)
                            {
                                TotalDamage += (LastTargetHealth - currentHealth);
                            }
                            LastTargetHealth = currentHealth;
                        }

                        // Apply bullet direction (only once per shot)
                        if (!_hasWrittenThisShot)
                        {
                            bool result = ApplyBulletDirection((uint)localPlayer, target);
                            if (result)
                            {
                                _hasWrittenThisShot = true;
                            }
                        }
                    }
                    catch (ThreadInterruptedException)
                    {
                        break;
                    }
                    catch (Exception ex) when (ex is ThreadAbortException || ex is OperationCanceledException)
                    {
                        break;
                    }
                    catch
                    {
                        Thread.Sleep(SleepNoTargetMs);
                    }
                }
            }
            catch (ThreadInterruptedException)
            {
                // Thread interrupted - clean exit
            }
            catch (Exception ex) when (ex is ThreadAbortException || ex is OperationCanceledException)
            {
                // Thread abort or cancellation - clean exit
            }
            catch (Exception ex)
            {
                Console.WriteLine($"SilentAim2 Worker Error: {ex.Message}");
            }
            finally
            {
                _isRunning = false;
            }
        }

        public static void Stop()
        {
            _cancelRequested = true;
            _isRunning = false;
            ResetState();
            ClearSilentAim();

            if (_thread != null && _thread.IsAlive)
            {
                if (!_thread.Join(500))
                {
                    try
                    {
                        _thread.Interrupt();
                        _thread.Join(100);
                    }
                    catch
                    {
                        // Ignore any errors during interrupt
                    }
                }
                _thread = null;
            }
        }

        private static void ResetState()
        {
            CurrentTarget = null;
            BestTarget = null;
            TotalDamage = 0;
            LastTargetHealth = 0;
            _shotCounter = 0;
            _wasFiring = false;
            _hasWrittenThisShot = false;
            _cachedWeaponData = 0;
            _cachedDirection = Vector3.Zero;
            _cacheValid = false;
            _entityCache = null;
            _entityCacheTime = DateTime.MinValue;
        }
        #endregion

        #region Target Selection - Closest to Crosshair Only
        private static Entity? GetTargetClosestToCrosshair()
        {
            if (Core.Width <= 0 || Core.Height <= 0 || !Core.HaveMatrix) return null;

            List<Entity>? entities = GetCachedEntities();
            if (entities == null || entities.Count == 0) return null;

            Entity? target = null;
            float bestDist = float.MaxValue;
            float halfWidth = Core.Width / 2f;
            float halfHeight = Core.Height / 2f;

            Vector3 cameraPos = Core.LocalMainCamera;

            foreach (var entity in entities)
            {
                if (!entity.IsKnown || entity.IsDead) continue;
                if (Config.IgnoreKnocked && entity.IsKnocked) continue;

                // HEAD ONLY
                Vector3 headPos = entity.Head;
                if (!IsValidVector(headPos) || headPos == Vector3.Zero) continue;

                float distance = Vector3.Distance(cameraPos, headPos);
                if (distance > Config.AimBotMaxDistance) continue;

                var target2D = W2S.WorldToScreen(Core.CameraMatrix, headPos, Core.Width, Core.Height);
                if (target2D.X < 1 || target2D.Y < 1) continue;

                float dx = target2D.X - halfWidth;
                float dy = target2D.Y - halfHeight;
                float crosshairDist = dx * dx + dy * dy;

                if (crosshairDist < bestDist)
                {
                    bestDist = crosshairDist;
                    target = entity;
                }
            }

            return target;
        }

        private static List<Entity>? GetCachedEntities()
        {
            if (_entityCache != null && (DateTime.Now - _entityCacheTime) < _entityCacheDuration)
                return _entityCache;

            var entities = new List<Entity>(Core.Entities.Values);
            _entityCache = entities;
            _entityCacheTime = DateTime.Now;
            return entities;
        }
        #endregion

        #region Core Logic
        private static Vector3 GetBoneForShot(Entity target, int shotIdx)
        {
            // HEAD ONLY
            if (IsValidVector(target.Head) && target.Head != Vector3.Zero)
                return target.Head;

            // Fallback to Neck if Head is invalid
            if (IsValidVector(target.Neck) && target.Neck != Vector3.Zero)
                return target.Neck;

            // Fallback to Spine if Head and Neck are invalid
            if (IsValidVector(target.Spine) && target.Spine != Vector3.Zero)
                return target.Spine;

            return Vector3.Zero;
        }

        private static bool ApplyBulletDirection(uint localPlayer, Entity target)
        {
            try
            {
                // Read weapon using correct offsets
                if (!InternalMemory.Read<uint>(localPlayer + Offsets.Weapon, out uint weapon))
                    return false;

                if (weapon == 0 || weapon < 0x10000)
                    return false;

                if (!InternalMemory.Read<uint>(weapon + Offsets.WeaponData, out uint weaponData))
                    return false;

                if (weaponData == 0 || weaponData < 0x10000)
                    return false;

                _cachedWeaponData = weaponData;

                // Get target position - HEAD ONLY
                Vector3 targetPos = GetBoneForShot(target, _shotCounter);
                if (!IsValidVector(targetPos) || targetPos == Vector3.Zero)
                {
                    ClearSilentAim();
                    return false;
                }

                // Read start position from sAim3
                if (!InternalMemory.Read<Vector3>(weaponData + Offsets.sAim3, out Vector3 startPosition))
                    return false;

                // Calculate direction
                Vector3 direction = targetPos - startPosition;
                if (direction == Vector3.Zero)
                {
                    ClearSilentAim();
                    return false;
                }

                float length = direction.Length();
                if (length > 0)
                    direction /= length;

                // Write to sAim2 (or sAim1 depending on what works)
                uint targetOffset = weaponData + Offsets.sAim2;
                for (int i = 0; i < WRITE_COUNT; i++)
                {
                    InternalMemory.Write<Vector3>(targetOffset, direction);
                }

                _cachedDirection = direction;
                _cacheValid = true;

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void ClearSilentAim()
        {
            if (Core.LocalPlayer == 0) return;

            try
            {
                if (InternalMemory.Read<uint>(Core.LocalPlayer + Offsets.Weapon, out uint weapon) && weapon != 0)
                {
                    if (InternalMemory.Read<uint>(weapon + Offsets.WeaponData, out uint weaponData) && weaponData != 0)
                    {
                        // Clear sAim2 (where we write)
                        if (Offsets.sAim2 != 0)
                        {
                            InternalMemory.Write<Vector3>(weaponData + Offsets.sAim2, Vector3.Zero);
                        }
                        // Also clear sAim1 and sAim4 to be safe
                        if (Offsets.sAim1 != 0)
                        {
                            InternalMemory.Write<Vector3>(weaponData + Offsets.sAim1, Vector3.Zero);
                        }
                        if (Offsets.sAim4 != 0)
                        {
                            InternalMemory.Write<Vector3>(weaponData + Offsets.sAim4, Vector3.Zero);
                        }
                    }
                }

                _cacheValid = false;
                _cachedDirection = Vector3.Zero;
                _hasWrittenThisShot = false;
            }
            catch { }
        }
        #endregion

        #region Helpers
        private static bool IsValidVector(Vector3 v)
        {
            return !float.IsNaN(v.X) && !float.IsNaN(v.Y) && !float.IsNaN(v.Z) &&
                   !float.IsInfinity(v.X) && !float.IsInfinity(v.Y) && !float.IsInfinity(v.Z);
        }
        #endregion
    }
}