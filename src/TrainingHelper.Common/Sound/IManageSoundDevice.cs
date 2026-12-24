namespace TrainingHelper.Common.Sound;

public interface IManageSoundDevice
{
    string SelectedAudioDevice
    {
        get;
    }
    IReadOnlyCollection<string> SoundDevicesNames
    {
        get;
    }
    void ChangeAudioDevice(string audioDeviceName);

}
