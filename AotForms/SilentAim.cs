using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace AotForms
{
    internal static class SilentAim2
    {
        #region Fields
        private static Task? _task;
        private static CancellationTokenSource? _cts;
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
        private const int SleepNoWorkMs = 50;
        private const int SleepNoTargetMs = 5;
        private const int SleepMicroDelay = 1;

        // Constants
        private const float MaxDistance = 300.0f;
        private const float MinHeadHeight = 0.5f;
        private const float MaxHeadHeight = 4.0f;

        // 200 writes per frame for bullet redirection
        private const int WRITE_COUNT = 200;

        // Cache for weapon data (reduces repeated memory reads)
        private static uint _cachedWeaponData = 0;
        private static uint _cachedLocalPlayer = 0;
        private static Vector3 _cachedDirection = Vector3.Zero;
        private static uint _cachedWeaponOffset = 0;
        private static bool _cacheValid = false;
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
            _cts = new CancellationTokenSource();
            CurrentTarget = null;
            BestTarget = null;
            TotalDamage = 0;
            LastTargetHealth = 0;
            _shotCounter = 0;
            _wasFiring = false;
            _cacheValid = false;

            _task = Task.Run(async () =>
            {
                Thread.CurrentThread.Priority = ThreadPriority.AboveNormal;

                while (_cts != null && !_cts.Token.IsCancellationRequested && !_cancelRequested)
                {
                    try
                    {
                        if (!Config.SilentAim)
                        {
                            await Task.Delay(SleepNoWorkMs, _cts.Token);
                            continue;
                        }

                        ulong localPlayer = Core.LocalPlayer;
                        if (localPlayer == 0 || localPlayer < 0x10000)
                        {
                            await Task.Delay(SleepNoTargetMs, _cts.Token);
                            continue;
                        }

                        // ===== CHECK IF FIRING FIRST =====
                        // Read firing state (sAim1 = IS_FIRING)
                        if (!InternalMemory.Read<bool>(localPlayer + Offsets.sAim1, out bool isFiring))
                        {
                            await Task.Delay(SleepMicroDelay, _cts.Token);
                            continue;
                        }

                        // ===== ONLY PROCEED IF FIRING =====
                        if (!isFiring)
                        {
                            _wasFiring = false;
                            _cacheValid = false;
                            await Task.Delay(SleepMicroDelay, _cts.Token);
                            continue;
                        }

                        // ===== FIRING - GET TARGET =====
                        Entity? target = GetTargetClosestToCrosshair();
                        BestTarget = target;

                        if (target == null)
                        {
                            CurrentTarget = null;
                            _cacheValid = false;
                            await Task.Delay(SleepNoTargetMs, _cts.Token);
                            continue;
                        }

                        // Shot edge detection
                        bool shotEdge = isFiring && !_wasFiring;
                        _wasFiring = isFiring;

                        if (shotEdge)
                            _shotCounter++;

                        // Target change → reset counter
                        if (target != CurrentTarget)
                        {
                            _shotCounter = 0;
                            CurrentTarget = target;
                            LastTargetHealth = target.Health;
                            _cacheValid = false;
                        }

                        // Damage tracking – always active
                        if (target.Health > 0)
                        {
                            short currentHealth = target.Health;
                            if (currentHealth < LastTargetHealth)
                            {
                                int damage = LastTargetHealth - currentHealth;
                                TotalDamage += damage;
                            }
                            LastTargetHealth = currentHealth;
                        }

                        // Real-time bone update (handles rotation hacks)
                        UpdateTargetBones(target);

                        // Apply the silent aim
                        ApplyBulletDirection((uint)localPlayer, target);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"SilentAim2 error: {ex.Message}");
                        if (_cts != null && !_cts.Token.IsCancellationRequested)
                            await Task.Delay(SleepNoTargetMs, _cts.Token);
                    }
                }
                _isRunning = false;
            }, _cts.Token);
        }

        public static void Stop()
        {
            _cancelRequested = true;
            _isRunning = false;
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

            try
            {
                _cts?.Cancel();
                _cts?.Dispose();
                _cts = null;
            }
            catch { }
        }
        #endregion

        #region Target Selection (ClosestToCrosshair Only)
        private static Entity? GetTargetClosestToCrosshair()
        {
            if (Core.Width == -1 || Core.Height == -1 || !Core.HaveMatrix) return null;

            Entity? target = null;
            float bestDist = float.MaxValue;
            var screenCenter = new Vector2(Core.Width / 2f, Core.Height / 2f);

            foreach (var entity in Core.Entities.Values)
            {
                if (!entity.IsKnown || entity.IsDead || (Config.IgnoreKnocked && entity.IsKnocked)) continue;

                Vector3 targetPosition = entity.Head;
                var target2D = W2S.WorldToScreen(Core.CameraMatrix, targetPosition, Core.Width, Core.Height);
                if (target2D.X < 1 || target2D.Y < 1) continue;

                var playerDistance = Vector3.Distance(Core.LocalMainCamera, targetPosition);
                if (playerDistance > Config.AimBotMaxDistance) continue;

                var x = target2D.X - screenCenter.X;
                var y = target2D.Y - screenCenter.Y;
                var crosshairDist = (float)Math.Sqrt(x * x + y * y);

                if (crosshairDist < bestDist)
                {
                    bestDist = crosshairDist;
                    target = entity;
                }
            }

            return target;
        }
        #endregion

        #region Core Logic (Bullet Redirection)
        private static Vector3 GetBoneForShot(Entity target, int shotIdx)
        {
            return (IsValidVector(target.Head) && target.Head != Vector3.Zero)
                ? target.Head
                : Vector3.Zero;
        }
        private static bool ApplyBulletDirection(uint localPlayer, Entity target)
        {
            try
            {
                // Read weapon data (sAim2 = weapon data pointer)
                if (!InternalMemory.Read<uint>(localPlayer + Offsets.sAim2, out uint weaponData))
                    return false;

                if (weaponData == 0 || weaponData < 0x10000)
                    return false;

                // Choose bone (head or body)
                Vector3 targetPos = GetBoneForShot(target, _shotCounter);
                if (!IsValidVector(targetPos) || targetPos == Vector3.Zero)
                    return false;

                // Start position (sAim3 = guntipposition)
                if (!InternalMemory.Read<Vector3>(weaponData + Offsets.sAim3, out Vector3 startPosition))
                    return false;

                // Calculate raw direction
                Vector3 direction = targetPos - startPosition;
                if (direction == Vector3.Zero) return false;

                uint targetOffset = weaponData + Offsets.sAim4;

                // Direction caching
                if (_cacheValid && _cachedWeaponOffset == targetOffset && _cachedDirection == direction)
                {
                    for (int i = 0; i < WRITE_COUNT; i++)
                    {
                        InternalMemory.Write<Vector3>(targetOffset, direction);
                    }
                    return true;
                }

                _cachedDirection = direction;
                _cachedWeaponOffset = targetOffset;
                _cacheValid = true;

                // Write the corrected direction 200 times
                for (int i = 0; i < WRITE_COUNT; i++)
                {
                    InternalMemory.Write<Vector3>(targetOffset, direction);
                }

                // Optional no‑recoil
                if (InternalMemory.Read<uint>(localPlayer + Offsets.Weapon, out uint weaponPtr) && weaponPtr != 0)
                {
                    if (InternalMemory.Read<uint>(weaponPtr + Offsets.WeaponData, out uint wData) && wData != 0)
                    {
                        if (InternalMemory.Read<float>(wData + Offsets.WeaponRecoil, out float recoil) && recoil != 0f)
                        {
                            InternalMemory.Write<float>(wData + Offsets.WeaponRecoil, 0f);
                        }
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void UpdateTargetBones(Entity target)
        {
            if (target.Address == 0) return;

            try
            {
                // Re‑read head bone to account for rotation hacks
                if (InternalMemory.Read<uint>(target.Address + (uint)Bones.Head, out uint headBone) && headBone != 0)
                {
                    Transform.GetNodePosition(headBone, out Vector3 newHead);
                    if (newHead != Vector3.Zero)
                        target.Head = newHead;
                }

                // Re‑read spine bone
                if (InternalMemory.Read<uint>(target.Address + (uint)Bones.Spine, out uint spineBone) && spineBone != 0)
                {
                    Transform.GetNodePosition(spineBone, out Vector3 newSpine);
                    if (newSpine != Vector3.Zero)
                        target.Spine = newSpine;
                }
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