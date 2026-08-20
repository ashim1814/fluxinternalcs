using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace AotForms
{
    internal static class Core
    {
        internal static IntPtr Handle;
        internal static int Width = -1;
        internal static int Height = -1;
        internal static bool HaveMatrix = false;
        public static uint CurrentGame = 0;
        internal static Matrix4x4 CameraMatrix;
        internal static ulong LocalPlayer;
        internal static Vector3 LocalMainCamera;
        public static ConcurrentDictionary<long, Entity> Entities = new();


        // Add missing properties
        internal static ulong LibUnity { get; set; }  // Base address for Unity module
        internal static ulong GameAssembly { get; set; } // Alternative name for Unity module

        // Optional: Add these if needed for other features
        internal static ulong UnityPlayerBase { get; set; }
        internal static ulong GameBase { get; set; }


    }
}