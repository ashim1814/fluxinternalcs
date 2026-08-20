using AotForms;
using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace Client
{
    internal static class JumpDown
    {
        // ===== VARIABLES =====
        private static Task jumpTask;
        private static CancellationTokenSource cts = new();
        private static bool isRunning = false;
        private static bool isInitialized = false;
        private static float groundY = 0f;
        private static float currentDepth = 0f;
        private static bool isUnderground = false;

        // ===== SETTINGS =====
        private const float DESCEND_SPEED = 0.3f;      // How fast you go down
        private const float MAX_DEPTH = 5f;            // 5 units underground
        private const int UPDATE_DELAY = 1;            // 1ms update speed

        // SnowSlide state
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

            jumpTask = Task.Run(async () =>
            {
                while (!cts.Token.IsCancellationRequested)
                {
                    // Check if feature is enabled
                    if (!Config.JumpDownEnabled) 
                    {
                        if (isInitialized)
                        {
                            RestoreNormalPosition();
                            isInitialized = false;
                            groundY = 0;
                            currentDepth = 0;
                            isUnderground = false;
                            slideValueSaved = false;
                        }
                        await Task.Delay(100, cts.Token);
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

                        // Get player position
                        if (!InternalMemory.Read<uint>(localPlayer + (uint)Bones.Root, out uint rootPtr) || rootPtr == 0) continue;
                        if (!InternalMemory.Read<uint>(rootPtr + 0x8, out uint t1) || t1 == 0) continue;
                        if (!InternalMemory.Read<uint>(t1 + 0x8, out uint t2) || t2 == 0) continue;
                        if (!InternalMemory.Read<uint>(t2 + 0x20, out uint matrixPtr) || matrixPtr == 0) continue;

                        // Read current position
                        if (!InternalMemory.Read<Vector3>(matrixPtr + 0x60, out Vector3 currentPos)) continue;

                        // Initialize ground position
                        if (!isInitialized)
                        {
                            groundY = currentPos.Y;
                            isInitialized = true;
                            currentDepth = 0;
                            isUnderground = false;
                        }

                        // ===== GO DOWN SMOOTHLY =====
                        if (!isUnderground)
                        {
                            // Move down until reaching MAX_DEPTH
                            if (currentDepth > -MAX_DEPTH)
                            {
                                currentDepth -= DESCEND_SPEED;
                                if (currentDepth < -MAX_DEPTH)
                                    currentDepth = -MAX_DEPTH;
                            }
                            else
                            {
                                isUnderground = true;
                            }
                        }

                        // Calculate target position (below ground)
                        float targetY = groundY + currentDepth;
                        Vector3 targetPos = currentPos;
                        targetPos.Y = targetY;

                        // ===== KEEP PLAYER UNDERGROUND =====
                        // If game tries to pull you up, push back down
                        if (targetPos.Y > groundY - MAX_DEPTH + 0.5f)
                        {
                            targetPos.Y = groundY + currentDepth;
                        }

                        // ===== WRITE POSITION (Multiple Writes) =====
                        for (int i = 0; i < 3; i++)
                        {
                            InternalMemory.Write<Vector3>(matrixPtr + 0x60, targetPos);
                        }
                        InternalMemory.Write<float>(matrixPtr + 0x60 + 0xC, 1.0f);

                        // ===== DISABLE GRAVITY =====
                        if (InternalMemory.Read<ulong>(localPlayer + 0x124C, out ulong moveComp) && moveComp != 0)
                        {
                            InternalMemory.Write<byte>(moveComp + 0x150, 0); // isGrounded = 0
                            InternalMemory.Write<float>(moveComp + 0x2C, 0.0f); // vSpeed = 0
                            InternalMemory.Write<float>(moveComp + 0x28, 0.0f); // hSpeed = 0
                        }

                        // ===== SNOWSLIDE DASHING (Anti-Detection) =====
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

                    await Task.Delay(UPDATE_DELAY, cts.Token);
                }
            }, cts.Token);
        }

        private static void RestoreNormalPosition()
        {
            try
            {
                ulong localPlayer = Core.LocalPlayer;
                if (localPlayer == 0) return;

                // Restore position to ground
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

                // Restore SnowSlide state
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
            currentDepth = 0;
            isUnderground = false;
        }
    }
}
// InSnowSlideWayDashing = 0x15E8;