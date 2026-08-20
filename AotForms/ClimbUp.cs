using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace AotForms
{
    internal static class CLIMBUP
    {
        private static CancellationTokenSource _cts;
        private static Task _task;
        private static bool _isRunning = false;

        internal static void Start()
        {
            if (_isRunning) return;
            _isRunning = true;

            if (_cts != null && _cts.IsCancellationRequested)
                _cts = new CancellationTokenSource();
            else if (_cts == null)
                _cts = new CancellationTokenSource();

            _task = Task.Run(async () =>
            {
                while (!_cts.Token.IsCancellationRequested)
                {
                    if (!Config.ClimbUpEnabled)
                    {
                        await Task.Delay(5, _cts.Token);
                        continue;
                    }

                    if (Core.Width == -1 || Core.Height == -1 || !Core.HaveMatrix)
                    {
                        await Task.Delay(5, _cts.Token);
                        continue;
                    }

                    try
                    {
                        if (!InternalMemory.Read(Core.LocalPlayer + (uint)Bones.Root, out uint rootBonePtr)) continue;
                        if (!InternalMemory.Read(rootBonePtr + 0x8, out uint transformValue)) continue;
                        if (!InternalMemory.Read(transformValue + 0x8, out uint transformObjPtr)) continue;
                        if (!InternalMemory.Read(transformObjPtr + 0x20, out uint matrixPtr)) continue;

                        if (!Transform.GetNodePosition(rootBonePtr, out var currentPos)) continue;

                        Vector3 lowerPos = new Vector3(currentPos.X, currentPos.Y - 0.2f, currentPos.Z);
                        for (int d = 0; d < 20; d++)
                        {
                            InternalMemory.Write(matrixPtr + 0x60, lowerPos);
                            await Task.Delay(5, _cts.Token);
                        }

                        if (!Transform.GetNodePosition(rootBonePtr, out currentPos)) continue;

                        float stepSize = 1.5f;
                        int safetyLimit = 50;
                        Vector3 climbPos = currentPos;

                        for (int i = 0; i < safetyLimit && Config.ClimbUpEnabled; i++)
                        {
                            Vector3 nextPos = new Vector3(climbPos.X, climbPos.Y + stepSize, climbPos.Z);
                            InternalMemory.Write(matrixPtr + 0x60, nextPos);
                            await Task.Delay(3, _cts.Token);

                            if (!Transform.GetNodePosition(rootBonePtr, out var updatedPos)) break;
                            climbPos = updatedPos;
                        }

                        Vector3 finalPos = new Vector3(climbPos.X, climbPos.Y + 1.0f, climbPos.Z);
                        InternalMemory.Write(matrixPtr + 0x60, finalPos);
                        await Task.Delay(100, _cts.Token);
                    }
                    catch { }
                }
            }, _cts.Token);
        }

        internal static void Stop()
        {
            if (!_isRunning) return;
            try { _cts?.Cancel(); } catch { }
            _isRunning = false;
            Config.ClimbUpEnabled = false;
        }
    }
}