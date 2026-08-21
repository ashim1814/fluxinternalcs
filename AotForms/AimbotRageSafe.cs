using System;
using System.Numerics;
using System.Threading;

namespace AotForms
{
    internal static class AimRage
    {
        private static Thread? _aimbotThread;
        private static bool _isRunning;
        private static readonly object _threadLock = new();

        private static Entity? _currentTarget;
        public static Entity? CurrentTarget => _currentTarget;

        private static bool _wasInGame;
        private static int _lastEntityCount;

        internal static void Start()
        {
            lock (_threadLock)
            {
                if (_isRunning) return;
                _isRunning = true;
                _aimbotThread = new Thread(Work)
                {
                    IsBackground = true,
                    Priority = ThreadPriority.AboveNormal, // Higher priority for instant aim
                    Name = "AimRageThread"
                };
                _aimbotThread.Start();
            }
        }

        public static void Stop()
        {
            lock (_threadLock)
            {
                if (!_isRunning) return;
                _isRunning = false;
            }

            try { _aimbotThread?.Join(2000); } catch { }
            _currentTarget = null;
        }

        private static void ClearTarget() => _currentTarget = null;

        private static bool IsInLobby()
        {
            return Core.Entities == null || Core.Entities.Count < 2;
        }

        private static bool HasGameStateChanged()
        {
            int count = Core.Entities?.Count ?? 0;
            bool isInGame = !IsInLobby();

            if (_wasInGame && !isInGame)
            {
                _wasInGame = isInGame;
                return true;
            }

            if (_lastEntityCount > 10 && count < 5)
            {
                _lastEntityCount = count;
                return true;
            }

            _wasInGame = isInGame;
            _lastEntityCount = count;
            return false;
        }

        private static void Work()
        {
            while (_isRunning)
            {
                try
                {
                    // Check game state
                    if (HasGameStateChanged())
                    {
                        ClearTarget();
                        Thread.Sleep(80);
                        continue;
                    }

                    // Check if aimbot enabled
                    if (!Config.enableAimBotV1)
                    {
                        ClearTarget();
                        Thread.Sleep(12);
                        continue;
                    }

                    // Check game state
                    if (Core.Width < 1 || Core.Height < 1 || !Core.HaveMatrix || Core.LocalPlayer == 0)
                    {
                        ClearTarget();
                        Thread.Sleep(6);
                        continue;
                    }

                    if (Core.Entities == null || Core.Entities.Count == 0)
                    {
                        ClearTarget();
                        Thread.Sleep(8);
                        continue;
                    }

                    // Find best target - closest to crosshair
                    Entity? target = null;
                    float bestCross = float.MaxValue;
                    var screenCenter = new Vector2(Core.Width / 2f, Core.Height / 2f);
                    float maxDist = Config.AimBotMaxDistance;

                    foreach (var entity in Core.Entities.Values)
                    {
                        // Skip invalid
                        if (!entity.IsKnown || entity.IsDead) continue;
                        if (entity.IsTeam != Bool3.False) continue;
                        if (Config.IgnoreKnocked && entity.IsKnocked) continue;

                        // ALWAYS HEAD - NO RANDOMIZATION
                        Vector3 pos = entity.Head;
                        if (pos == Vector3.Zero) continue;

                        // Check if on screen
                        var target2D = W2S.WorldToScreen(Core.CameraMatrix, pos, Core.Width, Core.Height);
                        if (target2D.X < 1f || target2D.Y < 1f) continue;

                        // Check distance
                        float dist3D = Vector3.Distance(Core.LocalMainCamera, pos);
                        if (dist3D > maxDist) continue;

                        // Check crosshair distance
                        float dx = target2D.X - screenCenter.X;
                        float dy = target2D.Y - screenCenter.Y;
                        float crosshairDist = MathF.Sqrt(dx * dx + dy * dy);

                        if (crosshairDist >= bestCross) continue;

                        bestCross = crosshairDist;
                        target = entity;
                    }

                    // Aim at target - ALWAYS HEAD - NO SMOOTHNESS
                    if (target != null)
                    {
                        _currentTarget = target;

                        // Calculate rotation to HEAD
                        Vector3 headPos = target.Head;
                        Vector3 cameraPos = Core.LocalMainCamera;

                        // Calculate direction vector
                        Vector3 direction = headPos - cameraPos;

                        // Normalize direction
                        float length = direction.Length();
                        if (length > 0)
                        {
                            direction /= length;
                        }

                        // Calculate pitch (up/down)
                        float pitch = MathF.Asin(Math.Clamp(-direction.Y, -1f, 1f));

                        // Calculate yaw (left/right)
                        float yaw = MathF.Atan2(direction.X, direction.Z);

                        // Create angles vector
                        Vector2 aimAngles = new Vector2(pitch, yaw);

                        // INSTANT AIM - Write directly to memory
                        InternalMemory.Write(Core.LocalPlayer + Offsets.AimRotation, aimAngles);

                        // NO SLEEP - Instant lock
                        // Thread.Sleep(0); // Minimal delay
                    }
                    else
                    {
                        ClearTarget();
                        Thread.Sleep(1);
                    }
                }
                catch
                {
                    Thread.Sleep(10);
                }
            }
        }

        internal static void Render()
        {
            if (!Config.enableAimBotV1 || Core.Width < 1 || Core.Height < 1 || !Core.HaveMatrix)
                return;

            var target = _currentTarget;
            if (target == null || IsInLobby())
                return;

            // ALWAYS HEAD
            Vector3 pos = target.Head;
            if (pos == Vector3.Zero) return;

            var p2 = W2S.WorldToScreen(Core.CameraMatrix, pos, Core.Width, Core.Height);
            if (p2.X < 1f || p2.Y < 1f) return;

            // Draw target indicator (optional)
        }

        public static void ForceClearTarget() => ClearTarget();
    }
}