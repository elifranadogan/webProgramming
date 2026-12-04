using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    // Identity kullanıcısı ile eşleştirme (Veteriner rolü giriş yaptığında kendi randevularını bulabilsin diye)
    public string? UygulamaKullaniciId { get; set; }

    [Required(ErrorMessage = "Hekim adı soyadı zorunludur.")]
    [StringLength(120)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(100)]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Required]
    public TimeSpan MesaiBaslangic { get; set; } = new(9, 0, 0);

    [Required]
    public TimeSpan MesaiBitis { get; set; } = new(18, 0, 0);

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
