using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace AotForms
{
    /// <summary>
    /// Redirects bullets to the nearest enemy's body within FOV.
    /// No enemy pulling. No headshots. Just clean body hits.
    /// </summary>
    internal static class MagicBullet
    {
        #region State
        private static Task? _task;
        private static CancellationTokenSource? _cts;
        private static bool _active;
        private static bool _wasFiring;
        private static Entity? _currentTarget;

        private const int WritesPerFrame = 5; // Reduced from 200
        #endregion

        #region Start / Stop
        internal static void Start()
        {
            if (!Config.MagicBullet) { Stop(); return; }
            if (_active) return;

            _active = true;
            _wasFiring = false;
            _currentTarget = null;
            _cts = new CancellationTokenSource();

            _task = Task.Run(Loop, _cts.Token);
        }

        internal static void Stop()
        {
            _active = false;
            _wasFiring = false;
            _currentTarget = null;
            try { _cts?.Cancel(); _cts?.Dispose(); _cts = null; } catch { }
        }
        #endregion

        #region Main Loop
        private static async Task Loop()
        {
            while (!_cts.Token.IsCancellationRequested)
            {
                try
                {
                    if (!Config.MagicBullet) { Stop(); break; }

                    var lp = Core.LocalPlayer;
                    if (lp == 0) { await Task.Delay(50); continue; }

                    if (IsDead(lp)) { await Task.Delay(100); continue; }
                    if (!ScreenReady()) { await Task.Delay(1); continue; }

                    if (!IsFiring(lp, out bool firing)) continue;
                    if (!firing) { _wasFiring = false; await Task.Delay(1); continue; }

                    var target = PickTarget();
                    if (target == null) { _currentTarget = null; await Task.Delay(1); continue; }

                    if (target != _currentTarget)
                    {
                        _currentTarget = target;
                    }

                    _wasFiring = true;
                    RedirectBullet(lp, target);
                    await Task.Delay(1);
                }
                catch (OperationCanceledException) { break; }
                catch { await Task.Delay(1); }
            }
            _active = false;
        }
        #endregion

        #region Targeting
        private static Entity? PickTarget()
        {
            return FindFovTarget() ?? FindNearbyTarget();
        }

        private static Entity? FindFovTarget()
        {
            Entity? best = null;
            float bestDist = float.MaxValue;
            var center = new Vector2(Core.Width / 2f, Core.Height / 2f);

            foreach (var e in Core.Entities.Values)
            {
                if (SkipEntity(e)) continue;

                var s = W2S.WorldToScreen(Core.CameraMatrix, e.Head, Core.Width, Core.Height);
                if (s.X < 1 || s.Y < 1 || s.X > Core.Width || s.Y > Core.Height) continue;

                float wDist = Vector3.Distance(Core.LocalMainCamera, e.Head);
                if (wDist > Config.AimBotMaxDistance) continue;

                float cDist = Vector2.Distance(s, center);
                if (cDist > Config.AimFov) continue;

                if (cDist < bestDist) { bestDist = cDist; best = e; }
            }
            return best;
        }

        private static Entity? FindNearbyTarget()
        {
            Entity? best = null;
            float bestDist = 15f;

            foreach (var e in Core.Entities.Values)
            {
                if (SkipEntity(e)) continue;
                float d = Vector3.Distance(Core.LocalMainCamera, e.Head);
                if (d < bestDist) { bestDist = d; best = e; }
            }
            return best;
        }
        #endregion

        #region Bullet Redirection
        private static void RedirectBullet(ulong lp, Entity target)
        {
            try
            {
                // Get weapon
                if (!InternalMemory.Read<uint>(lp + Offsets.Weapon, out uint weapon))
                    return;
                if (weapon == 0) return;

                // Get weapon data
                if (!InternalMemory.Read<uint>(weapon + Offsets.WeaponData, out uint weaponData))
                    return;
                if (weaponData == 0) return;

                // Get gun tip position
                if (!InternalMemory.Read<Vector3>(weaponData + 0x1C, out Vector3 muzzle))
                {
                    if (!InternalMemory.Read<Vector3>(weaponData + 0x20, out muzzle))
                        return;
                }

                // Body only - prefer Spine, then Hip
                Vector3 aim = GetBodyPosition(target);
                if (aim == Vector3.Zero) return;

                // Calculate direction
                Vector3 delta = aim - muzzle;
                if (delta.LengthSquared() < 0.01f) return;

                Vector3 dir = Vector3.Normalize(delta);

                // Find and write to bullet direction offset
                uint[] dirOffsets = { 0x24, 0x28, 0x2C, 0x30, 0x34, 0x38, 0x3C, 0x40 };

                bool written = false;
                foreach (uint offset in dirOffsets)
                {
                    if (InternalMemory.Read<Vector3>(weaponData + offset, out Vector3 test))
                    {
                        float mag = test.Length();
                        if (mag > 0.5f && mag < 2.0f)
                        {
                            for (int i = 0; i < WritesPerFrame; i++)
                            {
                                InternalMemory.Write<Vector3>(weaponData + offset, dir);
                            }
                            written = true;
                            break;
                        }
                    }
                }

                // If no direction offset found, try the original sAim4
                if (!written)
                {
                    if (InternalMemory.Read<uint>(weapon + Offsets.weaponinfo, out uint hitInfo) && hitInfo != 0)
                    {
                        if (InternalMemory.Read<Vector3>(hitInfo + Offsets.bullet_hit, out Vector3 test2))
                        {
                            float mag = test2.Length();
                            if (mag > 0.5f && mag < 2.0f)
                            {
                                for (int i = 0; i < WritesPerFrame; i++)
                                {
                                    InternalMemory.Write<Vector3>(hitInfo + Offsets.bullet_hit, dir);
                                }
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private static Vector3 GetBodyPosition(Entity target)
        {
            // Prefer Spine, then Hip, fallback to Head
            if (IsValidVector(target.Spine) && target.Spine != Vector3.Zero)
                return target.Spine;

            if (IsValidVector(target.Hip) && target.Hip != Vector3.Zero)
                return target.Hip + new Vector3(0, 0.3f, 0);

            if (IsValidVector(target.Head) && target.Head != Vector3.Zero)
                return target.Head;

            return Vector3.Zero;
        }
        #endregion

        #region Helpers
        private static bool IsDead(ulong lp)
        {
            return InternalMemory.Read<bool>(lp + Offsets.Player_IsDead, out bool dead) && dead;
        }

        private static bool ScreenReady()
        {
            return Core.Width != -1 && Core.Height != -1 && Core.HaveMatrix;
        }

        private static bool IsFiring(ulong lp, out bool firing)
        {
            return InternalMemory.Read<bool>(lp + Offsets.IS_FIRING, out firing);
        }

        private static bool SkipEntity(Entity e)
        {
            return e.IsDead || e.IsKnocked || !e.IsKnown || e.IsTeam == Bool3.True;
        }

        private static bool IsValidVector(Vector3 v)
        {
            return !float.IsNaN(v.X) && !float.IsNaN(v.Y) && !float.IsNaN(v.Z) &&
                   !float.IsInfinity(v.X) && !float.IsInfinity(v.Y) && !float.IsInfinity(v.Z);
        }
        #endregion
    }
}