using System;
using System.IO;
using Xunit;
using NeuralNote.Core;
using NeuralNote.Core.Audio;
using NeuralNote.Core.Model;

namespace NeuralNote.Tests
{
    /// <summary>
    /// Unit tests for audio loading and resampling
    /// </summary>
    public class AudioLoaderTests : IDisposable
    {
        private readonly AudioLoader _loader;
        private readonly string _testAudioDir;

        public AudioLoaderTests()
        {
            _loader = new AudioLoader();
            _testAudioDir = Path.Combine(AppContext.BaseDirectory, "TestAudio");
            Directory.CreateDirectory(_testAudioDir);
        }

        [Fact]
        public void LoadWav_ValidFile_ReturnsAudio()
        {
            // Arrange
            var wavFile = Path.Combine(_testAudioDir, "test.wav");
            CreateTestWavFile(wavFile, 44100, 2);

            // Act
            var audio = _loader.LoadAudioFile(wavFile, out int sampleRate, out int channels);

            // Assert
            Assert.NotNull(audio);
            Assert.True(audio.Length > 0);
            Assert.Equal(BasicPitchConstants.AUDIO_SAMPLE_RATE, sampleRate);
            Assert.Equal(1, channels); // Should be converted to mono
        }

        [Fact]
        public void LoadAudioFile_InvalidPath_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<FileNotFoundException>(() => 
                _loader.LoadAudioFile("/nonexistent/file.wav", out _, out _));
        }

        [Fact]
        public void LoadAudioFile_UnsupportedFormat_ThrowsException()
        {
            // Arrange
            var unsupportedFile = Path.Combine(_testAudioDir, "test.xyz");
            File.WriteAllText(unsupportedFile, "test");

            // Act & Assert
            Assert.Throws<NotSupportedException>(() => 
                _loader.LoadAudioFile(unsupportedFile, out _, out _));
        }

        [Fact]
        public void GetMetadata_ValidFile_ReturnsMetadata()
        {
            // Arrange
            var wavFile = Path.Combine(_testAudioDir, "test.wav");
            CreateTestWavFile(wavFile, 44100, 2);

            // Act
            var metadata = _loader.GetMetadata(wavFile);

            // Assert
            Assert.True(metadata.SampleRate > 0);
            Assert.True(metadata.Channels > 0);
        }

        private void CreateTestWavFile(string path, int sampleRate, int channels)
        {
            // Create a minimal WAV file for testing
            using (var stream = File.Create(path))
            {
                byte[] riff = System.Text.Encoding.ASCII.GetBytes("RIFF");
                stream.Write(riff, 0, 4);
                // File size placeholder
                stream.Write(BitConverter.GetBytes(36), 0, 4);
                byte[] wave = System.Text.Encoding.ASCII.GetBytes("WAVE");
                stream.Write(wave, 0, 4);
                // Add minimal format chunk
                byte[] fmt = System.Text.Encoding.ASCII.GetBytes("fmt ");
                stream.Write(fmt, 0, 4);
                stream.Write(BitConverter.GetBytes(16), 0, 4); // Chunk size
                stream.Write(BitConverter.GetBytes((short)1), 0, 2); // Audio format
                stream.Write(BitConverter.GetBytes((short)channels), 0, 2);
                stream.Write(BitConverter.GetBytes(sampleRate), 0, 4);
                stream.Write(BitConverter.GetBytes(sampleRate * channels * 2), 0, 4);
                stream.Write(BitConverter.GetBytes((short)(channels * 2)), 0, 2);
                stream.Write(BitConverter.GetBytes((short)16), 0, 2); // Bits per sample
            }
        }

        public void Dispose()
        {
            _loader?.Dispose();
            if (Directory.Exists(_testAudioDir))
                Directory.Delete(_testAudioDir, true);
        }
    }

    /// <summary>
    /// Unit tests for resampling
    /// </summary>
    public class ResamplerTests
    {
        [Fact]
        public void Resample_NoChange_ReturnsSameLength()
        {
            // Arrange
            var samples = new float[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f };

            // Act
            var resampled = Resampler.Resample(samples, 22050, 22050);

            // Assert
            Assert.Equal(samples.Length, resampled.Length);
        }

        [Fact]
        public void Resample_UpSample_IncreasesLength()
        {
            // Arrange
            var samples = new float[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f };

            // Act
            var resampled = Resampler.Resample(samples, 22050, 44100);

            // Assert
            Assert.True(resampled.Length > samples.Length);
            Assert.InRange(resampled.Length, samples.Length * 1.5f, samples.Length * 2.5f);
        }

        [Fact]
        public void Resample_DownSample_DecreasesLength()
        {
            // Arrange
            var samples = new float[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f };

            // Act
            var resampled = Resampler.Resample(samples, 44100, 22050);

            // Assert
            Assert.True(resampled.Length < samples.Length);
        }

        [Fact]
        public void ResampleLinear_ProducesValidOutput()
        {
            // Arrange
            var samples = new float[] { 0.0f, 0.5f, 1.0f, 0.5f, 0.0f };

            // Act
            var resampled = Resampler.ResampleLinear(samples, 100, 200);

            // Assert
            Assert.NotNull(resampled);
            Assert.True(resampled.Length > 0);
            Assert.All(resampled, s => Assert.InRange(s, -1.5f, 1.5f));
        }
    }

    /// <summary>
    /// Unit tests for MIDI export
    /// </summary>
    public class MidiExporterTests : IDisposable
    {
        private readonly MidiExporter _exporter;
        private readonly string _testDir;

        public MidiExporterTests()
        {
            _exporter = new MidiExporter();
            _testDir = Path.Combine(AppContext.BaseDirectory, "TestMidi");
            Directory.CreateDirectory(_testDir);
        }

        [Fact]
        public void ExportToFile_ValidNotes_CreatesFile()
        {
            // Arrange
            var notes = new System.Collections.Generic.List<Notes.Event>
            {
                new Notes.Event
                {
                    Pitch = 60,
                    StartFrame = 0,
                    EndFrame = 100,
                    Amplitude = 0.8
                },
                new Notes.Event
                {
                    Pitch = 64,
                    StartFrame = 110,
                    EndFrame = 210,
                    Amplitude = 0.85
                }
            };
            var outputPath = Path.Combine(_testDir, "test.mid");

            // Act
            _exporter.ExportToFile(notes, outputPath, 22050);

            // Assert
            Assert.True(File.Exists(outputPath));
            Assert.True(new FileInfo(outputPath).Length > 0);
        }

        [Fact]
        public void ExportToFile_EmptyNotes_CreatesValidFile()
        {
            // Arrange
            var notes = new System.Collections.Generic.List<Notes.Event>();
            var outputPath = Path.Combine(_testDir, "empty.mid");

            // Act
            _exporter.ExportToFile(notes, outputPath, 22050);

            // Assert
            Assert.True(File.Exists(outputPath));
        }

        [Fact]
        public void ExportToFile_MidiHeaderValid()
        {
            // Arrange
            var notes = new System.Collections.Generic.List<Notes.Event>
            {
                new Notes.Event { Pitch = 60, StartFrame = 0, EndFrame = 100, Amplitude = 0.8 }
            };
            var outputPath = Path.Combine(_testDir, "header_test.mid");

            // Act
            _exporter.ExportToFile(notes, outputPath, 22050);

            // Assert
            using (var reader = new BinaryReader(File.OpenRead(outputPath)))
            {
                var header = new string(reader.ReadChars(4));
                Assert.Equal("MThd", header);
            }
        }

        public void Dispose()
        {
            if (Directory.Exists(_testDir))
                Directory.Delete(_testDir, true);
        }
    }

    /// <summary>
    /// Unit tests for BasicPitch orchestrator
    /// </summary>
    public class BasicPitchTests
    {
        [Fact]
        public void Constructor_Initializes_Successfully()
        {
            // Act
            var basicPitch = new BasicPitch();

            // Assert
            Assert.NotNull(basicPitch);
            basicPitch.Dispose();
        }

        [Fact]
        public void Reset_ClearsState()
        {
            // Arrange
            var basicPitch = new BasicPitch();

            // Act
            basicPitch.Reset();
            var notes = basicPitch.GetNoteEvents();

            // Assert
            Assert.Empty(notes);
            basicPitch.Dispose();
        }

        [Fact]
        public void SetParameters_UpdatesConfiguration()
        {
            // Arrange
            var basicPitch = new BasicPitch();

            // Act
            basicPitch.SetParameters(0.5f, 0.6f, 100);

            // Assert - Should not throw
            basicPitch.Dispose();
        }
    }
}
