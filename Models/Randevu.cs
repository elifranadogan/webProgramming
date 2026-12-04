using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models;

public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3
}

public class Randevu
{
    public int Id { get; set; }

    [Required]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required]
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Required]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Required(ErrorMessage = "Randevu başlangıç zamanı zorunludur.")]
    public DateTime BaslangicZamani { get; set; }

    // Hizmet süresine göre hesaplanır
    public int SureDakika { get; set; }

    // Oluşturulduğu andaki hizmet ücreti sabitlenir
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(1000)]
    public string? MuayeneNotu { get; set; }
}
