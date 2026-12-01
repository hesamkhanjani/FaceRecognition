using OpenCvSharp;
using OpenCvSharp.Dnn;

namespace FaceRecognition.Infrastructure.Faces;

public sealed class AnimalClassifier : IDisposable
{
    private const int InputSize = 224;
    private const int ClassCount = 1000;
    private const int AnimalClassCount = 398;

    private static readonly string ModelPath =
        Path.Combine(AppContext.BaseDirectory, "Models", "image_classifier_mobilenetv2.onnx");

    private readonly Net _network = CvDnn.ReadNetFromOnnx(ModelPath)
        ?? throw new InvalidOperationException("Image classifier model could not be loaded.");

    private readonly Lock _lock = new();

    public double GetAnimalProbability(Mat image)
    {
        using var rgb = image.CvtColor(ColorConversionCodes.BGR2RGB);
        using var resized = rgb.Resize(new Size(InputSize, InputSize));
        using var normalized = Normalize(resized);
        using var blob = CvDnn.BlobFromImage(normalized);

        float[] scores;
        lock (_lock)
        {
            _network.SetInput(blob);
            using var output = _network.Forward();
            scores = new float[ClassCount];
            for (var i = 0; i < ClassCount; i++)
                scores[i] = output.At<float>(0, i);
        }

        return AnimalShare(scores);
    }

    private static Mat Normalize(Mat image)
    {
        var floats = new Mat();
        image.ConvertTo(floats, MatType.CV_32FC3, 1 / 255.0);
        Cv2.Subtract(floats, new Scalar(0.485, 0.456, 0.406), floats);
        Cv2.Divide(floats, new Scalar(0.229, 0.224, 0.225), floats);
        return floats;
    }

    private static double AnimalShare(float[] scores)
    {
        var max = scores.Max();
        var probabilities = scores.Select(score => Math.Exp(score - max)).ToArray();
        return probabilities.Take(AnimalClassCount).Sum() / probabilities.Sum();
    }

    public void Dispose() => _network.Dispose();
}
