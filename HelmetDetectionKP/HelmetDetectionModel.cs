
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace HelmetDetectionKP
{
    public class HelmetDetectionModel : IDisposable
    {
        private readonly InferenceSession _session;

        private const int ImageSize = 640;

        private readonly string[] _classNames =
        {
            "hardhat",
            "no-hardhat",
            "vest",
            "no-vest",
            "person"
        };

        public HelmetDetectionModel(string modelPath)
        {
            _session = new InferenceSession(modelPath);
        }

        public List<DetectionResult> Detect(
            Bitmap source,
            float confidenceThreshold = 0.25f,
            float iouThreshold = 0.45f)
        {
            int originalWidth = source.Width;
            int originalHeight = source.Height;

            
            float scale = Math.Min(
                (float)ImageSize / originalWidth,
                (float)ImageSize / originalHeight);

            int resizedWidth = (int)Math.Round(originalWidth * scale);
            int resizedHeight = (int)Math.Round(originalHeight * scale);

            int padX = (ImageSize - resizedWidth) / 2;
            int padY = (ImageSize - resizedHeight) / 2;

            
            using Bitmap resized = new Bitmap(ImageSize, ImageSize);

            using (Graphics graphics = Graphics.FromImage(resized))
            {
                graphics.Clear(Color.FromArgb(114, 114, 114));

                graphics.InterpolationMode =
                    InterpolationMode.HighQualityBicubic;

                graphics.DrawImage(
                    source,
                    new Rectangle(
                        padX,
                        padY,
                        resizedWidth,
                        resizedHeight));
            }

            
            DenseTensor<float> inputTensor =
                new DenseTensor<float>(
                    new[] { 1, 3, ImageSize, ImageSize });

            for (int y = 0; y < ImageSize; y++)
            {
                for (int x = 0; x < ImageSize; x++)
                {
                    Color pixel = resized.GetPixel(x, y);

                    inputTensor[0, 0, y, x] = pixel.R / 255f;
                    inputTensor[0, 1, y, x] = pixel.G / 255f;
                    inputTensor[0, 2, y, x] = pixel.B / 255f;
                }
            }

            
            var inputs = new[]
            {
                NamedOnnxValue.CreateFromTensor(
                    "images",
                    inputTensor)
            };

            using var results = _session.Run(inputs);

            var output = results.First().AsTensor<float>();

            
            int candidatesCount = output.Dimensions[2];

            List<DetectionResult> detections = new();

            for (int i = 0; i < candidatesCount; i++)
            {
                int bestClass = -1;
                float bestConfidence = 0f;

                
                for (int c = 0; c < _classNames.Length; c++)
                {
                    float confidence = output[0, 4 + c, i];

                    if (confidence > bestConfidence)
                    {
                        bestConfidence = confidence;
                        bestClass = c;
                    }
                }

                if (bestConfidence < confidenceThreshold)
                    continue;

                
                float centerX = output[0, 0, i];
                float centerY = output[0, 1, i];
                float boxWidth = output[0, 2, i];
                float boxHeight = output[0, 3, i];

                
                float x1 = (centerX - boxWidth / 2 - padX) / scale;
                float y1 = (centerY - boxHeight / 2 - padY) / scale;
                float x2 = (centerX + boxWidth / 2 - padX) / scale;
                float y2 = (centerY + boxHeight / 2 - padY) / scale;

                x1 = Math.Clamp(x1, 0, originalWidth);
                y1 = Math.Clamp(y1, 0, originalHeight);
                x2 = Math.Clamp(x2, 0, originalWidth);
                y2 = Math.Clamp(y2, 0, originalHeight);

                if (x2 <= x1 || y2 <= y1)
                    continue;

                detections.Add(new DetectionResult
                {
                    ClassId = bestClass,
                    ClassName = _classNames[bestClass],
                    Confidence = bestConfidence,
                    X = x1,
                    Y = y1,
                    Width = x2 - x1,
                    Height = y2 - y1
                });
            }

            return ApplyNms(detections, iouThreshold);
        }

        
        private List<DetectionResult> ApplyNms(
            List<DetectionResult> detections,
            float iouThreshold)
        {
            List<DetectionResult> result = new();

            foreach (var group in detections.GroupBy(d => d.ClassId))
            {
                List<DetectionResult> sorted = group
                    .OrderByDescending(d => d.Confidence)
                    .ToList();

                while (sorted.Count > 0)
                {
                    DetectionResult best = sorted[0];

                    result.Add(best);
                    sorted.RemoveAt(0);

                    sorted = sorted
                        .Where(d => CalculateIoU(best, d) < iouThreshold)
                        .ToList();
                }
            }

            return result
                .OrderByDescending(d => d.Confidence)
                .ToList();
        }

        
        private float CalculateIoU(
            DetectionResult a,
            DetectionResult b)
        {
            float x1 = Math.Max(a.X, b.X);
            float y1 = Math.Max(a.Y, b.Y);

            float x2 = Math.Min(a.X + a.Width, b.X + b.Width);
            float y2 = Math.Min(a.Y + a.Height, b.Y + b.Height);

            float intersectionWidth = Math.Max(0, x2 - x1);
            float intersectionHeight = Math.Max(0, y2 - y1);

            float intersection =
                intersectionWidth * intersectionHeight;

            float areaA = a.Width * a.Height;
            float areaB = b.Width * b.Height;

            float union = areaA + areaB - intersection;

            return union > 0 ? intersection / union : 0;
        }

        public void Dispose()
        {
            _session.Dispose();
        }
    }
}
