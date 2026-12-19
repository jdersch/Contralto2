using System;
using System.Collections.Generic;
using System.Text;

namespace ContraltoUI
{
    internal class Helpers
    {
        public static string ToOctalString(ushort value, bool pad)
        {
            if (pad)
            {
                return System.Convert.ToString(value, 8).PadLeft(6, '0');
            }

            return System.Convert.ToString(value, 8);
        }

        public static string ToOctalString(byte value, bool pad)
        {
            if (pad)
            {
                return System.Convert.ToString(value, 8).PadLeft(3, '0');
            }

            return System.Convert.ToString(value, 8);
        }
    }
}
