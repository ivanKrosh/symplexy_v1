using Microsoft.Extensions.DependencyInjection;
using Symplexy.Services;
using System;

namespace Symplexy.Extensions;

public static class GooglePlacesServiceCollectionExtensions
{
    public static IServiceCollection AddGooglePlaces(this IServiceCollection services)
    {
        services.AddSingleton<GooglePlacesService>();
        return services;
    }
}

