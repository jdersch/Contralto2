using Contralto;
using Contralto.CPU;
using Contralto.CPU.Nova;
using iText.StyledXmlParser.Jsoup.Select;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Numerics;
using System.Text;
using UiLib;

namespace ContraltoUI
{
    /// <summary>
    /// A really nifty debugger?
    /// </summary>
    public class Debugger 
    {
        public Debugger(AltoSystem system)
        {
            _system = system;
            // 2 banks for code w/source (ROM0,ROM1).
            // RAM banks are dynamically generated.
            // (TODO: would be nice to allow loading user source listings/mappings for any
            // of these)
            _ucodeSource = new List<SourceLine>[2];
            _ucodeSourceIndex = new int[2, 1024];

            _microcodeBreakpointEnabled = new bool[5, 1024];
            _novaBreakpointEnabled = new bool[65536];

            _system.Controller.StepCallback += OnExecutionStep;
            _system.Controller.ErrorCallback += OnExecutionError;

            LoadSourceCode(MicrocodeBank.ROM0, Path.Combine("Disassembly", "altoIIcode3.mu"));
            LoadSourceCode(MicrocodeBank.ROM1, Path.Combine("Disassembly", "MesaROM.mu"));

            // Pick up the current execution status (if the main window hands us a running
            // system, we want to know).
            _execType = _system.Controller.IsRunning ? ExecutionType.Normal : ExecutionType.None;
            _execState = _system.Controller.IsRunning ? ExecutionState.Running : ExecutionState.Stopped;

            _uCodeScrollToLine = int.MaxValue;
            _uCodeSelectedBank = int.MaxValue;
            _novaScrollToLine = int.MaxValue;
            _ucodeAddressInput = "";
        }

        public void LoadSourceCode(MicrocodeBank bank, string path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(path, "Microcode path must be specified.");
            }

            if (bank != MicrocodeBank.ROM0 && bank != MicrocodeBank.ROM1)
            {
                throw new InvalidOperationException("Invalid bank for microcode source code");
            }

            _ucodeSource[(int)bank] = new List<SourceLine>();

            using (StreamReader sr = new StreamReader(path))
            {
                while (!sr.EndOfStream)
                {
                    string line = sr.ReadLine();

                    if (string.IsNullOrWhiteSpace(line))
                    {
                        continue;
                    }

                    SourceLine source = new SourceLine(line);

                    if (source.Address != uint.MaxValue)
                    {
                        _ucodeSourceIndex[(int)bank, source.Address] = _ucodeSource[(int)bank].Count;
                    }

                    _ucodeSource[(int)bank].Add(source);
                }
            }
        }

        private void Close()
        {
            _system.Controller.StepCallback -= OnExecutionStep;
            _system.Controller.ErrorCallback -= OnExecutionError;
        }

        public void Render()
        {
            // TODO: why doesn't the vertical scrollbar render here?
            // Scrolls OK w/wheel....
            if (Ui.BeginChildScroll("Debugger"))
            {
                RenderMicrocodeSource(new Vector2(640, 200));

                Ui.Separator();
                RenderRegisterInfo();
                Ui.SameLine();
                RenderCPUState();
                Ui.SameLine();
                RenderTaskInfo();
                Ui.SameLine();
                RenderReservedMemory();

                RenderControls();
                RenderMemory();
                RenderDevices();

                Ui.EndChild();
            }
        }

        private string[] _execStateStrings =
        {
            "Stopped",
            "Stepping",
            "Stepping (auto)",
            "Running",
            "Breakpoint Stop",
            "Internal Error",
        };

        private void RenderControls()
        {
            Ui.BeginGroup();
            {
                string execState = "";
                if (_execState == ExecutionState.InternalError)
                {
                    execState = String.Format("Stopped (Internal Error: {0})", _lastExceptionText);
                }
                else
                {
                    execState = $"State: {_execStateStrings[(int)_execState]}";
                }

                Ui.SeparatorText(execState);

                Ui.BeginGroup();
                {
                    Ui.Text("Execution Mode:");

                    Ui.SameLine();
                    if (Ui.RadioButton("Run", _execType == ExecutionType.Normal))
                    {
                        _execType = ExecutionType.Normal;
                    }

                    Ui.SameLine();
                    if (Ui.RadioButton("Single µInstruction", _execType == ExecutionType.Step))
                    {
                        _execType = ExecutionType.Step;
                    }

                    Ui.SameLine();
                    if (Ui.RadioButton("Single Nova Instruction", _execType == ExecutionType.NextNovaInstruction))
                    {
                        _execType = ExecutionType.NextNovaInstruction;
                    }

                    Ui.SameLine();
                    if (Ui.RadioButton("Auto-Step", _execType == ExecutionType.Auto))
                    {
                        _execType = ExecutionType.Auto;
                    }

                    Ui.SameLine();
                    if (Ui.RadioButton("Task Step", _execType == ExecutionType.NextTask))
                    {
                        _execType = ExecutionType.NextTask;
                    }
                }
                Ui.EndGroup();

                if (Ui.Button("Continue"))
                {
                    _system.Controller.StartExecution(AlternateBootType.None);
                }

                Ui.SameLine();
                if (Ui.Button("Stop"))
                {
                    _system.Controller.StopExecution();
                }

                Ui.SameLine();
                if (Ui.Button("Reset"))
                {
                    _system.Controller.Reset(AlternateBootType.None);
                }

            }
            Ui.EndGroup();
        }

        private string[] _microcodeSourceTabLabels =
        {
            "ROM0",
            "ROM1",
            "RAM0",
            "RAM1",
            "RAM2",
            "RAM3",
        };

        private void RenderMicrocodeSource(Vector2 size)
        {
            Ui.BeginGroup();
            {
                Ui.SeparatorText("µCode Source");
                if (Ui.BeginTabGroup("SourceTabs"))
                {
                    for (int i = 0; i < 5; i++)
                    {
                        bool selected = i == _uCodeSelectedBank;
                        if (Ui.BeginTab(_microcodeSourceTabLabels[i], selected))
                        {
                            if (i < 2)
                            {
                                RenderMicrocodeSourceForBank((MicrocodeBank)i, size);
                            }
                            else
                            {
                                RenderMicrocodeDisassemblyForRamBank((MicrocodeBank)i, size);
                            }

                            bool addrChanged = Ui.InputTextNumber("µCode Address", ref _ucodeAddressInput, 2048);
                            ushort address = 0;
                            if (Ui.ValidateNumber(
                                _ucodeAddressInput,
                                ref address,
                                8,
                                0,
                                1024,
                                "Invalid octal value",
                                "Value must be between 0 and 1777",
                                true) &&
                                addrChanged)
                            {
                                _uCodeScrollToLine = _ucodeSourceIndex[i, address];
                            }

                            Ui.EndTab();
                        }

                    }

                    _uCodeSelectedBank = int.MaxValue;

                    Ui.EndTabGroup();
                }
            }

            Ui.EndGroup();

        }

        private void RenderMicrocodeSourceForBank(MicrocodeBank bank, Vector2 size)
        {
            int bankNumber = (int)bank;
            if (Ui.BeginTable("µCode Source", 4, size))
            {
                Ui.TableSetupScrollFreeze(4, 1);

                Ui.TableSetupColumn("B");
                Ui.TableSetupColumn("Addr");
                Ui.TableSetupColumn("uCode");
                Ui.TableSetupColumn("Source");
                Ui.TableHeadersRow();

                Ui.Clipper listClipper = new Ui.Clipper();

                listClipper.Begin(_ucodeSource[bankNumber].Count);

                ushort currentPC = _system.CPU.CurrentTask.MPC;

                if (_uCodeScrollToLine != int.MaxValue)
                {
                    listClipper.IncludeItemByIndex(_uCodeScrollToLine);
                }

                while (listClipper.Step())
                {
                    for (int i = listClipper.DisplayStart; i < listClipper.DisplayEnd; i++)
                    {
                        Ui.TableNextRow();

                        Ui.TableNextColumn();
                        SourceLine line = _ucodeSource[bankNumber][i];
                        bool activeLine = false;
                        if (line.Address != uint.MaxValue)
                        {
                            Ui.Checkbox($"##brk{i}", ref _microcodeBreakpointEnabled[bankNumber, line.Address]);

                            activeLine = (line.Address == currentPC &&
                                          bank == _system.CPU.UCodeMemory.GetBank(_system.CPU.CurrentTask.TaskType));
                            Ui.TableNextColumn();
                            Ui.Selectable(
                                $"{Conversion.ToOctal((int)line.Address, 4)}##addr{i}",
                                activeLine,
                                GetColorForTask(line.Task));

                            Ui.TableNextColumn();
                            Ui.Selectable(
                                $"{Conversion.ToOctal((int)_system.CPU.UCodeMemory.UCodeROM[line.Address], 11)}##ucode{i}",
                                activeLine,
                                GetColorForTask(line.Task));
                        }
                        else
                        {
                            Ui.TableNextColumn();
                            Ui.TableNextColumn();
                        }

                        Ui.TableNextColumn();
                        Ui.Selectable($"{line.Text}##src{i} ", activeLine, GetColorForTask(line.Task));

                        if (_uCodeScrollToLine == i)
                        {
                            Ui.SetScrollHereY();
                            _uCodeScrollToLine = int.MaxValue;
                        }
                    }
                }
                listClipper.End();

                Ui.EndTable();
            }
        }

        private void RenderMicrocodeDisassemblyForRamBank(MicrocodeBank bank, Vector2 size)
        {
            int bankNumber = (int)bank;
            Ui.Text("µCode Disassembly");
            if (Ui.BeginTable("µCode Disassembly", 4, size))
            {
                Ui.TableSetupScrollFreeze(4, 1);

                Ui.TableSetupColumn("B");
                Ui.TableSetupColumn("Addr");
                Ui.TableSetupColumn("µCode");
                Ui.TableSetupColumn("Disassembly");
                Ui.TableHeadersRow();

                Ui.Clipper listClipper = new Ui.Clipper();

                listClipper.Begin(1024);
                
                ushort currentPC = _system.CPU.CurrentTask.MPC;

                if (_uCodeScrollToLine != int.MaxValue)
                {
                    listClipper.IncludeItemByIndex(_uCodeScrollToLine);
                }

                while (listClipper.Step())
                {
                    for (int i = listClipper.DisplayStart; i < listClipper.DisplayEnd; i++)
                    {
                        Ui.TableNextRow();
                        Ui.TableNextColumn();

                        uint uCode = _system.CPU.UCodeMemory.UCodeRAM[i];

                        // TODO: would be nice to cache this
                        string disassembly = UCodeDisassembler.DisassembleInstruction(
                            new MicroInstruction(_system.CPU.UCodeMemory.UCodeRAM[i + 1024 * (bankNumber - 2)], _system.CPU.ControlROM),
                            TaskType.Emulator,
                            _system.CPU.ControlROM
                            );

                        Ui.Checkbox($"##brk{i}", ref _microcodeBreakpointEnabled[bankNumber, i]);

                        bool activeLine = (i == currentPC && 
                            bank == _system.CPU.UCodeMemory.GetBank(_system.CPU.CurrentTask.TaskType));
                        Ui.TableNextColumn();
                        Ui.Selectable(
                            $"{Conversion.ToOctal(i, 4)}##addr{i}",
                            activeLine,
                            GetColorForTask(TaskType.Emulator));

                        Ui.TableNextColumn();
                        Ui.Selectable(
                            $"{Conversion.ToOctal((int)uCode, 11)}##ucode{i}",
                            activeLine,
                            GetColorForTask(TaskType.Emulator));


                        Ui.TableNextColumn();
                        Ui.Selectable($"{disassembly}##dis{i} ", activeLine, GetColorForTask(TaskType.Emulator));

                        if (_uCodeScrollToLine == i)
                        {
                            Ui.SetScrollHereY();
                            _uCodeScrollToLine = int.MaxValue;
                        }
                    }
                }
                listClipper.End();

                Ui.EndTable();
            }
        }

        private void RenderRegisterInfo()
        {
            Ui.BeginGroup();
            {
                Ui.Text("µCode Regs");
                if (Ui.BeginTable("µCode Regs", 3, new Vector2(132, 240)))
                {
                    Ui.TableSetupScrollFreeze(3, 1);

                    Ui.TableSetupColumn("#");
                    Ui.TableSetupColumn("R");
                    Ui.TableSetupColumn("S");
                    Ui.TableHeadersRow();

                    for (int i = 0; i < 32; i++)
                    {
                        Ui.TableNextRow();

                        Ui.TableNextColumn();
                        Ui.Selectable($"{Conversion.ToOctal(i, 2)}##regno{i}");

                        // R registers
                        Ui.TableNextColumn();
                        Ui.Selectable($"{Conversion.ToOctal(_system.CPU.R[i], 6)}##rregval{i}");

                        // S registers
                        // TODO: need to show all 8 banks for 3KRAM systems?
                        Ui.TableNextColumn();
                        Ui.Selectable($"{Conversion.ToOctal(_system.CPU.S[0][i], 6)}##sregval{i}");

                    }

                    Ui.EndTable();
                }
            }
            Ui.EndGroup();
        }

        private void RenderTaskInfo()
        {
            Ui.BeginGroup();
            {
                Ui.Text("µCode Tasks");
                if (Ui.BeginTable("µCode Tasks", 4, new Vector2(148, 240)))
                {
                    Ui.TableSetupScrollFreeze(4, 1);

                    Ui.TableSetupColumn("Task");
                    Ui.TableSetupColumn("State");
                    Ui.TableSetupColumn("Bank");
                    Ui.TableSetupColumn("MPC");
                    Ui.TableHeadersRow();

                    for (int i = 0; i < 16; i++)
                    {
                        if (_system.CPU.Tasks[i].TaskType == TaskType.Invalid)
                        {
                            continue;
                        }

                        bool currentTask = (TaskType)i == _system.CPU.CurrentTask.TaskType;

                        Ui.TableNextRow();

                        Ui.TableNextColumn();
                        Ui.Selectable($"{GetTextForTask((TaskType)i)}##task{i}", currentTask);

                        Ui.TableNextColumn();
                        Ui.Selectable($"{GetTextForTaskState(_system.CPU.Tasks[i])}##state{i}", currentTask);

                        Ui.TableNextColumn();
                        Ui.Selectable($"{GetTextForTaskBank(_system.CPU.Tasks[i])}##bank{i}", currentTask);

                        Ui.TableNextColumn();
                        Ui.Selectable($"{Conversion.ToOctal(_system.CPU.Tasks[i].MPC, 4)}##mpc{i}", currentTask);
                    }

                    Ui.EndTable();
                }
            }
            Ui.EndGroup();
        }

        private void RenderReservedMemory()
        {
            Ui.BeginGroup();
            {
                Ui.Text("Resv'd Memory");
                if (Ui.BeginTable("Resv'd Memory", 3, new Vector2(160, 240)))
                {
                    Ui.TableSetupScrollFreeze(3, 1);

                    Ui.TableSetupColumn("Addr");
                    Ui.TableSetupColumn("Name");
                    Ui.TableSetupColumn("Value");
                    Ui.TableHeadersRow();

                    for (int i = 0; i < _reservedMemoryEntries.Length; i++)
                    {
                        Ui.TableNextRow();
                        Ui.TableNextColumn();

                        Ui.Selectable($"{Conversion.ToOctal(_reservedMemoryEntries[i].Address, 3)}##addr{i}");

                        Ui.TableNextColumn();
                        Ui.Selectable($"{_reservedMemoryEntries[i].Name}##name{i}");

                        Ui.TableNextColumn();
                        Ui.Selectable($"{Conversion.ToOctal(_system.MemoryBus.DebugReadWord(_reservedMemoryEntries[i].Address), 6)}##vals{i}");
                    }

                    Ui.EndTable();
                }
            }
            Ui.EndGroup();
        }

        private string[] _otherRegNames =
        {
            "L",
            "T",
            "M",
            "IR",
            "ALUC0",
            "MAR",
            "<-MDL",
            "<-MDH",
            "MD<-",
            "MCycle"
        };

        private void RenderCPUState()
        {
            Ui.BeginGroup();
            {
                Ui.Text("HW Regs");
                if (Ui.BeginTable("HW Regs", 2, new Vector2(108, 190)))
                {
                    Ui.TableSetupScrollFreeze(3, 1);

                    Ui.TableSetupColumn("Name");
                    Ui.TableSetupColumn("Value");
                    Ui.TableHeadersRow();

                    for (int i = 0; i < _otherRegNames.Length; i++)
                    {
                        Ui.TableNextRow();
                        Ui.TableNextColumn();

                        Ui.Selectable($"{_otherRegNames[i]}##name{i}");

                        int val = 0;
                        int digits = 6;
                        switch (i)
                        {
                            case 0:
                                val = _system.CPU.L;
                                break;

                            case 1:
                                val = _system.CPU.T;
                                break;

                            case 2:
                                val = _system.CPU.M;
                                break;

                            case 3:
                                val = _system.CPU.IR;
                                break;

                            case 4:
                                val = _system.CPU.ALUC0;
                                digits = 1;
                                break;

                            case 5:
                                val = _system.MemoryBus.MAR;
                                break;

                            case 6:
                                val = _system.MemoryBus.MDLow;
                                break;

                            case 7:
                                val = _system.MemoryBus.MDHigh;
                                break;

                            case 8:
                                val = _system.MemoryBus.MDWrite;
                                break;

                            case 9:
                                val = _system.MemoryBus.Cycle & 0x3f;
                                digits = 1;
                                break;
                        }

                        Ui.TableNextColumn();
                        Ui.Selectable($"{Conversion.ToOctal(val, digits)}##val{i}");
                    }

                    Ui.EndTable();
                }
            }
            Ui.EndGroup();
        }

        private void RenderMemory()
        {
            Ui.BeginGroup();
            {
                Ui.SeparatorText("Memory");

                if (Ui.BeginTabGroup("MemoryDebug"))
                {
                    RenderMemoryRaw();
                    RenderMemoryDisassembly();
                    RenderMemoryBitmap();

                    Ui.EndTabGroup();
                }
            }
            Ui.EndGroup();
        }

        /// <summary>
        /// TODO: reconcile this w/the version in MainWindow.
        /// Maybe figure out a way around this silly 32-bit color madness
        /// </summary>
        private void ExpandBitmapToARGB(ushort[] memoryWords)
        {
            int rgbIndex = 0;

            for (int i = 0; i < memoryWords.Length; i++)
            {
                ushort b = memoryWords[i];
                for (int bit = 15; bit >= 0; bit--)
                {
                    uint color = (b & (1 << bit)) == 0 ? _offPixelNormal : _litPixelNormal;

                    _debugDisplayBits[rgbIndex++] = (byte)(color >> 24);
                    _debugDisplayBits[rgbIndex++] = (byte)(color >> 16);
                    _debugDisplayBits[rgbIndex++] = (byte)(color >> 8);
                    _debugDisplayBits[rgbIndex++] = (byte)(color >> 0);
                }
            }
        }

        // 4k words to be displayed as 256x256x1bpp bitmap
        private const int _debugDisplaySizeMaxWidth = 640;
        private const int _debugDisplaySizeMaxHeight = 512;
        private ushort[] _debugDisplayWords = new ushort[_debugDisplaySizeMaxWidth * _debugDisplaySizeMaxHeight / 16];
        private int _debugDisplayWordsOffset;

        private int _debugDisplaySizeWidth = 608;
        private int _debugDisplaySizeHeight = 512;
        private Vector2 _debugDisplaySize = new Vector2(0, 0);

        // yes, again, 32bpp color to display 1bpp mono bitmap
        private byte[] _debugDisplayBits = new byte[_debugDisplaySizeMaxWidth * _debugDisplaySizeMaxHeight * 4];

        private const uint _litPixelNormal = 0xdffcffff;   // slightly bluish-greenish
        private const uint _offPixelNormal = 0x000000ff;

        private void RenderMemoryBitmap()
        {
            if (Ui.BeginTab("Bitmap"))
            {
                // TODO: do this without copying the memory from the emulated system, just use it directly.
                int wordsPerLine = (_debugDisplaySizeWidth / 16); // * _debugDisplaySizeHeight;
                _system.Memory.DebugRead(_debugDisplayWords, _debugDisplayWordsOffset, _debugDisplayWords.Length);
                ExpandBitmapToARGB(_debugDisplayWords);
                if (Ui.BeginChild("foo", _debugDisplaySize))
                {
                    _debugDisplaySize.X = _debugDisplaySizeWidth;
                    _debugDisplaySize.Y = _debugDisplaySizeHeight;

                    Ui.Image(_debugDisplayBits, _debugDisplaySize);
                    

                    Ui.EndChild();
                }

                Ui.SliderInt("Address", ref _debugDisplayWordsOffset, 0, _system.Memory.Size - _debugDisplayWords.Length, "%.6o");
                Ui.SliderInt("Width", ref _debugDisplaySizeWidth, 16, _debugDisplaySizeMaxWidth, "%.3d");

                // force offset to multiple of wordsPerLine
                _debugDisplayWordsOffset = (int)(_debugDisplayWordsOffset / wordsPerLine) * wordsPerLine;
                _debugDisplaySizeWidth = (int)(_debugDisplaySizeWidth / 16) * 16;

                Ui.EndTab();
            }
        }

        private void RenderMemoryDisassembly()
        {
            if (Ui.BeginTab("Disassembly"))
            {
                if (Ui.BeginTable("Disassembly", 4, new Vector2(256, 480)))
                {
                    Ui.TableSetupScrollFreeze(4, 1);

                    Ui.TableSetupColumn("B");
                    Ui.TableSetupColumn("Addr");
                    Ui.TableSetupColumn("Val");
                    Ui.TableSetupColumn("Disassembly");
                    Ui.TableHeadersRow();

                    Ui.Clipper listClipper = new Ui.Clipper();

                    // TODO: do all 4 banks
                    listClipper.Begin(65536);

                    ushort currentPC = _system.CPU.R[6]; // TODO: bank + _system.MemoryBus.;

                    if (_novaScrollToLine != int.MaxValue)
                    {
                        listClipper.IncludeItemByIndex(_novaScrollToLine);
                    }

                    while (listClipper.Step())
                    {
                        for (int i = listClipper.DisplayStart; i < listClipper.DisplayEnd; i++)
                        {
                            Ui.TableNextRow();
                            Ui.TableNextColumn();

                            ushort word = _system.MemoryBus.DebugReadWord((ushort)i);

                            // TODO: would be nice to cache this
                            string disassembly = NovaDisassembler.DisassembleInstruction((ushort)i, word);

                            Ui.Checkbox($"##brk{i}", ref _novaBreakpointEnabled[i]);

                            bool activeLine = (i == currentPC);

                            Ui.TableNextColumn();
                            Ui.Selectable(
                                $"{Conversion.ToOctal(i, 6)}##addr{i}",
                                activeLine);

                            Ui.TableNextColumn();
                            Ui.Selectable(
                                $"{Conversion.ToOctal((int)word, 6)}##word{i}",
                                activeLine);

                            Ui.TableNextColumn();
                            Ui.Selectable($"{disassembly}##dis{i} ",
                                activeLine);

                            if (_novaScrollToLine == i)
                            {
                                Ui.SetScrollHereY();
                                _novaScrollToLine = int.MaxValue;
                            }
                        }
                    }
                    listClipper.End();

                    Ui.EndTable();
                }
                Ui.EndTab();
            }
        }

        private char ConvertToDisplayableChar(byte b)
        {
            char c = (char)b;

            if (char.IsControl(c) || char.IsWhiteSpace(c))
            {
                return '.';
            }

            return c;
        }

        private void RenderMemoryRaw()
        {
            if (Ui.BeginTab("Raw"))
            {
                const int dataColumns = 8;
                const int columnCount = 1 + dataColumns + 1;  // address, 8 words of data, ascii representation
                if (Ui.BeginTable("Raw", columnCount, new Vector2(640, 440)))
                {
                    Ui.TableSetupScrollFreeze(columnCount, 1);

                    Ui.TableSetupColumn("Addr");

                    for (int i = 0; i < dataColumns; i++)
                    {
                        Ui.TableSetupColumn($"{i}");
                    }

                    Ui.TableSetupColumn("ASCII");
                    Ui.TableHeadersRow();

                    Ui.Clipper listClipper = new Ui.Clipper();

                    listClipper.Begin((65536 * 4) / dataColumns);

                    //if (_novaScrollToLine != int.MaxValue)
                    //{
                    //    listClipper.IncludeItemByIndex(_novaScrollToLine);
                    //}

                    ushort[] rowWords = new ushort[dataColumns];

                    while (listClipper.Step())
                    {
                        for (int i = listClipper.DisplayStart; i < listClipper.DisplayEnd; i++)
                        {
                            Ui.TableNextRow();
                            Ui.TableNextColumn();
                            
                            // Address
                            int address = i * dataColumns;
                            Ui.Selectable($"{Conversion.ToOctal(address, 6)}##addr{address}");

                            // Data columns
                            _system.Memory.DebugRead(rowWords, address, dataColumns);

                            StringBuilder ascii = new StringBuilder(dataColumns * 2);
                            for (int w = 0; w < dataColumns; w++)
                            {
                                Ui.TableNextColumn();
                                Ui.Selectable($"{Conversion.ToOctal(rowWords[w], 6)}##data{address + w}");

                                // build the ASCII representation as we go
                                // TODO: allow swapping byte order
                                ascii.Append(ConvertToDisplayableChar((byte)(rowWords[w] >> 8)));
                                ascii.Append(ConvertToDisplayableChar((byte)(rowWords[w] & 0xff)));
                            }

                            // ASCII
                            Ui.TableNextColumn();
                            Ui.Selectable($"{ascii.ToString()}##ascii{i}");
                        }
                    }
                    listClipper.End();

                    Ui.EndTable();
                }
                Ui.EndTab();
            }
        }

        private void RenderDevices()
        {
            Ui.BeginGroup();
            {
                Ui.SeparatorText("Devices");

                if (Ui.BeginTabGroup("DeviceInfo"))
                {
                    
                    Ui.EndTabGroup();
                }
            }
            Ui.EndGroup();
        }

        private string GetTextForTaskState(AltoCPU.Task task)
        {
            if (task == null)
            {
                return String.Empty;
            }
            else
            {
                // Wakeup bit
                string status = task.Wakeup ? "W" : String.Empty;

                // Run bit
                if (task.TaskType == _system.CPU.CurrentTask.TaskType)
                {
                    status += "R";
                }

                return status;
            }
        }

        private string GetTextForTaskBank(AltoCPU.Task task)
        {
            if (task == null || task.TaskType == TaskType.Invalid)
            {
                return String.Empty;
            }
            else
            {
                return _system.CPU.UCodeMemory.GetBank(task.TaskType).ToString();
            }
        }

        private string GetTextForTask(TaskType task)
        {
            string[] taskText =
            {
                "EM",   // 0 - emulator
                "OR",   // 1 - orbit
                String.Empty,
                "TO",   // 3 - trident output
                "KS",   // 4 - disk sector
                String.Empty,
                String.Empty,
                "EN",   // 7 - ethernet
                "MR",   // 8 - memory refresh
                "DW",   // 9 - display word
                "CU",   // 10 - cursor
                "DH",   // 11 - display horizontal
                "DV",   // 12 - display vertical
                "PA",   // 13 - parity
                "KW",   // 14 - disk word
                "TI",   // 15 - trident input
            };

            if (task == TaskType.Invalid)
            {
                return String.Empty;
            }
            else
            {
                return taskText[(int)task];
            }
        }

        private uint GetColorForTask(TaskType task)
        {
            int[] taskColors =
            {
                Color.LightBlue.ToArgb(),    // 0 - emulator
                Color.LightGoldenrodYellow.ToArgb(),    // 1 - orbit
                Color.LightGray.ToArgb(),    // 2 - unused
                Color.LightCoral.ToArgb(),   // 3 - trident output
                Color.LightGreen.ToArgb(),   // 4 - disk sector
                Color.LightGray.ToArgb(),    // 5 - unused
                Color.LightGray.ToArgb(),    // 6 - unused
                Color.LightSalmon.ToArgb(),  // 7 - ethernet
                Color.LightSeaGreen.ToArgb(),// 8 - memory refresh
                Color.LightYellow.ToArgb(),  // 9 - display word
                Color.LightPink.ToArgb(),    // 10 - cursor
                Color.Chartreuse.ToArgb(),   // 11 - display horizontal
                Color.LightCoral.ToArgb(),   // 12 - display vertical
                Color.LightSteelBlue.ToArgb(), // 13 - parity
                Color.Gray.ToArgb(),           // 14 - disk word
                Color.LightSteelBlue.ToArgb(), // 15 - trident output
            };

            if (task == TaskType.Invalid)
            {
                return (uint)Color.White.ToArgb();
            }
            else
            {
                return (uint)taskColors[(int)task];
            }
        }

        private struct SourceLine
        {
            public SourceLine(string sourceText)
            {
                //
                // Mangle "<-" found in the source into the unicode arrow character, just to be neat.
                // TODO: make this work with ImGui; something's mangling the encoding in the C++ interop,
                // I think.
                // sourceText = sourceText.Replace("<-", _arrowChar.ToString());

                // See if line begins with something of the form "TNxxxxx>".
                // If it does then we have extra metadata to parse out.
                string[] tokens = sourceText.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

                bool annotated = false;

                // Make the compiler happy
                Text = sourceText;
                Address = uint.MaxValue;
                Task = TaskType.Invalid;

                if (tokens.Length > 0 &&
                    tokens[0].Length == 7 &&
                    tokens[0].EndsWith(">"))
                {
                    // Close enough.  Look for the task tag and parse out the (octal) address
                    switch (tokens[0].Substring(0, 2))
                    {
                        case "EM":
                            Task = TaskType.Emulator;
                            break;

                        case "OR":
                            Task = TaskType.Orbit;
                            break;

                        case "SE":
                            Task = TaskType.DiskSector;
                            break;

                        case "EN":
                            Task = TaskType.Ethernet;
                            break;

                        case "MR":
                            Task = TaskType.MemoryRefresh;
                            break;

                        case "DW":
                            Task = TaskType.DisplayWord;
                            break;

                        case "CU":
                            Task = TaskType.Cursor;
                            break;

                        case "DH":
                            Task = TaskType.DisplayHorizontal;
                            break;

                        case "DV":
                            Task = TaskType.DisplayVertical;
                            break;

                        case "PA":
                            Task = TaskType.Parity;
                            break;

                        case "KW":
                            Task = TaskType.DiskWord;
                            break;

                        case "XM":  //XMesa code, which runs in the Emulator task
                            Task = TaskType.Emulator;
                            break;

                        default:
                            Task = TaskType.Invalid;
                            break;
                    }

                    if (Task != TaskType.Invalid)
                    {
                        try
                        {
                            // Belongs to a task, so we can grab the address out as well
                            Address = Convert.ToUInt32( sourceText.Substring(2, 4), 8);
                            annotated = true;
                        }
                        catch
                        {
                            // That didn't work for whatever reason, just treat this as a normal source line.
                            annotated = false;
                        }

                        string sourceCode = sourceText.Substring(tokens[0].Length, sourceText.Length - tokens[0].Length);
                        // Remove leading space if present
                        if (sourceCode.StartsWith(" "))
                        {
                            sourceCode = sourceCode.Substring(1);
                        }

                        Text = UnTabify(sourceCode);
                    }
                    else
                    {
                        // We will just display this as a non-source line
                        annotated = false;
                    }
                }

                if (!annotated)
                {
                    Text = UnTabify(sourceText);
                    Address = uint.MaxValue;
                    Task = TaskType.Invalid;
                }
            }

            public string Text;
            public uint Address;
            public TaskType Task;

            /// <summary>
            /// Converts tabs in the given string to 8 space tabulation.  As it should be.
            /// </summary>
            /// <param name="tabified"></param>
            /// <returns></returns>
            private string UnTabify(string tabified)
            {
                StringBuilder untabified = new StringBuilder();

                int column = 0;

                foreach (char c in tabified)
                {
                    if (c == '\t')
                    {
                        untabified.Append(" ");
                        column++;
                        while ((column % 8) != 0)
                        {
                            untabified.Append(" ");
                            column++;
                        }
                    }
                    else
                    {
                        untabified.Append(c);
                        column++;
                    }


                }

                return untabified.ToString();
            }
        }

        private void OnExecutionError(Exception e)
        {
            _lastExceptionText = e.Message;
            _execState = ExecutionState.InternalError;
        }

        private void HighlightCurrentSourceLines()
        {
            int ucodeBank = (int)_system.CPU.UCodeMemory.GetBank(_system.CPU.CurrentTask.TaskType);
            if (ucodeBank < 2)
            {
                // ROM (w/source)
                _uCodeScrollToLine = _ucodeSourceIndex[ucodeBank, _system.CPU.CurrentTask.MPC];
            }
            else
            {
                // RAM (just disassembly)
                _uCodeScrollToLine = _system.CPU.CurrentTask.MPC;
            }
            _uCodeSelectedBank = ucodeBank;
            _novaScrollToLine = _system.CPU.R[6];
        }

        private bool OnExecutionStep()
        {
            
            switch (_execType)
            {
                case ExecutionType.Auto:
                    // Highlight line and continue
                    HighlightCurrentSourceLines();
                    // TODO: need to run the UI in lockstep: how?
                    return false; /* keep going */

                case ExecutionType.Step:
                    // Highlight line and stop
                    HighlightCurrentSourceLines();
                    return true;  /* break always */

                case ExecutionType.Normal:
                case ExecutionType.NextTask:
                case ExecutionType.NextNovaInstruction:
                    int ucodeBank = (int)_system.CPU.UCodeMemory.GetBank(_system.CPU.CurrentTask.TaskType);
                    // See if we need to stop here
                    if (_execAbort ||                                               // The Stop button was hit
                        _microcodeBreakpointEnabled[ucodeBank,
                                _system.CPU.CurrentTask.MPC] ||                     // A microcode breakpoint was hit
                        (_execType == ExecutionType.NextTask &&
                            _system.CPU.NextTask != null &&
                            _system.CPU.NextTask != _system.CPU.CurrentTask) ||     // The next task was switched to
                        (_system.CPU.CurrentTask.MPC == 0x10 &&                     // MPC is 20(octal) meaning a new Nova instruction and...
                            (_novaBreakpointEnabled[_system.CPU.R[6]] ||            // A breakpoint is set here
                             _execType == ExecutionType.NextNovaInstruction)))      // or we're running only a single Nova instruction.                              
                    {
                        if (!_execAbort)
                        {
                            _execState = ExecutionState.BreakpointStop;
                            HighlightCurrentSourceLines();
                        }

                        _execAbort = false;
                        return true;
                    }

                    break;
            }

            return false;
        }

        private enum ExecutionType
        {
            None = 0,
            Step,
            Auto,
            Normal,
            NextTask,
            NextNovaInstruction,
        }

        private enum ExecutionState
        {
            Stopped = 0,
            SingleStep,
            AutoStep,
            Running,
            BreakpointStop,
            InternalError,
        }

        private struct ReservedMemoryEntry
        {
            public ReservedMemoryEntry(ushort address, string name)
            {
                Address = address;
                Name = name;
            }

            public ushort Address;
            public string Name;
        }

        private ReservedMemoryEntry[] _reservedMemoryEntries =
        {
            new ReservedMemoryEntry(0x110, "DASTART"),
            new ReservedMemoryEntry(0x111, "V.INT"),
            new ReservedMemoryEntry(0x112, "ITQUAN"),
            new ReservedMemoryEntry(0x113, "ITBITS"),
            new ReservedMemoryEntry(0x114, "MOUSEX"),
            new ReservedMemoryEntry(0x115, "MOUSEY"),
            new ReservedMemoryEntry(0x116, "CURSORX"),
            new ReservedMemoryEntry(0x117, "CURSORY"),
            new ReservedMemoryEntry(0x118, "RTC"),
            new ReservedMemoryEntry(0x119, "CURMAP0"),
            new ReservedMemoryEntry(0x11a, "CURMAP1"),
            new ReservedMemoryEntry(0x11b, "CURMAP2"),
            new ReservedMemoryEntry(0x11c, "CURMAP3"),
            new ReservedMemoryEntry(0x11d, "CURMAP4"),
            new ReservedMemoryEntry(0x11e, "CURMAP5"),
            new ReservedMemoryEntry(0x11f, "CURMAP6"),
            new ReservedMemoryEntry(0x120, "CURMAP7"),
            new ReservedMemoryEntry(0x121, "CURMAP8"),
            new ReservedMemoryEntry(0x122, "CURMAP9"),
            new ReservedMemoryEntry(0x123, "CURMAP10"),
            new ReservedMemoryEntry(0x124, "CURMAP11"),
            new ReservedMemoryEntry(0x125, "CURMAP12"),
            new ReservedMemoryEntry(0x126, "CURMAP13"),
            new ReservedMemoryEntry(0x127, "CURMAP14"),
            new ReservedMemoryEntry(0x128, "CURMAP15"),
            new ReservedMemoryEntry(0x12a, "WW"),
            new ReservedMemoryEntry(0x12b, "ACTIVE"),
            new ReservedMemoryEntry(0x140, "PCLOC"),
            new ReservedMemoryEntry(0x141, "INTVEC0"),
            new ReservedMemoryEntry(0x142, "INTVEC1"),
            new ReservedMemoryEntry(0x143, "INTVEC2"),
            new ReservedMemoryEntry(0x144, "INTVEC3"),
            new ReservedMemoryEntry(0x145, "INTVEC4"),
            new ReservedMemoryEntry(0x146, "INTVEC5"),
            new ReservedMemoryEntry(0x147, "INTVEC6"),
            new ReservedMemoryEntry(0x148, "INTVEC7"),
            new ReservedMemoryEntry(0x149, "INTVEC8"),
            new ReservedMemoryEntry(0x14a, "INTVEC9"),
            new ReservedMemoryEntry(0x14b, "INTVEC10"),
            new ReservedMemoryEntry(0x14c, "INTVEC11"),
            new ReservedMemoryEntry(0x14d, "INTVEC12"),
            new ReservedMemoryEntry(0x14e, "INTVEC13"),
            new ReservedMemoryEntry(0x14f, "INTVEC14"),
            new ReservedMemoryEntry(0x151, "KBLK"),
            new ReservedMemoryEntry(0x152, "KSTAT"),
            new ReservedMemoryEntry(0x153, "KADDR"),
            new ReservedMemoryEntry(0x154, "S.INTBM"),
            new ReservedMemoryEntry(0x155, "ITTIM"),
            new ReservedMemoryEntry(0x156, "TRAPPC"),
            new ReservedMemoryEntry(0x180, "EPLOC"),
            new ReservedMemoryEntry(0x181, "EBLOC"),
            new ReservedMemoryEntry(0x182, "EELOC"),
            new ReservedMemoryEntry(0x183, "ELLOC"),
            new ReservedMemoryEntry(0x184, "EICLOC"),
            new ReservedMemoryEntry(0x185, "EIPLOC"),
            new ReservedMemoryEntry(0x186, "EOCLOC"),
            new ReservedMemoryEntry(0x187, "EOPLOC"),
            new ReservedMemoryEntry(0x188, "EHLOC"),
        };

        private AltoSystem _system;

        // Unicode character for the Arrow used by Alto microcode
        private const char _arrowChar = (char)0x2190;

        // Execution / error state
        private bool _execAbort;
        private ExecutionState _execState;
        private ExecutionType _execType;
        private string _lastExceptionText;

        private delegate void StepDelegate();

        // Microcode source code
        private List<SourceLine>[] _ucodeSource;

        private string _ucodeAddressInput;

        // Maps from address to line # in the above
        private int[,] _ucodeSourceIndex;
        private int _uCodeScrollToLine;
        private int _uCodeSelectedBank;

        private int _novaScrollToLine;

        // Microcode Debugger breakpoints; one entry per address since we only need
        // to worry about a 10 bit address space, this is fast and uses little memory.
        private bool[,] _microcodeBreakpointEnabled;

        // Nova Debugger breakpoints; same as above
        private bool[] _novaBreakpointEnabled;
    }
}