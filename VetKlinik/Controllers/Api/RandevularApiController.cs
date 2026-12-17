using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Models.Dto;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/randevular")]
public class RandevularApiController : ControllerBase
{
    private readonly RandevuService _randevuService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RandevularApiController(
        RandevuService randevuService,
        UserManager<ApplicationUser> userManager)
    {
        _randevuService = randevuService;
        _userManager = userManager;
    }

    [HttpGet("uygun-saatler")]
    [AllowAnonymous]
    public async Task<IActionResult> UygunSaatler(
        [FromQuery] int hizmetId,
        [FromQuery] string tarih)
    {
        if (hizmetId <= 0)
            return BadRequest(new { mesaj = "Geçerli bir hizmetId parametresi giriniz." });

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", out var secilenTarih))
            return BadRequest(new { mesaj = "Tarih YYYY-AA-GG formatında olmalıdır." });

        var sonuc = await _randevuService.UygunSaatleriGetirAsync(hizmetId, secilenTarih);
        if (!sonuc.Basarili)
            return StatusCode(sonuc.DurumKodu, new { mesaj = sonuc.Mesaj });

        return Ok(sonuc.Veri);
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<List<RandevuDto>>> GetAll()
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);

        var randevular = await _randevuService.RandevulariGetirAsync(userId, isAdmin, vetId);
        return Ok(randevular);
    }

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<IActionResult> GetById(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);

        var sonuc = await _randevuService.RandevuDetayGetirAsync(id, userId, isAdmin, vetId);
        if (!sonuc.Basarili)
            return StatusCode(sonuc.DurumKodu, new { mesaj = sonuc.Mesaj });

        return Ok(sonuc.Veri);
    }

    [HttpPost]
    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Create([FromBody] RandevuOlusturIstegi istek)
    {
        if (istek.EvcilHayvanId <= 0 || istek.HizmetId <= 0 || istek.VeterinerId <= 0)
            return BadRequest(new { mesaj = "EvcilHayvanId, HizmetId ve VeterinerId pozitif olmalıdır." });

        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");

        var sonuc = await _randevuService.RandevuOlusturAsync(istek, userId, isAdmin);
        if (!sonuc.Basarili)
            return StatusCode(sonuc.DurumKodu, new { mesaj = sonuc.Mesaj });

        return CreatedAtAction(nameof(GetById), new { id = sonuc.Veri!.Id }, sonuc.Veri);
    }
}