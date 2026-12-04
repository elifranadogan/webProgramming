using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250)]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    public TimeSpan AcilisSaati { get; set; } = new(9, 0, 0);

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    public TimeSpan KapanisSaati { get; set; } = new(19, 0, 0);

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
