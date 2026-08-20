using System;
using System.Numerics;
using System.Threading;

namespace AotForms
{
    internal static class TeleportToEnemy
    {
        private static Thread _workerThread;
        private static volatile bool _isRunning = false;

        internal static void Work()
        {
            if (_isRunning) return;

            _isRunning = true;
            _workerThread = new Thread(() =>
            {
                while (_isRunning)
                {
                    try
                    {
                        if (!Config.TeleportToEnemyEnabled)
                        {
                            Thread.Sleep(5);
                            continue;
                        }

                        if (Core.LocalPlayer == 0)
                        {
                            Thread.Sleep(5);
                            continue;
                        }

                        // Find closest enemy
                        Entity bestTarget = null;
                        float bestDistance = float.MaxValue;

                        foreach (var entity in Core.Entities.Values)
                        {
                            if (!entity.IsKnown || entity.IsDead || (Config.IgnoreKnocked && entity.IsKnocked))
                                continue;

                            float dist = Vector3.Distance(Core.LocalMainCamera, entity.Head);
                            if (dist > 200f)
                                continue;

                            if (dist < bestDistance)
                            {
                                bestDistance = dist;
                                bestTarget = entity;
                            }
                        }

                        if (bestTarget != null)
                        {
                            // Get enemy root position
                            if (!InternalMemory.Read<uint>(bestTarget.Address + (uint)Bones.Root, out uint enemyRootBonePtr))
                            {
                                Thread.Sleep(5);
                                continue;
                            }

                            if (!InternalMemory.Read<uint>(enemyRootBonePtr + 0x8, out uint enemyTransformValue))
                            {
                                Thread.Sleep(5);
                                continue;
                            }

                            if (!InternalMemory.Read<uint>(enemyTransformValue + 0x8, out uint enemyTransformObjPtr))
                            {
                                Thread.Sleep(5);
                                continue;
                            }

                            if (!InternalMemory.Read<uint>(enemyTransformObjPtr + 0x20, out uint enemyMatrixValue))
                            {
                                Thread.Sleep(5);
                                continue;
                            }

                            if (!InternalMemory.Read(enemyMatrixValue + 0x60, out Vector3 enemyPosition))
                            {
                                Thread.Sleep(5);
                                continue;
                            }

                            // Get local player matrix
                            if (!InternalMemory.Read<uint>(Core.LocalPlayer + (uint)Bones.Root, out uint localRootBonePtr))
                            {
                                Thread.Sleep(5);
                                continue;
                            }

                            if (!InternalMemory.Read<uint>(localRootBonePtr + 0x8, out uint localTransformValue))
                            {
                                Thread.Sleep(5);
                                continue;
                            }

                            if (!InternalMemory.Read<uint>(localTransformValue + 0x8, out uint localTransformObjPtr))
                            {
                                Thread.Sleep(5);
                                continue;
                            }

                            if (!InternalMemory.Read<uint>(localTransformObjPtr + 0x20, out uint localMatrixValue))
                            {
                                Thread.Sleep(5);
                                continue;
                            }

                            // Teleport local player to enemy position
                            InternalMemory.Write(localMatrixValue + 0x60, enemyPosition);

                            Console.WriteLine($"[TeleportToEnemy] Teleported to: X={enemyPosition.X}, Y={enemyPosition.Y}, Z={enemyPosition.Z}");
                        }

                        Thread.Sleep(5);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[TeleportToEnemy] Error: {ex.Message}");
                        Thread.Sleep(10);
                    }
                }
            });
            _workerThread.IsBackground = true;
            _workerThread.Start();
        }

        internal static void Stop()
        {
            _isRunning = false;
            Config.TeleportToEnemyEnabled = false;

            if (_workerThread != null && _workerThread.IsAlive)
            {
                _workerThread.Join(1000);
            }
        }

        internal static bool IsRunning()
        {
            return _isRunning;
        }
    }
}