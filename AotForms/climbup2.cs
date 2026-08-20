using AotForms;
using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace Client
{
    internal static class CLIMBUP2
    {
        private static Task tpTask;
        private static CancellationTokenSource cts = new();
        private static bool isRunning = false;

        // ===== IMPROVED SETTINGS =====
        private static readonly float RISE_SPEED = 0.3f;         // Smooth rise speed
        private static float groundY = 0f;
        private static bool isInitialized = false;
        private static int teleportDelay = 1;                    // 1ms for faster writes
        private static float currentHeight = 0f;
        private static bool isFlying = false;

        // SnowSlide State tracking
        private static bool originalSlideValue = false;
        private static bool slideValueSaved = false;

        internal static void Work()
        {
            if (isRunning) return;
            isRunning = true;

            if (cts != null && cts.IsCancellationRequested)
                cts = new CancellationTokenSource();
            else if (cts == null)
                cts = new CancellationTokenSource();

            tpTask = Task.Run(async () =>
            {
                while (!cts.Token.IsCancellationRequested)
                {
                    // Master Toggle check
                    if (!Config.CLIMBUP20)
                    {
                        if (isInitialized)
                        {
                            RestoreNormalPosition();
                            isInitialized = false;
                            groundY = 0;
                            currentHeight = 0;
                            isFlying = false;
                            slideValueSaved = false;
                        }
                        await Task.Delay(500, cts.Token);
                        continue;
                    }

                    try
                    {
                        ulong localPlayer = Core.LocalPlayer;
                        if (localPlayer == 0)
                        {
                            await Task.Delay(10, cts.Token);
                            continue;
                        }

                        // Read player matrix
                        if (!InternalMemory.Read<uint>(localPlayer + (uint)Bones.Root, out uint rootPtr) || rootPtr == 0) continue;
                        if (!InternalMemory.Read<uint>(rootPtr + 0x8, out uint t1) || t1 == 0) continue;
                        if (!InternalMemory.Read<uint>(t1 + 0x8, out uint t2) || t2 == 0) continue;
                        if (!InternalMemory.Read<uint>(t2 + 0x20, out uint matrixPtr) || matrixPtr == 0) continue;

                        // Mutual Exclusion
                        if (Config.FlyHack80x) Config.FlyHack80x = false;
                        if (Config.FlyHack50x) Config.FlyHack50x = false;
                        if (Config.ClimbUpV2Enabled) Config.ClimbUpV2Enabled = false;

                        // Read CURRENT position
                        if (!InternalMemory.Read<Vector3>(matrixPtr + 0x60, out Vector3 currentPos)) continue;

                        // Initialize ground position
                        if (!isInitialized)
                        {
                            groundY = currentPos.Y;
                            isInitialized = true;
                            currentHeight = 0;
                            isFlying = false;
                        }

                        // If any teleport feature is active, skip
                        if (Config.TeleportAnywhere || Config.teleportmap || Config.directteleport)
                        {
                            await Task.Delay(10, cts.Token);
                            continue;
                        }

                        // ===== SMOOTH RISE (No Instant Flying) =====
                        if (!isFlying)
                        {
                            // Slowly rise instead of instantly jumping
                            if (currentHeight < Config.ClimbUpHeight)
                            {
                                currentHeight += RISE_SPEED;
                                if (currentHeight > Config.ClimbUpHeight)
                                    currentHeight = Config.ClimbUpHeight;
                            }
                            else
                            {
                                isFlying = true;
                            }
                        }

                        // Clamp height to max
                        float targetY = groundY + currentHeight;
                        Vector3 targetPos = currentPos;

                        // ===== MAINTAIN HEIGHT WITH SMALL ADJUSTMENTS =====
                        // If server pulls you down, gently push back up
                        if (targetPos.Y < groundY + (currentHeight - 0.5f))
                        {
                            // Server pulled you down too much, push back up smoothly
                            targetPos.Y = groundY + currentHeight;
                        }
                        else if (targetPos.Y > groundY + currentHeight + 0.5f)
                        {
                            // You went too high, pull back down
                            targetPos.Y = groundY + currentHeight;
                        }
                        else
                        {
                            // Maintain current height
                            targetPos.Y = groundY + currentHeight;
                        }

                        // ===== WRITE POSITION (Multiple Writes for Stability) =====
                        for (int i = 0; i < 3; i++)
                        {
                            InternalMemory.Write<Vector3>(matrixPtr + 0x60, targetPos);
                        }
                        InternalMemory.Write<float>(matrixPtr + 0x60 + 0xC, 1.0f);

                        // ===== MOVEMENT COMPONENT LOCKING (Anti-Gravity) =====
                        if (InternalMemory.Read<ulong>(localPlayer + 0x124C, out ulong moveComp) && moveComp != 0)
                        {
                            InternalMemory.Write<byte>(moveComp + 0x150, 0); // isGrounded = 0
                            InternalMemory.Write<float>(moveComp + 0x2C, 0.0f); // vSpeed = 0
                            InternalMemory.Write<float>(moveComp + 0x28, 0.0f); // hSpeed = 0 (optional)
                        }

                        // ===== SNOWSLIDE DASHING (Anti-Fall) =====
                        if (Offsets.InSnowSlideWayDashing != 0)
                        {
                            if (!slideValueSaved)
                            {
                                if (InternalMemory.Read<bool>(localPlayer + Offsets.InSnowSlideWayDashing, out originalSlideValue))
                                {
                                    slideValueSaved = true;
                                }
                            }
                            InternalMemory.Write<bool>(localPlayer + Offsets.InSnowSlideWayDashing, true);
                        }
                    }
                    catch { }

                    await Task.Delay(teleportDelay, cts.Token);
                }
            }, cts.Token);
        }

        private static void RestoreNormalPosition()
        {
            try
            {
                ulong localPlayer = Core.LocalPlayer;
                if (localPlayer == 0) return;

                // Restore Matrix Position
                if (InternalMemory.Read<uint>(localPlayer + (uint)Bones.Root, out uint rootPtr) &&
                    InternalMemory.Read<uint>(rootPtr + 0x8, out uint t1) &&
                    InternalMemory.Read<uint>(t1 + 0x8, out uint t2) &&
                    InternalMemory.Read<uint>(t2 + 0x20, out uint matrixPtr) && matrixPtr != 0)
                {
                    if (InternalMemory.Read<Vector3>(matrixPtr + 0x60, out Vector3 cur))
                    {
                        cur.Y = groundY;
                        InternalMemory.Write<Vector3>(matrixPtr + 0x60, cur);
                    }
                }

                // Restore Dashing State
                if (slideValueSaved && Offsets.InSnowSlideWayDashing != 0)
                {
                    InternalMemory.Write<bool>(localPlayer + Offsets.InSnowSlideWayDashing, originalSlideValue);
                }
            }
            catch { }
        }

        internal static void Stop()
        {
            if (!isRunning) return;
            try { cts.Cancel(); } catch { }
            RestoreNormalPosition();
            isRunning = false;
            isInitialized = false;
            groundY = 0;
            currentHeight = 0;
            isFlying = false;
        }

        internal static void SetTeleportDelay(int delay) => teleportDelay = delay;
    }
}