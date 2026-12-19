using Hexa.NET.ImGui;

namespace UiLib
{
    //
    // Just a very thin veneer over ImGuiKey 
    //
    public enum UiKey
    {
        //
        // Summary:
        //     To be documented.
        None = 0,
        //
        // Summary:
        //     First valid key value (other than 0)
        NamedKeyBegin = 512,
        //
        // Summary:
        //     == ImGuiKey_NamedKey_BEGIN
        Tab = 512,
        //
        // Summary:
        //     To be documented.
        LeftArrow = 513,
        //
        // Summary:
        //     To be documented.
        RightArrow = 514,
        //
        // Summary:
        //     To be documented.
        UpArrow = 515,
        //
        // Summary:
        //     To be documented.
        DownArrow = 516,
        //
        // Summary:
        //     To be documented.
        PageUp = 517,
        //
        // Summary:
        //     To be documented.
        PageDown = 518,
        //
        // Summary:
        //     To be documented.
        Home = 519,
        //
        // Summary:
        //     To be documented.
        End = 520,
        //
        // Summary:
        //     To be documented.
        Insert = 521,
        //
        // Summary:
        //     To be documented.
        Delete = 522,
        //
        // Summary:
        //     To be documented.
        Backspace = 523,
        //
        // Summary:
        //     To be documented.
        Space = 524,
        //
        // Summary:
        //     To be documented.
        Enter = 525,
        //
        // Summary:
        //     To be documented.
        Escape = 526,
        //
        // Summary:
        //     To be documented.
        LeftCtrl = 527,
        //
        // Summary:
        //     To be documented.
        LeftShift = 528,
        //
        // Summary:
        //     To be documented.
        LeftAlt = 529,
        //
        // Summary:
        //     Also see ImGuiMod_Ctrl, ImGuiMod_Shift, ImGuiMod_Alt, ImGuiMod_Super below!
        LeftSuper = 530,
        //
        // Summary:
        //     To be documented.
        RightCtrl = 531,
        //
        // Summary:
        //     To be documented.
        RightShift = 532,
        //
        // Summary:
        //     To be documented.
        RightAlt = 533,
        //
        // Summary:
        //     To be documented.
        RightSuper = 534,
        //
        // Summary:
        //     To be documented.
        Menu = 535,
        //
        // Summary:
        //     To be documented.
        Key0 = 536,
        //
        // Summary:
        //     To be documented.
        Key1 = 537,
        //
        // Summary:
        //     To be documented.
        Key2 = 538,
        //
        // Summary:
        //     To be documented.
        Key3 = 539,
        //
        // Summary:
        //     To be documented.
        Key4 = 540,
        //
        // Summary:
        //     To be documented.
        Key5 = 541,
        //
        // Summary:
        //     To be documented.
        Key6 = 542,
        //
        // Summary:
        //     To be documented.
        Key7 = 543,
        //
        // Summary:
        //     To be documented.
        Key8 = 544,
        //
        // Summary:
        //     To be documented.
        Key9 = 545,
        //
        // Summary:
        //     To be documented.
        A = 546,
        //
        // Summary:
        //     To be documented.
        B = 547,
        //
        // Summary:
        //     To be documented.
        C = 548,
        //
        // Summary:
        //     To be documented.
        D = 549,
        //
        // Summary:
        //     To be documented.
        E = 550,
        //
        // Summary:
        //     To be documented.
        F = 551,
        //
        // Summary:
        //     To be documented.
        G = 552,
        //
        // Summary:
        //     To be documented.
        H = 553,
        //
        // Summary:
        //     To be documented.
        I = 554,
        //
        // Summary:
        //     To be documented.
        J = 555,
        //
        // Summary:
        //     To be documented.
        K = 556,
        //
        // Summary:
        //     To be documented.
        L = 557,
        //
        // Summary:
        //     To be documented.
        M = 558,
        //
        // Summary:
        //     To be documented.
        N = 559,
        //
        // Summary:
        //     To be documented.
        O = 560,
        //
        // Summary:
        //     To be documented.
        P = 561,
        //
        // Summary:
        //     To be documented.
        Q = 562,
        //
        // Summary:
        //     To be documented.
        R = 563,
        //
        // Summary:
        //     To be documented.
        S = 564,
        //
        // Summary:
        //     To be documented.
        T = 565,
        //
        // Summary:
        //     To be documented.
        U = 566,
        //
        // Summary:
        //     To be documented.
        V = 567,
        //
        // Summary:
        //     To be documented.
        W = 568,
        //
        // Summary:
        //     To be documented.
        X = 569,
        //
        // Summary:
        //     To be documented.
        Y = 570,
        //
        // Summary:
        //     To be documented.
        Z = 571,
        //
        // Summary:
        //     To be documented.
        F1 = 572,
        //
        // Summary:
        //     To be documented.
        F2 = 573,
        //
        // Summary:
        //     To be documented.
        F3 = 574,
        //
        // Summary:
        //     To be documented.
        F4 = 575,
        //
        // Summary:
        //     To be documented.
        F5 = 576,
        //
        // Summary:
        //     To be documented.
        F6 = 577,
        //
        // Summary:
        //     To be documented.
        F7 = 578,
        //
        // Summary:
        //     To be documented.
        F8 = 579,
        //
        // Summary:
        //     To be documented.
        F9 = 580,
        //
        // Summary:
        //     To be documented.
        F10 = 581,
        //
        // Summary:
        //     To be documented.
        F11 = 582,
        //
        // Summary:
        //     To be documented.
        F12 = 583,
        //
        // Summary:
        //     To be documented.
        F13 = 584,
        //
        // Summary:
        //     To be documented.
        F14 = 585,
        //
        // Summary:
        //     To be documented.
        F15 = 586,
        //
        // Summary:
        //     To be documented.
        F16 = 587,
        //
        // Summary:
        //     To be documented.
        F17 = 588,
        //
        // Summary:
        //     To be documented.
        F18 = 589,
        //
        // Summary:
        //     To be documented.
        F19 = 590,
        //
        // Summary:
        //     To be documented.
        F20 = 591,
        //
        // Summary:
        //     To be documented.
        F21 = 592,
        //
        // Summary:
        //     To be documented.
        F22 = 593,
        //
        // Summary:
        //     To be documented.
        F23 = 594,
        //
        // Summary:
        //     To be documented.
        F24 = 595,
        //
        // Summary:
        //     '
        Apostrophe = 596,
        //
        // Summary:
        //     ,
        Comma = 597,
        //
        // Summary:
        //     -
        Minus = 598,
        //
        // Summary:
        //     .
        Period = 599,
        Slash = 600,
        //
        // Summary:
        //     ;
        Semicolon = 601,
        //
        // Summary:
        //     =
        Equal = 602,
        //
        // Summary:
        //     [
        LeftBracket = 603,
        //
        // Summary:
        //     \ (this text inhibit multiline comment caused by backslash)
        Backslash = 604,
        //
        // Summary:
        //     ]
        RightBracket = 605,
        //
        // Summary:
        //     `
        GraveAccent = 606,
        //
        // Summary:
        //     To be documented.
        CapsLock = 607,
        //
        // Summary:
        //     To be documented.
        ScrollLock = 608,
        //
        // Summary:
        //     To be documented.
        NumLock = 609,
        //
        // Summary:
        //     To be documented.
        PrintScreen = 610,
        //
        // Summary:
        //     To be documented.
        Pause = 611,
        //
        // Summary:
        //     To be documented.
        Keypad0 = 612,
        //
        // Summary:
        //     To be documented.
        Keypad1 = 613,
        //
        // Summary:
        //     To be documented.
        Keypad2 = 614,
        //
        // Summary:
        //     To be documented.
        Keypad3 = 615,
        //
        // Summary:
        //     To be documented.
        Keypad4 = 616,
        //
        // Summary:
        //     To be documented.
        Keypad5 = 617,
        //
        // Summary:
        //     To be documented.
        Keypad6 = 618,
        //
        // Summary:
        //     To be documented.
        Keypad7 = 619,
        //
        // Summary:
        //     To be documented.
        Keypad8 = 620,
        //
        // Summary:
        //     To be documented.
        Keypad9 = 621,
        //
        // Summary:
        //     To be documented.
        KeypadDecimal = 622,
        //
        // Summary:
        //     To be documented.
        KeypadDivide = 623,
        //
        // Summary:
        //     To be documented.
        KeypadMultiply = 624,
        //
        // Summary:
        //     To be documented.
        KeypadSubtract = 625,
        //
        // Summary:
        //     To be documented.
        KeypadAdd = 626,
        //
        // Summary:
        //     To be documented.
        KeypadEnter = 627,
        //
        // Summary:
        //     To be documented.
        KeypadEqual = 628,
        //
        // Summary:
        //     Available on some keyboardmouses. Often referred as "Browser Back"
        AppBack = 629,
        //
        // Summary:
        //     To be documented.
        AppForward = 630,
        //
        // Summary:
        //     Non-US backslash.
        Oem102 = 631,
        //
        // Summary:
        //     Menu | + | Options |
        GamepadStart = 632,
        //
        // Summary:
        //     View | - | Share |
        GamepadBack = 633,
        //
        // Summary:
        //     X | Y | Square | Toggle Menu. Hold for Windowing mode (FocusMoveResize windows)
        GamepadFaceLeft = 634,
        //
        // Summary:
        //     B | A | Circle | Cancel Close Exit
        GamepadFaceRight = 635,
        //
        // Summary:
        //     Y | X | Triangle | Open Context Menu
        GamepadFaceUp = 636,
        //
        // Summary:
        //     A | B | Cross | Activate Open Toggle. Hold for 0.60f to Activate in Text Input
        //     mode (e.g. wired to an on-screen keyboard).
        GamepadFaceDown = 637,
        //
        // Summary:
        //     D-pad Left | " | " | Move Tweak Resize Window (in Windowing mode)
        GamepadDpadLeft = 638,
        //
        // Summary:
        //     D-pad Right | " | " | Move Tweak Resize Window (in Windowing mode)
        GamepadDpadRight = 639,
        //
        // Summary:
        //     D-pad Up | " | " | Move Tweak Resize Window (in Windowing mode)
        GamepadDpadUp = 640,
        //
        // Summary:
        //     D-pad Down | " | " | Move Tweak Resize Window (in Windowing mode)
        GamepadDpadDown = 641,
        //
        // Summary:
        //     L Bumper | L | L1 | Tweak Slower Focus Previous (in Windowing mode)
        GamepadL1 = 642,
        //
        // Summary:
        //     R Bumper | R | R1 | Tweak Faster Focus Next (in Windowing mode)
        GamepadR1 = 643,
        //
        // Summary:
        //     L Trigger | ZL | L2 | [Analog]
        GamepadL2 = 644,
        //
        // Summary:
        //     R Trigger | ZR | R2 | [Analog]
        GamepadR2 = 645,
        //
        // Summary:
        //     L Stick | L3 | L3 |
        GamepadL3 = 646,
        //
        // Summary:
        //     R Stick | R3 | R3 |
        GamepadR3 = 647,
        //
        // Summary:
        //     | | | [Analog] Move Window (in Windowing mode)
        GamepadLStickLeft = 648,
        //
        // Summary:
        //     | | | [Analog] Move Window (in Windowing mode)
        GamepadLStickRight = 649,
        //
        // Summary:
        //     | | | [Analog] Move Window (in Windowing mode)
        GamepadLStickUp = 650,
        //
        // Summary:
        //     | | | [Analog] Move Window (in Windowing mode)
        GamepadLStickDown = 651,
        //
        // Summary:
        //     | | | [Analog]
        GamepadRStickLeft = 652,
        //
        // Summary:
        //     | | | [Analog]
        GamepadRStickRight = 653,
        //
        // Summary:
        //     | | | [Analog]
        GamepadRStickUp = 654,
        //
        // Summary:
        //     | | | [Analog]
        GamepadRStickDown = 655,
        //
        // Summary:
        //     To be documented.
        MouseLeft = 656,
        //
        // Summary:
        //     To be documented.
        MouseRight = 657,
        //
        // Summary:
        //     To be documented.
        MouseMiddle = 658,
        //
        // Summary:
        //     To be documented.
        MouseX1 = 659,
        //
        // Summary:
        //     To be documented.
        MouseX2 = 660,
        //
        // Summary:
        //     To be documented.
        MouseWheelX = 661,
        //
        // Summary:
        //     To be documented.
        MouseWheelY = 662,
        //
        // Summary:
        //     To be documented.
        ReservedForModCtrl = 663,
        //
        // Summary:
        //     To be documented.
        ReservedForModShift = 664,
        //
        // Summary:
        //     To be documented.
        ReservedForModAlt = 665,
        //
        // Summary:
        //     To be documented.
        ReservedForModSuper = 666,
        //
        // Summary:
        //     To be documented.
        NamedKeyEnd = 667,
        //
        // Summary:
        //     To be documented.
        NamedKeyCount = 155,
        //
        // Summary:
        //     To be documented.
        ModNone = 0,
        //
        // Summary:
        //     Ctrl (non-macOS), Cmd (macOS)
        ModCtrl = 4096,
        //
        // Summary:
        //     Shift
        ModShift = 8192,
        //
        // Summary:
        //     OptionMenu
        ModAlt = 16384,
        //
        // Summary:
        //     WindowsSuper (non-macOS), Ctrl (macOS)
        ModSuper = 32768,
        //
        // Summary:
        //     4-bits
        ModMask = 61440
    }

    public enum UiMouseButton
    {
        Left = 0,
        Right = 1,
        Middle = 2,
    }

    public enum UiMouseCursor
    {
        //
        // Summary:
        //     To be documented.
        None = -1,
        //
        // Summary:
        //     To be documented.
        Arrow,
        //
        // Summary:
        //     When hovering over InputText, etc.
        TextInput,
        //
        // Summary:
        //     (Unused by Dear ImGui functions)
        ResizeAll,
        //
        // Summary:
        //     When hovering over a horizontal border
        ResizeNs,
        //
        // Summary:
        //     When hovering over a vertical border or a column
        ResizeEw,
        //
        // Summary:
        //     When hovering over the bottom-left corner of a window
        ResizeNesw,
        //
        // Summary:
        //     When hovering over the bottom-right corner of a window
        ResizeNwse,
        //
        // Summary:
        //     (Unused by Dear ImGui functions. Use for e.g. hyperlinks)
        Hand,
        //
        // Summary:
        //     When waiting for something to processload.
        Wait,
        //
        // Summary:
        //     When waiting for something to processload, but application is still interactive.
        Progress,
        //
        // Summary:
        //     When hovering something with disallowed interaction. Usually a crossed circle.
        NotAllowed,
        //
        // Summary:
        //     To be documented.
        Count
    }
}
