using Microsoft.AspNetCore.Mvc;
using Symplexy.Models;
using Symplexy.Services;
using System.Linq;

namespace Symplexy.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlacesController : ControllerBase
{
    private readonly GooglePlacesService _placesService;

    public PlacesController(GooglePlacesService placesService)
    {
        _placesService = placesService;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string query, [FromQuery] double latitude, [FromQuery] double longitude, [FromQuery] int index = 0, CancellationToken cancellationToken = default)
    {
        var places = await _placesService.SearchAsync(query, latitude, longitude, cancellationToken);
        var best = places.OrderByDescending(p => p.Rating ?? double.MinValue).Skip(index).FirstOrDefault();
        if (best is null)
        {
            return NotFound();
        }

        var details = await _placesService.GetDetailsAsync(best.PlaceId, cancellationToken);
        return details is null ? NotFound() : Ok(details);
    }
}

