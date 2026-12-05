// SPDX-License-Identifier: GPL-3.0-or-later
// Ohman: OGH's Unleash PL1 clip (AdaptivePowerControlV1), ported for the 8D3F surface and battery sliders.
using System;

namespace Ohman {

    /// <summary>[Unleash PL1 clip]</summary>
    /// <remarks>
    /// - One Step per second. The surface (IR) rule runs every 30th step, the battery rule every step.
    /// - Pl1 is the clipped PL1 in watts, 0 while neither rule holds it below the user's PL1.
    /// </remarks>
    public sealed class PowerClip {
        public const int IrEvery = 30, ReleaseOffset = 5, OverheatCut = 5, RiseCut = 5, RiseCutMax = 3, Floor = 45, BatteryBuffer = 3;

        /// <summary>Battery charge 0..100, -1 unknown. Set by the Windows build; null = the battery rule never fires.</summary>
        public static Func<int> BatteryPercent;

        int ticks, irPl1, batteryPl1, lastIr = -1, lastBattery = -1;
        bool draining;

        public int Pl1 { get; private set; }
        public bool IrDue { get { return ticks % IrEvery == 0; } }

        public void Reset() {
            ticks = 0;
            irPl1 = 0;
            batteryPl1 = 0;
            lastIr = -1;
            lastBattery = -1;
            draining = false;
            Pl1 = 0;
        }

        /// <summary>ir is read only when IrDue (-1 otherwise); surface and batteryMin 0 switch their rule off.</summary>
        public int Step(
            int cap,
            int surface,
            int ir,
            int batteryMin,
            int battery,
            bool onBattery
        ) {
            int low = Math.Min(Floor, cap);

            // 1. surface: OGH CheckIfHandledByIrSensorV1, overheat = PL1 threshold = the slider, release 5 below
            if (surface <= 0) {
                irPl1 = 0;
                lastIr = -1;
            }
            else if (IrDue && ir >= 0) {
                int gap = lastIr < 0 ? 0 : ir - lastIr;
                int now = irPl1 > 0 ? irPl1 : cap;
                lastIr = ir;
                if (ir <= surface - ReleaseOffset) now = cap;
                else if (ir >= surface) now -= OverheatCut;
                else if (gap > 0) now -= Math.Min(gap, RiseCutMax) * RiseCut;
                else now += 1 - 2 * gap;
                now = Math.Max(low, Math.Min(cap, now));
                irPl1 = now < cap ? now : 0;
            }

            // 2. battery: charge falling on AC below 100 - min takes 1 W a step; inside the 3% buffer it holds
            if (battery >= 0 && lastBattery >= 0 && !onBattery && battery != lastBattery) draining = battery < lastBattery;
            if (onBattery || battery < 0) draining = false;
            if (battery >= 0) lastBattery = battery;
            int threshold = 100 - batteryMin;
            if (batteryMin <= 0 || battery < 0 || battery >= threshold + BatteryBuffer) batteryPl1 = 0;
            else if (draining && battery < threshold) batteryPl1 = Math.Max(low, (batteryPl1 > 0 ? batteryPl1 : cap) - 1);

            // 3. the lower of the two, never above the user's PL1
            int clip = cap;
            if (irPl1 > 0) clip = Math.Min(clip, irPl1);
            if (batteryPl1 > 0) clip = Math.Min(clip, batteryPl1);
            Pl1 = clip < cap ? clip : 0;
            ticks = (ticks + 1) % IrEvery;
            return Pl1;
        }
    }
}
