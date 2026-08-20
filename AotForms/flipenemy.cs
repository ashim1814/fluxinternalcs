using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using System.Threading;

namespace AotForms
{
    public class FlipEnemy
    {
        private static Dictionary<ulong, Quaternion> targetRotations = new Dictionary<ulong, Quaternion>();
        private static Dictionary<ulong, Quaternion> originalRotations = new Dictionary<ulong, Quaternion>();

        private static bool _isRunning = false;
        private static CancellationTokenSource cts = new();

        public static void Start()
        {
            if (_isRunning) return;
            _isRunning = true;

            if (cts != null && cts.IsCancellationRequested)
                cts = new CancellationTokenSource();
            else if (cts == null)
                cts = new CancellationTokenSource();

            Task.Run(async () =>
            {
                while (!cts.Token.IsCancellationRequested)
                {
                    if (!Config.FlipEnemyUpsideDown)
                    {
                        var flipper = new FlipEnemy();
                        flipper.RestoreAll();
                        targetRotations.Clear();
                        originalRotations.Clear();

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

                        // ===== REMOVED: SnowSlide Dashing (Only for CLIMBUP2!) =====
                        // ===== REMOVED: Movement Component Locking (Only for CLIMBUP2!) =====

                        // Flip each enemy
                        foreach (var kvp in Core.Entities)
                        {
                            long enemyKey = kvp.Key;
                            Entity enemy = kvp.Value;

                            if ((ulong)enemyKey == localPlayer) continue;
                            if (enemy.IsTeam == Bool3.True) continue;
                            if (enemy.IsDead) continue;
                            if (!enemy.IsKnown) continue;

                            LockEnemyRotation((ulong)enemyKey);
                        }
                    }
                    catch { }

                    await Task.Delay(1, cts.Token);
                }
            }, cts.Token);
        }

        public static void Stop()
        {
            if (!_isRunning) return;
            try { cts.Cancel(); } catch { }

            var flipper = new FlipEnemy();
            flipper.RestoreAll();
            targetRotations.Clear();
            originalRotations.Clear();

            _isRunning = false;
        }

        private static void LockEnemyRotation(ulong targetAddress)
        {
            try
            {
                if (targetAddress == 0) return;

                if (!InternalMemory.Read<uint>(targetAddress + (uint)Bones.Root, out uint rootBonePtr)) return;
                if (!InternalMemory.Read<uint>(rootBonePtr + 0x8, out uint transformValue)) return;
                if (!InternalMemory.Read<uint>(transformValue + 0x8, out uint transformObjPtr)) return;
                if (!InternalMemory.Read<uint>(transformObjPtr + 0x20, out uint matrixPtr)) return;

                // Save original rotation
                if (!originalRotations.ContainsKey(targetAddress))
                {
                    if (InternalMemory.Read<Quaternion>(matrixPtr + 0x70, out Quaternion originalRot))
                    {
                        originalRotations[targetAddress] = originalRot;
                    }
                }

                // Create target rotation
                if (!targetRotations.ContainsKey(targetAddress))
                {
                    Vector3 camFwd = GetCameraForward();
                    if (camFwd == Vector3.Zero) return;

                    Vector3 flat = new Vector3(camFwd.X, 0f, camFwd.Z);
                    if (flat.X * flat.X + flat.Z * flat.Z < 1e-10f)
                        flat = new Vector3(0f, 0f, 1f);
                    else
                        flat = Vector3.Normalize(flat);

                    Quaternion upsideRotation = LookRotation(flat, new Vector3(0f, -1f, 0f));
                    targetRotations[targetAddress] = upsideRotation;
                }

                // Read current rotation
                if (!InternalMemory.Read<Quaternion>(matrixPtr + 0x70, out Quaternion currentRot)) return;

                Quaternion targetRot = targetRotations[targetAddress];

                // Check if enemy moved away from target
                float dot = Quaternion.Dot(currentRot, targetRot);
                if (dot < 0.99f)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        InternalMemory.Write(matrixPtr + 0x70, targetRot);
                    }
                }
            }
            catch { }
        }

        public void RestoreAll()
        {
            try
            {
                foreach (var kvp in originalRotations)
                {
                    ulong targetAddress = kvp.Key;
                    Quaternion originalRot = kvp.Value;

                    if (InternalMemory.Read<uint>(targetAddress + (uint)Bones.Root, out uint rootBonePtr) && rootBonePtr != 0)
                    {
                        if (InternalMemory.Read<uint>(rootBonePtr + 0x8, out uint transformValue) && transformValue != 0)
                        {
                            if (InternalMemory.Read<uint>(transformValue + 0x8, out uint transformObjPtr) && transformObjPtr != 0)
                            {
                                if (InternalMemory.Read<uint>(transformObjPtr + 0x20, out uint matrixPtr) && matrixPtr != 0)
                                {
                                    InternalMemory.Write(matrixPtr + 0x70, originalRot);
                                }
                            }
                        }
                    }
                }
                originalRotations.Clear();
                targetRotations.Clear();
            }
            catch { }
        }

        private static Quaternion LookRotation(Vector3 forward, Vector3 up)
        {
            forward = Vector3.Normalize(forward);
            up = Vector3.Normalize(up);

            if (forward.Length() < 0.001f || up.Length() < 0.001f)
                return Quaternion.Identity;

            Vector3 right = Vector3.Cross(up, forward);
            right = Vector3.Normalize(right);

            if (right.Length() < 0.001f)
            {
                right = Vector3.Cross(new Vector3(0f, 0f, 1f), forward);
                if (right.Length() < 0.001f)
                    right = Vector3.Cross(new Vector3(1f, 0f, 0f), forward);
                right = Vector3.Normalize(right);
            }

            Vector3 newUp = Vector3.Cross(forward, right);
            newUp = Vector3.Normalize(newUp);

            Matrix4x4 rotMatrix = new Matrix4x4(
                right.X, right.Y, right.Z, 0f,
                newUp.X, newUp.Y, newUp.Z, 0f,
                forward.X, forward.Y, forward.Z, 0f,
                0f, 0f, 0f, 1f
            );

            return Quaternion.CreateFromRotationMatrix(rotMatrix);
        }

        private static Vector3 GetCameraForward()
        {
            try
            {
                Matrix4x4 viewMatrix = Core.CameraMatrix;
                Vector3 forward = new Vector3(-viewMatrix.M31, -viewMatrix.M32, -viewMatrix.M33);
                return Vector3.Normalize(forward);
            }
            catch
            {
                return Vector3.Zero;
            }
        }
    }
}