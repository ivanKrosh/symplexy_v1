using System.Collections.Generic;

namespace Symplexy.Models;

public record PlaceReview(string Text, double? Rating);

public record PlaceDetails(
    string Name,
    string? ImageUrl,
    string? WebsiteUrl,
    string? PhoneNumber,
    IReadOnlyList<PlaceReview> Reviews);
