using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = "Admin")]
public class RaporlarApiController : ControllerBase
{
    private readonly VeterinerRaporService _raporService;

    public RaporlarApiController(VeterinerRaporService raporService)
    {
        _raporService = raporService;
    }

    [HttpGet("hizmet-ozeti")]
    public async Task<IActionResult> HizmetOzeti(
        [FromQuery] DateTime? baslangic = null,
        [FromQuery] DateTime? bitis = null)
    {
        if (baslangic.HasValue && bitis.HasValue && baslangic.Value.Date > bitis.Value.Date)
            return BadRequest(new { mesaj = "Başlangıç tarihi bitiş tarihinden sonra olamaz." });

        var rapor = await _raporService.HizmetCiroRaporuGetirAsync(baslangic, bitis);
        return Ok(rapor);
    }
}