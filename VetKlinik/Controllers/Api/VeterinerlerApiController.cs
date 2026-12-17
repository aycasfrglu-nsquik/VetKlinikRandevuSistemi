using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Dto;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly VeterinerRaporService _raporService;

    public VeterinerlerApiController(VeterinerRaporService raporService)
    {
        _raporService = raporService;
    }

    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> GetAll(
        [FromQuery] string? uzmanlik = null,
        [FromQuery] int? hizmetId = null)
    {
        var liste = await _raporService.VeterinerleriGetirAsync(uzmanlik, hizmetId);
        return Ok(liste);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> GetById(int id)
    {
        var liste = await _raporService.VeterinerleriGetirAsync();
        var vet = liste.FirstOrDefault(v => v.Id == id);
        if (vet is null)
            return NotFound(new { mesaj = "Veteriner hekim bulunamadı." });

        return Ok(vet);
    }
}