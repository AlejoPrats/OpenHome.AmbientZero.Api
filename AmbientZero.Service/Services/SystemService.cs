using AmbientZero.Data.Constants;
using AmbientZero.Data.Entities;
using AmbientZero.Data.Interfaces;
using AmbientZero.Service.Constants;
using AmbientZero.Service.Interfaces;
using AmbientZero.Service.Models;
using AmbientZero.Service.Models.Options;
using AmbientZero.Service.Models.Response;
using AmbientZero.Service.Models.Result;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace AmbientZero.Service.Services
{
    public class SystemService : ISystemService
    {
        private readonly IMeasurmentLogRepository _measurmentLogRepository;
        private readonly IApplicationSettingRepository _advancedSettingsService;
        private readonly IBashScriptsService _bashScriptsService;
        private readonly DefinedPath _definedPath;
        private readonly Filenames _filenames;
        private readonly JsonSerializerOptions _caseInsensitiveOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        public SystemService(IMeasurmentLogRepository measurmentLogRepository,
            IApplicationSettingRepository advancedSettingsService,
            IBashScriptsService bashScriptsService,
            IOptions<DefinedPath> definedPath,
            IOptions<Filenames> filenames)
        {
            _measurmentLogRepository = measurmentLogRepository ?? throw new ArgumentNullException(nameof(measurmentLogRepository));
            _advancedSettingsService = advancedSettingsService ?? throw new ArgumentNullException(nameof(advancedSettingsService));
            _bashScriptsService = bashScriptsService ?? throw new ArgumentNullException(nameof(bashScriptsService));
            _definedPath = definedPath?.Value ?? throw new ArgumentNullException(nameof(definedPath));
            _filenames = filenames?.Value ?? throw new ArgumentNullException(nameof(filenames));
        }

        public async Task ScheduleReboot()
        {
            var now = DateTime.UtcNow;
            var bootTime = TimeSpan.FromSeconds(int.Parse(_advancedSettingsService.GetApplicationSettingByKey(ApplicationSettingsConstants.BootTime).SettingValue!));
            var sensorLastReadings = _measurmentLogRepository.GetLastReadingsFromAllSensors(DateTime.UtcNow.AddMinutes(-25)).Select(x => x.Date).ToList();

            var buffer = TimeSpan.FromMinutes(2);
            var extraShift = TimeSpan.FromMinutes(5);
            var ticksResult = CalculateSafeRebootTicks(sensorLastReadings, TimeSpan.FromMinutes(20), bootTime, buffer);
            await _bashScriptsService.ScheduleReboot(TimeSpan.FromTicks(ticksResult).Seconds);
        }

        private static long CalculateSafeRebootTicks(List<DateTime> sensorLastReadingsUtc, TimeSpan interval, TimeSpan bootTime, TimeSpan buffer)
        {
            long now = DateTime.UtcNow.Ticks;

            long intervalTicks = interval.Ticks;
            long bootTicks = bootTime.Ticks;
            long bufferTicks = buffer.Ticks;

            var nextReadings = sensorLastReadingsUtc
                .Select(r => r.Ticks + intervalTicks)
                .OrderBy(t => t)
                .ToList();

            if (nextReadings.Count == 0)
            {
                return now + bufferTicks;
            }

            long earliestNext = nextReadings.First();
            long safeStart = earliestNext - bootTicks - bufferTicks;

            if (safeStart > now)
            {
                return safeStart;
            }

            long candidate = now + bufferTicks + TimeSpan.FromMinutes(5).Ticks;

            foreach (var nextReading in nextReadings)
            {
                if (candidate + bootTicks >= nextReading)
                {
                    candidate = nextReading + bufferTicks;
                }
            }

            return candidate;
        }

        public async Task<DeviceDescription> GetDeviceInformation()
        {
            var deviceDescription = new DeviceDescription();

            deviceDescription.DeviceId = new Guid(_advancedSettingsService.GetApplicationSettingByKey(ApplicationSettingsConstants.RemoteDeviceId).SettingValue!);
            deviceDescription.DeviceName = _advancedSettingsService.GetApplicationSettingByKey(ApplicationSettingsConstants.DeviceName).SettingValue!;
            string deviceNetworkInformationJson = await _bashScriptsService.GetNetworkAdapterStatus("wlan1");
            deviceDescription.NetworkInformation = JsonSerializer.Deserialize<AddressObject>(deviceNetworkInformationJson)!;

            return deviceDescription;
        }

        public async Task<int> FreeRam(FreeRamMode freeRamMode)
        {
            if (freeRamMode == FreeRamMode.Cache)
            {
                await _bashScriptsService.FreeRam(freeRamMode);
                return 0;
            }
            else
            {
                List<DateTime> sensorLastReadings = _measurmentLogRepository.GetLastReadingsFromAllSensors(DateTime.UtcNow.AddMinutes(-25)).Select(x => x.Date).ToList();
                var extraShift = TimeSpan.FromMinutes(5);
                long ticksResult = CalculateSafeRebootTicks(sensorLastReadings, TimeSpan.FromMinutes(20), TimeSpan.Zero, TimeSpan.Zero);
                await _bashScriptsService.FreeRam(freeRamMode, ticksResult);
                return TimeSpan.FromTicks(ticksResult).Seconds;
            }
        }

        public async Task<WirelessNoiseScanResult?> ScanWirelessNoise()
        {
            string scanResult = await _bashScriptsService.ScanNetworkNoise();

            if (scanResult == null)
            {
                return null;
            }

            return JsonSerializer.Deserialize<WirelessNoiseScanResult>(scanResult, JsonSerializerOptionsConstants.CaseInsensitiveOptions);
        }

        public async Task<SystemTimeZone[]?> GetTimezones()
        {
            if (Directory.Exists(_definedPath.RamDisk))
            {
                string filePath = Path.Combine(_definedPath.RamDisk, _filenames.Timezones);
                if (!File.Exists(filePath))
                {
                    int exitCode = await _bashScriptsService.GenerateTimezones();

                    if (exitCode != 0)
                    {
                        return null;
                    }
                }

                using FileStream stream = File.OpenRead(filePath);
                return await JsonSerializer.DeserializeAsync<SystemTimeZone[]>(stream, JsonSerializerOptionsConstants.CaseInsensitiveOptions);
            }
            else
            {
                return TimeZoneInfo.GetSystemTimeZones().Select(x => new SystemTimeZone() { Id = x.Id, Name = x.DisplayName }).ToArray();
            }
        }
    }
}