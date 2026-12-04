using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api;

public record JsonRpcIstek(string? jsonrpc, object? id, string method, JsonElement? @params);

[Authorize]
[ApiController]
[Route("api/mcp")]
public class McpController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly KlinikIsServisi _isServisi;

    public McpController(ApplicationDbContext context, KlinikIsServisi isServisi)
    {
        _context = context;
        _isServisi = isServisi;
    }

    private string? AktifKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool AdminVeyaVeterinerMi => User.IsInRole("Admin") || User.IsInRole("Veteriner");

    [HttpPost]
    public async Task<IActionResult> Isle([FromBody] JsonRpcIstek istek)
    {
        switch (istek.method)
        {
            case "initialize":
                return Ok(new
                {
                    jsonrpc = "2.0",
                    id = istek.id,
                    result = new
                    {
                        protocolVersion = "2024-11-05",
                        capabilities = new { tools = new { } },
                        serverInfo = new { name = "VeterinerKlinikMcpServer", version = "1.0.0" }
                    }
                });

            case "tools/list":
                return Ok(new
                {
                    jsonrpc = "2.0",
                    id = istek.id,
                    result = new
                    {
                        tools = new object[]
                        {
                            new
                            {
                                name = "hizmetleri_listele",
                                description = "Klinikte sunulan hizmetleri, sürelerini ve ücretlerini listeler.",
                                inputSchema = new { type = "object", properties = new { } }
                            },
                            new
                            {
                                name = "randevu_musaitlik_kontrol",
                                description = "Belirtilen veteriner, hizmet ve başlangıç zamanı için randevu uygunluğunu kontrol eder.",
                                inputSchema = new
                                {
                                    type = "object",
                                    properties = new
                                    {
                                        veterinerId = new { type = "integer" },
                                        hizmetId = new { type = "integer" },
                                        baslangicZamani = new { type = "string", format = "date-time" }
                                    },
                                    required = new[] { "veterinerId", "hizmetId", "baslangicZamani" }
                                }
                            },
                            new
                            {
                                name = "evcil_hayvan_asi_ozeti",
                                description = "Kullanıcının erişim yetkisi dahilindeki evcil hayvanın aşı kayıtları ve yaklaşan/gecikmiş doz özetini döndürür.",
                                inputSchema = new
                                {
                                    type = "object",
                                    properties = new
                                    {
                                        evcilHayvanId = new { type = "integer" }
                                    },
                                    required = new[] { "evcilHayvanId" }
                                }
                            },
                            new
                            {
                                name = "randevu_olustur",
                                description = "Kullanıcının kendi evcil hayvanı için 'Bekliyor' durumunda randevu oluşturur; uygun değilse nedenini açıklar.",
                                inputSchema = new
                                {
                                    type = "object",
                                    properties = new
                                    {
                                        evcilHayvanId = new { type = "integer" },
                                        veterinerId = new { type = "integer" },
                                        hizmetId = new { type = "integer" },
                                        baslangicZamani = new { type = "string", format = "date-time" }
                                    },
                                    required = new[] { "evcilHayvanId", "veterinerId", "hizmetId", "baslangicZamani" }
                                }
                            }
                        }
                    }
                });

            case "tools/call":
                return await AracCalistirAsync(istek);

            default:
                return Ok(new
                {
                    jsonrpc = "2.0",
                    id = istek.id,
                    error = new { code = -32601, message = $"Desteklenmeyen metot: {istek.method}" }
                });
        }
    }

    private async Task<IActionResult> AracCalistirAsync(JsonRpcIstek istek)
    {
        if (!istek.@params.HasValue)
        {
            return Ok(AracYaniti(istek.id, "Parametre eksik.", isError: true));
        }

        var paramsObj = istek.@params.Value;
        var aracAdi = paramsObj.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : null;
        paramsObj.TryGetProperty("arguments", out var argsEl);

        switch (aracAdi)
        {
            case "hizmetleri_listele":
                var hizmetler = await _context.Hizmetler
                    .Include(h => h.Klinik)
                    .Select(h => new { h.Id, h.Ad, h.SureDakika, h.Ucret, Klinik = h.Klinik != null ? h.Klinik.Ad : "" })
                    .ToListAsync();
                return Ok(AracYaniti(istek.id, JsonSerializer.Serialize(hizmetler)));

            case "randevu_musaitlik_kontrol":
                if (argsEl.ValueKind != JsonValueKind.Object ||
                    !argsEl.TryGetProperty("veterinerId", out var vetProp) ||
                    !argsEl.TryGetProperty("hizmetId", out var hizProp) ||
                    !argsEl.TryGetProperty("baslangicZamani", out var tarProp) ||
                    !DateTime.TryParse(tarProp.GetString(), out var tarih))
                {
                    return Ok(AracYaniti(istek.id, "veterinerId, hizmetId ve geçerli baslangicZamani gereklidir.", isError: true));
                }

                var sonuc = await _isServisi.RandevuUygunlugunuKontrolEtAsync(
                    vetProp.GetInt32(),
                    hizProp.GetInt32(),
                    tarih);
                return Ok(AracYaniti(istek.id, JsonSerializer.Serialize(sonuc)));

            case "evcil_hayvan_asi_ozeti":
                if (argsEl.ValueKind != JsonValueKind.Object ||
                    !argsEl.TryGetProperty("evcilHayvanId", out var hayProp))
                {
                    return Ok(AracYaniti(istek.id, "evcilHayvanId gereklidir.", isError: true));
                }

                var hayvanId = hayProp.GetInt32();
                var hayvan = await _context.EvcilHayvanlar.FindAsync(hayvanId);
                if (hayvan == null)
                {
                    return Ok(AracYaniti(istek.id, "Evcil hayvan bulunamadı.", isError: true));
                }

                if (!AdminVeyaVeterinerMi && hayvan.SahipKullaniciId != AktifKullaniciId)
                {
                    return Ok(AracYaniti(istek.id, "Bu evcil hayvana erişim yetkiniz yok.", isError: true));
                }

                var ozet = await _isServisi.EvcilHayvanAsiOzetiOlusturAsync(hayvanId);
                return Ok(AracYaniti(istek.id, ozet));

            case "randevu_olustur":
                if (argsEl.ValueKind != JsonValueKind.Object ||
                    !argsEl.TryGetProperty("evcilHayvanId", out var rHayProp) ||
                    !argsEl.TryGetProperty("veterinerId", out var rVetProp) ||
                    !argsEl.TryGetProperty("hizmetId", out var rHizProp) ||
                    !argsEl.TryGetProperty("baslangicZamani", out var rTarProp) ||
                    !DateTime.TryParse(rTarProp.GetString(), out var rTarih))
                {
                    return Ok(AracYaniti(istek.id, "evcilHayvanId, veterinerId, hizmetId ve geçerli baslangicZamani gereklidir.", isError: true));
                }

                var hedefHayvanId = rHayProp.GetInt32();
                var hedefHayvan = await _context.EvcilHayvanlar.FindAsync(hedefHayvanId);
                if (hedefHayvan == null)
                {
                    return Ok(AracYaniti(istek.id, "Evcil hayvan bulunamadı.", isError: true));
                }

                if (!AdminVeyaVeterinerMi && hedefHayvan.SahipKullaniciId != AktifKullaniciId)
                {
                    return Ok(AracYaniti(istek.id, "Başka bir kullanıcıya ait evcil hayvan için randevu oluşturamazsınız.", isError: true));
                }

                var uygunluk = await _isServisi.RandevuUygunlugunuKontrolEtAsync(
                    rVetProp.GetInt32(),
                    rHizProp.GetInt32(),
                    rTarih);

                if (!uygunluk.UygunMu)
                {
                    return Ok(AracYaniti(istek.id, $"Randevu oluşturulamadı: {uygunluk.Mesaj}", isError: true));
                }

                var yeniRandevu = new Randevu
                {
                    EvcilHayvanId = hedefHayvanId,
                    VeterinerId = rVetProp.GetInt32(),
                    HizmetId = rHizProp.GetInt32(),
                    BaslangicZamani = rTarih,
                    SureDakika = uygunluk.SureDakika,
                    Ucret = uygunluk.Ucret,
                    Durum = RandevuDurumu.Bekliyor
                };

                _context.Randevular.Add(yeniRandevu);
                await _context.SaveChangesAsync();

                return Ok(AracYaniti(istek.id, JsonSerializer.Serialize(new
                {
                    basarili = true,
                    randevuId = yeniRandevu.Id,
                    durum = yeniRandevu.Durum.ToString(),
                    sureDakika = yeniRandevu.SureDakika,
                    ucret = yeniRandevu.Ucret
                })));

            default:
                return Ok(AracYaniti(istek.id, $"Bilinmeyen araç: {aracAdi}", isError: true));
        }
    }

    private static object AracYaniti(object? id, string metin, bool isError = false) => new
    {
        jsonrpc = "2.0",
        id,
        result = new
        {
            content = new[] { new { type = "text", text = metin } },
            isError
        }
    };
}
