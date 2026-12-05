// SPDX-License-Identifier: GPL-3.0-or-later
// ohmanctl: command-line client for the running Ohman (src\win\CommandPipe.cs holds the server).
//   ohmanctl [--demo] status | get K | set K=V... | keys | help | mode eco|balanced|performance|unleash
//   ohmanctl [--demo] fan auto|manual [L1 L2]|pct N|curve [T:L,...]|max | apply | readback
//   --json after status, get, keys or readback prints one JSON value. Errors go to stderr; nothing prompts.
// Exit code: 0 ok, 1 rejected, 2 not running, 3 timeout. --demo talks to the simulated instance.
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;

namespace Ohman {
    static class OhmanCtl {
        const int TimeoutMs = 5000;
        const int ConnectMs = 2000;
        const int MaxRequest = 4096;
        const int Rejected = 1, NotRunning = 2, TimedOut = 3;
        const string Usage = "ohmanctl [--demo] status | get K | set K=V... | keys | help | mode eco|balanced|performance|unleash\n"
            + "         | fan auto|manual [L1 L2]|pct N|curve [T:L,...]|max | apply | readback\n"
            + "--json after status, get, keys or readback prints JSON; keys lists every key with type, bounds, default and value\n"
            + "exit code: 0 ok, 1 rejected, 2 not running, 3 timeout";

        static int Main(string[] args) {
            // 1. arguments
            string instance = "Ohman";
            StringBuilder text = new StringBuilder();
            foreach (string a in args) {
                string lower = a.ToLowerInvariant();
                if (lower == "--demo") {
                    instance = "Ohman_Demo";
                }
                else if (lower == "--version") {
                    Console.WriteLine("ohmanctl " + Meta.Version);
                    return 0;
                }
                else if (lower == "--help" || lower == "-h" || lower == "/?") {
                    Console.WriteLine(Usage);
                    return 0;
                }
                else {
                    if (text.Length > 0) {
                        text.Append(' ');
                    }
                    text.Append(a);
                }
            }
            if (text.Length == 0) {
                Console.Error.WriteLine(Usage);
                return Rejected;
            }
            byte[] request = Encoding.UTF8.GetBytes(text.ToString().Replace('\r', ' ').Replace('\n', ' ') + "\n");
            if (request.Length > MaxRequest) {
                Console.Error.WriteLine("rejected: request over " + MaxRequest + " bytes");
                return Rejected;
            }

            // 2. one request, one reply
            string reply;
            int code = Send(instance, request, out reply);
            if (code == 0) {
                Console.WriteLine(reply);
            }
            else {
                Console.Error.WriteLine(reply);
            }
            return code;
        }

        static int Send(
            string instance,
            byte[] request,
            out string reply
        ) {
            reply = "not running: no " + instance + " instance answers on its command pipe";
            using (NamedPipeClientStream pipe = new NamedPipeClientStream(".", instance + "_Cmd", PipeDirection.InOut, PipeOptions.Asynchronous)) {
                if (!Connect(pipe)) {
                    return NotRunning;
                }
                pipe.Write(request, 0, request.Length);
                pipe.Flush();
                string raw = ReadAll(pipe);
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

        /// <summary>The reply up to the server closing the pipe, or null after TimeoutMs.</summary>
        static string ReadAll(Stream pipe) {
            MemoryStream got = new MemoryStream();
            byte[] buf = new byte[4096];
            Stopwatch clock = Stopwatch.StartNew();
            while (true) {
                int left = TimeoutMs - (int)clock.ElapsedMilliseconds;
                if (left <= 0) {
                    return null;
                }
                IAsyncResult ar = pipe.BeginRead(buf, 0, buf.Length, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(left)) {
                    return null;
                }
                int n = pipe.EndRead(ar);
                if (n == 0) {
                    return Encoding.UTF8.GetString(got.ToArray());
                }
                got.Write(buf, 0, n);
            }
        }
    }
}
