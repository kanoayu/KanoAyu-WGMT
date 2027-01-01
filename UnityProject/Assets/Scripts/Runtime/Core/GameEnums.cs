namespace KanoAyuWGMT.Core
{
    public enum GameModeType
    {
        None = 0,
        Story = 1,
        Arcade = 2,
        TimeAttack = 3,
        Options = 4
    }

    public enum ScreenState
    {
        Title = 0,
        StorySelect = 1,
        StoryIntro = 2,
        CarCourseSelect = 3,
        Options = 4,
        Racing = 5,
        Paused = 6,
        Result = 7,
        Customize = 8
    }

    public enum CourseId
    {
        C1Inner = 0,
        C1Outer = 1,
        WanganBayshore = 2
    }

    public enum TuningTier
    {
        Stock = 0,
        Street600 = 1,
        WanganMax840 = 2
    }

    public enum DrivetrainType
    {
        FR = 0,
        AWD = 1,
        MR = 2,
        RR = 3,
        FF = 4
    }

    public enum EngineAudioProfile
    {
        Boxer4 = 0,
        Inline6 = 1,
        Rotary13B = 2,
        Inline4 = 3,
        Exotic = 4
    }

    public enum TransmissionMode
    {
        Automatic = 0,
        Manual = 1
    }

    public enum DifficultyLevel
    {
        Rookie = 0,
        Street = 1,
        Legend = 2
    }

    public enum TrafficDensity
    {
        Off = 0,
        Normal = 1,
        Heavy = 2
    }

    public enum QualityTier
    {
        Performance = 0,
        Balanced = 1,
        Ultra = 2
    }

    public enum AssistState
    {
        Off = 0,
        On = 1
    }

    public enum FullscreenState
    {
        Windowed = 0,
        Fullscreen = 1
    }

    public enum VSyncState
    {
        Off = 0,
        On = 1
    }

    public enum VisibilityState
    {
        Hidden = 0,
        Visible = 1
    }

    public enum LampState
    {
        Dim = 0,
        Lit = 1,
        Flash = 2
    }

    public enum CameraViewMode
    {
        ChaseDynamic = 0,
        ChaseWide = 1,
        BonnetHood = 2,
        BumperSense = 3
    }

    public enum RacePhase
    {
        Garage = 0,
        Countdown = 1,
        Active = 2,
        Finished = 3
    }

    public enum InputActionId
    {
        Throttle = 0,
        Brake = 1,
        SteerLeft = 2,
        SteerRight = 3,
        ShiftUp = 4,
        ShiftDown = 5,
        Handbrake = 6,
        PassFlash = 7,
        CameraSwitch = 8,
        Pause = 9
    }

    public enum InputDeviceKind
    {
        Keyboard = 0,
        Gamepad = 1
    }

    public enum VehicleRole
    {
        Player = 0,
        Rival = 1,
        GaragePreview = 2
    }

    public enum ResultOutcome
    {
        None = 0,
        Victory = 1,
        Defeat = 2,
        NewRecord = 3,
        TimeFinish = 4
    }

    public enum HandlingBalance
    {
        HandlingHG = 0,
        BalancedB = 1,
        DangerousDG = 2
    }

    public enum StartRollMode
    {
        StandingHold = 0,
        RollingHighway = 1
    }

    public enum PlayStyleMode
    {
        Beginner = 0,
        Pro = 1
    }

    public enum AeroKitType
    {
        Stock = 0,
        StreetSpecA = 1,
        WanganSpecB = 2,
        TimeAttackGtC = 3
    }

    public enum WingCustomType
    {
        Stock = 0,
        Wingless = 1,
        CarbonDucktail = 2,
        LowGtWing = 3,
        SwanNeckGt = 4,
        WanganTwinBlade = 5
    }

    public enum HoodCustomType
    {
        StockPaint = 0,
        CarbonWeave = 1,
        VentedCarbon = 2
    }

    public enum WheelColorPreset
    {
        Stock = 0,
        RacingGold = 1,
        WorksBronze = 2,
        Gunmetal = 3,
        PureWhite = 4,
        MatteBlack = 5,
        NeonCyan = 6,
        SakuraPink = 7
    }

    public enum UnderglowType
    {
        Off = 0,
        CyanBlue = 1,
        NeonPurple = 2,
        EmeraldGreen = 3,
        CrimsonRed = 4,
        AmberGold = 5,
        SakuraPink = 6
    }

    public enum GaragePreviewAngle
    {
        FrontQuarter = 0,
        RearQuarter = 1
    }

    public enum DressUpSlot
    {
        AeroKit = 0,
        Wing = 1,
        Hood = 2,
        WheelColor = 3,
        Underglow = 4
    }

    public enum TuneStatKind
    {
        Power = 0,
        Handling = 1
    }
}
