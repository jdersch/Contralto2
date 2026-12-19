using Hexa.NET.ImGui;
using Hexa.NET.ImGui.Backends.SDL3;
using Hexa.NET.SDL3;
using System.Numerics;
using ImSDLEvent = Hexa.NET.ImGui.Backends.SDL3.SDLEvent;
using ImSDLWindow = Hexa.NET.ImGui.Backends.SDL3.SDLWindow;
using SDLWindow = Hexa.NET.SDL3.SDLWindow;
using SDLEvent = Hexa.NET.SDL3.SDLEvent;
using SDLGPUDevice = Hexa.NET.SDL3.SDLGPUDevice;
using ImSDLGPUDevice = Hexa.NET.ImGui.Backends.SDL3.SDLGPUDevice;
using SDLGPUCommandBuffer = Hexa.NET.SDL3.SDLGPUCommandBuffer;
using ImSDLGPUCommandBuffer = Hexa.NET.ImGui.Backends.SDL3.SDLGPUCommandBuffer;
using SDLGPURenderPass = Hexa.NET.SDL3.SDLGPURenderPass;
using ImSDLGPURenderPass = Hexa.NET.ImGui.Backends.SDL3.SDLGPURenderPass;
using System.Text;

namespace UiLib
{
    /// <summary>
    /// Opaque Encapsulation of SDLGPUTexturePtr, that's all
    /// </summary>
    public class Texture
    {
        internal Texture(SDLGPUTexturePtr texture, Vector2 size)
        {
            unsafe
            {
                _texture = texture;
                _size = size;
                ImTextureData _texData = new ImTextureData();

                _texRef = new ImTextureRef(&_texData, new ImTextureID(&texture.Handle));
            }
        }

        internal SDLGPUTexturePtr Tex => _texture;
        internal ImTextureRef TexRef => _texRef;
        internal Vector2 Size => _size;

        private SDLGPUTexturePtr _texture;
        private Vector2 _size;

        //private ImTextureData _texData;

        private ImTextureRef _texRef;

    }
    public unsafe static class Ui
    {
        public delegate void Initialize();
        public delegate void Render();
        public delegate void Menu();

        public delegate void Key(UiKey key, bool down);

        public delegate void MouseMotion(Vector2 m);
        public delegate void MouseButton(UiMouseButton button, bool down);

        public static unsafe void SDLOutputLog(void* userdata, int category, SDLLogPriority pri, byte * message)
        {

        }

        public static void Start(string title, Vector2 size, Initialize initCallback, Render renderCallback, Key keyCallback, MouseMotion mouseMotionCallback, MouseButton mouseButtonCallback, Menu menuCallback)
        {
            _done = false;
            _keyCallback = keyCallback;
            _mouseMotionCallback = mouseMotionCallback;
            _mouseButtonCallback = mouseButtonCallback;

            unsafe
            {
                if (!SDL.Init((uint)(SDLInitFlags.Video | SDLInitFlags.Audio)))
                {
                    Console.WriteLine($"Error: SDL_Init(): {SDL.GetErrorS()}");
                    return;
                }

                SDL.SetLogOutputFunction(SDLOutputLog, null);

                float mainScale = SDL.GetDisplayContentScale(SDL.GetPrimaryDisplay());
                var windowFlags = SDLWindowFlags.Resizable | SDLWindowFlags.Hidden | SDLWindowFlags.HighPixelDensity;
                _window = SDL.CreateWindow(title,
                    (int)(size.X * mainScale), (int)(size.Y * mainScale), (uint)windowFlags);
                if (_window == null)
                {
                    Console.WriteLine($"Error: SDL_CreateWindow(): {SDL.GetErrorS()}");
                    return;
                }

                SDL.SetWindowPosition(_window, (int)SDL.SDL_WINDOWPOS_CENTERED_MASK, (int)SDL.SDL_WINDOWPOS_CENTERED_MASK);
                SDL.ShowWindow(_window);

                _gpuDevice = SDL.CreateGPUDevice(
                    (uint)(SDLGPUShaderFormat.Spirv | SDLGPUShaderFormat.Dxil | SDLGPUShaderFormat.Metallib),
                    true, (byte*)null);
                if (_gpuDevice.IsNull)
                {
                    Console.WriteLine($"Error: SDL_CreateGPUDevice(): {SDL.GetErrorS()}");
                    return;
                }

                if (!SDL.ClaimWindowForGPUDevice(_gpuDevice, _window))
                {
                    Console.WriteLine($"Error: SDL_ClaimWindowForGPUDevice(): {SDL.GetErrorS()}");
                    return;
                }

                // No sense in running things faster than vsync for our purposes.
                SDL.SetGPUSwapchainParameters(_gpuDevice, _window,
                    SDLGPUSwapchainComposition.Sdr, SDLGPUPresentMode.Vsync);

                var ctx = ImGui.CreateContext();
                ImGui.SetCurrentContext(ctx);
                ImGuiIOPtr io = ImGui.GetIO();
                io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard
                                | ImGuiConfigFlags.DockingEnable;

                // I'd like to use viewports but they don't work well on non-windows platforms
                // *and* right now they don't even work well on Windows (likely due to a bug
                // in the Hexa.NET wrappers, but who can say).
                // So no independent windows for us.
                                // | ImGuiConfigFlags.ViewportsEnable;
                                

                ImGui.StyleColorsDark();
                var style = ImGui.GetStyle();
                style.ScaleAllSizes(mainScale);
                style.FontScaleDpi = mainScale;
                io.ConfigDpiScaleFonts = true;
                io.ConfigDpiScaleViewports = true;
                io.ConfigErrorRecovery = true;
                io.ConfigErrorRecoveryEnableTooltip = true;

                // Turn the "safe area" (analogous to overscan?) off so we don't
                // get extra padding around our host's window borders.
                style.DisplaySafeAreaPadding.X = 0;
                style.DisplaySafeAreaPadding.Y = 0;

                if ((io.ConfigFlags & ImGuiConfigFlags.ViewportsEnable) != 0)
                {
                    style.WindowRounding = 0.0f;
                    style.Colors[(int)ImGuiCol.WindowBg].W = 1.0f;
                }

                ImGuiImplSDL3.SetCurrentContext(ctx);
                ImGuiImplSDL3.InitForSDLGPU((ImSDLWindow*)_window);

                ImGuiImplSDLGPU3InitInfo initInfo = new()
                {
                    Device = (ImSDLGPUDevice*)_gpuDevice.Handle,
                    ColorTargetFormat = (int)SDL.GetGPUSwapchainTextureFormat(_gpuDevice, _window),
                    MSAASamples = (int)SDLGPUSampleCount.Samplecount1
                };
                ImGuiImplSDL3.SDLGPU3Init(&initInfo);

                initCallback();

                SDLGPUTransferBufferCreateInfo createInfo;
                createInfo.Usage = (uint)SDLGPUTransferBufferUsage.Upload;
                createInfo.Size = 2048 * 2048;
                createInfo.Props = 0;
                _transferBuffer = SDL.CreateGPUTransferBuffer(_gpuDevice, createInfo);

                Vector4 clearColor = new(0.45f, 0.55f, 0.60f, 1.00f);

                while (!_done)
                {
                    SDLEvent e;
                    while (SDL.PollEvent(&e))
                    {
                        ImGuiImplSDL3.ProcessEvent((ImSDLEvent*)&e);

                        var type = (SDLEventType)e.Type;

                        switch (type)
                        {
                            case SDLEventType.Quit:
                            case SDLEventType.WindowCloseRequested:
                                if (e.Window.WindowID == SDL.GetWindowID(_window))
                                {
                                    _done = true;
                                }
                                break;
                        }
                    }

                    if ((SDL.GetWindowFlags(_window) & (ulong)SDLWindowFlags.Minimized) != 0)
                    {
                        SDL.Delay(10);
                        continue;
                    }

                    ImGuiImplSDL3.SDLGPU3NewFrame();
                    ImGuiImplSDL3.NewFrame();
                    ImGui.NewFrame();

                   

                    ImGui.BeginMainMenuBar();
                    menuCallback();
                    ImGui.EndMainMenuBar();

                    renderCallback();

                    // TODO: we can't do this this way because we need to nest modal windows properly,
                    // rather than rendering them all at the same level.
                    // Should each IUiWindow instance have its own list of subwindows?  probably.
                    // Make an abstract base class that implements this contract.
                    foreach (var window in _newWindows)
                    {
                        _activeWindows.Insert(0,window);
                    }

                    _newWindows.Clear();

                    // Render whatever subwindow is currently open and drop references
                    // to windows that have been closed this frame.
                    if (_activeWindows.Any())
                    {
                        List<IUiDialog> toClose = new List<IUiDialog>();

                        foreach (IUiDialog window in _activeWindows)
                        {
                            window.Render();

                            if (!window.IsOpen)
                            {
                                toClose.Add(window);
                            }
                        }

                        _activeWindows.RemoveAll(window => toClose.Contains(window));
                    }

                    ImGui.Render();
                    ImDrawData* drawData = ImGui.GetDrawData();
                    bool isMinimized = drawData->DisplaySize.X <= 0 || drawData->DisplaySize.Y <= 0;

                    SDLGPUCommandBuffer* commandBuffer = SDL.AcquireGPUCommandBuffer(_gpuDevice);
                    SDLGPUTexture* swapTexture;
                    SDL.AcquireGPUSwapchainTexture(commandBuffer, _window, &swapTexture, null, null);
                    if (swapTexture != null && !isMinimized)
                    {
                        ImGuiImplSDL3.SDLGPU3PrepareDrawData(drawData, (ImSDLGPUCommandBuffer*)commandBuffer);

                        SDLGPUColorTargetInfo targetInfo = new()
                        {
                            Texture = swapTexture,
                            ClearColor = new SDLFColor
                            {
                                R = clearColor.X,
                                G = clearColor.Y,
                                B = clearColor.Z,
                                A = clearColor.W
                            },
                            LoadOp = SDLGPULoadOp.Clear,
                            StoreOp = SDLGPUStoreOp.Store,
                            MipLevel = 0,
                            LayerOrDepthPlane = 0,
                            Cycle = 0
                        };

                        SDLGPURenderPass* renderPass = SDL.BeginGPURenderPass(commandBuffer, &targetInfo, 1, null);
                        ImGuiImplSDL3.SDLGPU3RenderDrawData(drawData, (ImSDLGPUCommandBuffer*)commandBuffer, (ImSDLGPURenderPass*)renderPass, null);
                        SDL.EndGPURenderPass(renderPass);
                    }

                    if ((io.ConfigFlags & ImGuiConfigFlags.ViewportsEnable) != 0)
                    {
                        ImGui.UpdatePlatformWindows();
                        ImGui.RenderPlatformWindowsDefault();
                    }

                    SDL.SubmitGPUCommandBuffer(commandBuffer);

                    foreach(var tex in _toFree)
                    {
                        SDL.ReleaseGPUTexture(_gpuDevice, tex);
                    }

                    _toFree.Clear();
                }

                SDL.WaitForGPUIdle(_gpuDevice);
                ImGuiImplSDL3.Shutdown();
                ImGuiImplSDL3.SDLGPU3Shutdown();
                ImGui.DestroyContext();

                SDL.ReleaseGPUTransferBuffer(_gpuDevice, _transferBuffer);

                SDL.ReleaseWindowFromGPUDevice(_gpuDevice, _window);
                SDL.DestroyGPUDevice(_gpuDevice);
                SDL.DestroyWindow(_window);
                SDL.Quit();
            }
        }

        public static void Shutdown()
        {
            _done = true;
        }

        public static Vector2 GetContentRegionAvailable()
        {
            return ImGui.GetContentRegionAvail();
        }

        public static void SetNextWindowSize(Vector2 size)
        {
            ImGui.SetNextWindowSize(size);
        }

        public static void SetNextWindowContentSize(Vector2 size)
        {
            ImGui.SetNextWindowContentSize(size);
        }

        public static void SetMainWindowSize(int width, int height)
        {
            SDL.SetWindowSize(_window, width, height);
        }

        public static void Begin(string label)
        {
            ImGui.Begin(ToUTF8(label));
        }

        public static bool Begin(string label, ref bool widgets)
        {
            return ImGui.Begin(
                ToUTF8(label),
                ref widgets,
                ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoResize);
        }

        public static bool BeginBorderless(string label, Vector2 position, bool hasMenu)
        {
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0);
            ImGui.SetNextWindowPos(position, ImGuiCond.Always);
            bool begin = ImGui.Begin(ToUTF8(label), 
                ImGuiWindowFlags.NoSavedSettings |
                ImGuiWindowFlags.NoDecoration | 
                ImGuiWindowFlags.AlwaysAutoResize |
                ImGuiWindowFlags.NoMove | 
                //ImGuiWindowFlags.NoScrollbar |
                //ImGuiWindowFlags.NoBringToFrontOnFocus |
                ImGuiWindowFlags.NoResize |
                (hasMenu ? ImGuiWindowFlags.MenuBar : ImGuiWindowFlags.None));
            ImGui.PopStyleVar(2);

            return begin;
        }

        public static bool IsMouseDoubleClicked()
        {
            return ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left);
        }

        public static bool OpenPopup(string label)
        {
            return ImGui.OpenPopup(ToUTF8(label));
        }

        public static void CloseCurrentPopup()
        {
            ImGui.CloseCurrentPopup();
        }

        public static bool BeginPopup(string label, ref bool widgets)
        {
            return ImGui.BeginPopup(
                ToUTF8(label),
                ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.AlwaysAutoResize);
        }

        public static bool BeginPopupModal(string label, ref bool widgets)
        {
            return ImGui.BeginPopupModal(
                ToUTF8(label), 
                ref widgets, 
                ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.AlwaysAutoResize);
        }

        public static void End()
        {
            ImGui.End();
        }

        public static void EndPopup()
        {
            ImGui.EndPopup();
        }

        public static void BeginDisabled(bool disabled)
        {
            ImGui.BeginDisabled(disabled);
        }

        public static void EndDisabled()
        {
            ImGui.EndDisabled();
        }

        public static void Text(string text)
        {
            ImGui.Text(ToUTF8(text));
        }

        public static bool TextLink(string label, string url)
        {
            return ImGui.TextLinkOpenURL(ToUTF8(label), ToUTF8(url));
        }

        public static void TextColored(Vector4 color, string text)
        {
            ImGui.TextColored(color, ToUTF8(text));
        }

        public static void Separator()
        {
            ImGui.Separator();
        }

        public static void SeparatorText(string text)
        {
            ImGui.SeparatorText(ToUTF8(text));
        }

        

        public static void SameLine()
        {
            ImGui.SameLine();
        }

        public static bool Checkbox(string label, ref bool value)
        {
            ImGui.PushStyleVarX(ImGuiStyleVar.FramePadding, 0.0f);
            ImGui.PushStyleVarY(ImGuiStyleVar.FramePadding, 0.0f);
            bool res = ImGui.Checkbox(ToUTF8(label), ref value);
            ImGui.PopStyleVar(2);
            return res;
        }

        public static bool BeginCombo(string label, string preview)
        {
            return ImGui.BeginCombo(label, preview, ImGuiComboFlags.WidthFitPreview);
        }

        public static void EndCombo()
        {
            ImGui.EndCombo();
        }

        public static bool BeginChild(string id, Vector2 size)
        {
            return ImGui.BeginChild(id, size);
        }

        public static bool BeginChild(string id)
        {
            return ImGui.BeginChild(id, ImGuiChildFlags.AutoResizeX | ImGuiChildFlags.AutoResizeY);
        }

        public static bool BeginChildScroll(string id)
        {
            return ImGui.BeginChild(id, ImGuiChildFlags.AutoResizeX, ImGuiWindowFlags.AlwaysVerticalScrollbar);
        }

        public static void EndChild()
        {
            ImGui.EndChild();
        }

        public static bool BeginTable(string id, int columns)
        {
            return ImGui.BeginTable(id, columns);
        }

        public static bool BeginTable(string id, int columns, Vector2 size)
        {
            return ImGui.BeginTable(id, 
                columns, 
                ImGuiTableFlags.ScrollY | ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg,
                size);
        }

        public static void EndTable()
        {
            ImGui.EndTable();
        }

        public static void TableSetupScrollFreeze(int cols, int rows)
        {
            ImGui.TableSetupScrollFreeze(cols, rows);
        }

        public static void TableSetupColumn(string label)
        {
            ImGui.TableSetupColumn(label, ImGuiTableColumnFlags.NoReorder | ImGuiTableColumnFlags.NoResize | ImGuiTableColumnFlags.NoSort);
        }

        public static void TableSetColumnIndex(int columnIndex)
        {
            ImGui.TableSetColumnIndex(columnIndex);
        }

        public static void TableNextColumn()
        {
            ImGui.TableNextColumn();
        }

        public static void TableHeader(string label)
        {
            ImGui.TableHeader(label);
        }

        public static void TableHeadersRow()
        {
            ImGui.TableHeadersRow();
        }

        public static void TableNextRow()
        {
            ImGui.TableNextRow();
        }

        public static void TableSetBgColor(uint color0, uint color1)
        {
            ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, color0);
            ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg1, color1);
        }

        public static void SetScrollHereY()
        {
            ImGui.SetScrollHereY();
        }

        public static bool BeginListBox(string label, Vector2 size)
        {
            return ImGui.BeginListBox(ToUTF8(label), size);
        }

        public static void EndListBox()
        {
            ImGui.EndListBox();
        }

        public static bool Selectable(string label, bool selected)
        {
            return ImGui.Selectable(ToUTF8(label), selected, ImGuiSelectableFlags.AllowDoubleClick);
        }

        public static bool Selectable(string label)
        {
            return ImGui.Selectable(ToUTF8(label), ImGuiSelectableFlags.AllowDoubleClick);
        }

        public static bool Selectable(string label, bool selected, uint color)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, color);
            bool ret = ImGui.Selectable(ToUTF8(label), selected, ImGuiSelectableFlags.AllowDoubleClick);
            ImGui.PopStyleColor();
            return ret;
        }

        public static bool RadioButton(string label, bool active)
        {
            return ImGui.RadioButton(ToUTF8(label), active);
        }

        public static bool InputTextNumber(string label, ref string value, uint maxLength)
        {
            return ImGui.InputText(label, ref value, maxLength, ImGuiInputTextFlags.CharsDecimal);
        }

        public static bool InputText(string label, ref string value, uint maxLength)
        {
            return ImGui.InputText(label, ref value, maxLength);
        }

        public static bool Button(string label)
        {
            return ImGui.Button(label);
        }

        public static bool Button(string label, Vector2 size)
        {
            return ImGui.Button(label, size);
        }

        public static bool InputInt(string label, ref int value, int stepFast = 1)
        {
            return ImGui.InputInt(label, ref value, stepFast);
        }

        public static bool SliderFloat(string label, ref float value, float min, float max)
        {
            return ImGui.SliderFloat(label, ref value, min, max);
        }

        public static bool SliderInt(string label, ref int value, int min, int max, string format)
        {
            return ImGui.SliderInt(label, ref value, min, max, format);
        }

        public static bool ColorEdit4(string label, ref Vector4 color)
        {
            return ImGui.ColorEdit4(label, ref color);
        }

        public static void BeginGroup()
        {
            ImGui.BeginGroup();
        }

        public static void EndGroup()
        {
            ImGui.EndGroup();
        }

        // Tab stuff
        public static bool BeginTabGroup(string id)
        {
            return ImGui.BeginTabBar(id);
        }

        public static void EndTabGroup()
        {
            ImGui.EndTabBar();
        }

        public static bool BeginTab(string label)
        {
            return ImGui.BeginTabItem(label);
        }

        public static bool BeginTab(string label, bool selected)
        {
            return ImGui.BeginTabItem(label, selected ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None);
        }

        public static void EndTab()
        {
            ImGui.EndTabItem();
        }

        // Menu stuff
        public static bool BeginMenuBar()
        {
            return ImGui.BeginMenuBar();
        }

        public static void EndMenuBar()
        {
            ImGui.EndMenuBar();
        }

        public static bool BeginMenu(string label, bool enabled = true)
        {
            return ImGui.BeginMenu(ToUTF8(label), enabled);
        }

        public static void EndMenu()
        {
            ImGui.EndMenu();
        }

        public static bool AddMenuItem(string label)
        {
            return ImGui.MenuItem(ToUTF8(label));
        }

        public static bool AddMenuItem(string label, bool selected)
        {
            return ImGui.MenuItem(ToUTF8(label), selected);
        }

        public static bool AddMenuItem(string label, bool selected, bool enabled)
        {
            return ImGui.MenuItem(ToUTF8(label), selected, enabled);
        }

        public static bool AddMenuItem(string label, string shortcut, bool selected, bool enabled)
        {
            return ImGui.MenuItem(ToUTF8(label), shortcut, selected, enabled);
        }

        public static bool AddMenuItem(string label, string shortcut)
        {
            return ImGui.MenuItem(ToUTF8(label), shortcut);
        }

        public static bool AddMenuItem(string label, string shortcut, bool selected)
        {
            return ImGui.MenuItem(ToUTF8(label), shortcut, selected);
        }

        // keyboard stuff
        public static void PollKeyboard()
        {
            ImGuiIOPtr io = ImGui.GetIO();
            for (ImGuiKey key = ImGuiKey.NamedKeyBegin; key < ImGuiKey.NamedKeyEnd; ++key)
            {
                if (ImGui.IsKeyPressed(key))
                {
                    _keyCallback((UiKey)key, true);
                }
                else if (ImGui.IsKeyReleased(key))
                {
                    _keyCallback((UiKey)key, false);
                }
            }
        }

        public static Vector2 PollMouse(Vector2 frameOffset)
        {
            if (!ImGui.IsMousePosValid())
            {
                return InvalidMousePosition;
            }

            Vector2 mousePos = ImGui.GetMousePos() - frameOffset;
            if (mousePos != _lastMousePos)
            {
                _mouseMotionCallback(mousePos);
                _lastMousePos = mousePos;
            }

            for (ImGuiMouseButton button = ImGuiMouseButton.Left; button < ImGuiMouseButton.Middle + 1; button++)
            {
                if (ImGui.IsMouseDown(button))
                {
                    _mouseButtonCallback((UiMouseButton)button, true);
                }
                
                if (ImGui.IsMouseReleased(button))
                {
                    _mouseButtonCallback((UiMouseButton)button, false);
                }
            }

            return mousePos;
        }

        public static void SetMouseCursor(UiMouseCursor cursor)
        {
            ImGui.SetMouseCursor((ImGuiMouseCursor)cursor);
        }

        public static bool IsItemHovered()
        {
            return ImGui.IsItemHovered();
        }

        public static UiMouseCursor GetMouseCursor()
        {
            return (UiMouseCursor) ImGui.GetMouseCursor();
        }

        // Image stuff

        public static void Image(byte[] bytes, Vector2 size, float borderSize = 0)
        {
            // TODO: using fixed buffers for the input data?
            unsafe
            {
                SDLGPUTextureCreateInfo texInfo = new SDLGPUTextureCreateInfo();
                texInfo.Type = SDLGPUTextureType.Texturetype2D;
                texInfo.Format = SDLGPUTextureFormat.R8G8B8A8Unorm;
                texInfo.Usage = (uint)SDLGPUTextureUsageFlags.Sampler;
                texInfo.Width = (uint)size.X;
                texInfo.Height = (uint)size.Y;
                texInfo.LayerCountOrDepth = 1;
                texInfo.NumLevels = 1;
                texInfo.SampleCount = SDLGPUSampleCount.Samplecount1;

                SDLGPUTexturePtr screenTex = SDL.CreateGPUTexture(_gpuDevice, texInfo);

                void* texturePtr = SDL.MapGPUTransferBuffer(_gpuDevice, _transferBuffer, true);
                System.Runtime.InteropServices.Marshal.Copy(bytes, 0, new IntPtr(texturePtr), bytes.Length);
                SDL.UnmapGPUTransferBuffer(_gpuDevice, _transferBuffer);

                SDLGPUTextureTransferInfo transferInfo;
                transferInfo.Offset = 0;
                transferInfo.TransferBuffer = _transferBuffer;
                transferInfo.PixelsPerRow = (uint)size.X;

                SDLGPUTextureRegion textureRegion;
                textureRegion.Texture = screenTex;
                textureRegion.X = 0;
                textureRegion.Y = 0;
                textureRegion.W = (uint)size.X;
                textureRegion.H = (uint)size.Y;
                textureRegion.D = 1;

                // Upload
                SDLGPUCommandBuffer* cmd = SDL.AcquireGPUCommandBuffer(_gpuDevice);
                SDLGPUCopyPass* copy_pass = SDL.BeginGPUCopyPass(cmd);
                SDL.UploadToGPUTexture(copy_pass, &transferInfo, &textureRegion, false);
                SDL.EndGPUCopyPass(copy_pass);
                SDL.SubmitGPUCommandBuffer(cmd);

                ImGui.PushStyleVar(ImGuiStyleVar.ImageBorderSize, borderSize);
                ImGui.Image(new ImTextureRef(null, new ImTextureID(screenTex)), size);
                ImGui.PopStyleVar();

                _toFree.Add(screenTex);
            }
        }

        public static void AddSubWindow(IUiDialog window)
        {
            _newWindows.Add(window);
        }

        public static bool IsSubWindowOpen()
        {
            return _activeWindows.Any();
        }

        public class Clipper
        {
            public Clipper()
            {
                _clipper = ImGui.ImGuiListClipper();
            }

            public void Begin(int count)
            {
                _clipper.Begin(count);
            }

            public void End()
            {
                _clipper.End();
            }

            public bool Step()
            {
                return _clipper.Step();
            }
           
            public void IncludeItemByIndex(int index)
            {
                _clipper.IncludeItemByIndex(index);
            }

            public int DisplayStart => _clipper.DisplayStart;

            public int DisplayEnd => _clipper.DisplayEnd;



            private ImGuiListClipperPtr _clipper;
        }
        
        public static bool ValidateNumber(string number, ref byte output, byte b, int min, int max, string badValueMessage, string outOfRangeValueMessage, bool sameLine = false)
        {
            byte parsedValue = 0;

            try
            {
                parsedValue = Convert.ToByte(number, b);
            }
            catch
            {
                if (sameLine)
                {
                    Ui.SameLine();
                }
                // TODO: move colors to constants
                Ui.TextColored(new Vector4(1.0f, 0.0f, 0.0f, 1.0f), badValueMessage);
                return false;
            }

            if (parsedValue < min || parsedValue > max)
            {
                if (sameLine)
                {
                    Ui.SameLine();
                }
                // TODO: move colors to constants
                Ui.TextColored(new Vector4(1.0f, 0.0f, 0.0f, 1.0f), outOfRangeValueMessage);
                return false;
            }

            output = parsedValue;
            return true;
        }

        public static bool ValidateNumber(string number, ref ushort output, ushort b, int min, int max, string badValueMessage, string outOfRangeValueMessage, bool sameLine = false)
        {
            ushort parsedValue = 0;

            try
            {
                parsedValue = Convert.ToUInt16(number, b);
            }
            catch
            {
                if (sameLine)
                {
                    Ui.SameLine();
                }
                // TODO: move colors to constants
                Ui.TextColored(new Vector4(1.0f, 0.0f, 0.0f, 1.0f), badValueMessage);
                return false;
            }

            if (parsedValue < min || parsedValue > max)
            {
                if (sameLine)
                {
                    Ui.SameLine();
                }
                // TODO: move colors to constants
                Ui.TextColored(new Vector4(1.0f, 0.0f, 0.0f, 1.0f), outOfRangeValueMessage);
                return false;
            }

            output = parsedValue;
            return true;
        }

        private static byte[] ToUTF8(string text)
        {
            byte[] bytes = Encoding.Default.GetBytes(text);
            return Encoding.Default.GetBytes(Encoding.UTF8.GetString(bytes));
        }

        private static List<SDLGPUTexturePtr> _toFree = new List<SDLGPUTexturePtr>();

        private static Hexa.NET.SDL3.SDLGPUDevicePtr _gpuDevice;
        private static SDLGPUTransferBufferPtr _transferBuffer;

        private static SDLWindow* _window;

        private static bool _done;

        private static Key _keyCallback;
        private static MouseMotion _mouseMotionCallback;
        private static Vector2 _lastMousePos;

        private static MouseButton _mouseButtonCallback;
        private static Vector2 InvalidMousePosition = new Vector2(float.MinValue, float.MinValue);

        // List of windows to be added to _activeWindows starting in the next frame.
        private static List<IUiDialog> _newWindows = new List<IUiDialog>();
        private static List<IUiDialog> _activeWindows = new List<IUiDialog>();
    }
}
