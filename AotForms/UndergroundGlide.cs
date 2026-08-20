using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace AotForms
{
    internal static class UndergroundGlide
    {
        // ===== VARIABLES =====
        private static Task _task;
        private static CancellationTokenSource _cts;
        private static bool _isRunning = false;
        private static bool _isInitialized = false;
        private static float _groundY = 0f;

        // SnowSlide state
        private static bool _originalSlideValue = false;
        private static bool _slideValueSaved = false;

        // ===== HARD CODED DEPTH =====
        // Uses Config.UndergroundDepth instead (slider controlled)

        // ===== SETTINGS =====
        private const int UPDATE_DELAY = 1;

        // ===== MAIN WORK =====
        internal static void Work()
        {
            if (!Config.UndergroundGlideEnabled)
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
                    if (!Config.UndergroundGlideEnabled)
                    {
                        await Task.Delay(100, _cts.Token);
                        continue;
                    }

                    if (Core.LocalPlayer == 0)
                    {
                        await Task.Delay(10, _cts.Token);
                        continue;
                    }

                    try
                    {
                        ulong localPlayer = Core.LocalPlayer;

                        // ===== GET POSITION =====
                        if (!InternalMemory.Read<uint>(localPlayer + (uint)Bones.Root, out uint rootPtr) || rootPtr == 0) continue;
                        if (!InternalMemory.Read<uint>(rootPtr + 0x8, out uint t1) || t1 == 0) continue;
                        if (!InternalMemory.Read<uint>(t1 + 0x8, out uint t2) || t2 == 0) continue;
                        if (!InternalMemory.Read<uint>(t2 + 0x20, out uint matrixPtr) || matrixPtr == 0) continue;

                        // Read current position
                        if (!InternalMemory.Read<Vector3>(matrixPtr + 0x60, out Vector3 currentPos)) continue;

                        // ===== INITIALIZE GROUND POSITION =====
                        if (!_isInitialized)
                        {
                            _groundY = currentPos.Y;
                            _isInitialized = true;
                        }

                        // ===== CALCULATE TARGET POSITION =====
                        Vector3 targetPos = currentPos;
                        targetPos.Y = _groundY - Config.UndergroundDepth;

                        // ===== WRITE POSITION (Multiple Writes) =====
                        for (int i = 0; i < 3; i++)
                        {
                            InternalMemory.Write<Vector3>(matrixPtr + 0x60, targetPos);
                        }

                        // ===== DISABLE GRAVITY & MOVEMENT =====
                        // FIXED: Changed ulong to uint
                        if (InternalMemory.Read<uint>(localPlayer + 0x124C, out uint moveComp) && moveComp != 0)
                        {
                            InternalMemory.Write<byte>(moveComp + 0x150, 1); // isGrounded = 1 (STANDING!)
                            InternalMemory.Write<float>(moveComp + 0x2C, 0.0f); // vSpeed = 0
                            InternalMemory.Write<float>(moveComp + 0x28, 0.0f); // hSpeed = 0
                        }

                        // ===== SNOWSLIDE DASHING (Anti-Rubberband) =====
                        if (Offsets.InSnowSlideWayDashing != 0)
                        {
                            if (!_slideValueSaved)
                            {
                                if (InternalMemory.Read<bool>(localPlayer + Offsets.InSnowSlideWayDashing, out _originalSlideValue))
                                {
                                    _slideValueSaved = true;
                                }
                            }
                            InternalMemory.Write<bool>(localPlayer + Offsets.InSnowSlideWayDashing, true);
                        }

                        // ===== ZERO VELOCITY =====
                        if (InternalMemory.Read<uint>(localPlayer + Offsets.Player_Data, out uint playerData) && playerData != 0)
                        {
                            InternalMemory.Write<Vector3>(playerData + 0x1A0, Vector3.Zero);
                        }

                        // ===== SET GROUNDED (ShadowState) =====
                        if (InternalMemory.Read<uint>(localPlayer + Offsets.ShadowState, out uint shadowBase) && shadowBase != 0)
                        {
                            InternalMemory.Write<bool>(shadowBase + 0x200, true);
                        }

                        // ===== FORCE STANDING ANIMATION =====
                        if (InternalMemory.Read<uint>(localPlayer + 0x124C, out uint moveComp2) && moveComp2 != 0)
                        {
                            InternalMemory.Write<int>(moveComp2 + 0x1A0, 0); // Motion state = Idle/Stand
                        }
                    }
                    catch { }

                    await Task.Delay(UPDATE_DELAY, _cts.Token);
                }
            }, _cts.Token);
        }

        // ===== STOP =====
        internal static void Stop()
        {
            _isRunning = false;
            _isInitialized = false;
            _groundY = 0f;

            // Restore SnowSlide state
            try
            {
                if (_slideValueSaved && Offsets.InSnowSlideWayDashing != 0)
                {
                    ulong localPlayer = Core.LocalPlayer;
                    if (localPlayer != 0)
                    {
                        InternalMemory.Write<bool>(localPlayer + Offsets.InSnowSlideWayDashing, _originalSlideValue);
                    }
                }
            }
            catch { }

            try { _cts?.Cancel(); _cts?.Dispose(); _cts = null; } catch { }
        }
    }
}