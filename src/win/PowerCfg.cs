// SPDX-License-Identifier: GPL-3.0-or-later
// Ohman, Windows only: the processor boost mode (PERFBOOSTMODE) of the active power scheme through powercfg.exe,
// and Windows Game Mode read from the registry. Engine.BoostRead, BoostWrite and GameModeRead point here.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Microsoft.Win32;

namespace Ohman {

    static class PowerCfg {
        const int WaitMs = 5000;
        const string Boost = "SCHEME_CURRENT SUB_PROCESSOR PERFBOOSTMODE";

        /// <summary>PERFBOOSTMODE on AC and DC (0 disabled, 1 enabled, 2 aggressive, 3 efficient); false when unreadable.
        /// The query text is localized, so only its last two hex values are read: the AC index, then the DC index.</summary>
        public static bool ReadBoost(
            out int ac,
            out int dc
        ) {
            ac = -1;
            dc = -1;
            string text;
            if (Run("/query " + Boost, out text) != null) {
                return false;
            }
            int last = text.LastIndexOf("0x", StringComparison.OrdinalIgnoreCase);
            int before = last > 0 ? text.LastIndexOf("0x", last - 1, StringComparison.OrdinalIgnoreCase) : -1;
            if (before < 0) {
                return false;
            }
            return Hex(text, before, out ac) && Hex(text, last, out dc);
        }

        /// <summary>Both indexes, then the scheme made active again so they take effect; null when done, else why.</summary>
        public static string WriteBoost(
            int ac,
            int dc
        ) {
            string text;
            string why = Run("/setacvalueindex " + Boost + " " + ac, out text);
            if (why == null) why = Run("/setdcvalueindex " + Boost + " " + dc, out text);
            if (why == null) why = Run("/setactive SCHEME_CURRENT", out text);
            return why;
        }

        /// <summary>Windows Game Mode: 1 on, 0 off, -1 never set (Windows has it on).</summary>
        public static int GameMode() {
            try {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\GameBar")) {
                    object v = key == null ? null : key.GetValue("AutoGameModeEnabled");
                    if (v is int) return (int)v == 0 ? 0 : 1;
                    return -1;
                }
            }
            catch (Exception ex) {
                Log.Write("game mode: " + ex.Message);
                return -1;
            }
        }

        static bool Hex(
            string text,
            int at,
            out int value
        ) {
            int end = at + 2;
            while (end < text.Length && Uri.IsHexDigit(text[end])) end++;
            return int.TryParse(text.Substring(at + 2, end - at - 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>powercfg.exe with args, no window, at most WaitMs; null when it exits 0, else why.</summary>
        static string Run(
            string args,
            out string output
        ) {
            output = "";
            ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "powercfg.exe"), args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            try {
                using (Process p = Process.Start(psi)) {
                    output = p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit(WaitMs)) return "powercfg " + args + " did not finish in " + WaitMs / 1000 + " s";
                    return p.ExitCode == 0 ? null : "powercfg " + args + " exited " + p.ExitCode;
                }
            }
            catch (Exception ex) {
                return "powercfg: " + ex.Message;
            }
        }
    }
}
