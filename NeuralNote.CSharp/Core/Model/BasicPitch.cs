using System;
using System.Collections.Generic;

namespace NeuralNote.Core.Model
{
    /// <summary>
    /// Main class for audio-to-MIDI transcription
    /// Orchestrates Features, CNN, and Notes components
    /// </summary>
    public class BasicPitch : IDisposable
    {
        private Features _features;
        private BasicPitchCNN _cnn;
        private Notes _notesCreator;
        
        private List<float[]> _contoursPosteriors;
        private List<float[]> _notesPosteriors;
        private List<float[]> _onsetsPosteriors;
        private List<Notes.Event> _noteEvents;
        private Notes.ConvertParams _params;

        public BasicPitch()
        {
            _features = new Features();
            _cnn = new BasicPitchCNN();
            _notesCreator = new Notes();
            
            _contoursPosteriors = new List<float[]>();
            _notesPosteriors = new List<float[]>();
            _onsetsPosteriors = new List<float[]>();
            _noteEvents = new List<Notes.Event>();
            
            _params = new Notes.ConvertParams();
        }

        /// <summary>
        /// Reset all states and clear posteriors/notes
        /// </summary>
        public void Reset()
        {
            _cnn.Reset();
            _contoursPosteriors.Clear();
            _notesPosteriors.Clear();
            _onsetsPosteriors.Clear();
            _noteEvents.Clear();
        }

        /// <summary>
        /// Set transcription parameters
        /// </summary>
        public void SetParameters(float noteSensitivity, float splitSensitivity, float minNoteDurationMs)
        {
            _params.FrameThreshold = noteSensitivity;
            _params.OnsetThreshold = splitSensitivity;
            _params.MinNoteLength = (int)(minNoteDurationMs / 1000.0f * BasicPitchConstants.ANNOTATIONS_FPS);
        }

        /// <summary>
        /// Transcribe audio to MIDI
        /// </summary>
        public void TranscribeToMIDI(float[] audio, int numSamples)
        {
            Reset();

            try
            {
                // Step 1: Compute features (CQT + harmonic stacking)
                var features = _features.ComputeFeatures(audio, numSamples, out int numFrames);
                
                if (numFrames == 0)
                    return;

                // Step 2: Run CNN inference on features
                RunCNNInference(features, numFrames);

                // Step 3: Convert posteriors to MIDI notes
                UpdateMIDI();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Transcription failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Update MIDI notes with current parameters (without re-running CNN)
        /// </summary>
        public void UpdateMIDI()
        {
            if (_notesPosteriors.Count == 0)
                return;

            _noteEvents = _notesCreator.Convert(
                _notesPosteriors,
                _onsetsPosteriors,
                _contoursPosteriors,
                _params,
                true);
        }

        private void RunCNNInference(float[] features, int numFrames)
        {
            int inputSize = BasicPitchConstants.NUM_HARMONICS * BasicPitchConstants.NUM_FREQ_IN;
            int flatSize = inputSize * numFrames;
            
            for (int frame = 0; frame < numFrames; frame++)
            {
                // Extract frame from features
                var frameData = new float[inputSize];
                Array.Copy(features, frame * inputSize, frameData, 0, inputSize);

                // Run CNN inference
                var contours = new float[BasicPitchConstants.NUM_FREQ_IN];
                var notes = new float[BasicPitchConstants.NUM_FREQ_OUT];
                var onsets = new float[BasicPitchConstants.NUM_FREQ_OUT];

                _cnn.FrameInference(frameData, contours, notes, onsets);

                _contoursPosteriors.Add(contours);
                _notesPosteriors.Add(notes);
                _onsetsPosteriors.Add(onsets);
            }
        }

        public List<Notes.Event> GetNoteEvents() => _noteEvents;

        public void Dispose()
        {
            _features?.Dispose();
            _cnn?.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}