using System;

namespace NeuralNote.Core.Audio
{
    /// <summary>
    /// High-quality audio resampler using multiple interpolation methods
    /// </summary>
    public class Resampler
    {
        private enum InterpolationMethod
        {
            Linear,
            Cubic,
            Lanczos
        }

        private const InterpolationMethod DefaultMethod = InterpolationMethod.Cubic;

        /// <summary>
        /// Resample audio with cubic interpolation for better quality
        /// </summary>
        public static float[] Resample(float[] samples, int originalRate, int targetRate)
        {
            if (originalRate == targetRate)
                return samples;

            double ratio = (double)originalRate / targetRate;
            int newLength = (int)(samples.Length / ratio);
            var resampled = new float[newLength];

            for (int i = 0; i < newLength; i++)
            {
                double sourceIndex = i * ratio;
                resampled[i] = SampleCubic(samples, sourceIndex);
            }

            return resampled;
        }

        /// <summary>
        /// Cubic interpolation for smoother resampling
        /// </summary>
        private static float SampleCubic(float[] samples, double index)
        {
            int i = (int)index;
            float fraction = (float)(index - i);

            // Handle boundary cases
            float p0 = (i > 0) ? samples[i - 1] : samples[0];
            float p1 = samples[i];
            float p2 = (i + 1 < samples.Length) ? samples[i + 1] : samples[samples.Length - 1];
            float p3 = (i + 2 < samples.Length) ? samples[i + 2] : samples[samples.Length - 1];

            // Catmull-Rom spline coefficients
            float a0 = -0.5f * p0 + 1.5f * p1 - 1.5f * p2 + 0.5f * p3;
            float a1 = p0 - 2.5f * p1 + 2.0f * p2 - 0.5f * p3;
            float a2 = -0.5f * p0 + 0.5f * p2;
            float a3 = p1;

            return a0 * fraction * fraction * fraction
                 + a1 * fraction * fraction
                 + a2 * fraction
                 + a3;
        }

        /// <summary>
        /// Linear interpolation (fastest, lower quality)
        /// </summary>
        public static float[] ResampleLinear(float[] samples, int originalRate, int targetRate)
        {
            if (originalRate == targetRate)
                return samples;

            double ratio = (double)originalRate / targetRate;
            int newLength = (int)(samples.Length / ratio);
            var resampled = new float[newLength];

            for (int i = 0; i < newLength; i++)
            {
                double sourceIndex = i * ratio;
                int sourceIndexInt = (int)sourceIndex;
                float fraction = (float)(sourceIndex - sourceIndexInt);

                if (sourceIndexInt + 1 < samples.Length)
                {
                    resampled[i] = samples[sourceIndexInt] * (1 - fraction)
                                 + samples[sourceIndexInt + 1] * fraction;
                }
                else if (sourceIndexInt < samples.Length)
                {
                    resampled[i] = samples[sourceIndexInt];
                }
            }

            return resampled;
        }
    }
}