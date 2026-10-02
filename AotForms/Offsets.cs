namespace AotForms
{
    internal static class Offsets
    {
        internal static uint Il2Cpp;
        internal static uint InitBase = 0xA342EFC;
        internal static uint StaticClass = 0x5C;

        // Game/Match
        internal static uint CurrentMatch = 0x50;
        internal static uint MatchStatus = 0x8C;
        internal static uint LocalPlayer = 0x94;
        internal static uint DictionaryEntities = 0x68;

        // Player
        internal static uint Player_IsDead = 0x50;
        internal static uint Player_Name = 0x31C;
        internal static uint Player_Data = 0x48;
        internal static uint Player_ShadowBase = 0x1A60;
        internal static uint XPose = 0x78;
        internal static uint IsClientBot = 0x324;
        internal static uint PlayerID = 0x268;
        internal static uint BaseProfileInfo = 0x18CC;


        // Avatar
        internal static uint Avatar = 0xA8;               //  0xA0
        internal static uint AvatarManager = 0x504;       //  0x4C4
        internal static uint Avatar_Data = 0x14;
        internal static uint Avatar_Data_IsTeam = 0x59;
        internal static uint Avatar_IsVisible = 0x95;

        // Camera
        internal static uint FollowCamera = 0x494;        //  0x454
        internal static uint Camera = 0x18;
        internal static uint MainCameraTransform = 0x28C; //  0x254
        internal static uint ViewMatrix = 0xE8;
        internal static uint AimRotation = 0x440;         //  0x404

        // Observer
        internal static uint CurrentObserver = 0xB4;
        internal static uint ObserverPlayer = 0x28;

        // Aim
        internal static uint AimbotVisible = 0x4E8;       //  0x4a8

        // Silent Aim
        internal static uint sAim1 = 0x540;               //  0x544
        internal static uint sAim2 = 0x978;               //  0x948
        internal static uint sAim3 = 0x38;
        internal static uint sAim4 = 0x2C;
        internal static uint SientAim = 0x32c;

        // Weapon
        internal static uint Weapon = 0x434;              //  0x3f8
        internal static uint WeaponData = 0x58;
        internal static uint WeaponInfo = 0x950;
        internal static uint WeaponRecoil = 0xC;
        internal static uint WeaponName = 0x38;
        internal static uint WeaponID = 0x14;
        internal static uint WeaponOnHand = 0x54;
        internal static uint CombineWeaponOnHand = 0x58;
        internal static uint IsCombineWeapon = 0xD8;
        internal static uint UnkPlayerWeaponInfoClass = 0x4A8;
        internal static uint IS_FIRING = 0x58C;
        internal static uint LastAimingInfoFromWeapon = 0x978;
        internal static uint StartPosition = 0x38;
        internal static uint RayDir = 0x2C;
        internal static uint LockedAimingCollider = 0x54;

        // Profile Info
        internal static uint ProfileInfo = 0x18CC;
        internal static uint Profile_Streak = 0x1A4;
        internal static uint Profile_Level = 0x14;
        internal static uint Profile_UID = 0x8;

        internal static uint pomba = 0x4E0;
        internal static uint weaponinfo = 0x950;

        internal static uint PlayerAttributes = 0x4BC;    //  0x4C0
        internal static uint LocalPlayerAttributes = 0x500;
        internal static uint NoReload = 0xC1;
        internal static uint InSnowSlideWayDashing = 0x15E8;

        // Speed Internal
        internal static uint GameTimer = 0x10;
        internal static uint FixedDeltaTime = 0x24;
        internal static uint ShadowState = 0x1A60;
        internal static uint setposition = 0x60;
        internal static uint SimulationTimer =0x20;

        // UI/Map
        internal static uint m_UIScene = 0x8;
        internal static uint m_BigMapCtrl = 0x240;
        internal static uint m_MapContentCtrl = 0x5C;
        internal static uint m_LocalMapMarkController = 0x94;
        internal static uint m_pos = 0x60;
        internal static uint bullet_hit = 0x2C;

        internal static uint CurrentId = 0x60;
        internal static uint CurrentMode = 0xB4;
        internal static uint StartedFlag = 0x159;
        internal static uint RankingType_CS = 6;


        // AntiHack TypeInfo
        internal static class AntiHackTypeInfo
        {
            internal static uint MFHPGMELLCC = 0xA9A02B8;
            internal static uint PCNABJAFBDO = 0xA9A0338;
        }

        // AntiHack Part 1 (MFHPGMELLCC)
        internal static class AntiHack1
        {
            internal static uint OFILJKNCLPL = 0x00;
            internal static uint EIEICOFJAGK = 0x04;
            internal static uint DNNFOOGPFHO = 0x08;
            internal static uint IHFAKODFHLN = 0x0C;
            internal static uint GFABLDLLFLC = 0x10;
            internal static uint MFAHGKBMEJA = 0x14;
            internal static uint CKIPBOCGEAD = 0x18;
            internal static uint HACPJJINDHE = 0x1C;
            internal static uint NBGNNKGCEOH = 0x20;
            internal static uint BEIAIGMGKAI = 0x24;
            internal static uint LEPELCKMEOJ = 0x28;
            internal static uint JOKOCAOBHIH = 0x2C;
            internal static uint PHEEFAHAHFE = 0x30;
            internal static uint IBJJDBEJMLD = 0x31;
            internal static uint CAANLIGMMKP = 0x32;
            internal static uint KIBPPIFNAKC = 0x33;
            internal static uint GPANAPICKMA = 0x34;
            internal static uint EHEJDNLIKPJ = 0x38;
            internal static uint IKNJCAGCGDL = 0x3C;
            internal static uint ANFAMBFAHHB = 0x40;
            internal static uint HDJALNKOBJM = 0x41;
        }

        // AntiHack Part 2 (PCNABJAFBDO)
        internal static class AntiHack2
        {
            internal static uint FJPIDPLAOLB = 0x00;
            internal static uint EFCGJFLJAEL = 0x01;
            internal static uint PEEKMAIOKOM = 0x04;
            internal static uint ENONCFFMNLC = 0x08;
            internal static uint JLGIMNGKGLG = 0x0C;
            internal static uint KELKEEMEPBN = 0x10;
            internal static uint FBCIKEOBPLO = 0x18;
            internal static uint IPACBPHKMJM = 0x20;
            internal static uint FFLECAGEMBI = 0x24;
            internal static uint PDFHIFNOMAB = 0x28;
            internal static uint CLIHDHKHLKC = 0x30;
            internal static uint PC_HACPJJINDHE = 0x34;
            internal static uint PC_NBGNNKGCEOH = 0x38;
            internal static uint IOHDGCLENAN = 0x3C;
            internal static uint FFMCFIAGADG = 0x3D;
            internal static uint LIFMGNBIDPM = 0x3E;
            internal static uint IMCKFEHELJK = 0x3F;
            internal static uint PKHIBFONEOB = 0x40;
            internal static uint PMEJNLOMNHB = 0x44;
            internal static uint MKJMCGALJDK = 0x48;
            internal static uint MNAHMKDJCEE = 0x4C;
        }
    }

}
