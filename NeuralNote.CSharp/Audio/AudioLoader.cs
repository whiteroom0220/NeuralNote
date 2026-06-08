using System;
using System.Collections.Generic;
using System.IO;
using NAudio.Wave;
using NAudio.Flac;
using NAudio.Vorbis;
using TagLib;

namespace NeuralNote.Core.Audio
{
    /// <summary>
    /// Loads audio files in various formats (WAV, MP3, FLAC, OGG)
    /// Handles sample rate conversion to 22050 Hz for model input
    /// </summary>
    public class AudioLoader : IDisposable
    {
        private const int TARGET_SAMPLE_RATE = 22050;  // BasicPitch expects 22050 Hz
        private IWaveProvider? _waveProvider;
        private WaveStream? _waveStream;

        /// <summary>
        /// Load audio file and resample to target sample rate
        /// </summary>
        public float[] LoadAudioFile(string filePath, out int originalSampleRate, out int channels)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Audio file not found: {filePath}");

            string extension = Path.GetExtension(filePath).ToLowerInvariant();

            return extension switch
            {
                ".wav" => LoadWav(filePath, out originalSampleRate, out channels),
                ".mp3" => LoadMp3(filePath, out originalSampleRate, out channels),
                ".flac" => LoadFlac(filePath, out originalSampleRate, out channels),
                ".ogg" => LoadOgg(filePath, out originalSampleRate, out channels),
                _ => throw new NotSupportedException($"Audio format not supported: {extension}")
            };
        }

        /// <summary>
        /// Load WAV file
        /// </summary>
        private float[] LoadWav(string filePath, out int sampleRate, out int channels)
        {
            using var reader = new WaveFileReader(filePath);
            sampleRate = reader.WaveFormat.SampleRate;
            channels = reader.WaveFormat.Channels;

            // Read all samples
            var samples = new float[reader.Length / sizeof(float)];
            int samplesRead = reader.Read(samples, 0, samples.Length);

            // Resize if not all samples were read
            if (samplesRead < samples.Length)
                Array.Resize(ref samples, samplesRead);

            // Convert to mono if stereo
            if (channels > 1)
                samples = ConvertToMono(samples, channels);

            // Resample if necessary
            if (sampleRate != TARGET_SAMPLE_RATE)
                samples = Resample(samples, sampleRate, TARGET_SAMPLE_RATE);

            return samples;
        }

        /// <summary>
        /// Load MP3 file
        /// </summary>
        private float[] LoadMp3(string filePath, out int sampleRate, out int channels)
        {
            using var reader = new Mp3FileReader(filePath);
            sampleRate = reader.WaveFormat.SampleRate;
            channels = reader.WaveFormat.Channels;

            var samples = ReadWaveStream(reader, sampleRate, channels);
            return samples;
        }

        /// <summary>
        /// Load FLAC file
        /// </summary>
        private float[] LoadFlac(string filePath, out int sampleRate, out int channels)
        {
            using var reader = new FlacReader(filePath);
            sampleRate = reader.WaveFormat.SampleRate;
            channels = reader.WaveFormat.Channels;

            var samples = ReadWaveStream(reader, sampleRate, channels);
            return samples;
        }

        /// <summary>
        /// Load OGG Vorbis file
        /// </summary>
        private float[] LoadOgg(string filePath, out int sampleRate, out int channels)
        {
            using var reader = new VorbisWaveReader(filePath);
            sampleRate = reader.WaveFormat.SampleRate;
            channels = reader.WaveFormat.Channels;

            var samples = ReadWaveStream(reader, sampleRate, channels);
            return samples;
        }

        /// <summary>
        /// Read samples from a WaveStream
        /// </summary>
        private float[] ReadWaveStream(WaveStream stream, int sampleRate, int channels)
        {
            const int bufferSize = 65536;
            var samplesList = new List<float>();
            var buffer = new byte[bufferSize];
            int bytesRead;

            while ((bytesRead = stream.Read(buffer, 0, bufferSize)) > 0)
            {
                // Convert bytes to floats
                for (int i = 0; i < bytesRead; i += 4)
                {
                    if (i + 3 < bytesRead)
                    {
                        // Assuming 32-bit float format
                        float sample = BitConverter.ToSingle(buffer, i);
                        samplesList.Add(sample);
                    }
                }
            }

            var samples = samplesList.ToArray();

            // Convert to mono if stereo
            if (channels > 1)
                samples = ConvertToMono(samples, channels);

            // Resample if necessary
            if (sampleRate != TARGET_SAMPLE_RATE)
                samples = Resample(samples, sampleRate, TARGET_SAMPLE_RATE);

            return samples;
        }

        /// <summary>
        /// Convert stereo to mono by averaging channels
        /// </summary>
        private float[] ConvertToMono(float[] samples, int channels)
        {
            if (channels == 1)
                return samples;

            var monoSamples = new float[samples.Length / channels];
            for (int i = 0; i < monoSamples.Length; i++)
            {
                float sum = 0;
                for (int ch = 0; ch < channels; ch++)
                {
                    sum += samples[i * channels + ch];
                }
                monoSamples[i] = sum / channels;
            }

            return monoSamples;
        }

        /// <summary>
        /// Resample audio using linear interpolation
        /// </summary>
        private float[] Resample(float[] samples, int originalRate, int targetRate)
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
                double fraction = sourceIndex - sourceIndexInt;

                if (sourceIndexInt + 1 < samples.Length)
                {
                    // Linear interpolation
                    resampled[i] = samples[sourceIndexInt] * (1 - (float)fraction)
                                 + samples[sourceIndexInt + 1] * (float)fraction;
                }
                else if (sourceIndexInt < samples.Length)
                {
                    resampled[i] = samples[sourceIndexInt];
                }
            }

            return resampled;
        }

        /// <summary>
        /// Get audio metadata without loading full file
        /// </summary>
        public AudioMetadata GetMetadata(string filePath)
        {
            try
            {
                var file = TagLib.File.Create(filePath);
                return new AudioMetadata
                {
                    Title = file.Tag.Title,
                    Artist = file.Tag.FirstPerformer,
                    Duration = file.Properties.Duration,
                    SampleRate = file.Properties.AudioSampleRate,
                    Channels = file.Properties.AudioChannels,
                    Bitrate = file.Properties.AudioBitrate
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to read metadata: {ex.Message}");
                return new AudioMetadata();
            }
        }

        public void Dispose()
        {
            _waveStream?.Dispose();
            _waveProvider = null;
            GC.SuppressFinalize(this);
        }
    }

    /// <summary>
    /// Audio file metadata
    /// </summary>
    public struct AudioMetadata
    {
        public string Title { get; set; }
        public string Artist { get; set; }
        public TimeSpan Duration { get; set; }
        public int SampleRate { get; set; }
        public int Channels { get; set; }
        public int Bitrate { get; set; }
    }
}