// SPDX-License-Identifier: GPL-3.0-or-later
// Ohman: the CPU's own registers, through the driver. Shared: what the registers mean. How they are reached
// is a CpuPort, which the Driver class of each operating system hands out (src\win\Driver.cs: PawnIO;
// src\linux\Driver.cs: /dev/cpu/N/msr through the root helper).
//
// The ACPI zone Windows exposes is whatever the firmware put there: sometimes the package sensor, sometimes a
// skin sensor, on a few boards a constant 28. The CPU itself knows, and says so in a register only ring 0 can
// read, along with the power limits it is holding and why it is slowing down.
//
// Intel (SDM vol. 4, cross-checked against LibreHardwareMonitor's IntelCpu.cs): TjMax in IA32_TEMPERATURE_TARGET
// 0x1A2 bits 23:16; the distance below it and the throttle flags in IA32_PACKAGE_THERM_STATUS 0x1B1; PL1/PL2 in
// MSR_PKG_POWER_LIMIT 0x610, scaled by MSR_RAPL_POWER_UNIT 0x606; energy in MSR_PKG_ENERGY_STATUS 0x611.
// AMD (Amd17Cpu.cs): the die temperature is not an MSR but SMN register THM_TCON_CUR_TMP 0x59800; energy is
// MSR_PKG_ENERGY_STAT 0xC001029B.
//
// Reads, and on Intel the writes the signed IntelMSR 0.2.12 module allow-lists (is_allowed_msr_write):
// MSR_PKG_POWER_LIMIT, VR_CURRENT_CONFIG, OC mailbox, TEMPERATURE_TARGET and the turbo ratio limits.
using System;
using System.Threading;

namespace Ohman {

    /// <summary>What one poll said. NaN where this CPU or this driver cannot say.</summary>
    public sealed class CpuTelemetry {
        public double DieTemp = double.NaN;         // the package sensor, degrees C
        public int TjMax;                           // where the CPU starts to throttle; 0 = unknown
        public double Pl1 = double.NaN, Pl2 = double.NaN;   // watts allowed, long and short term
        public bool Pl1On, Pl2On, PlLocked;
        public double Watts = double.NaN;           // package power over the last poll interval
        public double Mhz = double.NaN;             // what the cores actually ran at over that interval
        public string Throttle = "";                // "" or why the CPU is being held back right now
    }

    /// <summary>How the registers are reached on this operating system. True means the read or write happened.</summary>
    public abstract class CpuPort : IDisposable {
        public abstract bool ReadMsr(uint msr, out ulong value);
        /// <summary>Only ever asked for the package power limit; each implementation refuses anything else.</summary>
        public abstract bool WriteMsr(uint msr, ulong value);
        /// <summary>AMD's SMN bus, where the die temperature lives. False where it cannot be reached.</summary>
        public virtual bool ReadSmn(uint address, out uint value) { value = 0; return false; }
        /// <summary>Two per-core counters read from the same core, one straight after the other. False when the
        /// pair could not be had from one core: an unpinned pair can difference one core's counter against
        /// another's for a ratio that looks entirely plausible, and no reading beats a wrong one.</summary>
        public abstract bool ReadPair(uint first, uint second, out ulong a, out ulong b);
        /// <summary>Why the last write was refused, in the words the settings row shows.</summary>
        public virtual string WriteRefusal { get { return "the driver refused the write"; } }
        public virtual void Dispose() { }
    }

    /// <summary>The CPU's registers behind an interface, so the preview build can pretend to have them.</summary>
    public abstract class CpuRegisters : IDisposable {
        readonly object sync = new object();
        protected readonly CpuPort Port;
        ulong lastEnergy;
        DateTime lastEnergyAt = DateTime.MinValue;
        protected double EnergyUnit;                // joules per count, read once from the CPU

        protected CpuRegisters(CpuPort port) { Port = port; }

        public abstract string Describe { get; }
        protected abstract CpuTelemetry PollCore();

        /// <summary>One reading. Serialised: the sensor loop polls every couple of seconds and the driver check
        /// polls eighty times in two, and the energy counter is a difference against the last call, so two
        /// callers sharing an instance would take each other's measurement window.</summary>
        public CpuTelemetry Poll() { return Poll(true); }
        /// <summary>full false is a light poll: the temperature and limits only. The driver report samples this
        /// eighty times in two seconds to characterise the die sensor, and a full poll would spoil two other
        /// things each time: the clock pins the caller to core 0, so the spread would be one core measured
        /// through an affinity change rather than the sensor free-running; and the energy counter is a
        /// difference against the last call, so eighty calls leave the sensor thread a window too short to
        /// divide by and its wattage drops out for a tick.</summary>
        public CpuTelemetry Poll(bool full) {
            lock (sync) {
                light = !full;
                try { return PollCore(); } finally { light = false; }
            }
        }
        bool light;

        public virtual void Dispose() { if (Port != null) Port.Dispose(); }

        // Architectural on both vendors. APERF counts cycles the core actually ran, MPERF counts them at the
        // base clock, so their ratio over an interval is the average multiplier for that interval. Windows'
        // "% Processor Performance" counter is a sampled estimate of the same ratio, which is why it was the
        // number people kept reporting as wrong.
        const uint IA32_MPERF = 0xE7, IA32_APERF = 0xE8;
        ulong lastAperf, lastMperf;
        bool haveClock;
        protected double BaseMhz;                   // max non-turbo, set by the subclass

        /// <summary>The average clock since the last call. Both counters are per core, so a thread that moved
        /// cores between calls would difference one core's counter against another's and produce nonsense; the
        /// reads are pinned to core 0 for that reason (CpuPort.ReadPair), and the result is that core's clock
        /// rather than a package average, which is the same thing the Windows counter approximates.</summary>
        protected double Clock() {
            if (BaseMhz <= 0 || light) return double.NaN;
            ulong a, m;
            if (!Port.ReadPair(IA32_APERF, IA32_MPERF, out a, out m)) return double.NaN;
            double mhz = double.NaN;
            if (haveClock) {
                ulong da = a - lastAperf, dm = m - lastMperf;
                // A core that was parked reports no cycles, and a migration that slipped past the pin reports a
                // ratio no chip can hold. Both mean "no reading this time", never a number.
                if (dm > 0 && da > 0 && da < dm * 12) mhz = BaseMhz * da / (double)dm;
            }
            lastAperf = a; lastMperf = m; haveClock = true;
            return mhz > 200 && mhz < 12000 ? mhz : double.NaN;
        }

        /// <summary>The nominal clock the kernel recorded at boot, which is the base clock on every machine we
        /// have seen. Only a fallback: Intel states it exactly in a register.</summary>
        protected static double NominalMhz() { return Driver.NominalMhz(); }

        /// <summary>Set the package limits OGH sets for this mode. Null when they are in place, else why not.
        /// The first value read is kept and put back by RestorePackageLimits.</summary>
        public virtual string SetPackageLimits(int pl1, int pl2) { return "not on this CPU"; }
        public virtual void RestorePackageLimits() { }

        // OGH's tuning page (8D3F). A Set returns null when the value was written and read back, else why not.
        // The first value read is kept and put back by RestoreTuning.
        public virtual string ReadLimits(out int pl1, out int pl2, out int pl4) { pl1 = -1; pl2 = -1; pl4 = -1; return "not on this CPU"; }
        public virtual string SetIccMax(int amps) { return "not on this CPU"; }
        public virtual int GetIccMax() { return -1; }
        /// <summary>IccMax read before the first write (or from the persisted baseline); -1 = unknown.</summary>
        public virtual int StartupIccMax { get { return -1; } }
        public virtual string SetVoltOffset(int mv) { return "not on this CPU"; }
        public virtual int GetVoltOffset() { return int.MinValue; }
        /// <summary>Each voltage plane's offset (core, cache) in mV, int.MinValue where unread; null = no planes.</summary>
        public virtual int[] GetVoltPlanes() { return null; }
        /// <summary>The core plane's offset before the first write (or from the persisted baseline); int.MinValue = unknown.</summary>
        public virtual int StartupVoltOffset { get { return int.MinValue; } }
        /// <summary>Eight per-group ratios each for P-cores (0x1AD) and E-cores (0x650); 0 leaves that group.</summary>
        public virtual string SetRatios(byte[] p, byte[] e) { return "not on this CPU"; }
        public virtual byte[] GetRatios(bool eCores) { return null; }
        public virtual byte[] StartupRatios(bool eCores) { return null; }
        /// <summary>Put back every start value that differs now; true when nothing failed.</summary>
        public virtual bool RestoreTuning() { return true; }
        /// <summary>A voltage write did not read back: no further voltage writes this session.</summary>
        public virtual bool VoltUnsupported { get { return false; } }
        /// <summary>TCC activation offset, C below TjMax (0x1A2 bits 29:24); -1 = unknown. Put back by RestoreTuning.</summary>
        public virtual string SetTccOffset(int c) { return "not on this CPU"; }
        public virtual int GetTccOffset() { return -1; }
        /// <summary>Null when the TCC offset can be written, else why not (0x1A2 locked, or a write did not take).</summary>
        public virtual string TccRefusal { get { return null; } }
        /// <summary>Start values from the startup baseline; RestoreTuning puts these back instead of reading the
        /// registers, which an unclean exit left as Ohman set them. 0 or -1 (voltage int.MinValue) leaves that value to
        /// the first read.</summary>
        public virtual void SeedBaseline(
            int iccMax,
            ulong ratioP,
            ulong ratioE,
            int tcc,
            int[] volt
        ) { }
        protected bool WriteMsr(uint msr, ulong v) { return Port != null && Port.WriteMsr(msr, v); }

        protected bool Msr(uint msr, out ulong v) {
            if (Port == null) { v = 0; return false; }
            bool ok = Port.ReadMsr(msr, out v);
            if (!ok) v = 0;
            return ok;
        }

        /// <summary>Energy counters are 32-bit and wrap; the difference over the interval is the power.</summary>
        protected double Power(ulong now) {
            if (light) return double.NaN;              // and leave the window for the caller that owns it
            DateTime t = DateTime.UtcNow;
            double w = double.NaN;
            if (lastEnergyAt != DateTime.MinValue) {
                double secs = (t - lastEnergyAt).TotalSeconds;
                ulong delta = (now - lastEnergy) & 0xFFFFFFFFu;
                if (secs > 0.2 && secs < 120) w = delta * EnergyUnit / secs;
            }
            lastEnergy = now;
            lastEnergyAt = t;
            return w;
        }

        /// <summary>The vendor the kernel recorded at boot; no CPUID instruction needed from here.</summary>
        public static string Vendor() { return Driver.CpuVendor(); }
        /// <summary>Cached: the settings row asks on every refresh and a CPU does not change under us.</summary>
        static int isIntel;
        public static bool IsIntel {
            get {
                if (isIntel == 0) isIntel = Vendor().IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : -1;
                return isIntel == 1;
            }
        }

        /// <summary>The register set for this machine's CPU, or null with the reason.</summary>
        public static CpuRegisters Open(out string why) { bool absent; return Open(out why, out absent); }
        public static CpuRegisters Open(out string why, out bool deviceAbsent) {
            string vendor = Vendor();
            deviceAbsent = false;
            if (IsIntel) {
                CpuPort m = Driver.OpenCpu("IntelMSR", out why, out deviceAbsent);
                return m == null ? null : new IntelCpu(m);
            }
            if (vendor.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0) {
                CpuPort m = Driver.OpenCpu("AMDFamily17", out why, out deviceAbsent);
                return m == null ? null : new AmdCpu(m);
            }
            why = "unknown CPU vendor '" + vendor + "'";
            return null;
        }
    }

    sealed class IntelCpu : CpuRegisters {
        const uint IA32_THERM_STATUS = 0x19C, IA32_TEMPERATURE_TARGET = 0x1A2, IA32_PACKAGE_THERM_STATUS = 0x1B1;
        const uint MSR_RAPL_POWER_UNIT = 0x606, MSR_PKG_POWER_LIMIT = 0x610, MSR_PKG_ENERGY_STATUS = 0x611;
        const uint MSR_PLATFORM_INFO = 0xCE;
        int tjMax;
        bool baseTried;
        double powerUnit;
        public IntelCpu(CpuPort port) : base(port) { }
        ulong firstLimit;
        bool firstKnown;
        readonly object limitSync = new object();
        const ulong LimitBits = 0x7FFFul | (0x7FFFul << 32);

        public override string SetPackageLimits(int pl1, int pl2) {
            lock (limitSync) {
                ulong v;
                if (powerUnit == 0) { if (!Msr(MSR_RAPL_POWER_UNIT, out v)) return "power unit unreadable"; powerUnit = 1.0 / (1 << (int)(v & 0xF)); }
                if (!Msr(MSR_PKG_POWER_LIMIT, out v)) return "0x610 unreadable";
                if ((v & (1ul << 63)) != 0) return "0x610 is locked by the firmware";
                if (!firstKnown) {
                    firstLimit = v; firstKnown = true;
                    Log.Write("cpu limits before Ohman: PL1 " + ((v & 0x7FFF) * powerUnit).ToString("0") + " W, PL2 " + (((v >> 32) & 0x7FFF) * powerUnit).ToString("0") + " W");
                }
                // The value is OGH's own for this mode (Platforms.CpuLimits); 15..125 W is a sanity bound, PL2 never under PL1.
                double w1 = Math.Max(15, Math.Min(125, pl1)), w2 = Math.Max(w1, Math.Min(125, pl2));
                ulong u1 = (ulong)Math.Round(w1 / powerUnit) & 0x7FFF, u2 = (ulong)Math.Round(w2 / powerUnit) & 0x7FFF;
                // Time windows and clamp bits stay as the firmware set them; only the two limits and their enables move.
                ulong nv = (v & ~LimitBits) | u1 | (1ul << 15) | (u2 << 32) | (1ul << 47);
                if (nv == v) return null;
                if (!WriteMsr(MSR_PKG_POWER_LIMIT, nv)) return Port.WriteRefusal;
                ulong back;
                if (!Msr(MSR_PKG_POWER_LIMIT, out back) || (back & LimitBits) != (nv & LimitBits)) return "written, but 0x610 did not keep it";
                return null;
            }
        }
        public override void RestorePackageLimits() {
            lock (limitSync) {
                ulong v;
                if (!firstKnown || !Msr(MSR_PKG_POWER_LIMIT, out v) || v == firstLimit || (v & (1ul << 63)) != 0) return;
                if (WriteMsr(MSR_PKG_POWER_LIMIT, firstLimit)) Log.Write("cpu limits put back as they were before Ohman");
            }
        }

        // Tuning registers. IntelMSR 0.2.12 allows writes to 0x601, 0x150, 0x1AD and 0x650 besides 0x610.
        const uint MSR_VR_CURRENT_CONFIG = 0x601, MSR_OC_MAILBOX = 0x150, MSR_TURBO_RATIO = 0x1AD, MSR_TURBO_RATIO_E = 0x650;
        const ulong MailboxBusy = 1ul << 63;
        // 0x10/0x11 voltage offset read/write per intel-undervolt; 0x16/0x17 IccMax read/write are unverified.
        const uint OcReadVolt = 0x10, OcWriteVolt = 0x11, OcReadIcc = 0x16, OcWriteIcc = 0x17;
        static readonly int[] VoltPlanes = { 0, 2 };        // core and cache/ring
        const ulong TccLock = 1ul << 31;
        ulong startP, startE;
        bool ratiosKnown, iccUnsupported, tccChecked;
        int startIcc = -1, startTcc = -1;
        readonly int[] startVolt = { int.MinValue, int.MinValue };   // per VoltPlanes entry
        bool voltUnsupported;
        string tccRefusal;
        const string VoltRefusal = "voltage offset unsupported on this CPU (a write did not read back; undervolt protection?)";

        public override string ReadLimits(out int pl1, out int pl2, out int pl4) {
            pl1 = -1; pl2 = -1; pl4 = -1;
            ulong v;
            if (powerUnit == 0) { if (!Msr(MSR_RAPL_POWER_UNIT, out v)) return "power unit unreadable"; powerUnit = 1.0 / (1 << (int)(v & 0xF)); }
            if (!Msr(MSR_PKG_POWER_LIMIT, out v)) return "0x610 unreadable";
            pl1 = (int)Math.Round((v & 0x7FFF) * powerUnit);
            pl2 = (int)Math.Round(((v >> 32) & 0x7FFF) * powerUnit);
            // 0x601 bits 12:0 in the same 1/8 unit read 180 on 8D3F, OGH's PL4. That it is PL4 and not IccMax is an inference.
            if (Msr(MSR_VR_CURRENT_CONFIG, out v)) pl4 = (int)Math.Round((v & 0x1FFF) * powerUnit);
            return null;
        }

        // OC mailbox 0x150 (intel-undervolt): bit 63 run/busy, 42:40 plane, 39:32 command, 31:0 data.
        // The reply holds a status in 39:32; nonzero is a refusal, and its data is not a reading.
        bool Mailbox(uint cmd, int plane, uint data, out uint reply) {
            // 1. never over a command still running
            reply = 0;
            ulong v;
            if (!Msr(MSR_OC_MAILBOX, out v) || (v & MailboxBusy) != 0) return false;

            // 2. the command, then its reply once busy clears
            v = MailboxBusy | ((ulong)(plane & 7) << 40) | ((ulong)cmd << 32) | data;
            if (!WriteMsr(MSR_OC_MAILBOX, v)) return false;
            for (int i = 0; i < 10; i++) {
                if (!Msr(MSR_OC_MAILBOX, out v)) return false;
                if ((v & MailboxBusy) != 0) { Thread.Sleep(1); continue; }
                if (((v >> 32) & 0xFF) != 0) {
                    Log.Write("cpu mailbox: command 0x" + cmd.ToString("X2") + " plane " + plane + " status 0x" + ((v >> 32) & 0xFF).ToString("X2"));
                    return false;
                }
                reply = (uint)v;
                return true;
            }
            return false;
        }

        public override int GetIccMax() {
            lock (limitSync) {
                uint r;
                if (!Mailbox(OcReadIcc, 0, 0, out r)) return -1;
                return (int)((r & 0x7FF) / 4);
            }
        }
        public override int StartupIccMax { get { return startIcc; } }
        public override string SetIccMax(int amps) {
            if (iccUnsupported) return "IccMax unsupported on this CPU";
            uint r;
            lock (limitSync) {
                // the value before the first write is what the exit puts back; unknown means never written
                if (startIcc < 0 && Mailbox(OcReadIcc, 0, 0, out r)) {
                    startIcc = (int)((r & 0x7FF) / 4);
                    Log.Write("cpu IccMax before Ohman: " + startIcc + " A");
                }
                if (startIcc < 0) return "0x150 IccMax unreadable; not written";
                if (!Mailbox(OcWriteIcc, 0, (uint)(amps * 4) & 0x7FF, out r)) return Port == null ? "no driver" : Port.WriteRefusal;
            }
            if (GetIccMax() == amps) return null;
            // Logged once and never retried: a mailbox that does not keep it would otherwise be written every heartbeat.
            iccUnsupported = true;
            Log.Write("cpu IccMax: unsupported, 0x150 did not read back " + amps + " A; not retried");
            return "IccMax unsupported on this CPU";
        }

        static uint VoltField(int mv) { return ((uint)(int)Math.Round(mv * 1.024) & 0x7FF) << 21; }
        int ReadVolt(int plane) {
            uint r;
            if (!Mailbox(OcReadVolt, plane, 0, out r)) return int.MinValue;
            int raw = (int)((r >> 21) & 0x7FF);
            if (raw >= 0x400) raw -= 0x800;
            return (int)Math.Round(raw / 1.024);
        }
        public override int GetVoltOffset() { lock (limitSync) { return ReadVolt(0); } }
        public override int[] GetVoltPlanes() {
            lock (limitSync) {
                int[] planes = new int[VoltPlanes.Length];
                for (int i = 0; i < VoltPlanes.Length; i++) {
                    planes[i] = ReadVolt(VoltPlanes[i]);
                }
                return planes;
            }
        }
        public override int StartupVoltOffset { get { return startVolt[0]; } }
        public override bool VoltUnsupported { get { return voltUnsupported; } }
        public override string SetVoltOffset(int mv) {
            lock (limitSync) {
                // 1. refused once, refused for the session; never written blind
                if (voltUnsupported) {
                    return VoltRefusal;
                }

                // 2. each plane's own value before the first write, for the rollback and the exit
                for (int i = 0; i < VoltPlanes.Length; i++) {
                    if (startVolt[i] == int.MinValue) {
                        startVolt[i] = ReadVolt(VoltPlanes[i]);
                    }
                    if (startVolt[i] == int.MinValue) {
                        return "0x150 voltage offset unreadable (plane " + VoltPlanes[i] + "); not written";
                    }
                }

                // 3. write each plane and read it back; a plane that does not keep it puts every plane back
                uint r;
                for (int i = 0; i < VoltPlanes.Length; i++) {
                    if (!Mailbox(OcWriteVolt, VoltPlanes[i], VoltField(mv), out r)) {
                        return Port == null ? "no driver" : Port.WriteRefusal;
                    }
                    if (ReadVolt(VoltPlanes[i]) == mv) {
                        continue;
                    }
                    for (int j = 0; j < VoltPlanes.Length; j++) {
                        Mailbox(OcWriteVolt, VoltPlanes[j], VoltField(startVolt[j]), out r);
                    }
                    voltUnsupported = true;
                    Log.Write("cpu voltage offset: plane " + VoltPlanes[i] + " did not keep " + mv + " mV; planes put back to " + startVolt[0] + "/" + startVolt[1] + " mV, not retried");
                    return VoltRefusal;
                }
                return null;
            }
        }

        public override int GetTccOffset() {
            ulong v;
            if (!Msr(IA32_TEMPERATURE_TARGET, out v)) {
                return -1;
            }
            return (int)((v >> 24) & 0x3F);
        }
        public override string TccRefusal {
            get {
                lock (limitSync) {
                    // 1. checked once: the lock bit holds until the next reset
                    ulong v;
                    if (tccChecked || !Msr(IA32_TEMPERATURE_TARGET, out v)) {
                        return tccRefusal;
                    }
                    tccChecked = true;

                    // 2. bit 31 set: the firmware locked 0x1A2, so a write is ignored
                    if ((v & TccLock) != 0 && tccRefusal == null) {
                        tccRefusal = "TCC offset locked by the firmware (0x1A2 bit 31)";
                        Log.Write("cpu TCC offset: unsupported, " + tccRefusal + "; 0x1A2 = 0x" + v.ToString("X8"));
                    }
                    return tccRefusal;
                }
            }
        }
        public override string SetTccOffset(int c) {
            lock (limitSync) {
                ulong v;
                if (TccRefusal != null) {
                    return TccRefusal;
                }
                if (!Msr(IA32_TEMPERATURE_TARGET, out v)) {
                    return "0x1A2 unreadable";
                }
                if (startTcc < 0) {
                    startTcc = (int)((v >> 24) & 0x3F);
                    Log.Write("cpu TCC offset before Ohman: " + startTcc + " C");
                }
                return WriteTcc(v, c);
            }
        }
        /// <summary>Bits 29:24 of 0x1A2 to c, the rest as read, then read back. Caller holds limitSync.</summary>
        string WriteTcc(
            ulong v,
            int c
        ) {
            ulong nv = (v & ~(0x3Ful << 24)) | ((ulong)(c & 0x3F) << 24);
            if (nv == v) {
                return null;
            }
            if (!WriteMsr(IA32_TEMPERATURE_TARGET, nv)) {
                return Port.WriteRefusal;
            }
            ulong back;
            if (Msr(IA32_TEMPERATURE_TARGET, out back) && back == v) {
                tccRefusal = "TCC offset write ignored (0x1A2 read back unchanged)";
                Log.Write("cpu TCC offset: unsupported, " + tccRefusal + "; not retried");
                return tccRefusal;
            }
            if (back != nv) {
                return "written, but 0x1A2 did not keep it";
            }
            return null;
        }

        void KeepRatios() {
            if (ratiosKnown) return;
            ulong p, e;
            if (!Msr(MSR_TURBO_RATIO, out p) || !Msr(MSR_TURBO_RATIO_E, out e)) return;
            startP = p; startE = e; ratiosKnown = true;
            Log.Write("cpu ratios before Ohman: P 0x" + p.ToString("X16") + ", E 0x" + e.ToString("X16"));
        }
        public override byte[] GetRatios(bool eCores) {
            ulong v;
            if (!Msr(eCores ? MSR_TURBO_RATIO_E : MSR_TURBO_RATIO, out v)) return null;
            return BitConverter.GetBytes(v);
        }
        public override byte[] StartupRatios(bool eCores) {
            lock (limitSync) {
                KeepRatios();
                if (!ratiosKnown) return null;
                return BitConverter.GetBytes(eCores ? startE : startP);
            }
        }
        public override string SetRatios(byte[] p, byte[] e) {
            lock (limitSync) {
                KeepRatios();
                if (!ratiosKnown) return "0x1AD/0x650 unreadable";
                string why = WriteRatios(MSR_TURBO_RATIO, p, startP);
                if (why != null) return why;
                return WriteRatios(MSR_TURBO_RATIO_E, e, startE);
            }
        }
        // One byte per core-count group; 0 leaves the group, and no group goes above what it held at startup.
        string WriteRatios(uint msr, byte[] want, ulong start) {
            if (want == null) return null;
            ulong v;
            if (!Msr(msr, out v)) return "0x" + msr.ToString("X") + " unreadable";
            byte[] b = BitConverter.GetBytes(v), s = BitConverter.GetBytes(start);
            for (int i = 0; i < 8 && i < want.Length; i++) {
                if (want[i] == 0) continue;
                b[i] = Math.Min(want[i], s[i]);
            }
            ulong nv = BitConverter.ToUInt64(b, 0);
            if (nv == v) return null;
            if (!WriteMsr(msr, nv)) return Port.WriteRefusal;
            ulong back;
            if (!Msr(msr, out back) || back != nv) return "written, but 0x" + msr.ToString("X") + " did not keep it";
            return null;
        }

        public override bool RestoreTuning() {
            lock (limitSync) {
                // 1. ratios, each register that differs, read back
                bool ok = true;
                ulong v;
                uint r;
                uint[] ratioMsrs = { MSR_TURBO_RATIO, MSR_TURBO_RATIO_E };
                ulong[] ratioStarts = { startP, startE };
                string[] ratioNames = { "P-core", "E-core" };
                for (int i = 0; i < ratioMsrs.Length && ratiosKnown; i++) {
                    if (!Msr(ratioMsrs[i], out v) || v == ratioStarts[i]) continue;
                    ulong back;
                    bool put = WriteMsr(ratioMsrs[i], ratioStarts[i]) && Msr(ratioMsrs[i], out back) && back == ratioStarts[i];
                    ok &= put;
                    Log.Write("cpu " + ratioNames[i] + " ratios " + (put ? "put back" : "not put back (write or readback failed)"));
                }

                // 2. voltage planes that differ from their start
                for (int i = 0; i < VoltPlanes.Length; i++) {
                    if (startVolt[i] == int.MinValue || ReadVolt(VoltPlanes[i]) == startVolt[i]) continue;
                    bool put = Mailbox(OcWriteVolt, VoltPlanes[i], VoltField(startVolt[i]), out r) && ReadVolt(VoltPlanes[i]) == startVolt[i];
                    ok &= put;
                    Log.Write("cpu voltage offset plane " + VoltPlanes[i] + (put ? " put back to " : " not put back to ") + startVolt[i] + " mV");
                }

                // 3. IccMax when it reads different from the start, whoever wrote it
                if (!iccUnsupported && startIcc > 0 && Mailbox(OcReadIcc, 0, 0, out r) && (int)((r & 0x7FF) / 4) != startIcc) {
                    bool put = Mailbox(OcWriteIcc, 0, ((uint)startIcc * 4) & 0x7FF, out r);
                    ok &= put;
                    Log.Write("cpu IccMax " + (put ? "put back to " : "not put back to ") + startIcc + " A (baseline value)");
                }

                // 4. TCC offset
                if (startTcc >= 0 && TccRefusal == null && Msr(IA32_TEMPERATURE_TARGET, out v) && (int)((v >> 24) & 0x3F) != startTcc) {
                    string why = WriteTcc(v, startTcc);
                    ok &= why == null;
                    Log.Write(why == null ? "cpu TCC offset put back to " + startTcc + " C" : "cpu TCC offset not put back: " + why);
                }
                return ok;
            }
        }
        public override void SeedBaseline(
            int iccMax,
            ulong ratioP,
            ulong ratioE,
            int tcc,
            int[] volt
        ) {
            lock (limitSync) {
                if (iccMax > 0) startIcc = iccMax;
                if (tcc >= 0) startTcc = tcc;
                if (ratioP != 0 && ratioE != 0) { startP = ratioP; startE = ratioE; ratiosKnown = true; }
                for (int i = 0; volt != null && i < volt.Length && i < startVolt.Length; i++) {
                    if (volt[i] != int.MinValue) startVolt[i] = volt[i];
                }
            }
        }
        public override string Describe { get { return "Intel MSR" + (tjMax > 0 ? " · TjMax " + tjMax : ""); } }

        protected override CpuTelemetry PollCore() {
            var t = new CpuTelemetry();
            ulong v;
            if (tjMax == 0 && Msr(IA32_TEMPERATURE_TARGET, out v)) { tjMax = (int)((v >> 16) & 0xFF); if (tjMax == 0) tjMax = 100; }
            t.TjMax = tjMax;
            if (tjMax > 0 && Msr(IA32_PACKAGE_THERM_STATUS, out v) && (v & 0x80000000u) != 0) {
                t.DieTemp = tjMax - (int)((v >> 16) & 0x7F);
                // Each status bit has a sticky log bit above it, which is history and not wanted here.
                if ((v & (1u << 0)) != 0) t.Throttle = "thermal";
                else if ((v & (1u << 2)) != 0) t.Throttle = "PROCHOT";
                else if ((v & (1u << 10)) != 0) t.Throttle = "power limit";
            }
            // 0x19C is per core, but the current limit it reports is a package-level regulator decision, so
            // whichever core this thread landed on is a fair sample.
            if (t.Throttle.Length == 0 && Msr(IA32_THERM_STATUS, out v) && (v & (1u << 12)) != 0) t.Throttle = "current limit";
            if (powerUnit == 0 && Msr(MSR_RAPL_POWER_UNIT, out v)) {
                powerUnit = 1.0 / (1 << (int)(v & 0xF));
                EnergyUnit = 1.0 / (1 << (int)((v >> 8) & 0x1F));
            }
            if (powerUnit > 0 && Msr(MSR_PKG_POWER_LIMIT, out v)) {
                t.Pl1 = (v & 0x7FFF) * powerUnit; t.Pl1On = (v & (1ul << 15)) != 0;
                t.Pl2 = ((v >> 32) & 0x7FFF) * powerUnit; t.Pl2On = (v & (1ul << 47)) != 0;
                t.PlLocked = (v & (1ul << 63)) != 0;
            }
            if (EnergyUnit > 0 && Msr(MSR_PKG_ENERGY_STATUS, out v)) t.Watts = Power(v & 0xFFFFFFFFu);
            // Bits 15:8 are the max non-turbo ratio, times the 100 MHz bus clock every part since Sandy Bridge
            // uses. Read once; it does not change.
            if (!baseTried) {
                baseTried = true;
                if (Msr(MSR_PLATFORM_INFO, out v)) BaseMhz = ((v >> 8) & 0xFF) * 100.0;
                if (BaseMhz <= 0) BaseMhz = NominalMhz();
            }
            t.Mhz = Clock();
            return t;
        }
    }

    /// <summary>AMD Ryzen, family 17h to 1Ah. No power limits or throttle reasons: those live in the SMU's
    /// power-management table, which is a different module and a much larger job.</summary>
    sealed class AmdCpu : CpuRegisters {
        const uint THM_TCON_CUR_TMP = 0x00059800;
        const uint MSR_PWR_UNIT = 0xC0010299, MSR_PKG_ENERGY_STAT = 0xC001029B;
        bool baseTried;
        public AmdCpu(CpuPort port) : base(port) { }
        public override string Describe { get { return "AMD SMN + MSR"; } }

        bool Smn(uint addr, out uint v) { return Port.ReadSmn(addr, out v); }

        protected override CpuTelemetry PollCore() {
            var t = new CpuTelemetry();
            uint r;
            if (Smn(THM_TCON_CUR_TMP, out r)) {
                // bits 31:21 in eighths of a degree; bit 19 shifts the range down by 49 (Zen 2 and later).
                double tctl = ((r >> 21) & 0x7FF) * 0.125;
                if ((r & (1u << 19)) != 0) tctl -= 49;
                if (tctl > 0 && tctl < 130) t.DieTemp = tctl;
            }
            ulong v;
            if (EnergyUnit == 0 && Msr(MSR_PWR_UNIT, out v)) EnergyUnit = 1.0 / (1 << (int)((v >> 8) & 0x1F));
            if (EnergyUnit > 0 && Msr(MSR_PKG_ENERGY_STAT, out v)) t.Watts = Power(v & 0xFFFFFFFFu);
            // No equivalent of Intel's platform-info register here, so the kernel's nominal figure it is.
            if (!baseTried) { baseTried = true; BaseMhz = NominalMhz(); }
            t.Mhz = Clock();
            return t;
        }
    }

    /// <summary>Simulated registers for the preview build.</summary>
    public sealed class DemoCpu : CpuRegisters {
        readonly Random rnd = new Random();
        double temp = 52;
        // The 8D3F registers as read live: PL 90/130/180, P 46x and E 37x in every group, no offset, IccMax 200.
        const int StartIcc = 200, StartTcc = 0;
        int pl1 = 90, pl2 = 130, pl4 = 180, icc = StartIcc, volt, tcc = StartTcc;
        bool voltUnsupported;
        /// <summary>The scripted run's undervolt protection: a voltage write does not read back.</summary>
        public bool VoltLocked;
        readonly byte[] ratioP = { 0x2E, 0x2E, 0x2E, 0x2E, 0x2E, 0x2E, 0x2E, 0x2E }, ratioE = { 0x25, 0x25, 0x25, 0x25, 0x25, 0x25, 0x25, 0x25 };
        readonly byte[] startP = { 0x2E, 0x2E, 0x2E, 0x2E, 0x2E, 0x2E, 0x2E, 0x2E }, startE = { 0x25, 0x25, 0x25, 0x25, 0x25, 0x25, 0x25, 0x25 };
        public DemoCpu() : base(null) { }
        public override string Describe { get { return "simulated"; } }
        public override string ReadLimits(out int a, out int b, out int c) { a = pl1; b = pl2; c = pl4; return null; }
        public override string SetIccMax(int amps) { icc = amps; return null; }
        public override int GetIccMax() { return icc; }
        public override int StartupIccMax { get { return StartIcc; } }
        public override bool VoltUnsupported { get { return voltUnsupported; } }
        public override string SetVoltOffset(int mv) {
            if (VoltLocked) {
                voltUnsupported = true;
                return "voltage offset unsupported on this CPU (a write did not read back; undervolt protection?)";
            }
            volt = mv;
            return null;
        }
        public override int GetVoltOffset() { return volt; }
        public override int[] GetVoltPlanes() { return new int[] { volt, volt }; }
        public override int StartupVoltOffset { get { return 0; } }
        public override string SetTccOffset(int c) { tcc = c; return null; }
        public override int GetTccOffset() { return tcc; }
        public override string SetRatios(byte[] p, byte[] e) {
            for (int i = 0; i < 8; i++) {
                if (p != null && i < p.Length && p[i] != 0) ratioP[i] = Math.Min(p[i], startP[i]);
                if (e != null && i < e.Length && e[i] != 0) ratioE[i] = Math.Min(e[i], startE[i]);
            }
            return null;
        }
        public override byte[] GetRatios(bool eCores) { return (byte[])(eCores ? ratioE : ratioP).Clone(); }
        public override byte[] StartupRatios(bool eCores) { return (byte[])(eCores ? startE : startP).Clone(); }
        public override bool RestoreTuning() { Array.Copy(startP, ratioP, 8); Array.Copy(startE, ratioE, 8); volt = 0; icc = StartIcc; tcc = StartTcc; return true; }
        protected override CpuTelemetry PollCore() {
            temp = Math.Max(38, Math.Min(88, temp + rnd.Next(-2, 3)));
            return new CpuTelemetry { DieTemp = temp, TjMax = 110, Pl1 = 45, Pl2 = 80, Pl1On = true, Pl2On = true, Watts = 12 + rnd.Next(0, 9), Mhz = 2300 + rnd.Next(0, 1800), Throttle = temp > 84 ? "power limit" : "" };
        }
    }
}
