using OpenCvSharp;

namespace FaceRecognition.Infrastructure.Faces;

public static class FaceOrientation
{
    private const double MaxTiltDegrees = 10;
    private const double MinNoseBalance = 0.3;
    private const double MaxNoseBalance = 0.7;
    private const double MinMouthBalance = 0.35;
    private const double MaxMouthBalance = 0.65;
    private const double MinVerticalBalance = 0.35;
    private const double MaxVerticalBalance = 0.75;

    public static bool IsFrontal(DetectedFace face, Size imageSize)
    {
        return IsInsideImage(face.Area, imageSize)
            && IsLevel(face)
            && IsLookingForward(face)
            && IsNotTiltedUpOrDown(face);
    }

    private static bool IsInsideImage(Rect2f area, Size imageSize)
    {
        return area.Left >= 0
            && area.Top >= 0
            && area.Right <= imageSize.Width
            && area.Bottom <= imageSize.Height;
    }

    private static bool IsLevel(DetectedFace face)
    {
        var dx = face.LeftEye.X - face.RightEye.X;
        var dy = face.LeftEye.Y - face.RightEye.Y;
        var angle = Math.Abs(Math.Atan2(dy, dx) * 180 / Math.PI);
        return angle <= MaxTiltDegrees;
    }

    private static bool IsLookingForward(DetectedFace face)
    {
        var noseBalance = Projection(face.RightEye, face.LeftEye, face.Nose);
        var mouthBalance = Projection(face.RightEye, face.LeftEye, Middle(face.RightMouth, face.LeftMouth));

        return IsBetween(noseBalance, MinNoseBalance, MaxNoseBalance)
            && IsBetween(mouthBalance, MinMouthBalance, MaxMouthBalance);
    }

    private static bool IsNotTiltedUpOrDown(DetectedFace face)
    {
        var eyesCenter = Middle(face.RightEye, face.LeftEye);
        var mouthCenter = Middle(face.RightMouth, face.LeftMouth);
        var noseBalance = Projection(eyesCenter, mouthCenter, face.Nose);

        return IsBetween(noseBalance, MinVerticalBalance, MaxVerticalBalance);
    }

    private static double Projection(Point2f start, Point2f end, Point2f point)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = dx * dx + dy * dy;
        if (length < 1)
            return -1;

        return ((point.X - start.X) * dx + (point.Y - start.Y) * dy) / length;
    }

    private static Point2f Middle(Point2f a, Point2f b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    private static bool IsBetween(double value, double min, double max) => value >= min && value <= max;
}
