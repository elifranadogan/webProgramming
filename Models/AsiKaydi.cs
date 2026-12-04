using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    [Required]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    public DateTime YapildigiTarih { get; set; }

    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(250)]
    public string? Notlar { get; set; }
}
