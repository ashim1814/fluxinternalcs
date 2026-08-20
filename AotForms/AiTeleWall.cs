using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AotForms;

namespace Client
{
    internal static class Teleportwall
    {
        private static Task tpTask;
        private static CancellationTokenSource cts = new();
        private static bool isRunning = false;
        private static bool hasTriggered = false;

        // Keep your existing config names
        private static float teleportDistance
        {
            get => Config.teliportwallDistance > 0 ? Config.teliportwallDistance : 0.9f;
            set => Config.teliportwallDistance = value;
        }

        private static float GetCameraYaw()
        {
            return MathF.Atan2(Core.CameraMatrix.M31, Core.CameraMatrix.M33);
        }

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
                    try
                    {
                        // Using YOUR existing config
                        if (!Config.teliportwall)
                        {
                            hasTriggered = false;
                            await Task.Delay(50, cts.Token);
                            continue;
                        }

                        // Only run ONCE per toggle
                        if (hasTriggered)
                        {
                            await Task.Delay(10, cts.Token);
                            continue;
                        }

                        ulong rawLocalPlayer = Core.LocalPlayer;
                        if (rawLocalPlayer == 0)
                        {
                            await Task.Delay(50, cts.Token);
                            continue;
                        }

                        uint localPlayer = (uint)rawLocalPlayer;

                        // Navigate bone structure
                        if (!InternalMemory.Read<uint>(localPlayer + (uint)Bones.Root, out uint rootPtr) || rootPtr == 0)
                            continue;
                        if (!InternalMemory.Read<uint>(rootPtr + 0x8, out uint t1) || t1 == 0)
                            continue;
                        if (!InternalMemory.Read<uint>(t1 + 0x8, out uint t2) || t2 == 0)
                            continue;
                        if (!InternalMemory.Read<uint>(t2 + 0x20, out uint matrixPtr) || matrixPtr == 0)
                            continue;

                        // Read current position
                        if (!InternalMemory.Read<Vector3>(matrixPtr + 0x60, out Vector3 currentPos))
                            continue;

                        if (!Core.HaveMatrix)
                        {
                            await Task.Delay(50, cts.Token);
                            continue;
                        }

                        // FRIEND'S METHOD - Horizontal direction only (Y-axis locked)
                        float cameraYaw = -GetCameraYaw();
                        Vector3 forward = new Vector3(
                            MathF.Sin(cameraYaw),
                            0f,  // LOCKED to horizontal plane
                            MathF.Cos(cameraYaw)
                        );
                        forward = Vector3.Normalize(forward);

                        // Set target position
                        Vector3 targetPos = currentPos + forward * teleportDistance;

                        // 3-SECOND AGGRESSIVE LOCKING LOOP
                        Stopwatch freezeTimer = Stopwatch.StartNew();

                        while (freezeTimer.ElapsedMilliseconds < 3000 &&
                               Config.teliportwall &&
                               !cts.Token.IsCancellationRequested)
                        {
                            // Read current position
                            if (InternalMemory.Read<Vector3>(matrixPtr + 0x60, out Vector3 livePos))
                            {
                                // If game moved us, FORCE back to target
                                if (livePos.X != targetPos.X || livePos.Y != targetPos.Y || livePos.Z != targetPos.Z)
                                {
                                    InternalMemory.Write<Vector3>(matrixPtr + 0x60, targetPos);
                                }
                            }

                            // Micro-delay for performance
                            Thread.SpinWait(5);
                        }
                        freezeTimer.Stop();

                        // Mark as triggered - won't run again until toggled
                        hasTriggered = true;
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch
                    {
                        await Task.Delay(100, cts.Token);
                    }
                }
            }, cts.Token);
        }

        internal static void Stop()
        {
            if (!isRunning) return;
            try
            {
                cts?.Cancel();
                cts?.Dispose();
                cts = null;
            }
            catch { }
            isRunning = false;
            hasTriggered = false;
        }

        internal static void SetTeleportDistance(float distance) => teleportDistance = distance;
        internal static void SetTeleportDelay(int delay) { } // Not used in friend's method
    }
}