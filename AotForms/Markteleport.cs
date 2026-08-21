using System;
using System.Numerics;
using System.Threading;
using System.Windows.Forms;

namespace AotForms
{
    internal static class TeleportMark
    {
        private static Thread _workerThread;
        private static volatile bool _isRunning = false;
        private static uint _staticGameFacade = 0;
        private static bool _isTeleporting = false;
        private static bool _isLevitating = false;
        private static bool _isDescending = false;
        private static DateTime _levitationStartTime;
        private static DateTime _descendStartTime;
        private static Vector3 _targetPosition;
        private static float _floatingY = 0.0f;

        private const float LEVITATION_HEIGHT = 5.0f;
        private const int LEVITATION_DURATION_MS = 1000;
        private const int DESCEND_DURATION_MS = 500;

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
                        if (!Config.TeleportMarkEnabled)
                        {
                            _isTeleporting = false;
                            _isLevitating = false;
                            _isDescending = false;
                            _floatingY = 0.0f;
                            Thread.Sleep(10);
                            continue;
                        }

                        // ===== GET GAME FACADE =====
                        if (_staticGameFacade == 0)
                        {
                            if (!InternalMemory.Read<uint>(Offsets.Il2Cpp + Offsets.InitBase, out var baseGameFacade))
                            {
                                Thread.Sleep(10);
                                continue;
                            }

                            if (!InternalMemory.Read<uint>(baseGameFacade, out var gameFacade))
                            {
                                Thread.Sleep(10);
                                continue;
                            }

                            if (!InternalMemory.Read<uint>(gameFacade + Offsets.StaticClass, out _staticGameFacade))
                            {
                                Thread.Sleep(10);
                                continue;
                            }
                        }

                        // ===== READ MARKER POSITION =====
                        if (!InternalMemory.Read<uint>(_staticGameFacade + 0x0, out var currentGame))
                        {
                            Thread.Sleep(10);
                            continue;
                        }

                        if (!InternalMemory.Read<uint>(currentGame + 0x8, out uint UIInGameScene))
                        {
                            Thread.Sleep(10);
                            continue;
                        }

                        if (!InternalMemory.Read<uint>(UIInGameScene + 0x218, out uint m_BigMapCtrl))
                        {
                            Thread.Sleep(10);
                            continue;
                        }

                        if (!InternalMemory.Read<uint>(m_BigMapCtrl + 0x54, out uint m_MapContentCtrl))
                        {
                            Thread.Sleep(10);
                            continue;
                        }

                        if (!InternalMemory.Read<uint>(m_MapContentCtrl + 0x90, out uint m_LocalMapMarkController))
                        {
                            Thread.Sleep(10);
                            continue;
                        }

                        if (!InternalMemory.Read(m_LocalMapMarkController + 0x58, out Vector3 markPos))
                        {
                            Thread.Sleep(10);
                            continue;
                        }

                        // ===== IF MARKER IS VALID, START TELEPORT =====
                        if (markPos != Vector3.Zero)
                        {
                            if (!_isLevitating && !_isTeleporting && !_isDescending)
                            {
                                _targetPosition = markPos;
                                _isLevitating = true;
                                _isTeleporting = true;
                                _levitationStartTime = DateTime.Now;
                                _floatingY = 0.0f;
                                Console.WriteLine($"[TeleportMark] Target set to: X={_targetPosition.X}, Y={_targetPosition.Y}, Z={_targetPosition.Z}");
                            }
                            else if (_isLevitating && _isTeleporting)
                            {
                                var elapsed = (DateTime.Now - _levitationStartTime).TotalMilliseconds;

                                if (elapsed < LEVITATION_DURATION_MS)
                                {
                                    uint localPlayer = (uint)Core.LocalPlayer;
                                    if (localPlayer == 0)
                                    {
                                        Thread.Sleep(10);
                                        continue;
                                    }

                                    if (!InternalMemory.Read<uint>(localPlayer + (uint)Bones.Root, out uint localRootBonePtr))
                                    {
                                        Thread.Sleep(2);
                                        continue;
                                    }

                                    if (!InternalMemory.Read<uint>(localRootBonePtr + 0x8, out uint localTransformValue))
                                    {
                                        Thread.Sleep(2);
                                        continue;
                                    }

                                    if (!InternalMemory.Read<uint>(localTransformValue + 0x8, out uint localTransformObjPtr))
                                    {
                                        Thread.Sleep(2);
                                        continue;
                                    }

                                    if (!InternalMemory.Read<uint>(localTransformObjPtr + 0x20, out uint localMatrixValue))
                                    {
                                        Thread.Sleep(2);
                                        continue;
                                    }

                                    if (!InternalMemory.Read(localMatrixValue + 0x60, out Vector3 currentPos))
                                    {
                                        Thread.Sleep(2);
                                        continue;
                                    }

                                    if (_floatingY == 0.0f)
                                    {
                                        _floatingY = _targetPosition.Y + LEVITATION_HEIGHT;
                                    }

                                    Vector3 newPos = new Vector3(
                                        _targetPosition.X,
                                        _floatingY,
                                        _targetPosition.Z
                                    );

                                    InternalMemory.Write(localMatrixValue + 0x60, newPos);
                                    Console.WriteLine($"[TeleportMark] Levitating to: X={newPos.X}, Y={newPos.Y}, Z={newPos.Z}");

                                    Thread.Sleep(2);
                                }
                                else
                                {
                                    _isLevitating = false;
                                    _isTeleporting = false;
                                    _isDescending = true;
                                    _descendStartTime = DateTime.Now;
                                    Console.WriteLine("[TeleportMark] Levitation complete, starting descent");
                                }
                            }
                            else if (_isDescending)
                            {
                                var elapsed = (DateTime.Now - _descendStartTime).TotalMilliseconds;

                                if (elapsed < DESCEND_DURATION_MS)
                                {
                                    uint localPlayer = (uint)Core.LocalPlayer;
                                    if (localPlayer == 0)
                                    {
                                        Thread.Sleep(10);
                                        continue;
                                    }

                                    if (!InternalMemory.Read<uint>(localPlayer + (uint)Bones.Root, out uint localRootBonePtr))
                                    {
                                        Thread.Sleep(2);
                                        continue;
                                    }

                                    if (!InternalMemory.Read<uint>(localRootBonePtr + 0x8, out uint localTransformValue))
                                    {
                                        Thread.Sleep(2);
                                        continue;
                                    }

                                    if (!InternalMemory.Read<uint>(localTransformValue + 0x8, out uint localTransformObjPtr))
                                    {
                                        Thread.Sleep(2);
                                        continue;
                                    }

                                    if (!InternalMemory.Read<uint>(localTransformObjPtr + 0x20, out uint localMatrixValue))
                                    {
                                        Thread.Sleep(2);
                                        continue;
                                    }

                                    if (!InternalMemory.Read(localMatrixValue + 0x60, out Vector3 currentPos))
                                    {
                                        Thread.Sleep(2);
                                        continue;
                                    }

                                    float progress = (float)elapsed / DESCEND_DURATION_MS;
                                    float currentY = _targetPosition.Y + (_floatingY - _targetPosition.Y) * (1 - progress);

                                    Vector3 descendPos = new Vector3(
                                        _targetPosition.X,
                                        currentY,
                                        _targetPosition.Z
                                    );

                                    InternalMemory.Write(localMatrixValue + 0x60, descendPos);
                                    Console.WriteLine($"[TeleportMark] Descending to: X={descendPos.X}, Y={descendPos.Y}, Z={descendPos.Z}");

                                    Thread.Sleep(2);
                                }
                                else
                                {
                                    _isDescending = false;
                                    _floatingY = 0.0f;
                                    Console.WriteLine("[TeleportMark] Teleport complete!");
                                    Thread.Sleep(10);
                                }
                            }
                        }
                        else
                        {
                            if (_isLevitating || _isTeleporting || _isDescending)
                            {
                                _isTeleporting = false;
                                _isLevitating = false;
                                _isDescending = false;
                                _floatingY = 0.0f;
                            }
                            Thread.Sleep(10);
                            continue;
                        }

                        Thread.Sleep(5);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[TeleportMark] Error: {ex.Message}");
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
            _staticGameFacade = 0;
            _isTeleporting = false;
            _isLevitating = false;
            _isDescending = false;
            _floatingY = 0.0f;
            Config.TeleportMarkEnabled = false;

            if (_workerThread != null && _workerThread.IsAlive)
            {
                _workerThread.Join(1000);
            }
        }

        internal static void ResetState()
        {
            _isTeleporting = false;
            _isLevitating = false;
            _isDescending = false;
            _floatingY = 0.0f;
            _targetPosition = Vector3.Zero;
            Console.WriteLine("[TeleportMark] State reset");
        }

        internal static bool IsRunning()
        {
            return _isRunning;
        }
    }
}