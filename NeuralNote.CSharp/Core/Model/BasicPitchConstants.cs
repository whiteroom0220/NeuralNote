using System;

namespace NeuralNote.Core.Model
{
    /// <summary>
    /// Constants used by the BasicPitch model
    /// These match the C++ BasicPitchConstants.h values
    /// </summary>
    public static class BasicPitchConstants
    {
        // Audio processing constants
        public const int AUDIO_SAMPLE_RATE = 22050;  // Hz
        public const int FFT_HOP = 512;              // samples
        public const int FFT_SIZE = 2048;            // samples
        
        // Model architecture constants
        public const int NUM_FREQ_IN = 264;          // CQT frequency bins
        public const int NUM_FREQ_OUT = 88;          // MIDI notes (A0 to C8)
        public const int NUM_HARMONICS = 8;          // Harmonic stacking layers
        
        // Computed constants
        public static readonly int ANNOTATIONS_FPS = AUDIO_SAMPLE_RATE / FFT_HOP;  // 43 fps
        public const int AUDIO_WINDOW_LENGTH = 5;     // seconds
        public static readonly int ANNOT_N_FRAMES = ANNOTATIONS_FPS * AUDIO_WINDOW_LENGTH;
        
        // Feature extraction
        public const float CQT_FMIN = 32.70f;        // C1 in Hz
        public const float CQT_FMAX = 8000f;         // Upper frequency bound
        public const float CENTS_PER_BIN = 2f;       // BasicPitch uses 2 cents per bin
        
        // Pitch constants
        public const int MIN_MIDI_NOTE = 21;         // A0
        public const int MAX_MIDI_NOTE = 108;        // C8
        public const float MIDI_C0_FREQUENCY = 8.1758f;  // Hz
    }
}