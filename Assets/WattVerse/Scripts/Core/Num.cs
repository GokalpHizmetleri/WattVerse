using System;
using System.Globalization;

namespace WattVerse
{
    public static class Num
    {
        static readonly string[] Suffix = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };

        public static string Fmt(double v, int decimals = 1)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "inf";
            bool neg = v < 0; v = Math.Abs(v);
            string s;
            if (v < 1000) s = v < 10 && v % 1 != 0 ? v.ToString("0.#", CultureInfo.InvariantCulture) : Math.Floor(v).ToString("0", CultureInfo.InvariantCulture);
            else
            {
                int i = 0;
                while (v >= 1000 && i < Suffix.Length - 1) { v /= 1000; i++; }
                if (v >= 1000) s = v.ToString("0.##e0", CultureInfo.InvariantCulture);
                else s = v.ToString(v >= 100 ? "0" : (decimals >= 2 ? "0.00" : "0.0"), CultureInfo.InvariantCulture) + Suffix[i];
            }
            return neg ? "-" + s : s;
        }

        public static string Money(double v) => "$" + Fmt(v);

        public static string Time(double seconds)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, seconds));
            if (t.TotalHours >= 1) return $"{(int)t.TotalHours}sa {t.Minutes}dk";
            if (t.TotalMinutes >= 1) return $"{t.Minutes}dk {t.Seconds}sn";
            return $"{t.Seconds}sn";
        }
    }
}
