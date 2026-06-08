using System;
using Xunit;
using NeuralNote.Core.Model;

namespace NeuralNote.Tests
{
    /// <summary>
    /// Unit tests for constants and model configuration
    /// </summary>
    public class BasicPitchConstantsTests
    {
        [Fact]
        public void Constants_HaveValidValues()
        {
            // Assert
            Assert.Equal(22050, BasicPitchConstants.AUDIO_SAMPLE_RATE);
            Assert.Equal(512, BasicPitchConstants.FFT_HOP);
            Assert.Equal(2048, BasicPitchConstants.FFT_SIZE);
            Assert.Equal(264, BasicPitchConstants.NUM_FREQ_IN);
            Assert.Equal(88, BasicPitchConstants.NUM_FREQ_OUT);
            Assert.Equal(8, BasicPitchConstants.NUM_HARMONICS);
        }

        [Fact]
        public void ComputedConstants_AreCorrect()
        {
            // Assert
            Assert.Equal(43, BasicPitchConstants.ANNOTATIONS_FPS);
            Assert.Equal(215, BasicPitchConstants.ANNOT_N_FRAMES);
        }

        [Fact]
        public void MidiConstants_AreValid()
        {
            // Assert
            Assert.Equal(21, BasicPitchConstants.MIN_MIDI_NOTE); // A0
            Assert.Equal(108, BasicPitchConstants.MAX_MIDI_NOTE); // C8
        }

        [Fact]
        public void CqtConstants_AreInRange()
        {
            // Assert
            Assert.InRange(BasicPitchConstants.CQT_FMIN, 30, 35);
            Assert.InRange(BasicPitchConstants.CQT_FMAX, 7900, 8100);
        }
    }

    /// <summary>
    /// Unit tests for Notes event generation
    /// </summary>
    public class NotesTests
    {
        [Fact]
        public void Convert_EmptyPosteriors_ReturnsEmptyEvents()
        {
            // Arrange
            var notes = new Notes();
            var notesPosteriors = new System.Collections.Generic.List<float[]>();
            var onsetsPosteriors = new System.Collections.Generic.List<float[]>();
            var contoursPosteriors = new System.Collections.Generic.List<float[]>();
            var @params = new Notes.ConvertParams();

            // Act
            var events = notes.Convert(notesPosteriors, onsetsPosteriors, contoursPosteriors, @params, true);

            // Assert
            Assert.Empty(events);
        }

        [Fact]
        public void Convert_SingleNote_GeneratesEvent()
        {
            // Arrange
            var notes = new Notes();
            var notesPosteriors = new System.Collections.Generic.List<float[]>
            {
                new float[88],
                new float[88],
                new float[88]
            };
            // Set middle note to high probability
            notesPosteriors[0][44] = 0.9f;
            notesPosteriors[1][44] = 0.85f;
            notesPosteriors[2][44] = 0.9f;

            var onsetsPosteriors = new System.Collections.Generic.List<float[]>
            {
                new float[88],
                new float[88],
                new float[88]
            };
            onsetsPosteriors[0][44] = 0.8f;

            var contoursPosteriors = new System.Collections.Generic.List<float[]>();
            var @params = new Notes.ConvertParams { MinNoteLength = 1 };

            // Act
            var events = notes.Convert(notesPosteriors, onsetsPosteriors, contoursPosteriors, @params, true);

            // Assert
            Assert.NotEmpty(events);
            Assert.True(events[0].Pitch >= BasicPitchConstants.MIN_MIDI_NOTE);
        }

        [Fact]
        public void ConvertParams_DefaultValuesValid()
        {
            // Arrange & Act
            var @params = new Notes.ConvertParams();

            // Assert
            Assert.InRange(@params.OnsetThreshold, 0, 1);
            Assert.InRange(@params.FrameThreshold, 0, 1);
            Assert.True(@params.MinNoteLength > 0);
        }
    }
}
