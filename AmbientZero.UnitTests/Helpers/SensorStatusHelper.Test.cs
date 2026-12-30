using AmbientZero.Service.Enums;
using AmbientZero.Service.Models.Records;
using Xunit;
using System;
using System.Collections.Generic;
using System.Text;
using AmbientZero.Service.Helpers;

namespace AmbientZero.Tests.Unit.Helpers
{
    public class SensorStatusHelperTests
    {
        private static readonly DateTimeOffset _now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private static readonly SensorStatusThresholds _defaults = new();

        // Defaults: report 5 min ago, ADC 50%, no signaling, no previous flags.
        private static SensorStatusEvaluationResult Eval(double batteryPercentage = 50, TimeSpan? reportAge = null, bool isSignaling = false, bool isMigrated = false, SensorStatusThresholds? thresholds = null)
        {
            var lastReportAt = reportAge is null ? _now.AddMinutes(-5) : _now - reportAge.Value;
            var input = new SensorStatusInput(batteryPercentage, lastReportAt, isMigrated, isSignaling);

            return SensorStatusHelper.EvaluateStatus(input, _now, thresholds ?? _defaults);
        }

        ///////////////////////////
        //// Healthy reporting ////
        ///////////////////////////

        [Fact]
        public void Evaluate_HealthyReporting_ReturnsReportingOnly()
        {
            var sensorStatusEvaluationResult = Eval();

            Assert.Equal(SensorStatus.Reporting, sensorStatusEvaluationResult.Flags);
            Assert.Equal(SensorPrimaryStatus.Reporting, sensorStatusEvaluationResult.Primary);
        }

        [Fact]
        public void Evaluate_AdcExactlyAtLowThreshold_IsNotLow()
        {
            // Enter threshold is <10, so 10 itself is still Ok.
            var sensorStatusEvaluationResult = Eval(batteryPercentage: 10);

            Assert.False(sensorStatusEvaluationResult.Flags.HasFlag(SensorStatus.LowBattery));
            Assert.Equal(SensorPrimaryStatus.Reporting, sensorStatusEvaluationResult.Primary);
        }

        //////////////////////////////
        //////// Low battery /////////
        //////////////////////////////

        [Fact]
        public void Evaluate_LowBatteryStillReporting_IsLowBattery()
        {
            var sensorStatusEvaluationResult = Eval(batteryPercentage: 8);

            Assert.True(sensorStatusEvaluationResult.Flags.HasFlag(SensorStatus.LowBattery));
            Assert.False(sensorStatusEvaluationResult.Flags.HasFlag(SensorStatus.NoBattery));
            Assert.False(sensorStatusEvaluationResult.Flags.HasFlag(SensorStatus.Stale));
            Assert.Equal(SensorPrimaryStatus.LowBattery, sensorStatusEvaluationResult.Primary);
        }

        [Fact]
        public void Evaluate_LowBatteryAndStale_IsNoBattery()
        {
            var sensorStatusEvaluationResult = Eval(batteryPercentage: 8, reportAge: TimeSpan.FromMinutes(70));

            Assert.Equal(SensorStatus.LowBattery | SensorStatus.Stale | SensorStatus.NoBattery, sensorStatusEvaluationResult.Flags);
            Assert.Equal(SensorPrimaryStatus.NoBattery, sensorStatusEvaluationResult.Primary);
        }

        //////////////////////////
        //// Critical battery ////
        //////////////////////////

        [Fact]
        public void Evaluate_CriticalBattery_IsNoBattery_EvenWhenReporting()
        {
            var sensorStatusEvaluationResult = Eval(batteryPercentage: 3);

            Assert.Equal(SensorStatus.CriticalBattery | SensorStatus.Reporting | SensorStatus.NoBattery, sensorStatusEvaluationResult.Flags);
            Assert.Equal(SensorPrimaryStatus.NoBattery, sensorStatusEvaluationResult.Primary);
        }

        [Fact]
        public void Evaluate_CriticalBatteryAndStale_IsNoBattery()
        {
            var sensorStatusEvaluationResult = Eval(batteryPercentage: 3, reportAge: TimeSpan.FromMinutes(70));

            Assert.Equal(SensorStatus.CriticalBattery | SensorStatus.Stale | SensorStatus.NoBattery, sensorStatusEvaluationResult.Flags);
            Assert.Equal(SensorPrimaryStatus.NoBattery, sensorStatusEvaluationResult.Primary);
        }

        /////////////////////////////////////
        //// Stale (healthy ADC, silent) ////
        /////////////////////////////////////

        [Fact]
        public void Evaluate_HealthyAdcButSilent_IsStaleNotDead()
        {
            var sensorStatusEvaluationResult = Eval(batteryPercentage: 50, reportAge: TimeSpan.FromMinutes(70));
            Assert.Equal(SensorStatus.Stale, sensorStatusEvaluationResult.Flags);
            Assert.Equal(SensorPrimaryStatus.Stale, sensorStatusEvaluationResult.Primary);
        }

        [Theory]
        [InlineData(60, false)] // exactly at threshold is NOT overdue
        [InlineData(61, true)]  // past threshold IS overdue
        public void Evaluate_StaleBoundary(int minutesAgo, bool expectedStale)
        {
            var sensorStatusEvaluationResult = Eval(batteryPercentage: 50, reportAge: TimeSpan.FromMinutes(minutesAgo));
            Assert.Equal(expectedStale, sensorStatusEvaluationResult.Flags.HasFlag(SensorStatus.Stale));
        }

        /////////////////////////////////////////////
        //// Signaling (transient, from payload) ////
        /////////////////////////////////////////////

        [Fact]
        public void Evaluate_SignalingWithLowBattery_KeepsBoth()
        {
            var sensorStatusEvaluationResult = Eval(batteryPercentage: 8, isSignaling: true);
            Assert.True(sensorStatusEvaluationResult.Flags.HasFlag(SensorStatus.LowBattery));
            Assert.True(sensorStatusEvaluationResult.Flags.HasFlag(SensorStatus.Signaling));
            // Signaling must NOT hijack the primary severity.
            Assert.Equal(SensorPrimaryStatus.LowBattery, sensorStatusEvaluationResult.Primary);
        }

        [Fact]
        public void Evaluate_SignalingOnStaleSensor_KeepsBoth()
        {
            var sensorStatusEvaluationResult = Eval(batteryPercentage: 50, reportAge: TimeSpan.FromMinutes(70), isSignaling: true);
            Assert.Equal(SensorStatus.Stale | SensorStatus.Signaling, sensorStatusEvaluationResult.Flags);
            Assert.Equal(SensorPrimaryStatus.Stale, sensorStatusEvaluationResult.Primary);
        }

        [Fact]
        public void Evaluate_SignalingFlagFalse_IsNotSignaling_EvenWithRecentReport()
        {
            // The edit flow sets IsSignaling=false directly; the helper trusts the bool
            // and does not try to second-guess it from timestamps.
            var r = Eval(batteryPercentage: 50, isSignaling: false);
            Assert.False(r.Flags.HasFlag(SensorStatus.Signaling));
        }

        [Fact]
        public void Evaluate_Signaling_DoesNotChangePrimary()
        {
            var withoutSignal = Eval(batteryPercentage: 50);
            var withSignal = Eval(batteryPercentage: 50, isSignaling: true);
            Assert.Equal(withoutSignal.Primary, withSignal.Primary);
        }
    }
}