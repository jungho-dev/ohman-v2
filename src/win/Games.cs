// SPDX-License-Identifier: GPL-3.0-or-later
// Ohman, Windows only: is a game running? The game profile (Engine.GameScan) asks every 5 s. A game is an exe
// on CapFrameX's list (games.txt) that the deny list lets through, or one the owner typed into GameExtra.
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Ohman {

    public static partial class Games {
        /// <summary>The first running game's exe stem, lower case, or null. extra: exe names split by ; or ,.</summary>
        public static string Running(string extra) {
            // 1. the owner's own names, without .exe
            if (names == null) names = LoadNames();
            HashSet<string> own = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string part in (extra ?? "").Split(new char[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)) {
                string stem = part.Trim();
                if (stem.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) stem = stem.Substring(0, stem.Length - 4);
                if (stem.Length > 0) own.Add(stem);
            }

            // 2. the processes, each one released
            string found = null;
            foreach (Process p in Process.GetProcesses()) {
                string stem = "";
                try {
                    stem = p.ProcessName;
                }
                catch (InvalidOperationException) {
                    stem = "";
                }
                p.Dispose();
                bool game = own.Contains(stem) || (names.ContainsKey(stem) && !Denied(stem));
                if (found == null && stem.Length > 0 && game) found = stem.ToLowerInvariant();
            }
            return found;
        }
    }
}
