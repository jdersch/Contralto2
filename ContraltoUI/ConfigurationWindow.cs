using Contralto;
using Contralto.IO;
using Hexa.NET.SDL3;
using iText.Commons.Actions.Processors;
using SharpPcap;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;

using UiLib;

namespace ContraltoUI
{
    internal class ConfigurationWindow : UiDialogBase
    {
        public ConfigurationWindow(Configuration altoConfig) : base("Configuration")
        {
            _config = new Configuration(altoConfig);
            _ethernetAddressInput = Helpers.ToOctalString(_config.HostAddress, true);
        }

        protected override void RenderImpl()
        {

            if (Ui.BeginTabGroup("ConfigTabs"))
            {
                if (Ui.BeginTab("Processor"))
                {
                    Ui.SeparatorText("Processor Type");
                    Ui.BeginGroup();
                    for (SystemType t = SystemType.AltoI; t <= SystemType.ThreeKRam; t++)
                    {
                        if (Ui.RadioButton(t.ToString(), t == _config.SystemType))
                        {
                            _config.SystemType = t;
                        }
                    }
                    Ui.EndGroup();
                    Ui.SeparatorText("Memory");

                    if (_config.SystemType == SystemType.AltoI)
                    {
                        Ui.Text("64KW");
                    }
                    else
                    {
                        if (Ui.BeginCombo("Memory Size", $"{_config.MemorySize * 64}KW"))
                        {
                            for (int i = 1; i < 5; i++)
                            {
                                if (Ui.Selectable($"{i * 64}KW", i == _config.MemorySize))
                                {
                                    _config.MemorySize = i;
                                }
                            }
                            Ui.EndCombo();
                        }
                    }
                    Ui.EndTab();
                }

                if (Ui.BeginTab("Ethernet"))
                {
                    Ui.SeparatorText("Address");
                    string lastValue = _ethernetAddressInput;
                    Ui.InputTextNumber("Ethernet Address (octal)", ref _ethernetAddressInput, 2048);

                    Ui.ValidateNumber(
                        _ethernetAddressInput,
                        ref _config.HostAddress,
                        8,
                        1,
                        254,
                        "Invalid octal value",
                        "Value must be between 1 and 376");

                    Ui.SeparatorText("Host Ethernet Encapsulation");

                    Ui.BeginGroup();
                    for (PacketInterfaceType e = PacketInterfaceType.EthernetEncapsulation; e <= PacketInterfaceType.None; e++)
                    {
                        if (Ui.RadioButton(
                            _hostPacketInterfaceTypes[(int)e],
                            e == _config.HostPacketInterfaceType))
                        {
                            _config.HostPacketInterfaceType = e;
                        }
                        Ui.SameLine();
                    }
                    Ui.EndGroup();

                    Ui.SeparatorText("Host Ethernet Interface");

                    IEnumerable<string> interfaceNames;
                    switch (_config.HostPacketInterfaceType)
                    {
                        case PacketInterfaceType.UDPEncapsulation:
                            interfaceNames = NetworkInterface.GetAllNetworkInterfaces().Select(d => d.Name);
                            break;

                        case PacketInterfaceType.EthernetEncapsulation:
                            interfaceNames = CaptureDeviceList.Instance.Select(d => d.Description);
                            break;

                        default:
                            interfaceNames = new List<string>();
                            break;
                    }

                    if (Ui.BeginListBox(String.Empty, new Vector2(480, 140)))
                    {
                        foreach (string name in interfaceNames)
                        {
                            if (Ui.Selectable(name, name == _config.HostPacketInterfaceName))
                            {
                                _config.HostPacketInterfaceName = name;
                            }
                        }

                        Ui.EndListBox();
                    }
                    Ui.EndTab();
                }

                if (Ui.BeginTab("Display"))
                {
                    Ui.SeparatorText("Display Options");
                    if (Ui.BeginCombo("Display Scale", $"{_config.DisplayScale}x"))
                    {
                        for (int i = 1; i < 5; i++)
                        {
                            if (Ui.Selectable($"{i}x", i == _config.DisplayScale))
                            {
                                _config.DisplayScale = i;
                            }
                        }
                        Ui.EndCombo();
                    }

                    Ui.Checkbox("Stretch Fullscreen Display", ref _config.FullScreenStretch);
                    Ui.Checkbox("Slow Phosphor Simulation", ref _config.SlowPhosphorSimulation);

                    Ui.EndTab();
                }

                if (Ui.BeginTab("Printing"))
                {
                    Ui.SeparatorText("Printing Options");

                    Ui.Checkbox("Enable Printing", ref _config.EnablePrinting);
                    Ui.InputText("Print output path", ref _config.PrintOutputPath, 2048);
                    Ui.SameLine();
                    if (Ui.Button("Browse..."))
                    {
                        string startingPath = string.IsNullOrWhiteSpace(_config.PrintOutputPath) ? "." : _config.PrintOutputPath;
                        FileDialog browse = new FileDialog(
                            FileDialogType.DirectoryPick,
                            "Choose a directory for print output",
                            startingPath,
                            null,
                            selected =>
                            {
                                if (!string.IsNullOrWhiteSpace(selected))
                                {
                                    _config.PrintOutputPath = selected;
                                }
                            }
                            );

                        browse.Open();

                        AddSubWindow(browse);
                    }

                    Ui.Checkbox("Reverse output page order", ref _config.ReversePageOrder);

                    Ui.InputInt("Raster Offset X", ref _config.PageRasterOffsetX);
                    Ui.InputInt("Raster Offset Y", ref _config.PageRasterOffsetY);

                    Ui.EndTab();
                }

                if (Ui.BeginTab("Audio"))
                {
                    Ui.SeparatorText("Audio Options");
                    Ui.Checkbox("Enable Audio DAC", ref _config.EnableAudioDAC);
                    Ui.Checkbox("Enable Audio Capture", ref _config.EnableAudioDACCapture);

                    Ui.BeginDisabled(!_config.EnableAudioDACCapture);

                    Ui.InputText("Audio capture path", ref _config.AudioDACCapturePath, 2048);
                    Ui.SameLine();
                    if (Ui.Button("Browse..."))
                    {
                        string startingPath = string.IsNullOrWhiteSpace(_config.AudioDACCapturePath) ? "." : _config.AudioDACCapturePath;
                        FileDialog browse = new FileDialog(
                            FileDialogType.DirectoryPick,
                            "Choose a directory for audio capture",
                            startingPath,
                            null,
                            selected =>
                            {
                                if (!string.IsNullOrWhiteSpace(selected))
                                {
                                    _config.AudioDACCapturePath = selected;
                                }
                            }
                            );

                        browse.Open();
                        AddSubWindow(browse);
                    }

                    Ui.EndDisabled();

                    Ui.EndTab();
                }

                if (Ui.BeginTab("Emulation"))
                {
                    Ui.SeparatorText("Options");

                    Ui.Checkbox("Throttle execution", ref _config.ThrottleSpeed);
                    Ui.Checkbox("Pause system when ContrAlto window loses focus", ref _config.PauseWhenNotActive);

                    Ui.EndTab();
                }

                Ui.EndTabGroup();
            }

            if (Ui.Button("OK"))
            {
                _opened = false;
                Ui.CloseCurrentPopup();

                // actually apply settings
            }

            Ui.SameLine();
            if (Ui.Button("Cancel"))
            {
                _opened = false;
                Ui.CloseCurrentPopup();
            }
        }

        private string _ethernetAddressInput;

        private bool _opened;
        private Configuration _config;


        private static string[] _hostPacketInterfaceTypes =
        {
            "Raw Ethernet", "UDP", "None"
        };
    }
}
