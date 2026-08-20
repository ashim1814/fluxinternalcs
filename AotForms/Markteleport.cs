using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace AotForms
{
    internal static class TeleportMark
    {
        private static Task? _task;
        private static CancellationTokenSource? _cts;
        private static bool _isRunning = false;
        private static uint _staticGameFacade = 0;
        private static Vector3 _lastMarkPos = Vector3.Zero;
        private static uint _currentGame = 0;
        private static bool _isTeleporting = false;

        internal static void Work()
        {
            if (!Config.TeleportMarkEnabled)
            {
                Stop();
                return;
            }

            if (_isRunning) return;

            _isRunning = true;
            _cts = new CancellationTokenSource();

            _task = Task.Run(async () =>
            {
                while (!_cts.Token.IsCancellationRequested)
                {
                    try
                    {
                        if (!Config.TeleportMarkEnabled)
                        {
                            Stop();
                            break;
                        }

                        if (Core.LocalPlayer == 0)
                        {
                            await Task.Delay(10, _cts.Token);
                            continue;
                        }

                        // Get game facade
                        if (_staticGameFacade == 0)
                        {
                            if (!InternalMemory.Read<uint>(Offsets.Il2Cpp + Offsets.InitBase, out var baseGameFacade))
                            {
                                await Task.Delay(10, _cts.Token);
                                continue;
                            }

                            if (!InternalMemory.Read<uint>(baseGameFacade, out var gameFacade))
                            {
                                await Task.Delay(10, _cts.Token);
                                continue;
                            }

                            if (!InternalMemory.Read<uint>(gameFacade + Offsets.StaticClass, out _staticGameFacade))
                            {
                                await Task.Delay(10, _cts.Token);
                                continue;
                            }
                        }

                        // Get current game
                        if (!InternalMemory.Read<uint>(_staticGameFacade + 0x0, out _currentGame))
                        {
                            await Task.Delay(10, _cts.Token);
                            continue;
                        }

                        // Get marker position
                        Vector3 markPos = GetMarkerPosition();

                        if (markPos == Vector3.Zero)
                        {
                            await Task.Delay(10, _cts.Token);
                            continue;
                        }

                        // Teleport when mark position changes
                        if (markPos != _lastMarkPos && !_isTeleporting)
                        {
                            _lastMarkPos = markPos;
                            _isTeleporting = true;
                            await TeleportToPosition(markPos, _cts.Token);
                            _isTeleporting = false;
                        }

                        await Task.Delay(50, _cts.Token);
                    }
                    catch (OperationCanceledException) { break; }
                    catch { await Task.Delay(100, _cts.Token); }
                }
            }, _cts.Token);
        }

        private static Vector3 GetMarkerPosition()
        {
            try
            {
                // Get UIInGameScene
                if (!InternalMemory.Read<uint>(_currentGame + Offsets.m_UIScene, out uint UIInGameScene))
                    return Vector3.Zero;

                if (UIInGameScene == 0)
                    return Vector3.Zero;

                // Get BigMapCtrl
                if (InternalMemory.Read<uint>(UIInGameScene + Offsets.m_BigMapCtrl, out uint m_BigMapCtrl) && m_BigMapCtrl != 0)
                {
                    // Read marker position
                    if (InternalMemory.Read<Vector3>(m_BigMapCtrl + Offsets.m_pos, out Vector3 pos))
                    {
                        if (pos.X > -10000 && pos.X < 10000 && pos.Z > -10000 && pos.Z < 10000 && pos != Vector3.Zero)
                        {
                            return pos;
                        }
                    }
                }

                // Alternative: Try MapContentCtrl
                if (InternalMemory.Read<uint>(UIInGameScene + Offsets.m_MapContentCtrl, out uint mapContent) && mapContent != 0)
                {
                    if (InternalMemory.Read<uint>(mapContent + Offsets.m_LocalMapMarkController, out uint markCtrl) && markCtrl != 0)
                    {
                        if (InternalMemory.Read<Vector3>(markCtrl + Offsets.m_pos, out Vector3 pos2))
                        {
                            if (pos2.X > -10000 && pos2.X < 10000 && pos2.Z > -10000 && pos2.Z < 10000 && pos2 != Vector3.Zero)
                            {
                                return pos2;
                            }
                        }
                    }
                }
            }
            catch { }

            return Vector3.Zero;
        }

        private static async Task TeleportToPosition(Vector3 targetPos, CancellationToken token)
        {
            try
            {
                ulong localPlayer = Core.LocalPlayer;
                if (localPlayer == 0) return;

                // FIX: Cast Bones.Root to uint
                if (!InternalMemory.Read<uint>(localPlayer + (uint)Bones.Root, out uint rootPtr) || rootPtr == 0) return;
                if (!InternalMemory.Read<uint>(rootPtr + 0x8, out uint t1) || t1 == 0) return;
                if (!InternalMemory.Read<uint>(t1 + 0x8, out uint t2) || t2 == 0) return;
                if (!InternalMemory.Read<uint>(t2 + 0x20, out uint matrixPtr) || matrixPtr == 0) return;

                // Teleport
                Vector3 flyUpPos = new Vector3(targetPos.X, targetPos.Y + 10f, targetPos.Z);

                // Fly up
                for (int i = 0; i < 5; i++)
                {
                    InternalMemory.Write<Vector3>(matrixPtr + Offsets.setposition, flyUpPos);
                }
                await Task.Delay(50, token);

                // Teleport to target
                for (int i = 0; i < 10; i++)
                {
                    InternalMemory.Write<Vector3>(matrixPtr + Offsets.setposition, targetPos);
                }

                // Zero out velocity
                if (InternalMemory.Read<uint>(localPlayer + Offsets.Player_Data, out uint playerData) && playerData != 0)
                {
                    InternalMemory.Write<Vector3>(playerData + 0x1A0, Vector3.Zero);
                    InternalMemory.Write<Vector3>(playerData + 0x1B0, Vector3.Zero);
                    InternalMemory.Write<Vector3>(playerData + 0x1C0, Vector3.Zero);
                }

                // Set grounded
                if (InternalMemory.Read<uint>(localPlayer + Offsets.ShadowState, out uint shadowBase) && shadowBase != 0)
                {
                    InternalMemory.Write<byte>(shadowBase + 0x200, 1);
                }

                await Task.Delay(50, token);
            }
            catch { }
        }

        internal static void ResetState()
        {
            try
            {
                _isTeleporting = false;
                _lastMarkPos = Vector3.Zero;
                _staticGameFacade = 0;
                _currentGame = 0;

                if (Core.LocalPlayer != 0)
                {
                    if (InternalMemory.Read<uint>(Core.LocalPlayer + Offsets.Player_Data, out uint playerData) && playerData != 0)
                    {
                        InternalMemory.Write<Vector3>(playerData + 0x1A0, Vector3.Zero);
                        InternalMemory.Write<Vector3>(playerData + 0x1B0, Vector3.Zero);
                        InternalMemory.Write<Vector3>(playerData + 0x1C0, Vector3.Zero);
                    }

                    if (InternalMemory.Read<uint>(Core.LocalPlayer + Offsets.ShadowState, out uint shadowBase) && shadowBase != 0)
                    {
                        InternalMemory.Write<byte>(shadowBase + 0x200, 1);
                    }
                }
            }
            catch { }
        }

        internal static void Stop()
        {
            _isRunning = false;
            ResetState();

            try { _cts?.Cancel(); _cts?.Dispose(); _cts = null; } catch { }
        }
    }
}