using System;
using System.Runtime.InteropServices;

namespace NeuralNote.Core.Model
{
    /// <summary>
    /// P/Invoke wrapper for RTNeural C++ bridge DLL
    /// Handles CNN inference for BasicPitch model
    /// </summary>
    public class RTNeuralBridge
    {
        private const string DLL_NAME = "RTNeuralBridge.dll";
        private static bool _isInitialized = false;

        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        private static extern int RTNeural_Initialize();

        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        private static extern void RTNeural_Reset();

        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        private static extern void RTNeural_FrameInference(
            float[] inData,
            float[] outContours,
            float[] outNotes,
            float[] outOnsets);

        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        private static extern int RTNeural_GetNumFramesLookahead();

        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        private static extern void RTNeural_Cleanup();

        /// <summary>
        /// Initialize RTNeural CNN
        /// </summary>
        public static void Initialize()
        {
            if (_isInitialized)
                return;

            try
            {
                int result = RTNeural_Initialize();
                if (result != 0)
                    throw new InvalidOperationException($"RTNeural initialization failed with code {result}");

                _isInitialized = true;
                System.Diagnostics.Debug.WriteLine("RTNeural CNN initialized successfully");
            }
            catch (DllNotFoundException ex)
            {
                throw new InvalidOperationException(
                    "RTNeuralBridge.dll not found. Ensure it's in the plugin directory or system PATH.", ex);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to initialize RTNeural CNN", ex);
            }
        }

        /// <summary>
        /// Reset CNN internal state
        /// </summary>
        public static void Reset()
        {
            if (!_isInitialized)
                throw new InvalidOperationException("RTNeural not initialized");

            try
            {
                RTNeural_Reset();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"RTNeural reset failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Run inference for a single frame
        /// </summary>
        public static void FrameInference(
            float[] inData,
            float[] outContours,
            float[] outNotes,
            float[] outOnsets)
        {
            if (!_isInitialized)
                throw new InvalidOperationException("RTNeural not initialized");

            if (inData.Length != BasicPitchConstants.NUM_HARMONICS * BasicPitchConstants.NUM_FREQ_IN)
                throw new ArgumentException($"Input must have {BasicPitchConstants.NUM_HARMONICS * BasicPitchConstants.NUM_FREQ_IN} elements");

            if (outContours.Length != BasicPitchConstants.NUM_FREQ_IN)
                throw new ArgumentException($"Contours output must have {BasicPitchConstants.NUM_FREQ_IN} elements");

            if (outNotes.Length != BasicPitchConstants.NUM_FREQ_OUT)
                throw new ArgumentException($"Notes output must have {BasicPitchConstants.NUM_FREQ_OUT} elements");

            if (outOnsets.Length != BasicPitchConstants.NUM_FREQ_OUT)
                throw new ArgumentException($"Onsets output must have {BasicPitchConstants.NUM_FREQ_OUT} elements");

            try
            {
                RTNeural_FrameInference(inData, outContours, outNotes, outOnsets);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"RTNeural frame inference failed: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Get lookahead frames count
        /// </summary>
        public static int GetNumFramesLookahead()
        {
            try
            {
                return RTNeural_GetNumFramesLookahead();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to get lookahead frames: {ex.Message}");
                return 10;  // Default fallback
            }
        }

        /// <summary>
        /// Cleanup RTNeural resources
        /// </summary>
        public static void Cleanup()
        {
            if (_isInitialized)
            {
                try
                {
                    RTNeural_Cleanup();
                    _isInitialized = false;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"RTNeural cleanup failed: {ex.Message}");
                }
            }
        }
    }
}
