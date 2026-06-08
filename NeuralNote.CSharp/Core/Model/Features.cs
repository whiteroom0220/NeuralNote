using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace NeuralNote.Core.Model
{
    /// <summary>
    /// Computes Constant-Q Transform (CQT) features and harmonic stacking
    /// This replaces the C++ Features class that uses ONNX Runtime
    /// </summary>
    public class Features : IDisposable
    {
        private InferenceSession? _session;
        private float[] _audioBuffer;
        private List<float[]> _featureFrames;
        private int _currentFrameCount;

        public Features(string? modelPath = null)
        {
            _audioBuffer = new float[BasicPitchConstants.FFT_SIZE];
            _featureFrames = new List<float[]>();
            _currentFrameCount = 0;
            
            // Load ONNX model for CQT + harmonic stacking
            try
            {
                var sessionOptions = new SessionOptions();
                sessionOptions.AppendExecutionProvider_CPU();
                sessionOptions.GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL;
                
                string modelFile = modelPath ?? GetDefaultModelPath();
                _session = new InferenceSession(modelFile, sessionOptions);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to load ONNX model for CQT features", ex);
            }
        }

        /// <summary>
        /// Compute features for full audio signal
        /// </summary>
        public float[] ComputeFeatures(float[] audio, int numSamples, out int numFrames)
        {
            if (_session == null)
                throw new ObjectDisposedException("Features session is disposed");

            _featureFrames.Clear();
            _currentFrameCount = 0;

            try
            {
                // Prepare input tensor (audio should be at 22050 Hz)
                var shape = new long[] { 1, numSamples };
                var inputTensor = new DenseTensor<float>(audio, shape);

                var inputs = new List<NamedOnnxValue>
                {
                    NamedOnnxValue.CreateFromTensor("input_1", inputTensor)
                };

                // Run ONNX inference to compute CQT + harmonic stacking
                using var results = _session.Run(inputs);
                
                // Extract output features
                var output = results.FirstOrDefault(r => r.Name == "harmonic_stacking");
                if (output?.Value is DenseTensor<float> featureTensor)
                {
                    // Output shape: [1, num_frames, num_freq, num_harmonics]
                    var outputArray = featureTensor.ToArray();
                    numFrames = (int)(featureTensor.Dimensions[1]);
                    
                    return outputArray;
                }

                numFrames = 0;
                return Array.Empty<float>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Feature computation failed: {ex.Message}");
                numFrames = 0;
                return Array.Empty<float>();
            }
        }

        private static string GetDefaultModelPath()
        {
            var candidates = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "models", "features_model.ort"),
                Path.Combine(AppContext.BaseDirectory, "Lib", "ModelData", "features_model.ort"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), 
                    "NeuralNote", "models", "features_model.ort")
            };

            foreach (var path in candidates)
            {
                if (File.Exists(path))
                    return path;
            }

            throw new FileNotFoundException("features_model.ort not found");
        }

        public void Dispose()
        {
            _session?.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}