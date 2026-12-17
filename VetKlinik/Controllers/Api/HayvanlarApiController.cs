using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/hayvanlar")]
[Authorize]
public class HayvanlarApiController : ControllerBase
{
    private readonly AsiService _asiService;
    private readonly RandevuService _randevuService;
    private readonly UserManager<ApplicationUser> _userManager;

    public HayvanlarApiController(
        AsiService asiService,
        RandevuService randevuService,
        UserManager<ApplicationUser> userManager)
    {
        _asiService = asiService;
        _randevuService = randevuService;
        _userManager = userManager;
    }

    [HttpGet("{id:int}/asilar")]
    public async Task<IActionResult> Asilar(int id)
    {
        if (id <= 0)
            return BadRequest(new { mesaj = "Geçerli bir evcil hayvan ID giriniz." });

        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);

        var sonuc = await _asiService.HayvanAsilariGetirAsync(id, userId, isAdmin, vetId);
        if (!sonuc.Basarili)
            return StatusCode(sonuc.DurumKodu, new { mesaj = sonuc.Mesaj });

        return Ok(sonuc.Veri);
    }
}