using System;
using System.Runtime.InteropServices;
using NeuralNote.Core;

namespace NeuralNote.Interop
{
    /// <summary>
    /// P/Invoke interface for C++ VST3 plugin to call C# audio processing
    /// This is called from the C++ wrapper DLL
    /// </summary>
    public static class PluginInterop
    {
        private static AudioProcessor? _audioProcessor;

        /// <summary>
        /// Initialize the audio processor (called from C++ on plugin creation)
        /// </summary>
        [DllExport("InitializeProcessor")]
        public static int InitializeProcessor(int sampleRate)
        {
            try
            {
                _audioProcessor = new AudioProcessor(sampleRate);
                _audioProcessor.MidiNoteDetected += OnMidiNoteDetected;
                return 0; // Success
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"InitializeProcessor failed: {ex.Message}");
                return -1; // Error
            }
        }

        /// <summary>
        /// Process audio samples (called from C++ audio callback)
        /// </summary>
        [DllExport("ProcessAudioSamples")]
        public static void ProcessAudioSamples(IntPtr audioData, int sampleCount, int sampleRate)
        {
            if (_audioProcessor == null)
                return;

            try
            {
                // Marshal audio data from unmanaged memory
                float[] samples = new float[sampleCount];
                Marshal.Copy(audioData, samples, 0, sampleCount);

                _audioProcessor.ProcessAudioSamples(samples, sampleCount);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ProcessAudioSamples failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Start recording (called from C++)
        /// </summary>
        [DllExport("StartRecording")]
        public static void StartRecording()
        {
            _audioProcessor?.StartRecording();
        }

        /// <summary>
        /// Stop recording (called from C++)
        /// </summary>
        [DllExport("StopRecording")]
        public static void StopRecording()
        {
            _audioProcessor?.StopRecording();
        }

        /// <summary>
        /// Set voice detection threshold
        /// </summary>
        [DllExport("SetNoteSensitivity")]
        public static void SetNoteSensitivity(float sensitivity)
        {
            _audioProcessor?.SetNoteSensitivity(sensitivity);
        }

        /// <summary>
        /// Cleanup processor (called from C++ on plugin destruction)
        /// </summary>
        [DllExport("CleanupProcessor")]
        public static void CleanupProcessor()
        {
            _audioProcessor?.Dispose();
            _audioProcessor = null;
        }

        private static void OnMidiNoteDetected(object? sender, MidiNoteEventArgs e)
        {
            // Call C++ callback to send MIDI events
            SendMidiNoteToHost(e.Note);
        }

        private static void SendMidiNoteToHost(MidiNote note)
        {
            // This would call a C++ function via P/Invoke to send MIDI to the host
            System.Diagnostics.Debug.WriteLine($"MIDI Note: {note.NoteNumber}, Velocity: {note.Velocity}, Confidence: {note.Confidence}");
        }
    }
}