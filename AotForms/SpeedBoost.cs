using System;
using System.Threading;
using System.Threading.Tasks;

namespace AotForms
{
    internal static class SpeedHack
    {
        private static bool isdone = false;
        private static Task _task;
        private static CancellationTokenSource _cts;
        private static bool _isRunning = false;

        internal static void Start()
        {
            if (!Config.speedint)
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
                        if (!Config.speedint)
                        {
                            Stop();
                            break;
                        }

                        if (Config.SpeedHackKey > 0)
                        {
                            if ((WinAPI.GetAsyncKeyState(Config.SpeedHackKey) & 0x8000) == 0)
                            {
                                await Task.Delay(10, _cts.Token);
                                continue;
                            }
                        }

                        // Write to movement speed (not delta time)
                        InternalMemory.Read<uint>(Core.LocalPlayer + Offsets.ShadowState, out uint shadowBase);
                        if (shadowBase != 0)
                        {
                            InternalMemory.Write<float>(shadowBase + 0x554, 6.5f);  // Run speed (default 5)
                            InternalMemory.Write<float>(shadowBase + 0x550, 4f);    // Walk speed (default 3)
                        }

                        await Task.Delay(50, _cts.Token);
                    }
                    catch (OperationCanceledException) { break; }
                    catch { await Task.Delay(100, _cts.Token); }
                }
            }, _cts.Token);
        }

        internal static void Stop()
        {
            _isRunning = false;

            try
            {
                InternalMemory.Read<uint>(Core.LocalPlayer + Offsets.ShadowState, out uint shadowBase);
                if (shadowBase != 0)
                {
                    InternalMemory.Write<float>(shadowBase + 0x554, 5f);   // Restore run
                    InternalMemory.Write<float>(shadowBase + 0x550, 3f);   // Restore walk
                }
            }
            catch { }

            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }
    }
}