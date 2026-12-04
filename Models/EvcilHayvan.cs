using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    // Randevu ve sahiplik kontrolü için üye kullanıcı Id'si
    [Required]
    public string SahipKullaniciId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur (Kedi, Köpek vb.).")]
    [StringLength(50)]
    public string Tur { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    public DateTime DogumTarihi { get; set; }

    [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
    public double Kilo { get; set; }

    [StringLength(260)]
    public string? FotografYolu { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
