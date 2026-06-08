using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeuralNote.Core.Model;

namespace NeuralNote.Core.Audio
{
    /// <summary>
    /// Exports transcribed notes to MIDI files
    /// </summary>
    public class MidiExporter
    {
        private const int DEFAULT_TEMPO = 120;
        private const int TICKS_PER_BEAT = 480;

        /// <summary>
        /// Export notes to MIDI file
        /// </summary>
        public void ExportToFile(List<Notes.Event> notes, string outputPath, int sampleRate)
        {
            using var file = File.Create(outputPath);
            WriteMidiFile(file, notes, sampleRate);
        }

        private void WriteMidiFile(Stream stream, List<Notes.Event> notes, int sampleRate)
        {
            var writer = new BinaryWriter(stream);

            // Header chunk
            WriteHeaderChunk(writer);

            // Track chunk
            using var trackStream = new MemoryStream();
            var trackWriter = new BinaryWriter(trackStream);
            WriteTrackData(trackWriter, notes, sampleRate);

            // Write track chunk
            writer.Write(new[] { 'M', 'T', 'r', 'k' });
            writer.Write(SwapEndianness((uint)trackStream.Length));
            writer.Write(trackStream.ToArray());

            writer.Flush();
        }

        private void WriteHeaderChunk(BinaryWriter writer)
        {
            writer.Write(new[] { 'M', 'T', 'h', 'd' });
            writer.Write(SwapEndianness(6u));  // Header length
            writer.Write((ushort)0);            // Format type 0
            writer.Write(SwapEndianness((ushort)1));  // Number of tracks
            writer.Write(SwapEndianness((ushort)TICKS_PER_BEAT));
        }

        private void WriteTrackData(BinaryWriter writer, List<Notes.Event> notes, int sampleRate)
        {
            // Set tempo (microseconds per beat)
            int microsecondsPerBeat = (int)(60_000_000 / DEFAULT_TEMPO);
            WriteMetaEvent(writer, 0x51, new[] {
                (byte)((microsecondsPerBeat >> 16) & 0xFF),
                (byte)((microsecondsPerBeat >> 8) & 0xFF),
                (byte)(microsecondsPerBeat & 0xFF)
            });

            // Track name
            string trackName = "Transcribed Notes";
            WriteMetaEvent(writer, 0x03, System.Text.Encoding.ASCII.GetBytes(trackName));

            // Note events
            int currentTick = 0;
            foreach (var note in notes.OrderBy(n => n.StartFrame))
            {
                int noteStartTick = (int)(note.StartFrame * TICKS_PER_BEAT / (double)BasicPitchConstants.ANNOTATIONS_FPS);
                int noteDurationTick = (int)((note.EndFrame - note.StartFrame) * TICKS_PER_BEAT / (double)BasicPitchConstants.ANNOTATIONS_FPS);

                // Note on
                int deltaTime = noteStartTick - currentTick;
                WriteVariableLengthValue(writer, deltaTime);
                byte velocity = (byte)Math.Max(1, Math.Min(127, note.Amplitude * 100));
                writer.Write((byte)0x90);  // Note on, channel 0
                writer.Write((byte)note.Pitch);
                writer.Write(velocity);

                // Note off
                WriteVariableLengthValue(writer, noteDurationTick);
                writer.Write((byte)0x80);  // Note off, channel 0
                writer.Write((byte)note.Pitch);
                writer.Write((byte)64);  // Release velocity

                currentTick = noteStartTick + noteDurationTick;
            }

            // End of track
            WriteVariableLengthValue(writer, 0);
            writer.Write((byte)0xFF);  // Meta event
            writer.Write((byte)0x2F);  // End of track
            writer.Write((byte)0x00);
        }

        private void WriteMetaEvent(BinaryWriter writer, byte eventType, byte[] data)
        {
            WriteVariableLengthValue(writer, 0);
            writer.Write((byte)0xFF);
            writer.Write(eventType);
            WriteVariableLengthValue(writer, data.Length);
            writer.Write(data);
        }

        private void WriteVariableLengthValue(BinaryWriter writer, int value)
        {
            var buffer = new List<byte>();
            buffer.Add((byte)(value & 0x7F));
            value >>= 7;

            while (value > 0)
            {
                buffer.Insert(0, (byte)((value & 0x7F) | 0x80));
                value >>= 7;
            }

            foreach (byte b in buffer)
                writer.Write(b);
        }

        private uint SwapEndianness(uint value)
        {
            return ((value & 0x000000FF) << 24) |
                   ((value & 0x0000FF00) << 8) |
                   ((value & 0x00FF0000) >> 8) |
                   ((value & 0xFF000000) >> 24);
        }

        private ushort SwapEndianness(ushort value)
        {
            return (ushort)(((value & 0x00FF) << 8) | ((value & 0xFF00) >> 8));
        }
    }
}