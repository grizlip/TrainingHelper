using System;
using System.Collections.Generic;
using NLog;
using TrainingHelper.Common.Sound;

internal class ManageSoundDevice
{
    public IReadOnlyCollection<string> AudioDevices => _manageSoundDevice?.SoundDevicesNames ?? Array.Empty<string>();

    public string SelectedAudioDevice => _manageSoundDevice?.SelectedAudioDevice ?? string.Empty;
    private readonly IManageSoundDevice? _manageSoundDevice;
    private static readonly ILogger _logger = LogManager.GetCurrentClassLogger();

    public ManageSoundDevice(IManageSoundDevice manageSoundDevice)
    {
        _manageSoundDevice = manageSoundDevice;
        if (_manageSoundDevice?.SoundDevicesNames.Count == 0)
        {
            _logger.Warn($"Can't find any sound devices names. There will be no sound.");
        }
    }

    public void ChangeSelectedAudioDevice(string deviceName)
    {
        _logger.Trace($"Changed audio device to {deviceName}");
        try
        {
            _manageSoundDevice?.ChangeAudioDevice(deviceName);
        }
        catch (Exception ex)
        {
            _logger.Error(ex,$"Error while trying to change audio device to {deviceName}");
        }
    }

}