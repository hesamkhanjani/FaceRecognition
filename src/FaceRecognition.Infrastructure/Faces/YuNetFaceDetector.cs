using FaceRecognition.Application.Abstractions;
using FaceRecognition.Domain.Entities;
using OpenCvSharp;

namespace FaceRecognition.Infrastructure.Faces;

public sealed class YuNetFaceDetector(AnimalClassifier animalClassifier) : IFaceDetector
{
    private const float FaceThreshold = 0.75f;
    private const float RecheckThreshold = 0.5f;
    private const double AnimalThreshold = 0.9;
    private const int MaxImageSize = 640;
    private const int RecheckSize = 160;
    private const float VerificationCropScale = 2f;
    private const float FaceCropPadding = 0.3f;

    private static readonly string ModelPath =
        Path.Combine(AppContext.BaseDirectory, "Models", "face_detection_yunet.onnx");

    public FaceDetectionResult Detect(byte[] image)
    {
        using var source = Cv2.ImDecode(image, ImreadModes.Color);
        if (source.Empty())
            throw new ArgumentException("The input is not a valid image.");

        using var resized = Resize(source, MaxImageSize);

        var bestScore = 0f;
        DetectedFace? bestFace = null;

        foreach (var face in FindFaces(resized))
        {
            if (face.Score >= FaceThreshold && !IsHumanFace(resized, face))
                continue;

            if (face.Score >= FaceThreshold && (bestFace is null || face.Area.Width > bestFace.Area.Width))
                bestFace = face;

            bestScore = Math.Max(bestScore, face.Score);
        }

        if (bestFace is null)
            return new FaceDetectionResult(false, false, (int)Math.Round((1 - bestScore) * 100), null);

        var isFrontal = FaceOrientation.IsFrontal(bestFace, resized.Size());
        var faceImage = isFrontal ? CropFace(source, bestFace, (double)source.Width / resized.Width) : null;

        return new FaceDetectionResult(true, isFrontal, (int)Math.Round(bestScore * 100), faceImage);
    }

    private bool IsHumanFace(Mat image, DetectedFace face)
    {
        using var crop = CropSquare(image, face.Area, VerificationCropScale);
        if (crop.Width < 4 || crop.Height < 4)
            return false;

        if (animalClassifier.GetAnimalProbability(crop) >= AnimalThreshold)
            return false;

        using var enlarged = Resize(crop, RecheckSize, allowUpscale: true);
        return FindFaces(enlarged).Any(f => f.Score >= RecheckThreshold);
    }

    private static byte[] CropFace(Mat source, DetectedFace face, double scale)
    {
        var paddingX = face.Area.Width * FaceCropPadding;
        var paddingY = face.Area.Height * FaceCropPadding;

        var region = new Rect(
            (int)((face.Area.X - paddingX) * scale),
            (int)((face.Area.Y - paddingY) * scale),
            (int)((face.Area.Width + paddingX * 2) * scale),
            (int)((face.Area.Height + paddingY * 2) * scale))
            .Intersect(new Rect(0, 0, source.Width, source.Height));

        using var crop = new Mat(source, region);
        return crop.ImEncode(".jpg");
    }

    private static List<DetectedFace> FindFaces(Mat image)
    {
        using var detector = FaceDetectorYN.Create(ModelPath, string.Empty, image.Size(), 0.3f, 0.3f, 5000);
        using var output = new Mat();
        detector.Detect(image, output);

        var faces = new List<DetectedFace>();
        var rows = output.Rows;
        for (var row = 0; row < rows; row++)
        {
            var area = new Rect2f(
                output.At<float>(row, 0),
                output.At<float>(row, 1),
                output.At<float>(row, 2),
                output.At<float>(row, 3));

            var landmarks = new Point2f[5];
            for (var i = 0; i < landmarks.Length; i++)
                landmarks[i] = new Point2f(output.At<float>(row, 4 + i * 2), output.At<float>(row, 5 + i * 2));

            faces.Add(new DetectedFace(area, output.At<float>(row, 14), landmarks));
        }

        return faces;
    }

    private static Mat CropSquare(Mat image, Rect2f area, float scale)
    {
        var side = Math.Max(area.Width, area.Height) * scale;
        var centerX = area.X + area.Width / 2;
        var centerY = area.Y + area.Height / 2;

        var region = new Rect((int)(centerX - side / 2), (int)(centerY - side / 2), (int)side, (int)side)
            .Intersect(new Rect(0, 0, image.Width, image.Height));

        return new Mat(image, region);
    }

    private static Mat Resize(Mat image, int maxSize, bool allowUpscale = false)
    {
        var scale = (double)maxSize / Math.Max(image.Width, image.Height);
        if (!allowUpscale)
            scale = Math.Min(1.0, scale);

        var size = new Size(Math.Max(1, (int)(image.Width * scale)), Math.Max(1, (int)(image.Height * scale)));
        return image.Resize(size);
    }
}
