using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace AotForms
{
    internal static class CloseEnemy
    {
        private static Task pullTask;
        private static CancellationTokenSource cts;
        private static bool isRunning = false;

        // ===== SETTINGS =====
        private static float maxDistance = 150f;        // Max enemy distance to consider
        private static float screenPullRange = 100f;     // How close to crosshair (pixels)
        private static float pullAmount = 1.5f;          // Units to pull enemy toward you
        private static int checkIntervalMs = 15;         // Check every 15ms (like FlipEnemy)

        // Track which enemy is currently being pulled (like FlipEnemy uses dictionaries)
        private static ulong currentPulledEnemyAddress = 0;
        private static Vector3 targetPullPosition = Vector3.Zero;
        private static bool hasPulled = false;

        internal static void Work()
        {
            // Check if whitelisted
            if (!Config.IsWhitelisted)
            {
                Config.CloseEnemy = false;
                isRunning = false;
                return;
            }

            if (isRunning) return;

            // Reset tracking when starting
            currentPulledEnemyAddress = 0;
            targetPullPosition = Vector3.Zero;
            hasPulled = false;

            cts = new CancellationTokenSource();
            isRunning = true;

            pullTask = Task.Run(async () =>
            {
                var token = cts.Token;

                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        // Check if still whitelisted
                        if (!Config.IsWhitelisted)
                        {
                            Config.CloseEnemy = false;
                            isRunning = false;
                            break;
                        }

                        // Check if feature is enabled and game is valid
                        if (!Config.CloseEnemy || !Core.HaveMatrix || Core.Width <= 0 || Core.Height <= 0)
                        {
                            await Task.Delay(checkIntervalMs, token);
                            continue;
                        }

                        // Check if aim key is held
                        if ((WinAPI.GetAsyncKeyState(Config.AimbotKey) & 0x8000) == 0)
                        {
                            // Reset tracking when aim key is released (like FlipEnemy)
                            currentPulledEnemyAddress = 0;
                            targetPullPosition = Vector3.Zero;
                            hasPulled = false;
                            await Task.Delay(checkIntervalMs, token);
                            continue;
                        }

                        // Find the best target (closest to crosshair)
                        Entity bestTarget = null;
                        float bestScreenDist = float.MaxValue;
                        Vector2 screenCenter = new(Core.Width / 2f, Core.Height / 2f);

                        foreach (var entity in Core.Entities.Values)
                        {
                            // Skip invalid entities
                            if (!entity.IsKnown || entity.IsDead || (Config.IgnoreKnocked && entity.IsKnocked))
                                continue;

                            // Use head position for targeting
                            Vector3 bonePos = entity.Head;

                            // Check world distance
                            float worldDist = Vector3.Distance(Core.LocalMainCamera, bonePos);
                            if (worldDist < 2f || worldDist > maxDistance)
                                continue;

                            // Convert to screen position
                            Vector2 head2D = W2S.WorldToScreen(Core.CameraMatrix, bonePos, Core.Width, Core.Height);

                            // Skip if off-screen
                            if (head2D.X < 1 || head2D.Y < 1)
                                continue;

                            // Only consider enemies above center
                            if (head2D.Y > screenCenter.Y + 15f)
                                continue;

                            // Calculate screen distance from crosshair
                            float screenDist = Math.Abs(head2D.X - screenCenter.X);
                            if (screenDist < bestScreenDist)
                            {
                                bestScreenDist = screenDist;
                                bestTarget = entity;
                            }
                        }

                        // If we found a valid target within screen range
                        if (bestTarget != null && bestScreenDist <= screenPullRange)
                        {
                            ulong entityAddress = (ulong)bestTarget.Address;

                            // Check if this is a different enemy than the one we're currently pulling
                            bool isNewTarget = !hasPulled || currentPulledEnemyAddress != entityAddress;

                            if (isNewTarget)
                            {
                                // NEW TARGET: Calculate the pull position once
                                if (await PullEnemyTowardPlayer(bestTarget))
                                {
                                    currentPulledEnemyAddress = entityAddress;
                                    hasPulled = true;
                                }
                            }
                            else
                            {
                                // SAME TARGET: Continuously maintain the pulled position (like FlipEnemy)
                                await MaintainEnemyPosition(bestTarget);
                            }
                        }
                        else
                        {
                            // No valid target - reset tracking
                            if (hasPulled)
                            {
                                currentPulledEnemyAddress = 0;
                                targetPullPosition = Vector3.Zero;
                                hasPulled = false;
                            }
                        }

                        await Task.Delay(checkIntervalMs, token);
                    }
                }
                catch (OperationCanceledException)
                {
                    // Clean exit
                }
                catch (Exception ex)
                {
                    Console.WriteLine("CloseEnemy Error: " + ex.Message);
                }
            }, cts.Token);
        }

        internal static void Stop()
        {
            if (!isRunning) return;

            isRunning = false;
            currentPulledEnemyAddress = 0;
            targetPullPosition = Vector3.Zero;
            hasPulled = false;

            if (cts != null)
            {
                cts.Cancel();
                cts.Dispose();
                cts = null;
            }
        }

        private static async Task<bool> PullEnemyTowardPlayer(Entity target)
        {
            try
            {
                // Get the enemy's root bone position
                if (InternalMemory.Read(target.Address + (uint)Bones.Root, out uint rootBone) && rootBone != 0)
                {
                    if (InternalMemory.Read(rootBone + 0x8, out uint t1) &&
                        InternalMemory.Read(t1 + 0x8, out uint t2) &&
                        InternalMemory.Read(t2 + 0x20, out uint matrixPtr))
                    {
                        // Read current root position
                        if (InternalMemory.Read(matrixPtr + 0x60, out Vector3 currentRoot))
                        {
                            // Calculate direction from enemy to player
                            Vector3 playerPos = Core.LocalMainCamera;
                            Vector3 directionToPlayer = Vector3.Normalize(playerPos - currentRoot);

                            // Calculate new position (pull enemy toward player by pullAmount units)
                            Vector3 newRootPos = currentRoot + (directionToPlayer * pullAmount);

                            // Store this position to maintain it
                            targetPullPosition = newRootPos;

                            // Write the new position multiple times for reliability (like FlipEnemy)
                            for (int i = 0; i < 3; i++)
                            {
                                InternalMemory.Write(matrixPtr + 0x60, newRootPos);
                            }

                            Console.WriteLine($"Pulled enemy at address 0x{(ulong)target.Address:X} by {pullAmount} units");
                            return true;
                        }
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine("PullEnemyTowardPlayer Error: " + ex.Message);
                return false;
            }
        }

        private static async Task MaintainEnemyPosition(Entity target)
        {
            try
            {
                // Get the enemy's root bone position
                if (InternalMemory.Read(target.Address + (uint)Bones.Root, out uint rootBone) && rootBone != 0)
                {
                    if (InternalMemory.Read(rootBone + 0x8, out uint t1) &&
                        InternalMemory.Read(t1 + 0x8, out uint t2) &&
                        InternalMemory.Read(t2 + 0x20, out uint matrixPtr))
                    {
                        // Read current root position
                        if (InternalMemory.Read(matrixPtr + 0x60, out Vector3 currentRoot))
                        {
                            // Check if enemy moved away from the target position (like FlipEnemy checks rotation)
                            float distanceFromTarget = Vector3.Distance(currentRoot, targetPullPosition);

                            // If enemy moved more than 0.1 units, re-pull them back (like FlipEnemy's dot check)
                            if (distanceFromTarget > 0.1f)
                            {
                                // Calculate direction from enemy to the target position
                                Vector3 directionToTarget = Vector3.Normalize(targetPullPosition - currentRoot);
                                Vector3 newRootPos = currentRoot + (directionToTarget * distanceFromTarget);

                                // Write the corrected position multiple times for reliability
                                for (int i = 0; i < 3; i++)
                                {
                                    InternalMemory.Write(matrixPtr + 0x60, newRootPos);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("MaintainEnemyPosition Error: " + ex.Message);
            }
        }
    }
}