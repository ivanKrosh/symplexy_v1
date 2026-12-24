using GoogleApi;
using GoogleApi.Entities.Places.Details.Request;
using GoogleApi.Entities.Places.Search.Text.Request;
using Symplexy.Models;
using GoogleApi.Entities.Common.Enums;
using GoogleApi.Entities.Common;
using FieldTypes = GoogleApi.Entities.Places.Details.Request.Enums.FieldTypes;

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Caching.Memory;

namespace Symplexy.Services;

public class GooglePlacesService
{
    private readonly string _apiKey;
    private readonly IMemoryCache _cache;
    private const double SearchRadius = 2000;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    private class CachedPlace
    {
        public PlaceItem Item { get; }
        public PlaceDetails? Details { get; set; }
        public CachedPlace(PlaceItem item) => Item = item;
    }

    private class SearchCacheEntry
    {
        public Dictionary<string, CachedPlace> Places { get; }
        public SearchCacheEntry(IEnumerable<PlaceItem> places)
        {
            Places = places.ToDictionary(p => p.PlaceId, p => new CachedPlace(p));
        }
    }

    private class CacheKey
    {
        public string Key { get; }
        public string Query { get; }
        public double Latitude { get; }
        public double Longitude { get; }
        public double Radius { get; }
        public DateTimeOffset Expiration { get; }

        public CacheKey(string key, string query, double latitude, double longitude, double radius, DateTimeOffset expiration)
        {
            Key = key;
            Query = query;
            Latitude = latitude;
            Longitude = longitude;
            Radius = radius;
            Expiration = expiration;
        }
    }

    private readonly List<CacheKey> _keys = new();

    public GooglePlacesService(
        IConfiguration configuration, 
        IMemoryCache cache)
    {
        _apiKey = configuration["GooglePlaces:ApiKey"] ?? throw new ArgumentNullException("GooglePlaces:ApiKey");
        _cache = cache;
    }

    private void PruneExpiredEntries()
    {
        var now = DateTimeOffset.UtcNow;
        _keys.RemoveAll(k => k.Expiration <= now || !_cache.TryGetValue(k.Key, out _));
    }

    public async Task<IEnumerable<PlaceItem>> SearchAsync(string query, double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        PruneExpiredEntries();
        var cachedKey = _keys.FirstOrDefault(k => k.Query == query && Distance(latitude, longitude, k.Latitude, k.Longitude) <= k.Radius);
        if (cachedKey is not null && _cache.TryGetValue(cachedKey.Key, out SearchCacheEntry existing))
        {
            return existing.Places.Values.Select(p => p.Item);
        }

        var request = new PlacesTextSearchRequest
        {
            Key = _apiKey,
            Query = query,
            Language = Language.English,
            Location = new Coordinate(latitude, longitude),
            Radius = (int)SearchRadius
        };

        var response = await GooglePlaces.Search.TextSearch.QueryAsync(request, cancellationToken);
        var results = response.Results.Select(r => new PlaceItem(r.PlaceId, r.Name, r.Rating)).ToList();

        var entry = new SearchCacheEntry(results);
        var id = $"{query}:{latitude}:{longitude}:{SearchRadius}";
        var expiration = DateTimeOffset.UtcNow.Add(CacheDuration);
        _cache.Set(id, entry, new MemoryCacheEntryOptions { AbsoluteExpiration = expiration });
        _keys.Add(new CacheKey(id, query, latitude, longitude, SearchRadius, expiration));

        return results;
    }

    public async Task<PlaceDetails?> GetDetailsAsync(string placeId, CancellationToken cancellationToken = default)
    {
        PruneExpiredEntries();
        foreach (var key in _keys)
        {
            if (_cache.TryGetValue(key.Key, out SearchCacheEntry entry) && entry.Places.TryGetValue(placeId, out var cachedPlace))
            {
                if (cachedPlace.Details is not null)
                {
                    return cachedPlace.Details;
                }

                var request = new PlacesDetailsRequest
                {
                    Key = _apiKey,
                    PlaceId = placeId,
                    Fields = FieldTypes.Name | FieldTypes.Formatted_Phone_Number | FieldTypes.Website | FieldTypes.Review | FieldTypes.Photo
                };

                var response = await GooglePlaces.Details.QueryAsync(request, cancellationToken);
                var result = response.Result;
                if (result is null)
                {
                    return null;
                }

                var reviews = result.Reviews?.Select(r => new PlaceReview(r.Text, r.Rating)).ToList() ?? new List<PlaceReview>();
                var photoRef = result.Photos?.FirstOrDefault()?.PhotoReference;
                var imageUrl = photoRef is null ? null : $"https://maps.googleapis.com/maps/api/place/photo?maxwidth=200&maxheight=200&photoreference={photoRef}&key={_apiKey}";

                var details = new PlaceDetails(result.Name, imageUrl, result.Website?.ToString(), result.FormattedPhoneNumber, reviews);
                cachedPlace.Details = details;
                return details;
            }
        }

        var fallbackRequest = new PlacesDetailsRequest
        {
            Key = _apiKey,
            PlaceId = placeId,
            Fields = FieldTypes.Name | FieldTypes.Formatted_Phone_Number | FieldTypes.Website | FieldTypes.Review | FieldTypes.Photo
        };

        var fallbackResponse = await GooglePlaces.Details.QueryAsync(fallbackRequest, cancellationToken);
        var fallbackResult = fallbackResponse.Result;
        if (fallbackResult is null)
        {
            return null;
        }

        var fbReviews = fallbackResult.Reviews?.Select(r => new PlaceReview(r.Text, r.Rating)).ToList() ?? new List<PlaceReview>();
        var fbPhotoRef = fallbackResult.Photos?.FirstOrDefault()?.PhotoReference;
        var fbImageUrl = fbPhotoRef is null ? null : $"https://maps.googleapis.com/maps/api/place/photo?maxwidth=200&maxheight=200&photoreference={fbPhotoRef}&key={_apiKey}";
        return new PlaceDetails(fallbackResult.Name, fbImageUrl, fallbackResult.Website?.ToString(), fallbackResult.FormattedPhoneNumber, fbReviews);
    }

    private static double Distance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000; // metres
        var dLat = DegreesToRadians(lat2 - lat1);
        var dLon = DegreesToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double DegreesToRadians(double deg) => deg * (Math.PI / 180);
}
