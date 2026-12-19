using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace UiLib
{
    public class AboutDialog : UiDialogBase
    {
        public AboutDialog() : base("About ContrAlto")
        {

        }

        protected override void RenderImpl()
        {
            Ui.Text($"ContrAlto v2.0");
            Ui.Text($"A Xerox Alto Emulator");
            Ui.Text("(c) 2015-2026 J. Dersch");
            Ui.TextLink("https://github.com/jdersch/Contralto2", "https://github.com/jdersch/Contralto2");
            Ui.Text("");

            Ui.SeparatorText("Special Thanks");
            if (Ui.BeginChild("thanks", new System.Numerics.Vector2(400, 300)))
            {
                foreach (string entry in _thanksToList)
                {
                    Ui.Text(entry);
                }
                Ui.EndChild();
            }

            Ui.Separator();

            if (Ui.Button("OK"))
            {
                _isOpen = false;
                Ui.CloseCurrentPopup();
            }
        }

        private string[] _thanksToList =
        {
            "",                        
            "For archival of documentation and media",
            "without which this emulator would not have",
            "been possible:",
            "  Al Kossow and bitsavers.org",
            "",
            "For encouragement and support:",
            "  Ted Kaehler",
            "  Dan Ingalls",
            "  Alan Kay",
            "  Robert Sproull",
            "  Robert Garner",
            "  John Shoch",
            "  Stephen Jones",
            "  Robert Michaels",
            "  Rich Alderson",
            "  Ian King",
            "  Chris Hanson",
            "",
            "For giving me a place to hack on this:",
            "  The Living Computer Museum (RIP)",
            "",
            "For inventing the future:",
            "  Chuck Thacker",
            "  Alan Kay",
            "  Ed McCreight",
            "  Butler Lampson",
            "  Robert Sproull",
            "  Dave Boggs",
            "  Ted Kaehler",
            "  Dan Ingalls",
            "  Adele Goldberg",
            "  Robert Garner",
            "",
            "  ...and anyone I've forgotten to list here."
        };

    }
}
