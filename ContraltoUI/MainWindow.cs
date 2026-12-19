using Contralto;
using Contralto.Display;
using Contralto.IO;
using Hexa.NET.ImGui;
using Hexa.NET.SDL3;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using UiLib;

namespace ContraltoUI
{
    /// <summary>
    /// TODO: make this inherit from WindowBase, move root subwindow handling out of Ui?
    /// </summary>
    public class MainWindow : IAltoDisplay
    {
        public MainWindow(AltoSystem system)
        {
            BuildKeyMap();

            _system = system;
            _system.AttachDisplay(this);
            _system.LoadDiabloDrive(0, "f:\\software\\xerox\\alto\\diags.dsk", false);
            _system.Controller.StartExecution();

            _frameTimer = new HighResolutionTimer(16.6666666f);
            _frameTimer.Start();

            _debugger = new Debugger(_system);
        }

        public void Show()
        {
            Ui.Start("Contralto 2.0", 
                new Vector2(608,864),   // TODO: calculate this based on actual imgui metrics
                OnInitialize, 
                OnRender, 
                OnKey, 
                OnMouseMove, 
                OnMouseButton, 
                OnMenu);

            // TODO: does this belong here?
            _system.Controller.StopExecution();
        }

        public void DrawCursorWord(int scanline, int xOffset, bool whiteOnBlack, ushort cursorWord)
        {
            int address = scanline * 76 + xOffset / 8;

            //
            // Grab the 32 bits straddling the cursor from the display buffer
            // so we can merge the 16 cursor bits in.
            //
            UInt32 displayWord = (UInt32)((_1bppDisplayBuffer[address] << 24) |
                                        (_1bppDisplayBuffer[address + 1] << 16) |
                                        (_1bppDisplayBuffer[address + 2] << 8) |
                                        _1bppDisplayBuffer[address + 3]);

            // Slide the cursor word to the proper X position
            UInt32 adjustedCursorWord = (UInt32)(cursorWord << (16 - (xOffset % 8)));

            if (!whiteOnBlack)
            {
                displayWord &= ~adjustedCursorWord;
            }
            else
            {
                displayWord |= adjustedCursorWord;
            }

            _1bppDisplayBuffer[address] = (byte)(displayWord >> 24);
            _1bppDisplayBuffer[address + 1] = (byte)(displayWord >> 16);
            _1bppDisplayBuffer[address + 2] = (byte)(displayWord >> 8);
            _1bppDisplayBuffer[address + 3] = (byte)(displayWord);
        }

        public void DrawDisplayWord(int scanline, int wordOffset, ushort dataWord, bool lowRes)
        {
            // TODO: rewrite this to be as efficient as possible for creating the output texture data
            if (lowRes)
            {
                // Low resolution; double up pixels.
                int address = scanline * 76 + wordOffset * 4;

                if (address > _1bppDisplayBuffer.Length)
                {
                    throw new InvalidOperationException("Display word address is out of bounds.");
                }

                UInt32 stretched = StretchWord(dataWord);

                _1bppDisplayBuffer[address] = (byte)(stretched >> 24);
                _1bppDisplayBuffer[address + 1] = (byte)(stretched >> 16);
                _1bppDisplayBuffer[address + 2] = (byte)(stretched >> 8);
                _1bppDisplayBuffer[address + 3] = (byte)(stretched);
            }
            else
            {
                int address = scanline * 76 + wordOffset * 2;

                if (address > _1bppDisplayBuffer.Length)
                {
                    throw new InvalidOperationException("Display word address is out of bounds.");
                }

                _1bppDisplayBuffer[address] = (byte)(dataWord >> 8);
                _1bppDisplayBuffer[address + 1] = (byte)(dataWord);
            }

        }

        /// <summary>
        /// "Stretches" a 16 bit word into a 32-bit word (for low-res display purposes).
        /// </summary>
        /// <param name="word"></param>
        /// <returns></returns>
        private UInt32 StretchWord(ushort word)
        {
            UInt32 stretched = 0;

            for (int i = 0x8000, j = 15; j >= 0; i = i >> 1, j--)
            {
                uint bit = (uint)(word & i) >> j;

                stretched |= (bit << (j * 2 + 1));
                stretched |= (bit << (j * 2));
            }

            return stretched;
        }

        /// <summary>
        /// Transmogrify 1bpp display buffer to 32-bits.
        /// </summary>
        private void ExpandBitmapToARGB()
        {
            int rgbIndex = 0;

            for (int i = 0; i < _displayBits.Length / 32; i++)
            {
                byte b = _1bppDisplayBuffer[i];
                for (int bit = 7; bit >= 0; bit--)
                {
                    uint color = (b & (1 << bit)) == 0 ? _offPixelNormal : _litPixelNormal;

                    _displayBits[rgbIndex++] = (byte)(color >> 24);
                    _displayBits[rgbIndex++] = (byte)(color >> 16);
                    _displayBits[rgbIndex++] = (byte)(color >> 8);
                    _displayBits[rgbIndex++] = (byte)(color >> 0);
                }
            }
        }


        public void Render()
        {
            // TODO: should we synchronize the ImGui frame with the Alto frame
            // while the Alto is running to prevent tearing?  Do double-buffering?
            // How do we deal with UI responsiveness if emulation can't reach a reasonable framerate?
            // Do we care?
            if (_system.Configuration.ThrottleSpeed)
            {
                _frameTimer.Wait();
            }
        }

        private void OnInitialize()
        {
            _startTime = DateTime.Now;
        }

        private void OnKey(UiKey key, bool pressed)
        {
            if (_altoKeyMap.ContainsKey(key))
            {
                AltoKey altoKey = _altoKeyMap[key];
                if (pressed)
                {
                    _system.Keyboard.KeyDown(altoKey);
                }
                else
                {
                    _system.Keyboard.KeyUp(altoKey);
                }
            }

            if (_keysetMap.ContainsKey(key))
            {
                AltoKeysetKey keysetKey = _keysetMap[key];
                if (pressed)
                {
                    _system.MouseAndKeyset.KeysetDown(keysetKey);
                }
                else
                {
                    _system.MouseAndKeyset.KeysetUp(keysetKey);
                }
            }
        }

        private void OnMouseMove(Vector2 position)
        {
            bool flowControl = IsPointOnscreen(position);
            if (!flowControl)
            {
                return;
            }

            _system.MouseAndKeyset.MouseMoveAbsolute((int)position.X, (int)position.Y);
        }
        

        private void OnMouseButton(UiMouseButton button, bool down)
        {
            AltoMouseButton altoButton;

            switch (button)
            {
                case UiMouseButton.Left:
                    altoButton = AltoMouseButton.Left;
                    break;

                case UiMouseButton.Middle:
                    altoButton = AltoMouseButton.Middle;
                    break;

                case UiMouseButton.Right:
                    altoButton = AltoMouseButton.Right;
                    break;

                default:
                    throw new InvalidOperationException("Invalid mouse button value");
            }

            if (down)
            {
                _system.MouseAndKeyset.MouseDown(altoButton);
            }
            else
            {
                _system.MouseAndKeyset.MouseUp(altoButton);
            }
        }

        private void OnRender()
        {
            _frameCounter++;

            double fps = _frameCounter / (DateTime.Now - _startTime).TotalSeconds;

            // Main window (borderless, fills main client window.)
            //_altoWindow.Render();
            Ui.BeginBorderless("Alto", Vector2.Zero, true);
            {
                bool menuOpen = RenderMenu();
                if (Ui.BeginChild("AltoDisplay")) //, size))
                {
                    Vector2 altoDisplayOffset = RenderDisplay();
                    RenderStatusBar();

                    if (!Ui.IsSubWindowOpen())
                    {
                        // TODO: disable keyboard/mouse polling when menus/dialogs are active,
                        //       so the alto doesn't get inputs
                        // need to be able to query mouse pos independently from poll()
                        // Refresh keyboard/mouse stuff for use in feeding the emulator inputs
                        Ui.PollKeyboard();
                        Ui.PollMouse(altoDisplayOffset);
                    }

                    Ui.EndChild();
                }

                RenderDebugger();
            }
            Ui.End();
        }

        private bool RenderMenu()
        {
            bool menuOpen = false;
            if (Ui.BeginMenuBar())
            {
                if (Ui.BeginMenu("File"))
                {
                    menuOpen = true;
                    for (int i = 0; i < 2; i++)
                    {
                        int driveNumber = i;    // need this for proper capture in lambdas

                        if (Ui.BeginMenu($"Diablo Drive {i}"))
                        {
                            if (Ui.AddMenuItem("Load..."))
                            {
                                // TODO: pull dir from prefs and/or last pack loaded
                                string startDir = Directory.GetCurrentDirectory();
                                FileDialog dialog = new FileDialog(
                                    FileDialogType.Open,
                                    $"Select image for Diablo drive {i}",
                                    startDir,
                                    new FileTypeEntry[]
                                    {
                                        new FileTypeEntry
                                        {
                                            Description = "Diablo 31 Images",
                                            Wildcard = "*.dsk"
                                        },
                                        new FileTypeEntry
                                        {
                                            Description = "Diablo 44 Images",
                                            Wildcard = "*.dsk44"
                                        }
                                    },
                                    selected =>
                                    {
                                        bool wasRunning = _system.Controller.IsRunning;
                                        _system.Controller.StopExecution();
                                        _system.LoadDiabloDrive(driveNumber, selected, false);
                                        if (wasRunning)
                                        {
                                            _system.Controller.StartExecution();
                                        }
                                    }
                                    );

                                dialog.Open();
                                Ui.AddSubWindow(dialog);
                            }

                            bool driveIsLoaded = _system.DiskController.Drives[i].IsLoaded;
                            string packName = driveIsLoaded ? _system.DiskController.Drives[i].Pack.PackName : "<No image loaded>";
                            Ui.BeginDisabled(!driveIsLoaded);
                            if (Ui.AddMenuItem("Unload..."))
                            {
                                // TODO: factor this logic out
                                bool wasRunning = _system.Controller.IsRunning;
                                _system.Controller.StopExecution();
                                _system.UnloadDiabloDrive(driveNumber, true);
                                if (wasRunning)
                                {
                                    _system.Controller.StartExecution();
                                }
                            }
                            Ui.EndDisabled();

                            if (Ui.AddMenuItem("New..."))
                            {

                            }

                            Ui.BeginDisabled(true);
                            Ui.Text(packName);
                            Ui.EndDisabled();

                            Ui.EndMenu();
                        }

                    }

                    if (Ui.BeginMenu($"Trident Drives"))
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            if (Ui.BeginMenu($"Trident Drive {i}"))
                            {
                                if (Ui.AddMenuItem("Load..."))
                                {
                                    // load
                                }

                                if (Ui.AddMenuItem("Unload..."))
                                {
                                    // unload
                                }

                                if (Ui.AddMenuItem("New..."))
                                {

                                }

                                Ui.Text("Placeholder");

                                Ui.EndMenu();
                            }
                        }
                        Ui.EndMenu();
                    }

                    if (Ui.AddMenuItem("Exit"))
                    {
                        Ui.Shutdown();
                    }

                    Ui.EndMenu();
                }

                if (Ui.BeginMenu("System"))
                {
                    menuOpen = true;
                    bool systemRunning = _system.Controller.IsRunning;
                    if (Ui.AddMenuItem(systemRunning ? "Reset" : "Start", systemRunning ? "Ctrl+Alt+R" : "Ctrl+Alt+S"))
                    {
                        if (systemRunning)
                        {
                            _system.Controller.Reset(AlternateBootType.None);
                        }
                        else
                        {
                            _system.Controller.StartExecution();
                        }
                    }

                    if (Ui.AddMenuItem(systemRunning ? "Restart with Alternate Boot" : "Start with Alternate Boot"))
                    {
                        _system.Controller.Reset(_system.Configuration.AlternateBootType);
                    }

                    if (Ui.BeginMenu("Debugger"))
                    {
                        if (Ui.AddMenuItem("Processor"))
                        {
                            _showDebugger = true;
                        }

                        if (Ui.AddMenuItem("Microcode"))
                        {
                            // do that
                        }

                        if (Ui.AddMenuItem("Memory"))
                        {
                            // do that
                        }

                        if (Ui.AddMenuItem("Devices"))
                        {
                            // that too
                        }

                        // TODO: make conditional on build
                        if (Ui.AddMenuItem("ImGui"))
                        {
                            _showImGuiDebugWindow = !_showImGuiDebugWindow;
                        }

                        Ui.EndMenu();
                    }

                    if (Ui.AddMenuItem("Configuration..."))
                    {
                        ConfigurationWindow configWindow = new ConfigurationWindow(_system.Configuration);
                        configWindow.Open();
                        Ui.AddSubWindow(configWindow);
                    }

                    Ui.EndMenu();
                }

                if (Ui.BeginMenu("Help"))
                {
                    menuOpen = true;
                    if (Ui.AddMenuItem("About..."))
                    {
                        AboutDialog dialog = new AboutDialog();
                        dialog.Open();
                        Ui.AddSubWindow(dialog);
                    }
                    Ui.EndMenu();
                }


                Ui.EndMenuBar();
            }

            return menuOpen;
        }

        private Vector2 RenderDisplay()
        {
            ExpandBitmapToARGB();
            Vector2 altoDisplayOffset = ImGui.GetCursorPos();

            Ui.Image(_displayBits, new Vector2(ALTO_DISPLAY_WIDTH, ALTO_DISPLAY_HEIGHT));
            if (Ui.IsItemHovered())
            {
                Ui.SetMouseCursor(UiMouseCursor.None);
            }

            return altoDisplayOffset;
        }

        private void RenderStatusBar()
        {
            string rw = _system.DiskController.LastDiskActivity.ToString();
            Ui.BeginGroup();
            Ui.Text($"{rw} | ");
            Ui.SameLine();
            Ui.Text($"Alto {(_system.Controller.IsRunning ? "running" : "stopped")} | ");
            Ui.EndGroup();
        }

        private void RenderDebugger()
        {
            if (!_showDebugger)
            {
                return;
            }

            // TODO: calculate these numbers how
            Ui.SetMainWindowSize(1280, 864);

            Ui.SameLine();
            _debugger.Render();
        }

        private void OnMenu()
        {

        }

        private void BuildKeyMap()
        {
            _keysetMap = new Dictionary<UiKey, AltoKeysetKey>() { 
                // Map the 5 keyset keys to F5-F9.
                { UiKey.F5, AltoKeysetKey.Keyset0},
                { UiKey.F6, AltoKeysetKey.Keyset1},
                { UiKey.F7, AltoKeysetKey.Keyset2},
                { UiKey.F8, AltoKeysetKey.Keyset3},
                { UiKey.F9, AltoKeysetKey.Keyset4},
            };

            _altoKeyMap = new Dictionary<UiKey, AltoKey> {
                { UiKey.A, AltoKey.A },
                { UiKey.B, AltoKey.B},
                { UiKey.C, AltoKey.C},
                { UiKey.D, AltoKey.D},
                { UiKey.E, AltoKey.E},
                { UiKey.F, AltoKey.F},
                { UiKey.G, AltoKey.G},
                { UiKey.H, AltoKey.H},
                { UiKey.I, AltoKey.I},
                { UiKey.J, AltoKey.J},
                { UiKey.K, AltoKey.K},
                { UiKey.L, AltoKey.L},
                { UiKey.M, AltoKey.M},
                { UiKey.N, AltoKey.N},
                { UiKey.O, AltoKey.O},
                { UiKey.P, AltoKey.P},
                { UiKey.Q, AltoKey.Q},
                { UiKey.R, AltoKey.R},
                { UiKey.S, AltoKey.S},
                { UiKey.T, AltoKey.T},
                { UiKey.U, AltoKey.U},
                { UiKey.V, AltoKey.V},
                { UiKey.W, AltoKey.W},
                { UiKey.X, AltoKey.X},
                { UiKey.Y, AltoKey.Y},
                { UiKey.Z, AltoKey.Z},
                { UiKey.Key0, AltoKey.D0},
                { UiKey.Key1, AltoKey.D1},
                { UiKey.Key2, AltoKey.D2},
                { UiKey.Key3, AltoKey.D3},
                { UiKey.Key4, AltoKey.D4},
                { UiKey.Key5, AltoKey.D5},
                { UiKey.Key6, AltoKey.D6},
                { UiKey.Key7, AltoKey.D7},
                { UiKey.Key8, AltoKey.D8},
                { UiKey.Key9, AltoKey.D9},
                { UiKey.Space, AltoKey.Space},
                { UiKey.Period, AltoKey.Period},
                { UiKey.Comma, AltoKey.Comma},
                { UiKey.Apostrophe, AltoKey.Quote},
                { UiKey.Backslash, AltoKey.BSlash},
                { UiKey.Slash, AltoKey.FSlash},
                { UiKey.Equal, AltoKey.Plus},
                { UiKey.Minus, AltoKey.Minus},
                { UiKey.Escape, AltoKey.ESC},
                { UiKey.Delete, AltoKey.DEL},
                { UiKey.LeftArrow, AltoKey.Arrow},
                { UiKey.LeftShift, AltoKey.LShift},
                { UiKey.RightShift, AltoKey.RShift},
                { UiKey.LeftCtrl, AltoKey.CTRL},
                { UiKey.RightCtrl, AltoKey.CTRL},
                { UiKey.Enter, AltoKey.Return},
                { UiKey.F1, AltoKey.BlankTop},
                { UiKey.F2, AltoKey.BlankMiddle},
                { UiKey.F3, AltoKey.BlankBottom},
                { UiKey.F4, AltoKey.Lock},
                { UiKey.Backspace, AltoKey.BS},
                { UiKey.Tab, AltoKey.TAB},
                { UiKey.Semicolon, AltoKey.Semicolon},
                { UiKey.LeftBracket, AltoKey.LBracket},
                { UiKey.RightBracket, AltoKey.RBracket},
                { UiKey.DownArrow, AltoKey.LF},
            };
        }

        private static bool IsPointOnscreen(Vector2 position)
        {
            if (position.X < 0 || position.X > ALTO_DISPLAY_WIDTH ||
                             position.Y < 0 || position.Y > ALTO_DISPLAY_HEIGHT)
            {
                return false;
            }

            return true;
        }

        private DateTime _startTime;

        private ulong _frameCounter;

        private IUiWindow _altoWindow;

        private AltoSystem _system;

        private const uint ALTO_DISPLAY_WIDTH = 608;    // Actually 606 but 608 here to make it a multiple of 8 bits
        private const uint ALTO_DISPLAY_HEIGHT = 808;


        //
        // Buffer for display pixels.  This is 1bpp, directly written by the Alto.
        //
        private byte[] _1bppDisplayBuffer = new byte[ALTO_DISPLAY_HEIGHT * 76 + 4];       // + 4 (32-bits) to make cursor display logic simpler.
                                                                                          // and 608 pixels wide to make it a multiple of 8 bits.

        // RGBA buffer to be sent to the screen
        private byte[] _displayBits = new byte[ALTO_DISPLAY_WIDTH * ALTO_DISPLAY_HEIGHT * 4];

        // Pixel colors
        //private const uint _litPixelSlow = 0xffdffcff;   // slightly bluish-greenish
        private const uint _litPixelSlow = 0xdffcffff;   // slightly bluish-greenish
        private const uint _offPixelSlow = 0x00000002;   // provides a fakey-phosphor persistence

        private const uint _litPixelNormal = 0xdffcffff;   // slightly bluish-greenish
        private const uint _offPixelNormal = 0x000000ff;

        // Keyboard mapping data
        private Dictionary<UiKey, AltoKey> _altoKeyMap;
        private Dictionary<UiKey, AltoKeysetKey> _keysetMap;

        // window flags
        private static bool _showImGuiDebugWindow;

        private Debugger _debugger;
        private bool _showDebugger;

        private HighResolutionTimer _frameTimer;
    }
}
