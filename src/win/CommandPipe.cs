// SPDX-License-Identifier: GPL-3.0-or-later
// Ohman, Windows only: the command pipe that tools\ohmanctl.exe and Ohman.exe --cmd talk to.
// One request line per connection (at most 4 KB, sent within 5 s); the reply is "code\ntext".
// Codes: 0 ok, 1 rejected; the client adds 2 not running and 3 timeout.
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace Ohman {
    static class CommandPipe {
        public const int MaxBytes = 4096;
        public const int TimeoutMs = 5000;
        public const int ConnectMs = 2000;
        public const int Ok = 0, Rejected = 1, NotRunning = 2, TimedOut = 3;
        const int ClientLogGapMs = 60000;
        static readonly Stopwatch since = Stopwatch.StartNew();
        static long clientLoggedAt = -ClientLogGapMs;
        static int clientQuiet;
        const string Verbs = "status | get K | set K=V... | keys | help | mode eco|balanced|performance|unleash | fan auto|manual [L1 L2]|pct N|curve [T:L,...]|max | apply | readback";
        static Engine engine;
        static string pipeName;

        /// <summary>Serve instance+"_Cmd" on a background thread for the life of the process.</summary>
        public static void Start(
            Engine e,
            string instance
        ) {
            engine = e;
            pipeName = instance + "_Cmd";
            Thread t = new Thread(Serve);
            t.IsBackground = true;
            t.Name = "command-pipe";
            t.Start();
        }

        /// <summary>The user who runs Ohman, Administrators and SYSTEM; network logons denied, so remote clients fail.</summary>
        static PipeSecurity Acl() {
            PipeSecurity sec = new PipeSecurity();
            sec.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
            sec.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
            sec.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), PipeAccessRights.ReadWrite, AccessControlType.Allow));
            sec.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), PipeAccessRights.ReadWrite, AccessControlType.Allow));
            return sec;
        }

        static void Serve() {
            // Only failures to open or listen count, and a connection resets them: a client that connects and
            // goes away (or sends junk) ends its own connection, never the server.
            int failures = 0;
            Log.Write("command pipe: listening on " + pipeName);
            while (failures < 5) {
                NamedPipeServerStream pipe = null;
                bool connected = false;
                try {
                    pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, MaxBytes, MaxBytes, Acl());
                    pipe.WaitForConnection();
                    connected = true;
                    failures = 0;
                    string request = ReadUntil(pipe, MaxBytes, true);
                    string reply = Reply(Rejected, "rejected: no request line within " + TimeoutMs / 1000 + " s or over " + MaxBytes + " bytes");
                    if (request != null) {
                        reply = Respond(request);
                    }
                    // a client that never takes the reply ends its own connection after TimeoutMs; closing the
                    // handle (no disconnect) leaves a written reply readable, so no unbounded drain wait
                    byte[] bytes = Encoding.UTF8.GetBytes(reply);
                    IAsyncResult sent = pipe.BeginWrite(bytes, 0, bytes.Length, null, null);
                    if (!sent.AsyncWaitHandle.WaitOne(TimeoutMs)) {
                        throw new TimeoutException("reply not taken within " + TimeoutMs / 1000 + " s");
                    }
                    pipe.EndWrite(sent);
                }
                catch (Exception ex) {
                    if (connected) {
                        LogClient(ex.Message);
                        continue;
                    }
                    failures++;
                    Log.Write("command pipe: " + ex.Message);
                }
                finally {
                    if (pipe != null) {
                        pipe.Dispose();
                    }
                }
            }
            Log.Write("command pipe: stopped after 5 failures in a row");
        }

        /// <summary>A failed connection logs at most once per ClientLogGapMs; the next line counts the ones held back.</summary>
        static void LogClient(string message) {
            long now = since.ElapsedMilliseconds;
            if (now - clientLoggedAt < ClientLogGapMs) {
                clientQuiet++;
                return;
            }
            string held = clientQuiet > 0 ? " (" + clientQuiet + " more held back since the last line)" : "";
            clientLoggedAt = now;
            clientQuiet = 0;
            Log.Write("command pipe: client: " + message + held);
        }

        /// <summary>Bytes up to the first newline (line) or the end of the stream, within TimeoutMs and limit; null otherwise.</summary>
        static string ReadUntil(
            Stream pipe,
            int limit,
            bool line
        ) {
            byte[] buf = new byte[limit + 1];
            int got = 0;
            Stopwatch clock = Stopwatch.StartNew();
            while (got <= limit) {
                int left = TimeoutMs - (int)clock.ElapsedMilliseconds;
                if (left <= 0) {
                    return null;
                }
                IAsyncResult ar = pipe.BeginRead(buf, got, buf.Length - got, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(left)) {
                    return null;
                }
                int n = pipe.EndRead(ar);
                if (n == 0) {
                    return Encoding.UTF8.GetString(buf, 0, got);
                }
                int end = Array.IndexOf(buf, (byte)'\n', got, n);
                got += n;
                if (line && end >= 0) {
                    return Encoding.UTF8.GetString(buf, 0, end);
                }
            }
            return null;
        }

        static string Respond(string request) {
            try {
                return Handle(request);
            }
            catch (Exception ex) {
                Log.Write("command pipe: '" + request + "' failed: " + ex);
                return Reply(Rejected, "rejected: " + ex.Message);
            }
        }

        static string Handle(string request) {
            // 1. --json anywhere asks status, readback, get and keys for one JSON value
            string[] all = request.Trim().Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            bool json = Array.Exists(all, delegate(string w) { return string.Equals(w, "--json", StringComparison.OrdinalIgnoreCase); });
            string[] words = Array.FindAll(all, delegate(string w) { return !string.Equals(w, "--json", StringComparison.OrdinalIgnoreCase); });
            if (words.Length == 0) {
                return Reply(Rejected, "rejected: empty request; verbs: " + Verbs);
            }
            string verb = words[0].ToLowerInvariant();
            string rest = string.Join(" ", words, 1, words.Length - 1);
            if (verb == "status") {
                return Reply(Ok, json ? Json(engine.StateText()) : engine.StateText());
            }
            if (verb == "readback") {
                return Reply(Ok, json ? Json(engine.Readback()) : engine.Readback());
            }
            if (verb == "get") {
                return Get(rest, json);
            }
            if (verb == "keys") {
                return Reply(Ok, Keys(json));
            }
            if (verb == "help") {
                return Reply(Ok, "verbs: " + Verbs + "\n--json after status, get, keys or readback answers JSON\nkeys (key = current | type | bounds | default):\n" + Keys(false));
            }
            if (verb == "set") {
                return Set(words);
            }
            if (verb == "mode") {
                return One("Mode", rest);
            }
            if (verb == "fan") {
                return Fan(words);
            }
            if (verb == "apply") {
                engine.ApplyAll(false);
                return Reply(Ok, "ok");
            }
            return Reply(Rejected, "rejected: unknown verb '" + words[0] + "'; verbs: " + Verbs);
        }

        static string Get(
            string key,
            bool json
        ) {
            foreach (string line in engine.StateText().Split('\n')) {
                int eq = line.IndexOf('=');
                if (eq > 0 && string.Equals(line.Substring(0, eq), key, StringComparison.OrdinalIgnoreCase)) {
                    return Reply(Ok, json ? Json(line) : line);
                }
            }
            return Reply(Rejected, "rejected: unknown key '" + key + "'");
        }

        /// <summary>Every key, one line each, or a JSON array of { key, type, bounds, default, current, offered }.</summary>
        static string Keys(bool json) {
            StringBuilder sb = new StringBuilder();
            foreach (string[] row in engine.KeyCatalog()) {
                if (json) {
                    sb.Append(sb.Length == 0 ? "[" : ",").Append("{\"key\":").Append(Str(row[0])).Append(",\"type\":").Append(Str(row[1]))
                        .Append(",\"bounds\":").Append(Str(row[2])).Append(",\"default\":").Append(Str(row[3]))
                        .Append(",\"current\":").Append(Value(row[4])).Append(",\"offered\":").Append(row[5] == "yes" ? "true" : "false").Append('}');
                    continue;
                }
                if (sb.Length > 0) {
                    sb.Append('\n');
                }
                sb.Append(row[0]).Append(" = ").Append(row[4]).Append(" | ").Append(row[1]);
                if (row[2].Length > 0) sb.Append(" | ").Append(row[2]);
                if (row[3].Length > 0) sb.Append(" | default ").Append(row[3]);
                if (row[5] != "yes") sb.Append(" [not offered here]");
            }
            return json ? (sb.Length == 0 ? "[]" : sb.Append(']').ToString()) : sb.ToString();
        }

        /// <summary>key=value lines as one JSON object; whole numbers and True/False unquoted.</summary>
        static string Json(string lines) {
            StringBuilder sb = new StringBuilder("{");
            foreach (string line in lines.Split('\n')) {
                int eq = line.IndexOf('=');
                if (eq <= 0) {
                    continue;
                }
                if (sb.Length > 1) {
                    sb.Append(',');
                }
                sb.Append(Str(line.Substring(0, eq))).Append(':').Append(Value(line.Substring(eq + 1).TrimEnd('\r')));
            }
            return sb.Append('}').ToString();
        }

        static string Value(string v) {
            int n;
            if (int.TryParse(v, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out n)) {
                return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            if (v == "True" || v == "False") {
                return v.ToLowerInvariant();
            }
            return Str(v);
        }

        static string Str(string s) {
            StringBuilder sb = new StringBuilder("\"");
            foreach (char c in s) {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }

        /// <summary>Every K=V in order; code 1 when any one is rejected.</summary>
        static string Set(string[] words) {
            if (words.Length < 2) {
                return Reply(Rejected, "rejected: set needs K=V");
            }
            StringBuilder sb = new StringBuilder();
            int code = Ok;
            for (int i = 1; i < words.Length; i++) {
                int eq = words[i].IndexOf('=');
                string result = "rejected: '" + words[i] + "' is not K=V";
                if (eq > 0) {
                    result = engine.ApplyKey(words[i].Substring(0, eq), words[i].Substring(eq + 1));
                }
                if (result != "ok") {
                    code = Rejected;
                }
                if (sb.Length > 0) {
                    sb.Append('\n');
                }
                sb.Append(words[i]).Append(": ").Append(result);
            }
            return Reply(code, sb.ToString());
        }

        /// <summary>fan auto | max | manual [L1 L2] | pct N | curve [T:L,...]</summary>
        static string Fan(string[] words) {
            if (words.Length < 2) {
                return Reply(Rejected, "rejected: fan needs auto, manual, pct, curve or max");
            }
            string how = words[1].ToLowerInvariant();
            string rest = string.Join(" ", words, 2, words.Length - 2);
            if (how == "pct") {
                return One("SystemFanPct", rest);
            }
            if (how == "manual" && rest.Length > 0) {
                return One("FanLevels", rest);
            }
            if (how == "curve" && rest.Length > 0) {
                return One("FanCurve", rest);
            }
            if (rest.Length > 0) {
                return Reply(Rejected, "rejected: fan " + how + " takes no values");
            }
            return One("Fan", how);
        }

        static string One(
            string key,
            string value
        ) {
            string result = engine.ApplyKey(key, value);
            if (result == "ok") {
                return Reply(Ok, result);
            }
            return Reply(Rejected, result);
        }

        static string Reply(
            int code,
            string text
        ) {
            return code + "\n" + text;
        }

        /// <summary>Client side: one request to instance+"_Cmd"; returns the code and the reply text.</summary>
        public static int Send(
            string instance,
            string text,
            out string reply
        ) {
            reply = "not running: no " + instance + " instance answers on its command pipe";
            using (NamedPipeClientStream pipe = new NamedPipeClientStream(".", instance + "_Cmd", PipeDirection.InOut, PipeOptions.Asynchronous)) {
                if (!Connect(pipe)) {
                    return NotRunning;
                }
                byte[] bytes = Encoding.UTF8.GetBytes(text.Replace('\r', ' ').Replace('\n', ' ') + "\n");
                pipe.Write(bytes, 0, bytes.Length);
                pipe.Flush();
                string raw = ReadUntil(pipe, 1 << 20, false);
                if (raw == null) {
                    reply = "timeout: no reply within " + TimeoutMs / 1000 + " s";
                    return TimedOut;
                }
                int nl = raw.IndexOf('\n');
                int code;
                if (nl < 0 || !int.TryParse(raw.Substring(0, nl), out code)) {
                    reply = "rejected: malformed reply '" + raw + "'";
                    return Rejected;
                }
                reply = raw.Substring(nl + 1);
                return code;
            }
        }

        static bool Connect(NamedPipeClientStream pipe) {
            try {
                pipe.Connect(ConnectMs);
                return true;
            }
            catch (TimeoutException) {
                return false;
            }
            catch (IOException) {
                return false;
            }
            catch (UnauthorizedAccessException) {
                return false;
            }
        }
    }
}
