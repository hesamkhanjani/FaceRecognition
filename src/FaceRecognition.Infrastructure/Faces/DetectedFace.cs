using OpenCvSharp;

namespace FaceRecognition.Infrastructure.Faces;

public sealed record DetectedFace(Rect2f Area, float Score, Point2f[] Landmarks)
{
    public Point2f RightEye => Landmarks[0];
    public Point2f LeftEye => Landmarks[1];
    public Point2f Nose => Landmarks[2];
    public Point2f RightMouth => Landmarks[3];
    public Point2f LeftMouth => Landmarks[4];
}
