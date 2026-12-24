using Microsoft.AspNetCore.Mvc;

namespace Symplexy.Controllers;

public class PlacesTestController : Controller
{
    [HttpGet("/places/test")]
    public IActionResult Index()
    {
        return View();
    }
}
