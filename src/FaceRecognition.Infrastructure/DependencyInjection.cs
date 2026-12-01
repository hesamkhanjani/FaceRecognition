using Microsoft.Extensions.DependencyInjection;
using FaceRecognition.Application.Abstractions;
using FaceRecognition.Infrastructure.Faces;
using FaceRecognition.Infrastructure.Images;

namespace FaceRecognition.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddHttpClient<IImageLoader, ImageLoader>(client => client.Timeout = TimeSpan.FromSeconds(30));
        services.AddSingleton<AnimalClassifier>();
        services.AddSingleton<IFaceDetector, YuNetFaceDetector>();
        return services;
    }
}
