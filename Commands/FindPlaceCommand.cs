using MediatR;
using Symplexy.Models;
using Symplexy.Services;

namespace Symplexy.Commands;

public record FindPlaceCommand(string Message, double Latitude, double Longitude, int Index) : IRequest<PlaceDetails>;

public class FindPlaceCommandHandler : IRequestHandler<FindPlaceCommand, PlaceDetails>
{
    private readonly OpenAIAssistantService _assistantService;
    private readonly GooglePlacesService _placesService;

    public FindPlaceCommandHandler(OpenAIAssistantService assistantService, GooglePlacesService placesService)
    {
        _assistantService = assistantService;
        _placesService = placesService;
    }

    public async Task<PlaceDetails> Handle(FindPlaceCommand request, CancellationToken cancellationToken)
    {
        var query = await _assistantService.SendMessageAsync(request.Message, cancellationToken);
        var places = await _placesService.SearchAsync(query, request.Latitude, request.Longitude, cancellationToken);
        var ordered = places.OrderByDescending(p => p.Rating ?? double.MinValue).ToList();
        if (request.Index < 0 || request.Index >= ordered.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(request.Index));
        }
        var selected = ordered[request.Index];
        var details = await _placesService.GetDetailsAsync(selected.PlaceId, cancellationToken);
        if (details is null)
        {
            throw new InvalidOperationException("Place details not found");
        }
        return details;
    }
}
