using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Ohman {
    /// <summary>NVIDIA core and memory clock offsets through NVAPI Pstates20, the calls OGH's NvidiaOC.exe makes.</summary>
    static class GpuOc {
        const uint IdInitialize = 0x0150E828;
        const uint IdEnumGpus = 0xE5AC921F;
        const uint IdGetPstates = 0x6FF81213;
        const uint IdSetPstates = 0x0F4DAE6B;
        const int PstatesBytes = 0x1CF8;
        const int PstatesVersion = PstatesBytes | (2 << 16);
        const int PstateStrideInts = 0x1C8 / 4;
        const int ClockStrideInts = 0x2C / 4;
        const int DomainCore = 0;
        const int DomainMemory = 4;
        const int CoreMaxMhz = 200;
        const int MemMaxMhz = 400;

        static readonly object sync = new object();
        static bool tried;
        static string openErr = "";
        static IntPtr gpu;
        static NvPstates getPstates;
        static NvPstates setPstates;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int NvInitialize();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int NvEnumGpus(
            [Out] IntPtr[] handles,
            out int count
        );

        // NV_GPU_PERF_PSTATES20_INFO_V2 as 4-byte words
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int NvPstates(
            IntPtr gpu,
            [In, Out] int[] info
        );

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr LoadLibraryW(
            string path
        );

        // binds to the System32 module LoadLibraryW loaded first
        [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
        static extern IntPtr NvQueryInterface(
            uint id
        );

        public static bool Available {
            get {
                lock (sync) {
                    return OpenNvapi();
                }
            }
        }

        public static bool Set(
            int coreMhz,
            int memMhz,
            out string err
        ) {
            err = "";

            // 1. bounds
            if (coreMhz < 0 || coreMhz > CoreMaxMhz || memMhz < 0 || memMhz > MemMaxMhz) {
                err = "GPU offset out of range: core 0.." + CoreMaxMhz + ", memory 0.." + MemMaxMhz + " MHz";
                return false;
            }
            lock (sync) {
                if (!OpenNvapi()) {
                    err = openErr;
                    return false;
                }

                // 2. P0 core and memory deltas in one write, so neither domain passes through 0
                int[] info = new int[PstatesBytes / 4];
                info[0] = PstatesVersion;
                info[2] = 1;
                info[3] = 2;
                info[7] = DomainCore;
                info[10] = coreMhz * 1000;
                info[7 + ClockStrideInts] = DomainMemory;
                info[10 + ClockStrideInts] = memMhz * 1000;
                int rc = setPstates(gpu, info);
                if (rc != 0) {
                    err = "NVAPI SetPstates20 core+memory rc " + rc;
                    return false;
                }
            }
            return true;
        }

        public static bool Read(
            out int coreMhz,
            out int memMhz
        ) {
            coreMhz = 0;
            memMhz = 0;
            lock (sync) {
                if (!OpenNvapi()) {
                    return false;
                }

                // 1. Pstates20 query
                int[] info = new int[PstatesBytes / 4];
                info[0] = PstatesVersion;
                if (getPstates(gpu, info) != 0) {
                    return false;
                }

                // 2. P0 entry
                int pstates = Math.Min(Math.Max(info[2], 0), 16);
                int clocks = Math.Min(Math.Max(info[3], 0), 8);
                int p0 = -1;
                for (int p = 0; p < pstates; p++) {
                    if (info[5 + p * PstateStrideInts] == 0) {
                        p0 = 5 + p * PstateStrideInts;
                        break;
                    }
                }
                if (p0 < 0) {
                    return false;
                }

                // 3. core and memory deltas
                for (int c = 0; c < clocks; c++) {
                    int clock = p0 + 2 + c * ClockStrideInts;
                    if (info[clock] == DomainCore) {
                        coreMhz = info[clock + 3] / 1000;
                    }
                    else if (info[clock] == DomainMemory) {
                        memMhz = info[clock + 3] / 1000;
                    }
                }
            }
            return true;
        }

        /// <summary>One NVAPI load per process; caller holds sync.</summary>
        static bool OpenNvapi() {
            if (tried) {
                return getPstates != null;
            }
            tried = true;

            // 1. driver module and entry points
            if (LoadLibraryW(Path.Combine(Environment.SystemDirectory, "nvapi64.dll")) == IntPtr.Zero) {
                openErr = "nvapi64.dll not found";
                return false;
            }
            IntPtr initPtr = NvQueryInterface(IdInitialize);
            IntPtr enumPtr = NvQueryInterface(IdEnumGpus);
            IntPtr getPtr = NvQueryInterface(IdGetPstates);
            IntPtr setPtr = NvQueryInterface(IdSetPstates);
            if (initPtr == IntPtr.Zero || enumPtr == IntPtr.Zero || getPtr == IntPtr.Zero || setPtr == IntPtr.Zero) {
                openErr = "NVAPI entry point missing";
                return false;
            }

            // 2. initialize
            NvInitialize initialize = (NvInitialize)Marshal.GetDelegateForFunctionPointer(initPtr, typeof(NvInitialize));
            int rc = initialize();
            if (rc != 0) {
                openErr = "NVAPI Initialize rc " + rc;
                return false;
            }

            // 3. first physical NVIDIA GPU
            NvEnumGpus enumGpus = (NvEnumGpus)Marshal.GetDelegateForFunctionPointer(enumPtr, typeof(NvEnumGpus));
            IntPtr[] handles = new IntPtr[64];
            int count;
            rc = enumGpus(handles, out count);
            if (rc != 0 || count < 1) {
                openErr = "NVAPI EnumPhysicalGPUs rc " + rc + ", count " + count;
                return false;
            }
            gpu = handles[0];
            setPstates = (NvPstates)Marshal.GetDelegateForFunctionPointer(setPtr, typeof(NvPstates));
            getPstates = (NvPstates)Marshal.GetDelegateForFunctionPointer(getPtr, typeof(NvPstates));
            return true;
        }
    }
}
