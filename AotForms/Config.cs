using System.Drawing;
using System.Media;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using static Guna.UI2.Native.WinApi;

namespace AotForms
{
    internal static class Config
    {
        internal static bool ESPLineRGB = false;
        internal static bool ESPLineRGBGradient = false;
        
        internal static AimBotType AimBotType;
        internal static bool enableAimBot = false;
        internal static bool UpPlayer = false;
        internal static bool AimbotVisible = false;
        internal static bool ShakeUltra = false;
        internal static bool CameraD = false;
        internal static bool Aimkill = false;

        internal static int AIMBOTDELAY = 5;
        internal static bool Tele = false;
        internal static bool MagicBullet = false;
        internal static bool FOV360 = false;
        internal static bool enableAimBotV1 = false;
        internal static int AimBotSmooth = 1;
        internal static bool SilentAimBypass = false;

        //internal static bool JoystickSpeed = false;

        // Enemy Pull Configuration
        public static bool EnemyPullEnabled = false;
        public static float EnemyPullStrengthNormal = 5f;
        public static int EnemyPullMaxDistanceNormal = 200;
        public static int EnemyPullTickMsNormal = 8;

        public static bool teli = false;

        // Inside your Config class
        public static bool teliv2 = false;
        public static bool CloseEnemy = false;

        // Bone Selection Settings
        public static bool AimAtHead = true;
        public static bool AimAtBody = false;
        public static bool AimAtHip = false;
        public static bool SilentAimMode1 = false;
        public static bool SilentAimMode2 = false;
        public static bool SilentAimMode4 = false;
        public static bool spinbot = false;
        public static float SpinSpeed = 10.0f; // Default speed
        public static bool FlipEnemyUpsideDown = false;
        public static bool undergroundkill = false;
        public static int FlipEnemyKey = 0;  // 0 = not set

        public static int EnemyPullTickMs = 6;
        public static float EnemyPullMaxDistance = 300f; // Adjust as needed
        public static float Aimfov = 200f;               // Adjust as needed
        public static bool IgnoreKnocked = true;
        public static bool teliportwall = false;
        public static int DiveKillKey = 0;
        public static int SilentAimKey = 0;
        // Bone Selection

        public static bool ESPWinStreak = false;
        public static bool ESPLevel = false;

        // Aimbot Key (e.g., Right Mouse Button = 0x02)
        public static bool PullXZY = false;
        public static float Xyz = 1.4f;
 
        public static int EnemyPullKey = 0; // Default to CAPS LOCK (0x14)

        // TP TO UP (Instant Teleport)
        public static bool TPTOUPEnabled = false;
        public static float TPTOUPHeight = 30f;  // Adjustable height
        public static int TPTOUPKey = 0;  // Hotkey

        public static bool ClimbUpEnabled = false;
        public static int ClimbUpKey = 0; // 0 = not set by default
        public static bool flyhacks = false;
        public static int IgnoreKnockedKey = 0;

        internal static bool UnlimitedAmmo = false;
        internal static bool speedint = false;
        internal static bool ESPInformation = false;
        internal static bool espweapon = false;
        internal static bool AimBotRage = false;
        internal static bool SilentAim = false;
        internal static bool spawnkill = false;
        internal static bool FastReload = false;
        internal static bool SILENT = false;
        internal static Color MiniMapColor = Color.White;
        internal static Keys AimbotKey = Keys.LButton;
        internal static bool EspUp = true;
        internal static bool EspBottom = false;
        internal static bool EspMiddle = false;
        internal static int AimBotMaxDistance = 200;
        internal static float test = 10;
        public static float GlowRadius = 15;
        internal static bool UpdateEntities = false;
        internal static bool NoRecoil = false;
        internal static bool NoCache = false;
        internal static bool ESPShuriken = false;
        internal static bool ESPShurikenRotate = false;
        internal static bool EnemyCount = false;
        internal static bool ESPInfoBox = false;
        public static float SilentAimFOV = 150f;
        public static bool JumpDownEnabled = false;
        public static int JumpDownDepth = 5;
        public static int JumpDownKey = 0;

   
        public enum TargetingMode
        {
            ClosestToCrosshair = 0,
            Target360 = 1,
            LowestHealth = 2,
            ClosestToPlayer = 3
        }
        internal static bool ESPDistance = false;
        internal static bool ESPLine = false;
        internal static Color ESPLineColor = Color.White;
        internal static Color ESPTargetAimColor = Color.White;
        internal static float AimFov = 150f;
        internal static bool StreamMode = false;
        internal static Color ESPDistanceColor = Color.White;
        internal static Color NameCheat = Color.Cyan;
        internal static bool ESPBox = false;
        internal static bool EspWeaponIcon = false;
        internal static Color ESPBoxColor = Color.White;
        internal static Color EnemyCountColor = Color.Yellow;
        internal static bool ESPName = false;
        internal static Color ESPNameColor = Color.White;
        internal static bool ESPHealth = false;
        internal static bool ESPHealthText = false;
        internal static Color ESPHealthColor = Color.Lime;
        internal static bool ESPSkeleton = false;  
        internal static Color ESPSkeletonColor = Color.White;
        internal static bool FOVEnabled = false;
        internal static bool Minimap = false;
        internal static bool CrosshairEnabled = false;
        internal static Color CrosshairColor = Color.White;
        internal static float CrosshairSize = 15f;
        public static float CrosshairRotationSpeed = 2f; // Default speed
        internal static Color FOVColor = Color.White;
        internal static LinePosition ESPLinePosition = LinePosition.Top;
        internal static Color ESPCornerBoxColor = Color.White;
        internal static float cameraVal = 1.0f;
        internal static float speedVal = 1.0f;
        internal static float visionVal = 3.141592741f;
        internal static bool ESPBox2 = false;
        internal static bool ESPFillBox = false;
        internal static Color ESPFillBoxColor = Color.White;
        internal static float test1 = 0.01f;
        internal static int espran = 150;
        public static float TeleportRange = 10f;
        internal static bool FixEsp = false;
        public static bool CoverPullMode = false;




        public static string AimMode { get; set; } = "Head"; // "Head" or "Hip"
        public static int AimToggleKey { get; set; } = 0;


        // Match Timer Settings
        public static bool EspTimer { get; set; } = false;
        public static bool EnemyTimerActive { get; set; } = false;
        public static DateTime EnemyTimerStart { get; set; } = DateTime.Now;
        public static DateTime LastEnemySeen { get; set; } = DateTime.Now;
        public static int EnemyTimerDuration { get; set; } = 120; 
        public static int ResetAfterNoEnemy { get; set; } = 3;




        internal static bool Aimfovc = false;
        internal static Color Aimfovcolor = Color.White;

        internal static bool linetargetclose = false;

        public static bool PullAtHead = true;  // Default to head
        public static int TogglePullPointKey = 0x48; // 'H' key to toggle between head/body

        // GhostStep Settings
        public static bool GhostStepEnabled = false;

        // ===== TELEPORT TO ENEMY =====
        public static bool TeleportToEnemyEnabled = false;
        public static int TeleportToEnemyKey = 0;
        public static DateTime TeleportToEnemyLastBindChangedAt = DateTime.Now;

        // TeleportMark Settings
        public static bool TeleportMarkEnabled = false;
        public static int TeleportMarkKey = 0; // Key bind
        public static DateTime LastBindChangedAt = DateTime.Now;
        

        // These are CRITICAL - you need to find the actual values for your game version
        public static uint Il2Cpp;           // Base address of libil2cpp
        public static uint InitBase;         // init_base offset
        public static uint StaticClass;      // static_class offset
        public static uint CurrentMatch;     // CurrentMatch offset
        public static uint LocalPlayer;      // LocalPlayer offset in CurrentMatch

        // Player state offsets
        public static uint Player_IsDead;
        public static uint Player_Data;
        public static uint IS_FIRING;
        public static uint Weapon;
        public static uint WeaponData;
        public static uint WeaponID;
        public static bool speedext = false;  // External Speed Hack toggle
        public static int SpeedHackKey = 0;

        public static float ESPBoxThickness = 1.0f;


        // ===== CLIMBUP2 HEIGHT =====
        public static float ClimbUpHeight = 5.0f; // Default 5 units

        // ===== FLY HACK X40 =====
        public static bool CLIMBUP20 = false;
        public static int CLIMBUP2Key = 0;

        // For mutual exclusion (other fly hacks)
        public static bool FlyHack80x = false;
        public static bool FlyHack50x = false;
        public static bool ClimbUpV2Enabled = false;
        public static bool TeleportAnywhere = false;
        public static bool directteleport = false;
        public static bool teleportmap = false;

        internal static float teliportwallDistance = 0.9f;  // Distance per burst
        internal static int teliportwallDelay = 10;
        internal static int TeleportWallKey = 0;

        public static bool UndergroundGlideEnabled = false;
        public static int UndergroundGlideKey = 0;

        public static float UndergroundDepth = 2.02f;
        public static bool AimbotRageSafe = false; // Add this to config
        public static bool GameTimerEnabled = false;
        // Underwalk Settings
        public static bool UnderwalkEnabled = false;
        public static int UnderwalkKey = 0;  // 0 = not set by default
        public static float UnderwalkDepth = 8f;  // Adjustable depth

        // ===== WHITELIST SETTINGS =====
        public static string ApiUrl = "http://2.56.246.128:30268/check/";
        public static string UserUID = "";
        public static bool IsWhitelisted = false;

        internal static bool sound = false;
        public static void Notif()
        {


            if (!sound)
            {
                // Replace "YourNamespace.YourMP3File.mp3" with the correct namespace and file name
                Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Client.clicksound.wav");

                if (stream != null)
                {
                    using (SoundPlayer player = new SoundPlayer(stream))
                    {
                        player.Play();
                    }
                }
                else
                {

                }
            }

            else
            {


            }
        }

    }
    public enum TargetingMode
    {
        ClosestToCrosshair,
        Target360,
        ClosestToPlayer,
        LowestHealth,
    }
    public enum AimBotType
    {
        Rage,
        Visible,
        Silent360,
        SilentLite,

    }
    public enum LinePosition
    {
        Top,
        Center,
        Bottom
    }
   
}

