using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Required]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Aciklama { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    public int SureDakika { get; set; } = 30;

    [Range(0, 100000, ErrorMessage = "Ücret 0 veya pozitif olmalıdır.")]
    public decimal Ucret { get; set; }

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
