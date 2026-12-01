using Microsoft.Extensions.DependencyInjection;
using FaceRecognition.Application.Faces;

namespace FaceRecognition.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<DetectFaceService>();
        return services;
    }
}
