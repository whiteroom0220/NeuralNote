using System;
using System.Collections.Generic;
using System.Linq;

namespace NeuralNote.Core.Model
{
    /// <summary>
    /// Converts neural network posteriors to MIDI note events
    /// Handles note segmentation, pitch bending, onset detection, etc.
    /// </summary>
    public class Notes
    {
        public struct Event
        {
            public double StartTime { get; set; }
            public double EndTime { get; set; }
            public int StartFrame { get; set; }
            public int EndFrame { get; set; }
            public int Pitch { get; set; }  // MIDI note number
            public double Amplitude { get; set; }
            public List<int> Bends { get; set; }  // Pitch bend in 1/3 semitones per frame
        }

        public struct ConvertParams
        {
            public float OnsetThreshold { get; set; } = 0.3f;      // 0.05-0.95
            public float FrameThreshold { get; set; } = 0.5f;      // 0.05-0.95
            public int MinNoteLength { get; set; } = 11;           // frames
            public bool InferOnsets { get; set; } = true;
            public float MaxFrequency { get; set; } = -1;          // Hz, -1 = unset
            public float MinFrequency { get; set; } = -1;          // Hz, -1 = unset
            public bool MelodiaTrick { get; set; } = true;
            public int EnergyThreshold { get; set; } = 11;
        }

        /// <summary>
        /// Convert posteriors to MIDI events
        /// </summary>
        public List<Event> Convert(
            List<float[]> notesPosteriors,
            List<float[]> onsetsPosteriors,
            List<float[]> contoursPosteriors,
            ConvertParams parameters,
            bool isNewAudio)
        {
            var events = new List<Event>();
            int numFrames = notesPosteriors.Count;
            int numNotes = notesPosteriors[0].Length;

            // Step 1: Infer onsets if needed
            var effectiveOnsets = parameters.InferOnsets
                ? InferOnsets(onsetsPosteriors, notesPosteriors)
                : onsetsPosteriors;

            // Step 2: Extract note events based on posteriors
            events = ExtractNoteEvents(notesPosteriors, effectiveOnsets, parameters);

            // Step 3: Add pitch bends
            if (contoursPosteriors.Count > 0)
            {
                AddPitchBends(events, contoursPosteriors);
            }

            // Step 4: Post-processing
            SortEvents(events);
            MergeOverlappingNotesWithSamePitch(events);

            return events;
        }

        private List<Event> ExtractNoteEvents(
            List<float[]> notesPosteriors,
            List<float[]> onsetsPosteriors,
            ConvertParams parameters)
        {
            var events = new List<Event>();
            int numFrames = notesPosteriors.Count;
            int numNotes = notesPosteriors[0].Length;

            // Track active notes
            var activeNotes = new Dictionary<int, Event>();

            for (int frame = 0; frame < numFrames; frame++)
            {
                var notePosterior = notesPosteriors[frame];
                var onsetPosterior = onsetsPosteriors[frame];

                for (int note = 0; note < numNotes; note++)
                {
                    float noteProb = notePosterior[note];
                    float onsetProb = onsetPosterior[note];

                    // Check for note onset
                    if (onsetProb > parameters.OnsetThreshold && noteProb > parameters.FrameThreshold)
                    {
                        if (!activeNotes.ContainsKey(note))
                        {
                            activeNotes[note] = new Event
                            {
                                Pitch = BasicPitchConstants.MIN_MIDI_NOTE + note,
                                StartFrame = frame,
                                StartTime = FrameToTime(frame),
                                Amplitude = noteProb,
                                Bends = new List<int>()
                            };
                        }
                    }

                    // Check for note offset
                    if (activeNotes.ContainsKey(note) && noteProb <= parameters.FrameThreshold)
                    {
                        var evt = activeNotes[note];
                        evt.EndFrame = frame;
                        evt.EndTime = FrameToTime(frame);

                        // Only add if duration is sufficient
                        if (evt.EndFrame - evt.StartFrame >= parameters.MinNoteLength)
                        {
                            events.Add(evt);
                        }

                        activeNotes.Remove(note);
                    }
                }
            }

            // Close any remaining active notes
            foreach (var note in activeNotes.Values)
            {
                note.EndFrame = numFrames - 1;
                note.EndTime = FrameToTime(numFrames - 1);
                events.Add(note);
            }

            return events;
        }

        private List<float[]> InferOnsets(List<float[]> onsetsPosteriors, List<float[]> notesPosteriors)
        {
            int numFrames = notesPosteriors.Count;
            int numNotes = notesPosteriors[0].Length;
            var inferredOnsets = new List<float[]>();

            // Initialize with original onsets
            for (int i = 0; i < numFrames; i++)
            {
                inferredOnsets.Add((float[])onsetsPosteriors[i].Clone());
            }

            // Compute differences in note posteriorgrams
            float maxMinNotesDiff = 0;
            float maxOnset = 0;

            for (int n = 0; n < 2; n++)  // inNumDiffs = 2
            {
                int offset = n + 1;
                for (int i = 0; i < numFrames; i++)
                {
                    int iBehind = i - offset;
                    for (int j = 0; j < numNotes; j++)
                    {
                        float diff = notesPosteriors[i][j] - (iBehind >= 0 ? notesPosteriors[iBehind][j] : 0);
                        diff = Math.Max(0, diff);

                        if (offset == 2)
                        {
                            maxOnset = Math.Max(maxOnset, onsetsPosteriors[i][j]);
                            maxMinNotesDiff = Math.Max(maxMinNotesDiff, diff);
                        }
                    }
                }
            }

            // Rescale and combine with original onsets
            for (int i = 0; i < numFrames; i++)
            {
                for (int j = 0; j < numNotes; j++)
                {
                    float scaled = maxMinNotesDiff > 0 ? maxOnset * inferredOnsets[i][j] / maxMinNotesDiff : 0;
                    inferredOnsets[i][j] = Math.Max(onsetsPosteriors[i][j], scaled);
                }
            }

            return inferredOnsets;
        }

        private void AddPitchBends(List<Event> events, List<float[]> contoursPosteriors)
        {
            // Placeholder for pitch bend detection
            // This would analyze contour posteriorgrams to add fine-grained pitch information
        }

        private static double FrameToTime(int frame)
        {
            return (frame * BasicPitchConstants.FFT_HOP) / (double)BasicPitchConstants.AUDIO_SAMPLE_RATE;
        }

        private static void SortEvents(List<Event> events)
        {
            events.Sort((a, b) =>
            {
                if (a.StartFrame != b.StartFrame)
                    return a.StartFrame.CompareTo(b.StartFrame);
                return a.EndFrame.CompareTo(b.EndFrame);
            });
        }

        private static void MergeOverlappingNotesWithSamePitch(List<Event> events)
        {
            SortEvents(events);
            for (int i = 0; i < events.Count - 1; i++)
            {
                for (int j = i + 1; j < events.Count; j++)
                {
                    if (events[j].StartFrame >= events[i].EndFrame)
                        break;

                    if (events[i].Pitch == events[j].Pitch)
                    {
                        events[i].EndTime = events[j].EndTime;
                        events[i].EndFrame = events[j].EndFrame;
                        events.RemoveAt(j);
                        j--;
                    }
                }
            }
        }
    }
}