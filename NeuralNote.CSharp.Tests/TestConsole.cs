using System;
using System.Diagnostics;
using System.IO;
using NeuralNote.Core.Audio;

namespace NeuralNote.TestConsole
{
    /// <summary>
    /// Console test application for NeuralNote C# pipeline
    /// Tests audio loading, transcription, and MIDI export
    /// </summary>
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== NeuralNote C# Hybrid Test Console ===");
            Console.WriteLine();

            try
            {
                // Check for test audio file
                if (args.Length == 0)
                {
                    Console.WriteLine("Usage: TestConsole <audio_file> [output_midi]");
                    Console.WriteLine();
                    Console.WriteLine("Supported formats: WAV, MP3, FLAC, OGG");
                    Console.WriteLine();
                    Console.WriteLine("Example: TestConsole input.wav output.mid");
                    return;
                }

                string audioFile = args[0];
                string outputMidi = args.Length > 1 ? args[1] : Path.ChangeExtension(audioFile, ".mid");

                if (!File.Exists(audioFile))
                {
                    Console.WriteLine($"Error: Audio file not found: {audioFile}");
                    return;
                }

                // Create pipeline
                Console.WriteLine($"Initializing audio processing pipeline...");
                using var pipeline = new AudioProcessingPipeline();

                // Subscribe to completion event
                pipeline.TranscriptionComplete += OnTranscriptionComplete;

                // Get file info
                Console.WriteLine();
                Console.WriteLine($"Loading audio file: {audioFile}");
                var metadata = pipeline.GetMetadata(audioFile);
                Console.WriteLine($"  Title: {metadata.Title}");
                Console.WriteLine($"  Artist: {metadata.Artist}");
                Console.WriteLine($"  Duration: {metadata.Duration.TotalSeconds:F2}s");
                Console.WriteLine($"  Sample Rate: {metadata.SampleRate} Hz");
                Console.WriteLine($"  Channels: {metadata.Channels}");
                Console.WriteLine();

                // Process
                Console.WriteLine($"Processing audio...");
                var stopwatch = Stopwatch.StartNew();
                pipeline.ProcessAudioFile(audioFile);
                stopwatch.Stop();

                Console.WriteLine($"Processing took: {stopwatch.ElapsedMilliseconds}ms");
                Console.WriteLine();

                // Get results
                var notes = pipeline.GetNoteEvents();
                Console.WriteLine($"Transcription Results:");
                Console.WriteLine($"  Total notes: {notes.Count}");

                if (notes.Count > 0)
                {
                    Console.WriteLine();
                    Console.WriteLine($"  First 10 notes:");
                    for (int i = 0; i < Math.Min(10, notes.Count); i++)
                    {
                        var note = notes[i];
                        Console.WriteLine($"    [{i + 1}] Pitch: {note.Pitch} ({MidiNoteName(note.Pitch)}) | " +
                                        $"Start: {note.StartTime:F3}s | End: {note.EndTime:F3}s | " +
                                        $"Amplitude: {note.Amplitude:F2}");
                    }
                }

                // Export MIDI
                Console.WriteLine();
                Console.WriteLine($"Exporting MIDI file: {outputMidi}");
                pipeline.ExportMidiFile(outputMidi);
                Console.WriteLine($"✓ MIDI file exported successfully");

                Console.WriteLine();
                Console.WriteLine("=== Test Complete ===");
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error: {ex.Message}");
                Console.WriteLine();
                Console.WriteLine($"Stack trace:");
                Console.WriteLine(ex.StackTrace);
                Console.ResetColor();
            }
        }

        private static void OnTranscriptionComplete(object? sender, TranscriptionCompleteEventArgs e)
        {
            if (e.Success)
            {
                Console.WriteLine();
                Console.WriteLine("✓ Transcription successful");
                Console.WriteLine($"  Duration: {e.Duration.TotalSeconds:F2}s");
                Console.WriteLine($"  Notes found: {e.NoteCount}");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"✗ Transcription failed: {e.ErrorMessage}");
                Console.ResetColor();
            }
        }

        /// <summary>
        /// Convert MIDI note number to note name
        /// </summary>
        private static string MidiNoteName(int noteNumber)
        {
            string[] notes = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
            int octave = (noteNumber / 12) - 1;
            int noteIndex = noteNumber % 12;
            return $"{notes[noteIndex]}{octave}";
        }
    }
}
