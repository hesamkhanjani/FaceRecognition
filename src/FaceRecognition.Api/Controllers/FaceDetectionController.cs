using Microsoft.AspNetCore.Mvc;
using FaceRecognition.Api.Contracts;
using FaceRecognition.Application.Faces;
using FaceRecognition.Domain.Entities;

namespace FaceRecognition.Api.Controllers;

[ApiController]
[Route("api/face-detection")]
public sealed class FaceDetectionController(DetectFaceService service) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<FaceDetectionResponse>> Detect(FaceDetectionRequest request, CancellationToken cancellationToken)
    {
        return await Handle(request, cancellationToken, result =>
            Ok(new FaceDetectionResponse(result.IsHumanFace, result.IsFrontalFace, result.Confidence)));
    }

    [HttpPost("crop")]
    public async Task<ActionResult<FaceCropResponse>> Crop(FaceDetectionRequest request, CancellationToken cancellationToken)
    {
        return await Handle(request, cancellationToken, result =>
            result.FaceImage is null
                ? UnprocessableEntity(new { error = "No frontal human face was found in the image." })
                : Ok(new FaceCropResponse(Convert.ToBase64String(result.FaceImage))));
    }

    private async Task<ActionResult> Handle(
        FaceDetectionRequest request,
        CancellationToken cancellationToken,
        Func<FaceDetectionResult, ActionResult> onSuccess)
    {
        try
        {
            var result = await service.DetectAsync(request.Image, cancellationToken);
            return onSuccess(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (HttpRequestException)
        {
            return BadRequest(new { error = "Could not download the image from the URL." });
        }
    }
}
