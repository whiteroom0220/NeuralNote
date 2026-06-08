using System;
using NAudio.Wave;
using NeuralNote.Core.Model;

namespace NeuralNote.Core
{
    /// <summary>
    /// Main audio processor that handles audio input and MIDI transcription
    /// </summary>
    public class AudioProcessor : IDisposable
    {
        private readonly BasicPitch _basicPitch;
        private float[] _audioBuffer;
        private int _sampleRate;
        private bool _isRecording;

        public event EventHandler<MidiNoteEventArgs>? MidiNoteDetected;

        public AudioProcessor(int sampleRate = 22050)
        {
            _sampleRate = sampleRate;
            _audioBuffer = new float[sampleRate]; // 1 second buffer initially
            _basicPitch = new BasicPitch();
            _isRecording = false;
        }

        /// <summary>
        /// Process incoming audio samples
        /// </summary>
        public void ProcessAudioSamples(float[] samples, int length)
        {
            if (!_isRecording)
                return;

            // Ensure buffer is large enough
            if (_audioBuffer.Length < length)
            {
                Array.Resize(ref _audioBuffer, length * 2);
            }

            Array.Copy(samples, _audioBuffer, length);

            // Run transcription
            _basicPitch.TranscribeToMIDI(_audioBuffer, length);
            
            // Get resulting MIDI notes
            var notes = _basicPitch.GetNoteEvents();
            
            foreach (var note in notes)
            {
                var midiNote = new MidiNote
                {
                    NoteNumber = note.Pitch,
                    Velocity = (byte)(note.Amplitude * 127),
                    Confidence = (float)note.Amplitude,
                    Timestamp = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond
                };
                
                MidiNoteDetected?.Invoke(this, new MidiNoteEventArgs(midiNote));
            }
        }

        public void StartRecording()
        {
            _isRecording = true;
            _basicPitch.Reset();
        }

        public void StopRecording()
        {
            _isRecording = false;
        }

        public void SetSampleRate(int sampleRate)
        {
            _sampleRate = sampleRate;
            Array.Resize(ref _audioBuffer, sampleRate);
        }

        public void SetNoteSensitivity(float sensitivity)
        {
            _basicPitch.SetParameters(sensitivity, 0.5f, 100);
        }

        public void Dispose()
        {
            _basicPitch?.Dispose();
            GC.SuppressFinalize(this);
        }
    }

    public class MidiNoteEventArgs : EventArgs
    {
        public MidiNote Note { get; }

        public MidiNoteEventArgs(MidiNote note)
        {
            Note = note;
        }
    }

    public struct MidiNote
    {
        public int NoteNumber { get; set; }
        public byte Velocity { get; set; }
        public float Confidence { get; set; }
        public long Timestamp { get; set; }
    }
}