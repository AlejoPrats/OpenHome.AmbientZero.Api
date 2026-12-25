using AmbientZero.Data.Entities;
using AmbientZero.Service.Enums;
using AmbientZero.Service.Helpers;

namespace AmbientZero.Tests.Unit.Helpers
{
    public class SensorTemperatureTendencyTests
    {
        private static MeasurementLog Reading(float temperature) => new() { Temperature = temperature };

        private static MeasurementLog[] Readings(params float[] temperatures) => temperatures.Select(Reading).ToArray();

        ////////////////
        //// NoData ////
        ////////////////

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(4)]
        public void CalculateTendency_FewerThanFiveReadings_ReturnsNoData(int count)
        {
            var readings = Enumerable.Range(0, count).Select(i => Reading(20 + i)).ToArray();

            Assert.Equal(TemperatureTendency.NoData, SensorStatusHelper.CalculateTendency(readings));
        }

        [Fact]
        public void CalculateTendency_FiveReadings_IsEnoughToEvaluate()
        {
            var readings = Readings(20, 20, 20, 20, 20);

            Assert.Equal(TemperatureTendency.Stable, SensorStatusHelper.CalculateTendency(readings));
        }

        ////////////////
        //// Stable ////
        ////////////////

        [Fact]
        public void CalculateTendency_EqualEndpoints_IsStable()
        {
            var readings = Readings(20, 20, 20, 20, 20);

            Assert.Equal(TemperatureTendency.Stable, SensorStatusHelper.CalculateTendency(readings));
        }

        [Fact]
        public void CalculateTendency_WithinThreshold_IsStable()
        {
            // 20.0 -> 20.4, diff 0.4 <= 0.5
            var readings = Readings(20.0f, 20.0f, 20.0f, 20.0f, 20.4f);

            Assert.Equal(TemperatureTendency.Stable, SensorStatusHelper.CalculateTendency(readings));
        }

        [Theory]
        [InlineData(20.0f, 20.5f)] // rising direction, exact 0.5
        [InlineData(20.5f, 20.0f)] // descending direction, exact 0.5
        public void CalculateTendency_ExactlyAtStabilityThreshold_IsStable(float first, float last)
        {
            // Use binary-exact .5 values: 20.1/19.6 can drift past 0.5 in double.
            var readings = Readings(first, first, first, first, last);

            Assert.Equal(TemperatureTendency.Stable, SensorStatusHelper.CalculateTendency(readings));
        }

        [Fact]
        public void CalculateTendency_OnlyEndpointsMatter()
        {
            // Documents the definition of "tendency": first vs last of the 5.
            // Middle values are counted but never compared.
            var readings = Readings(20, 999, -999, 999, 20);

            Assert.Equal(TemperatureTendency.Stable, SensorStatusHelper.CalculateTendency(readings));
        }

        /////////////////////////////
        //// Rising / Descending ////
        /////////////////////////////

        [Fact]
        public void CalculateTendency_EndpointRose_IsRising()
        {
            var readings = Readings(20, 20, 20, 20, 22);

            Assert.Equal(TemperatureTendency.Rising, SensorStatusHelper.CalculateTendency(readings));
        }

        [Fact]
        public void CalculateTendency_EndpointDropped_IsDescending()
        {
            var readings = Readings(22, 22, 22, 22, 20);

            Assert.Equal(TemperatureTendency.Descending, SensorStatusHelper.CalculateTendency(readings));
        }

        [Fact]
        public void CalculateTendency_JustAboveThreshold_IsRising()
        {
            var readings = Readings(20.0f, 20.0f, 20.0f, 20.0f, 20.6f);

            Assert.Equal(TemperatureTendency.Rising, SensorStatusHelper.CalculateTendency(readings));
        }

        [Fact]
        public void CalculateTendency_JustAboveThreshold_IsDescending()
        {
            var readings = Readings(20.6f, 20.6f, 20.6f, 20.6f, 20.0f);

            Assert.Equal(TemperatureTendency.Descending, SensorStatusHelper.CalculateTendency(readings));
        }

        [Fact]
        public void CalculateTendency_NegativeTemperatures_RespectSign()
        {
            var rising = Readings(-7.0f, -7.0f, -7.0f, -7.0f, -5.0f);
            var falling = Readings(-5.0f, -5.0f, -5.0f, -5.0f, -7.0f);

            Assert.Equal(TemperatureTendency.Rising, SensorStatusHelper.CalculateTendency(rising));
            Assert.Equal(TemperatureTendency.Descending, SensorStatusHelper.CalculateTendency(falling));
        }

        //////////////////////////
        //// Custom threshold ////
        //////////////////////////

        [Fact]
        public void CalculateTendency_CustomThreshold_WidensStableBand()
        {
            var readings = Readings(20.0f, 20.0f, 20.0f, 20.0f, 21.5f);

            Assert.Equal(TemperatureTendency.Rising, SensorStatusHelper.CalculateTendency(readings));
            Assert.Equal(TemperatureTendency.Stable, SensorStatusHelper.CalculateTendency(readings, stabilityThreshold: 2.0f));
        }

        [Fact]
        public void CalculateTendency_CustomThreshold_ExactBoundaryIsStable()
        {
            var readings = Readings(20.0f, 20.0f, 20.0f, 20.0f, 21.5f);

            Assert.Equal(TemperatureTendency.Stable, SensorStatusHelper.CalculateTendency(readings, stabilityThreshold: 1.5f));
        }
    }
}
