using System.Diagnostics;
using System.Runtime.InteropServices;
using DynamicIsland.Native;
using NAudio.CoreAudioApi;

namespace DynamicIsland.Services;

public enum AudioOutputKind { Speakers, Headphones, Display }

public sealed record AudioOutput(string Id, string Name, AudioOutputKind Kind, bool IsDefault);

public interface IAudioOutputs
{
    /// <summary>The active ones. Empty if they can't be read.</summary>
    IReadOnlyList<AudioOutput> List();

    /// <summary>For console, multimedia and communications. Returns false if Windows didn't allow it.</summary>
    bool SetDefault(string id);
}

/// <summary>Output devices. Read only when asked: nothing runs in the meantime.</summary>
public sealed class AudioOutputs : IAudioOutputs
{
    // Values of PKEY_AudioEndpoint_FormFactor.
    private const uint Headphones = 3;
    private const uint Headset = 5;
    private const uint DigitalAudioDisplayDevice = 9;

    public IReadOnlyList<AudioOutput> List()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            string? defaultId = null;

            try
            {
                using MMDevice current = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                defaultId = current.ID;
            }
            catch (COMException)
            {
                // There is no default one.
            }

            var outputs = new List<AudioOutput>();

            foreach (MMDevice device in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                using (device)
                    outputs.Add(new AudioOutput(device.ID, device.FriendlyName, ReadKind(device), device.ID == defaultId));
            }

            return outputs;
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException)
        {
            Debug.WriteLine($"Couldn't list the outputs: {ex.Message}");
            return [];
        }
    }

    public bool SetDefault(string id)
    {
        try
        {
            return PolicyConfig.SetDefaultEndpoint(id);
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException)
        {
            Debug.WriteLine($"Couldn't change the output: {ex.Message}");
            return false;
        }
    }

    private static AudioOutputKind ReadKind(MMDevice device)
    {
        try
        {
            object? value = device.Properties[PropertyKeys.PKEY_AudioEndpoint_FormFactor].Value;

            return Convert.ToUInt32(value) switch
            {
                Headphones or Headset => AudioOutputKind.Headphones,
                DigitalAudioDisplayDevice => AudioOutputKind.Display,
                _ => AudioOutputKind.Speakers,
            };
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or FormatException or OverflowException)
        {
            return AudioOutputKind.Speakers;
        }
    }
}
