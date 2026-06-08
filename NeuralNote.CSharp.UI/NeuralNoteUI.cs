using System;
using System.Collections.Generic;
using System.Windows.Forms;
using NeuralNote.Core;
using NeuralNote.Core.Audio;
using NeuralNote.Core.Model;

namespace NeuralNote.UI
{
    /// <summary>
    /// Main plugin UI form with parameter controls and MIDI preview
    /// </summary>
    public partial class NeuralNoteUI : Form
    {
        private readonly AudioProcessingPipeline _pipeline;
        private List<Notes.Event> _currentNotes;
        private bool _isPlaying = false;

        public NeuralNoteUI()
        {
            InitializeComponent();
            _pipeline = new AudioProcessingPipeline();
            _currentNotes = new List<Notes.Event>();

            // Subscribe to events
            _pipeline.TranscriptionComplete += OnTranscriptionComplete;

            // Initialize UI
            InitializeUI();
        }

        private void InitializeUI()
        {
            // Form properties
            Text = "NeuralNote - Audio to MIDI Transcription";
            Size = new System.Drawing.Size(1000, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = System.Drawing.Color.FromArgb(30, 30, 30);
            ForeColor = System.Drawing.Color.White;

            // Main layout
            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 2,
                Padding = new Padding(10)
            };
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));  // File controls
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 150)); // Parameters
            mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Piano roll

            // File controls
            var filePanel = CreateFileControlPanel();
            mainPanel.Controls.Add(filePanel, 0, 0);
            mainPanel.SetColumnSpan(filePanel, 2);

            // Parameters panel
            var paramsPanel = CreateParametersPanel();
            mainPanel.Controls.Add(paramsPanel, 0, 1);
            mainPanel.SetColumnSpan(paramsPanel, 2);

            // Piano roll panel
            var pianoPanel = CreatePianoRollPanel();
            mainPanel.Controls.Add(pianoPanel, 0, 2);
            mainPanel.SetColumnSpan(pianoPanel, 2);

            Controls.Add(mainPanel);
        }

        private Panel CreateFileControlPanel()
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = System.Drawing.Color.FromArgb(40, 40, 40) };
            var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };

            var loadBtn = new Button
            {
                Text = "Load Audio File",
                Width = 120,
                Height = 30,
                BackColor = System.Drawing.Color.FromArgb(0, 120, 200),
                ForeColor = System.Drawing.Color.White,
                Font = new System.Drawing.Font("Arial", 10, System.Drawing.FontStyle.Bold)
            };
            loadBtn.Click += (s, e) => OnLoadAudioFile();

            var exportBtn = new Button
            {
                Text = "Export MIDI",
                Width = 120,
                Height = 30,
                BackColor = System.Drawing.Color.FromArgb(0, 150, 100),
                ForeColor = System.Drawing.Color.White,
                Font = new System.Drawing.Font("Arial", 10, System.Drawing.FontStyle.Bold),
                Enabled = false
            };
            exportBtn.Click += (s, e) => OnExportMidi();
            exportBtn.Name = "ExportMidiBtn";

            var playBtn = new Button
            {
                Text = "Play",
                Width = 60,
                Height = 30,
                BackColor = System.Drawing.Color.FromArgb(200, 100, 0),
                ForeColor = System.Drawing.Color.White
            };
            playBtn.Click += (s, e) => OnPlayPause();
            playBtn.Name = "PlayBtn";

            var statusLabel = new Label
            {
                Text = "Ready",
                Margin = new Padding(20, 5, 0, 0),
                ForeColor = System.Drawing.Color.LightGreen
            };
            statusLabel.Name = "StatusLabel";

            layout.Controls.Add(loadBtn);
            layout.Controls.Add(exportBtn);
            layout.Controls.Add(playBtn);
            layout.Controls.Add(statusLabel);

            panel.Controls.Add(layout);
            return panel;
        }

        private Panel CreateParametersPanel()
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = System.Drawing.Color.FromArgb(40, 40, 40) };
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 2,
                Padding = new Padding(10)
            };

            // Note Sensitivity
            var label1 = new Label { Text = "Note Sensitivity:", AutoSize = true, ForeColor = System.Drawing.Color.White };
            var slider1 = new TrackBar
            {
                Minimum = 5,
                Maximum = 95,
                Value = 30,
                Dock = DockStyle.Fill
            };
            slider1.ValueChanged += (s, e) => OnParameterChanged("noteSensitivity", slider1.Value / 100.0f);
            var value1 = new Label { Text = "0.30", Width = 50, ForeColor = System.Drawing.Color.Cyan };
            slider1.ValueChanged += (s, e) => value1.Text = (slider1.Value / 100.0f).ToString("F2");
            slider1.Name = "NoteSensitivitySlider";

            // Split Sensitivity
            var label2 = new Label { Text = "Split Sensitivity:", AutoSize = true, ForeColor = System.Drawing.Color.White };
            var slider2 = new TrackBar
            {
                Minimum = 5,
                Maximum = 95,
                Value = 50,
                Dock = DockStyle.Fill
            };
            slider2.ValueChanged += (s, e) => OnParameterChanged("splitSensitivity", slider2.Value / 100.0f);
            var value2 = new Label { Text = "0.50", Width = 50, ForeColor = System.Drawing.Color.Cyan };
            slider2.ValueChanged += (s, e) => value2.Text = (slider2.Value / 100.0f).ToString("F2");
            slider2.Name = "SplitSensitivitySlider";

            // Min Note Duration
            var label3 = new Label { Text = "Min Note Duration (ms):", AutoSize = true, ForeColor = System.Drawing.Color.White };
            var slider3 = new TrackBar
            {
                Minimum = 50,
                Maximum = 500,
                Value = 100,
                Dock = DockStyle.Fill
            };
            slider3.ValueChanged += (s, e) => OnParameterChanged("minNoteDuration", slider3.Value);
            var value3 = new Label { Text = "100", Width = 50, ForeColor = System.Drawing.Color.Cyan };
            slider3.ValueChanged += (s, e) => value3.Text = slider3.Value.ToString();
            slider3.Name = "MinNoteDurationSlider";

            layout.Controls.Add(label1, 0, 0);
            layout.Controls.Add(slider1, 1, 0);
            layout.Controls.Add(value1, 2, 0);

            layout.Controls.Add(label2, 0, 1);
            layout.Controls.Add(slider2, 1, 1);
            layout.Controls.Add(value2, 2, 1);

            layout.Controls.Add(label3, 0, 2);
            layout.Controls.Add(slider3, 1, 2);
            layout.Controls.Add(value3, 2, 2);

            panel.Controls.Add(layout);
            return panel;
        }

        private Panel CreatePianoRollPanel()
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = System.Drawing.Color.FromArgb(20, 20, 20), BorderStyle = BorderStyle.Fixed3D };
            var pianoRoll = new PianoRollControl
            {
                Dock = DockStyle.Fill,
                BackColor = System.Drawing.Color.FromArgb(20, 20, 20)
            };
            pianoRoll.Name = "PianoRoll";
            panel.Controls.Add(pianoRoll);
            return panel;
        }

        private void OnLoadAudioFile()
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Filter = "Audio Files (*.wav;*.mp3;*.flac;*.ogg)|*.wav;*.mp3;*.flac;*.ogg|All Files (*.*)|*.*";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var statusLabel = Controls.Find("StatusLabel", true)[0] as Label;
                        statusLabel.Text = "Loading...";
                        statusLabel.Refresh();

                        _pipeline.ProcessAudioFile(dialog.FileName);
                        statusLabel.Text = $"Loaded: {System.IO.Path.GetFileName(dialog.FileName)}";

                        // Enable export button
                        var exportBtn = Controls.Find("ExportMidiBtn", true)[0] as Button;
                        exportBtn.Enabled = true;

                        // Update piano roll
                        UpdatePianoRoll();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnExportMidi()
        {
            using (var dialog = new SaveFileDialog())
            {
                dialog.Filter = "MIDI Files (*.mid)|*.mid|All Files (*.*)|*.*";
                dialog.DefaultExt = "mid";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        _pipeline.ExportMidiFile(dialog.FileName);
                        MessageBox.Show($"MIDI exported to {dialog.FileName}", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnPlayPause()
        {
            _isPlaying = !_isPlaying;
            var playBtn = Controls.Find("PlayBtn", true)[0] as Button;
            playBtn.Text = _isPlaying ? "Stop" : "Play";
            playBtn.BackColor = _isPlaying ? System.Drawing.Color.FromArgb(200, 50, 50) : System.Drawing.Color.FromArgb(200, 100, 0);
        }

        private void OnParameterChanged(string paramName, dynamic value)
        {
            if (_currentNotes.Count > 0)
            {
                var noteSensitivity = (Controls.Find("NoteSensitivitySlider", true)[0] as TrackBar)?.Value / 100.0f ?? 0.3f;
                var splitSensitivity = (Controls.Find("SplitSensitivitySlider", true)[0] as TrackBar)?.Value / 100.0f ?? 0.5f;
                var minDuration = (Controls.Find("MinNoteDurationSlider", true)[0] as TrackBar)?.Value ?? 100;

                _pipeline.SetTranscriptionParameters(noteSensitivity, splitSensitivity, minDuration);
                UpdatePianoRoll();
            }
        }

        private void OnTranscriptionComplete(object? sender, TranscriptionCompleteEventArgs e)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => OnTranscriptionComplete(sender, e)));
                return;
            }

            if (e.Success)
            {
                _currentNotes = _pipeline.GetNoteEvents();
                UpdatePianoRoll();
                var statusLabel = Controls.Find("StatusLabel", true)[0] as Label;
                statusLabel.Text = $"Transcribed: {_currentNotes.Count} notes in {e.Duration.TotalSeconds:F2}s";
            }
            else
            {
                MessageBox.Show($"Transcription failed: {e.ErrorMessage}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdatePianoRoll()
        {
            var pianoRoll = Controls.Find("PianoRoll", true)[0] as PianoRollControl;
            if (pianoRoll != null)
            {
                pianoRoll.SetNotes(_currentNotes);
                pianoRoll.Refresh();
            }
        }
    }

    /// <summary>
    /// Custom control for displaying MIDI notes on a piano roll
    /// </summary>
    public class PianoRollControl : Control
    {
        private List<Notes.Event> _notes = new List<Notes.Event>();
        private const int KEY_HEIGHT = 20;
        private const int MIDI_NOTES = 128;

        public PianoRollControl()
        {
            DoubleBuffered = true;
        }

        public void SetNotes(List<Notes.Event> notes)
        {
            _notes = notes;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (_notes.Count == 0)
            {
                e.Graphics.DrawString("No notes to display", Font, System.Drawing.Brushes.Gray, 10, 10);
                return;
            }

            // Draw piano keys
            for (int i = 0; i < MIDI_NOTES; i++)
            {
                int y = Height - (i + 1) * KEY_HEIGHT;
                if (y < 0) continue;

                var isBlackKey = IsBlackKey(i);
                var color = isBlackKey ? System.Drawing.Color.FromArgb(50, 50, 50) : System.Drawing.Color.FromArgb(100, 100, 100);
                e.Graphics.FillRectangle(new System.Drawing.SolidBrush(color), 0, y, Width, KEY_HEIGHT);
                e.Graphics.DrawRectangle(System.Drawing.Pens.Black, 0, y, Width, KEY_HEIGHT);
            }

            // Draw notes
            double maxTime = _notes.Count > 0 ? _notes[_notes.Count - 1].EndTime : 1.0;
            double pixelsPerSecond = Width / maxTime;

            foreach (var note in _notes)
            {
                int y = Height - (note.Pitch + 1) * KEY_HEIGHT;
                int x = (int)(note.StartTime * pixelsPerSecond);
                int width = (int)((note.EndTime - note.StartTime) * pixelsPerSecond);
                width = Math.Max(1, width);

                if (y >= 0 && y < Height && x < Width)
                {
                    var noteColor = System.Drawing.Color.FromArgb(0, 200, 100);
                    e.Graphics.FillRectangle(new System.Drawing.SolidBrush(noteColor), x, y, width, KEY_HEIGHT);
                    e.Graphics.DrawRectangle(System.Drawing.Pens.White, x, y, width, KEY_HEIGHT);
                }
            }
        }

        private bool IsBlackKey(int midiNote)
        {
            int note = midiNote % 12;
            return note == 1 || note == 3 || note == 6 || note == 8 || note == 10;
        }
    }
}
