using System;
using System.Collections.Generic;
using NeuralNote.Core.Model;

namespace NeuralNote.Core.Audio
{
    /// <summary>
    /// High-level audio processor combining file loading, transcription, and MIDI export
    /// </summary>
    public class AudioProcessingPipeline : IDisposable
    {
        private readonly AudioLoader _audioLoader;
        private readonly BasicPitch _transcriber;
        private float[] _currentAudio;
        private int _currentSampleRate;
        private List<Notes.Event> _currentNotes;

        public event EventHandler<TranscriptionCompleteEventArgs>? TranscriptionComplete;

        public AudioProcessingPipeline()
        {
            _audioLoader = new AudioLoader();
            _transcriber = new BasicPitch();
            _currentAudio = Array.Empty<float>();
            _currentSampleRate = 22050;
            _currentNotes = new List<Notes.Event>();
        }

        /// <summary>
        /// Load and transcribe audio file
        /// </summary>
        public void ProcessAudioFile(string filePath)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"Loading audio file: {filePath}");

                // Load audio
                _currentAudio = _audioLoader.LoadAudioFile(filePath, out int origSampleRate, out int channels);
                _currentSampleRate = BasicPitchConstants.AUDIO_SAMPLE_RATE;  // Already resampled by loader

                System.Diagnostics.Debug.WriteLine(
                    $"Loaded {_currentAudio.Length} samples at {origSampleRate} Hz, {channels} channels");

                // Normalize audio
                NormalizeAudio(_currentAudio);

                // Transcribe
                System.Diagnostics.Debug.WriteLine("Starting transcription...");
                _transcriber.TranscribeToMIDI(_currentAudio, _currentAudio.Length);
                _currentNotes = _transcriber.GetNoteEvents();

                System.Diagnostics.Debug.WriteLine($"Transcription complete: {_currentNotes.Count} notes detected");

                TranscriptionComplete?.Invoke(this, new TranscriptionCompleteEventArgs
                {
                    Success = true,
                    NoteCount = _currentNotes.Count,
                    Duration = TimeSpan.FromSeconds(_currentAudio.Length / (double)_currentSampleRate)
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Transcription failed: {ex.Message}");
                TranscriptionComplete?.Invoke(this, new TranscriptionCompleteEventArgs
                {
                    Success = false,
                    ErrorMessage = ex.Message
                });
            }
        }

        /// <summary>
        /// Process raw audio samples (e.g., from recording)
        /// </summary>
        public void ProcessAudioSamples(float[] samples, int sampleRate)
        {
            try
            {
                _currentAudio = samples.Length > 0 ? (float[])samples.Clone() : samples;
                _currentSampleRate = sampleRate;

                // Resample if needed
                if (sampleRate != BasicPitchConstants.AUDIO_SAMPLE_RATE)
                {
                    _currentAudio = Resampler.Resample(_currentAudio, sampleRate, BasicPitchConstants.AUDIO_SAMPLE_RATE);
                    _currentSampleRate = BasicPitchConstants.AUDIO_SAMPLE_RATE;
                }

                // Normalize
                NormalizeAudio(_currentAudio);

                // Transcribe
                _transcriber.TranscribeToMIDI(_currentAudio, _currentAudio.Length);
                _currentNotes = _transcriber.GetNoteEvents();

                TranscriptionComplete?.Invoke(this, new TranscriptionCompleteEventArgs
                {
                    Success = true,
                    NoteCount = _currentNotes.Count,
                    Duration = TimeSpan.FromSeconds(_currentAudio.Length / (double)_currentSampleRate)
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Audio processing failed: {ex.Message}");
                TranscriptionComplete?.Invoke(this, new TranscriptionCompleteEventArgs
                {
                    Success = false,
                    ErrorMessage = ex.Message
                });
            }
        }

        /// <summary>
        /// Get transcribed MIDI notes
        /// </summary>
        public List<Notes.Event> GetNoteEvents() => new List<Notes.Event>(_currentNotes);

        /// <summary>
        /// Export notes as MIDI file
        /// </summary>
        public void ExportMidiFile(string outputPath)
        {
            try
            {
                var midiExporter = new MidiExporter();
                midiExporter.ExportToFile(_currentNotes, outputPath, BasicPitchConstants.AUDIO_SAMPLE_RATE);
                System.Diagnostics.Debug.WriteLine($"MIDI exported to: {outputPath}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"MIDI export failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Get audio file metadata
        /// </summary>
        public AudioMetadata GetMetadata(string filePath)
        {
            return _audioLoader.GetMetadata(filePath);
        }

        /// <summary>
        /// Update transcription parameters
        /// </summary>
        public void SetTranscriptionParameters(float noteSensitivity, float splitSensitivity, float minNoteDurationMs)
        {
            _transcriber.SetParameters(noteSensitivity, splitSensitivity, minNoteDurationMs);
            _transcriber.UpdateMIDI();  // Re-generate MIDI with new parameters
            _currentNotes = _transcriber.GetNoteEvents();
        }

        private void NormalizeAudio(float[] samples)
        {
            // Find peak
            float peak = 0;
            foreach (float sample in samples)
            {
                float abs = Math.Abs(sample);
                if (abs > peak)
                    peak = abs;
            }

            // Normalize to [-1, 1]
            if (peak > 1.0f)
            {
                float scale = 0.95f / peak;
                for (int i = 0; i < samples.Length; i++)
                {
                    samples[i] *= scale;
                }
            }
        }

        public void Dispose()
        {
            _audioLoader?.Dispose();
            _transcriber?.Dispose();
            GC.SuppressFinalize(this);
        }
    }

    public class TranscriptionCompleteEventArgs : EventArgs
    {
        public bool Success { get; set; }
        public int NoteCount { get; set; }
        public TimeSpan Duration { get; set; }
        public string? ErrorMessage { get; set; }
    }
}