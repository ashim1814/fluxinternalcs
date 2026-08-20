using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using static AotForms.Offsets;

namespace AotForms
{
    /// <summary>
    /// Silent Aim Anti-Cheat Bypass System
    /// </summary>
    internal static class SilentAimBypass
    {
        #region Fields
        private static Task? _task;
        private static CancellationTokenSource? _cts;
        private static bool _isRunning = false;
        private static uint _staticGameFacade = 0;
        private static uint _currentGame = 0;
        private static uint _antiHack1Addr = 0;
        private static uint _antiHack2Addr = 0;

        // Original values backup
        private static Dictionary<uint, byte[]> _originalValues = new();
        #endregion

        #region Start / Stop
        internal static void Start()
        {
            if (!Config.SilentAimBypass)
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
                        if (!Config.SilentAimBypass)
                        {
                            Stop();
                            break;
                        }

                        if (Core.LocalPlayer == 0)
                        {
                            await Task.Delay(100, _cts.Token);
                            continue;
                        }

                        // Get game facade
                        if (_staticGameFacade == 0)
                        {
                            if (!InternalMemory.Read<uint>(Offsets.Il2Cpp + Offsets.InitBase, out var baseGameFacade))
                            {
                                await Task.Delay(100, _cts.Token);
                                continue;
                            }

                            if (!InternalMemory.Read<uint>(baseGameFacade, out var gameFacade))
                            {
                                await Task.Delay(100, _cts.Token);
                                continue;
                            }

                            if (!InternalMemory.Read<uint>(gameFacade + Offsets.StaticClass, out _staticGameFacade))
                            {
                                await Task.Delay(100, _cts.Token);
                                continue;
                            }
                        }

                        // Get current game
                        if (!InternalMemory.Read<uint>(_staticGameFacade + 0x0, out _currentGame))
                        {
                            await Task.Delay(100, _cts.Token);
                            continue;
                        }

                        // Get AntiHack addresses
                        if (_antiHack1Addr == 0 || _antiHack2Addr == 0)
                        {
                            if (!InternalMemory.Read<uint>(_currentGame + 0x8, out uint uiInGameScene))
                            {
                                await Task.Delay(100, _cts.Token);
                                continue;
                            }

                            _antiHack1Addr = uiInGameScene + AntiHackTypeInfo.MFHPGMELLCC;
                            _antiHack2Addr = uiInGameScene + AntiHackTypeInfo.PCNABJAFBDO;
                        }

                        // Bypass both anti-hack structures
                        BypassAntiHack1();
                        BypassAntiHack2();

                        await Task.Delay(100, _cts.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch
                    {
                        await Task.Delay(100, _cts.Token);
                    }
                }
                _isRunning = false;
            }, _cts.Token);
        }

        internal static void Stop()
        {
            _isRunning = false;
            _antiHack1Addr = 0;
            _antiHack2Addr = 0;
            _staticGameFacade = 0;
            _currentGame = 0;

            try
            {
                _cts?.Cancel();
                _cts?.Dispose();
                _cts = null;
            }
            catch { }
        }
        #endregion

        #region AntiHack1 Bypass (MFHPGMELLCC)
        private static void BypassAntiHack1()
        {
            if (_antiHack1Addr == 0) return;

            try
            {
                uint baseAddr = _antiHack1Addr;

                // === CRITICAL: Bullet redirect detection (0x20) ===
                // This is what detects Silent Aim
                InternalMemory.Write<byte>(baseAddr + AntiHack1.NBGNNKGCEOH, 0);

                // === Aimbot detection (0x1C) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.HACPJJINDHE, 0);

                // === Speed hack detection (0x10) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.GFABLDLLFLC, 0);

                // === Teleport detection (0x14) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.MFAHGKBMEJA, 0);

                // === Fly hack detection (0x18) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.CKIPBOCGEAD, 0);

                // === Main detection flag (0x00) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.OFILJKNCLPL, 0);

                // === Integrity check (0x08) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.DNNFOOGPFHO, 0);

                // === Memory scan flag (0x0C) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.IHFAKODFHLN, 0);

                // === ESP detection (0x24) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.BEIAIGMGKAI, 0);

                // === Secondary detection (0x04) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.EIEICOFJAGK, 0);

                // === Counters - Reset to 0 ===
                InternalMemory.Write<uint>(baseAddr + AntiHack1.LEPELCKMEOJ, 0); // Speed counter
                InternalMemory.Write<uint>(baseAddr + AntiHack1.JOKOCAOBHIH, 0); // Teleport counter
                InternalMemory.Write<uint>(baseAddr + AntiHack1.PHEEFAHAHFE, 0); // Violation counter
                InternalMemory.Write<uint>(baseAddr + AntiHack1.IKNJCAGCGDL, 0); // Report counter

                // === Boolean flags ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.IBJJDBEJMLD, 0); // 0x31
                InternalMemory.Write<byte>(baseAddr + AntiHack1.CAANLIGMMKP, 0); // 0x32
                InternalMemory.Write<byte>(baseAddr + AntiHack1.KIBPPIFNAKC, 0); // 0x33
                InternalMemory.Write<byte>(baseAddr + AntiHack1.GPANAPICKMA, 0); // 0x34

                // === Ban flag (0x38) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.EHEJDNLIKPJ, 0);

                // === Toggle flag (0x40) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.ANFAMBFAHHB, 1);

                // === Active flag (0x41) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack1.HDJALNKOBJM, 1);
            }
            catch { }
        }
        #endregion

        #region AntiHack2 Bypass (PCNABJAFBDO)
        private static void BypassAntiHack2()
        {
            if (_antiHack2Addr == 0) return;

            try
            {
                uint baseAddr = _antiHack2Addr;

                // === Main toggle (0x00) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack2.FJPIDPLAOLB, 1);

                // === Active flag (0x01) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack2.EFCGJFLJAEL, 0);

                // === Detection counter (0x04) ===
                InternalMemory.Write<uint>(baseAddr + AntiHack2.PEEKMAIOKOM, 0);

                // === Violation flags (0x08) ===
                InternalMemory.Write<uint>(baseAddr + AntiHack2.ENONCFFMNLC, 0);

                // === Ban status (0x0C) ===
                InternalMemory.Write<uint>(baseAddr + AntiHack2.JLGIMNGKGLG, 0);

                // === Report count (0x10) ===
                InternalMemory.Write<uint>(baseAddr + AntiHack2.KELKEEMEPBN, 0);

                // === Detection flags (0x18) ===
                InternalMemory.Write<uint>(baseAddr + AntiHack2.FBCIKEOBPLO, 0);

                // === Integrity check (0x20) ===
                InternalMemory.Write<uint>(baseAddr + AntiHack2.IPACBPHKMJM, 0);

                // === Signature check (0x24) ===
                InternalMemory.Write<uint>(baseAddr + AntiHack2.FFLECAGEMBI, 0);

                // === Memory check (0x28) ===
                InternalMemory.Write<uint>(baseAddr + AntiHack2.PDFHIFNOMAB, 0);

                // === Anti-debug (0x30) ===
                InternalMemory.Write<uint>(baseAddr + AntiHack2.CLIHDHKHLKC, 0);

                // === Silent Aim specific: Aimbot detection mirror (0x34) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack2.PC_HACPJJINDHE, 0);

                // === Silent Aim specific: Bullet detection mirror (0x38) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack2.PC_NBGNNKGCEOH, 0);

                // === Flags (0x3C-0x3F) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack2.IOHDGCLENAN, 0);
                InternalMemory.Write<byte>(baseAddr + AntiHack2.FFMCFIAGADG, 0);
                InternalMemory.Write<byte>(baseAddr + AntiHack2.LIFMGNBIDPM, 0);
                InternalMemory.Write<byte>(baseAddr + AntiHack2.IMCKFEHELJK, 0);

                // === Main bypass (0x40) ===
                InternalMemory.Write<byte>(baseAddr + AntiHack2.PKHIBFONEOB, 1);

                // === Bypass counter (0x44) ===
                InternalMemory.Write<uint>(baseAddr + AntiHack2.PMEJNLOMNHB, 0);

                // === Validation (0x48) ===
                InternalMemory.Write<uint>(baseAddr + AntiHack2.MKJMCGALJDK, 0);

                // === Final check (0x4C) ===
                InternalMemory.Write<uint>(baseAddr + AntiHack2.MNAHMKDJCEE, 0);
            }
            catch { }
        }
        #endregion

        #region Single Call Bypass (For Manual Calling)
        /// <summary>
        /// Call this once to bypass anti-cheat for Silent Aim
        /// </summary>
        internal static void BypassOnce()
        {
            if (_antiHack1Addr != 0 && _antiHack2Addr != 0)
            {
                BypassAntiHack1();
                BypassAntiHack2();
            }
        }
        #endregion

        #region Silent Aim Specific Bypass
        /// <summary>
        /// Bypass just the bullet redirection detection
        /// </summary>
        internal static void BypassBulletDetection()
        {
            if (_antiHack1Addr == 0 || _antiHack2Addr == 0) return;

            try
            {
                // Clear bullet redirect detection (0x20)
                InternalMemory.Write<byte>(_antiHack1Addr + AntiHack1.NBGNNKGCEOH, 0);
                
                // Clear mirror detection (0x38)
                InternalMemory.Write<byte>(_antiHack2Addr + AntiHack2.PC_NBGNNKGCEOH, 0);

                // Reset violation counter
                InternalMemory.Write<uint>(_antiHack1Addr + AntiHack1.PHEEFAHAHFE, 0);
            }
            catch { }
        }

        /// <summary>
        /// Bypass just the aimbot detection
        /// </summary>
        internal static void BypassAimbotDetection()
        {
            if (_antiHack1Addr == 0 || _antiHack2Addr == 0) return;

            try
            {
                // Clear aimbot detection (0x1C)
                InternalMemory.Write<byte>(_antiHack1Addr + AntiHack1.HACPJJINDHE, 0);
                
                // Clear mirror detection (0x34)
                InternalMemory.Write<byte>(_antiHack2Addr + AntiHack2.PC_HACPJJINDHE, 0);

                // Reset report counter
                InternalMemory.Write<uint>(_antiHack1Addr + AntiHack1.IKNJCAGCGDL, 0);
            }
            catch { }
        }
        #endregion
    }
}