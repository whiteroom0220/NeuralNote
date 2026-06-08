using System;
using Xunit;
using NeuralNote.Core.Audio;

namespace NeuralNote.Tests
{
    /// <summary>
    /// Integration tests for complete pipeline
    /// </summary>
    public class AudioProcessingPipelineTests : IDisposable
    {
        private readonly AudioProcessingPipeline _pipeline;

        public AudioProcessingPipelineTests()
        {
            _pipeline = new AudioProcessingPipeline();
        }

        [Fact]
        public void Pipeline_ProcessSamples_DoesNotThrow()
        {
            // Arrange
            var samples = new float[22050]; // 1 second at 22050 Hz
            for (int i = 0; i < samples.Length; i++)
                samples[i] = (float)Math.Sin(2 * Math.PI * 440 * i / 22050); // 440 Hz sine wave

            // Act & Assert - Should not throw
            _pipeline.ProcessAudioSamples(samples, 22050);
        }

        [Fact]
        public void Pipeline_GetNoteEvents_ReturnsValidList()
        {
            // Arrange
            var samples = new float[22050];
            for (int i = 0; i < samples.Length; i++)
                samples[i] = (float)Math.Sin(2 * Math.PI * 440 * i / 22050);

            // Act
            _pipeline.ProcessAudioSamples(samples, 22050);
            var notes = _pipeline.GetNoteEvents();

            // Assert
            Assert.NotNull(notes);
            Assert.IsType<System.Collections.Generic.List<NeuralNote.Core.Model.Notes.Event>>(notes);
        }

        [Fact]
        public void Pipeline_SetTranscriptionParameters_DoesNotThrow()
        {
            // Act & Assert - Should not throw
            _pipeline.SetTranscriptionParameters(0.4f, 0.6f, 150);
        }

        public void Dispose()
        {
            _pipeline?.Dispose();
        }
    }
}
