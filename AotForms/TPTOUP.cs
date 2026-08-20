using System;
using System.Numerics;
using System.Threading;

namespace AotForms
{
    internal static class TPTOUP
    {
        private static bool hasTeleported = false;
        private static float roofY = 0f;

        internal static void Start()
        {
            while (true)
            {
                if (!Config.TPTOUPEnabled)
                {
                    hasTeleported = false;
                    Thread.Sleep(5);
                    continue;
                }

                if (Core.Width == -1 || Core.Height == -1 || !Core.HaveMatrix)
                {
                    Thread.Sleep(5);
                    continue;
                }

                try
                {
                    // Get player position
                    if (!InternalMemory.Read(Core.LocalPlayer + (uint)Bones.Root, out uint rootBonePtr)) continue;
                    if (!InternalMemory.Read(rootBonePtr + 0x8, out uint transformValue)) continue;
                    if (!InternalMemory.Read(transformValue + 0x8, out uint transformObjPtr)) continue;
                    if (!InternalMemory.Read(transformObjPtr + 0x20, out uint matrixPtr)) continue;
                    if (!Transform.GetNodePosition(rootBonePtr, out var currentPos)) continue;

                    if (!hasTeleported)
                    {
                        // Calculate roof position (100 units above current)
                        roofY = currentPos.Y + 20f;

                        // INSTANT TELEPORT to roof
                        Vector3 roofPos = currentPos;
                        roofPos.Y = roofY;
                        InternalMemory.Write(matrixPtr + 0x60, roofPos);

                        hasTeleported = true;
                        Thread.Sleep(50); // Let position settle
                    }
                    else
                    {
                        // LOCK position at roof to prevent falling
                        Vector3 lockedPos = currentPos;
                        lockedPos.Y = roofY;
                        InternalMemory.Write(matrixPtr + 0x60, lockedPos);
                        Thread.Sleep(10);
                    }
                }
                catch
                {
                }
            }
        }

        internal static void Stop()
        {
            Config.TPTOUPEnabled = false;
            hasTeleported = false;
        }
    }
}