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

        // Constants
        private const float MaxDistance = 300.0f;
        private const float MinHeadHeight = 0.5f;
        private const float MaxHeadHeight = 4.0f;

        // CRITICAL: Optimal write count based on your findings
        // 30-40 writes is the sweet spot - enough to redirect bullets, not enough to trigger detection
        private const int WRITE_COUNT = 35;  // Balanced between 5 (ban) and 200 (blacklist)

        // Cache for weapon data
        private static uint _cachedWeaponData = 0;
        private static uint _cachedLocalPlayer = 0;
        private static Vector3 _cachedDirection = Vector3.Zero;
        private static uint _cachedWeaponOffset = 0;
        private static bool _cacheValid = false;

        // Frame skipping
        private static int _frameCounter = 0;
        private const int PROCESS_EVERY_N_FRAMES = 2;

        // Entity cache
        private static List<Entity>? _entityCache = null;
        private static DateTime _entityCacheTime = DateTime.MinValue;
        private static readonly TimeSpan _entityCacheDuration = TimeSpan.FromMilliseconds(50);

        // Random for offset rotation
        private static readonly Random _rand = new Random();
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
                Priority = ThreadPriority.BelowNormal,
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

                        if (!InternalMemory.Read<bool>(localPlayer + Offsets.sAim1, out bool isFiring))
                        {
                            Thread.Sleep(SleepMicroDelay);
                            continue;
                        }

                        if (!isFiring)
                        {
                            _wasFiring = false;
                            _cacheValid = false;
                            ClearSilentAim();
                            Thread.Sleep(SleepMicroDelay);
                            continue;
                        }

                        _frameCounter++;
                        if (_frameCounter % PROCESS_EVERY_N_FRAMES != 0)
                        {
                            if (_cacheValid && CurrentTarget != null)
                            {
                                ApplyCachedDirection((uint)localPlayer);
                            }
                            Thread.Sleep(SleepMicroDelay);
                            continue;
                        }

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

                        bool shotEdge = isFiring && !_wasFiring;
                        _wasFiring = isFiring;

                        if (shotEdge)
                            _shotCounter++;

                        if (target != CurrentTarget)
                        {
                            _shotCounter = 0;
                            CurrentTarget = target;
                            LastTargetHealth = target.Health;
                            _cacheValid = false;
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

                        ApplyBulletDirection((uint)localPlayer, target);
                    }
                    catch (ThreadInterruptedException)
                    {
                        // Thread was interrupted - exit cleanly
                        break;
                    }
                    catch (Exception ex) when (ex is ThreadAbortException || ex is OperationCanceledException)
                    {
                        // Thread abort or cancellation - exit cleanly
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
                // Log error but don't crash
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

            // Wait for thread to exit gracefully (max 500ms)
            if (_thread != null && _thread.IsAlive)
            {
                // Give thread time to exit naturally
                if (!_thread.Join(500))
                {
                    // Thread didn't exit - interrupt it
                    try
                    {
                        _thread.Interrupt();
                        // Wait another 100ms after interrupt
                        _thread.Join(100);
                    }
                    catch
                    {
                        // Ignore any errors during interrupt
                    }
                }

                // If still alive, detach and let it die naturally
                if (_thread.IsAlive)
                {
                    // The thread will exit when _cancelRequested is true and it checks the flag
                    // Just detach and let GC handle it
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
            _cachedWeaponData = 0;
            _cachedLocalPlayer = 0;
            _cachedDirection = Vector3.Zero;
            _cachedWeaponOffset = 0;
            _cacheValid = false;
            _entityCache = null;
            _entityCacheTime = DateTime.MinValue;
        }
        #endregion

        #region Target Selection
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
            return (IsValidVector(target.Head) && target.Head != Vector3.Zero)
                ? target.Head
                : Vector3.Zero;
        }

        // BYPASS: Rotate between different offsets to avoid pattern detection
        private static uint GetTargetOffset(uint weaponData)
        {
            int offsetChoice = _rand.Next(0, 3);

            switch (offsetChoice)
            {
                case 0:
                    return weaponData + Offsets.sAim1;
                case 1:
                    return weaponData + Offsets.sAim4;
                case 2:
                default:
                    return weaponData + Offsets.sAim2;
            }
        }

        private static void ApplyCachedDirection(uint localPlayer)
        {
            if (!_cacheValid || _cachedWeaponOffset == 0 || _cachedDirection == Vector3.Zero)
                return;

            try
            {
                // Use WRITE_COUNT (35 writes - sweet spot)
                for (int i = 0; i < WRITE_COUNT; i++)
                {
                    // BYPASS: Rotate offset for each write
                    uint currentOffset = GetTargetOffset(_cachedWeaponData);
                    InternalMemory.Write<Vector3>(currentOffset, _cachedDirection);
                }
            }
            catch { }
        }

        private static bool ApplyBulletDirection(uint localPlayer, Entity target)
        {
            try
            {
                if (_cacheValid && _cachedWeaponData != 0)
                {
                    // Use cached weapon data
                }
                else
                {
                    if (!InternalMemory.Read<uint>(localPlayer + Offsets.sAim2, out uint weaponData))
                        return false;

                    if (weaponData == 0 || weaponData < 0x10000)
                        return false;

                    _cachedWeaponData = weaponData;
                }

                Vector3 targetPos = GetBoneForShot(target, _shotCounter);
                if (!IsValidVector(targetPos) || targetPos == Vector3.Zero)
                {
                    ClearSilentAim();
                    return false;
                }

                if (!InternalMemory.Read<Vector3>(_cachedWeaponData + Offsets.sAim3, out Vector3 startPosition))
                    return false;

                Vector3 direction = targetPos - startPosition;
                if (direction == Vector3.Zero)
                {
                    ClearSilentAim();
                    return false;
                }

                float length = direction.Length();
                if (length > 0)
                    direction /= length;

                if (_cacheValid && _cachedWeaponOffset != 0 &&
                    Vector3.Distance(_cachedDirection, direction) < 0.001f)
                {
                    // Write 35 times - optimal balance with rotating offsets
                    for (int i = 0; i < WRITE_COUNT; i++)
                    {
                        // BYPASS: Rotate offset for each write
                        uint currentOffset = GetTargetOffset(_cachedWeaponData);
                        InternalMemory.Write<Vector3>(currentOffset, direction);
                    }
                    return true;
                }

                _cachedDirection = direction;
                _cachedWeaponOffset = 1; // Just mark as valid, actual offset rotates
                _cacheValid = true;

                // Write 35 times - optimal balance with rotating offsets
                for (int i = 0; i < WRITE_COUNT; i++)
                {
                    // BYPASS: Rotate offset for each write
                    uint currentOffset = GetTargetOffset(_cachedWeaponData);
                    InternalMemory.Write<Vector3>(currentOffset, direction);
                }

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
                        // BYPASS: Clear all three offsets
                        if (Offsets.sAim1 != 0)
                        {
                            InternalMemory.Write<Vector3>(weaponData + Offsets.sAim1, Vector3.Zero);
                        }
                        if (Offsets.sAim2 != 0)
                        {
                            InternalMemory.Write<Vector3>(weaponData + Offsets.sAim2, Vector3.Zero);
                        }
                        if (Offsets.sAim4 != 0)
                        {
                            InternalMemory.Write<Vector3>(weaponData + Offsets.sAim4, Vector3.Zero);
                        }
                    }
                }

                _cacheValid = false;
                _cachedDirection = Vector3.Zero;
                _cachedWeaponOffset = 0;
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