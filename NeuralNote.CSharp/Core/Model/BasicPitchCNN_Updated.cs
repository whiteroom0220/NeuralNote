using System;
using System.Collections.Generic;

namespace NeuralNote.Core.Model
{
    /// <summary>
    /// Updated BasicPitchCNN that uses RTNeural bridge instead of stub
    /// </summary>
    public class BasicPitchCNN : IDisposable
    {
        private bool _isInitialized = false;
        private int _lookaheadFrames;

        public BasicPitchCNN()
        {
            try
            {
                RTNeuralBridge.Initialize();
                _lookaheadFrames = RTNeuralBridge.GetNumFramesLookahead();
                _isInitialized = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to initialize RTNeural: {ex.Message}");
                _isInitialized = false;
            }
        }

        /// <summary>
        /// Run inference for a single frame
        /// inData should have 8 * 264 elements (NUM_HARMONICS * NUM_FREQ_IN)
        /// </summary>
        public void FrameInference(
            float[] inData,
            float[] outContours,
            float[] outNotes,
            float[] outOnsets)
        {
            if (!_isInitialized)
                throw new InvalidOperationException("RTNeural CNN not initialized");

            if (inData.Length != BasicPitchConstants.NUM_HARMONICS * BasicPitchConstants.NUM_FREQ_IN)
                throw new ArgumentException($"Input data must have {BasicPitchConstants.NUM_HARMONICS * BasicPitchConstants.NUM_FREQ_IN} elements");

            if (outContours.Length != BasicPitchConstants.NUM_FREQ_IN)
                throw new ArgumentException($"Contours output must have {BasicPitchConstants.NUM_FREQ_IN} elements");

            if (outNotes.Length != BasicPitchConstants.NUM_FREQ_OUT)
                throw new ArgumentException($"Notes output must have {BasicPitchConstants.NUM_FREQ_OUT} elements");

            if (outOnsets.Length != BasicPitchConstants.NUM_FREQ_OUT)
                throw new ArgumentException($"Onsets output must have {BasicPitchConstants.NUM_FREQ_OUT} elements");

            try
            {
                RTNeuralBridge.FrameInference(inData, outContours, outNotes, outOnsets);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CNN frame inference failed: {ex.Message}");
                throw;
            }
        }

        public void Reset()
        {
            if (_isInitialized)
            {
                try
                {
                    RTNeuralBridge.Reset();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"CNN reset failed: {ex.Message}");
                }
            }
        }

        public int GetNumFramesLookahead() => _lookaheadFrames;

        public void Dispose()
        {
            if (_isInitialized)
            {
                RTNeuralBridge.Cleanup();
                _isInitialized = false;
            }
            GC.SuppressFinalize(this);
        }
    }
}
