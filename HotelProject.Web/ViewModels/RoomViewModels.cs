using System.ComponentModel.DataAnnotations;

namespace HotelProject.Web.ViewModels;

public class RoomListItemViewModel
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public string GuestUrl { get; set; } = string.Empty;
    public int OpenRequestCount { get; set; }
    public int TotalRequestCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateRoomViewModel
{
    [Required(ErrorMessage = "Oda numarası zorunludur.")]
    [StringLength(20, ErrorMessage = "Oda numarası en fazla 20 karakter olabilir.")]
    [Display(Name = "Oda Numarası")]
    public string RoomNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kat bilgisi zorunludur.")]
    [Range(-5, 200, ErrorMessage = "Kat bilgisi -5 ile 200 arasında olmalıdır.")]
    [Display(Name = "Kat")]
    public int Floor { get; set; } = 1;
}

public class EditRoomViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Oda numarası zorunludur.")]
    [StringLength(20, ErrorMessage = "Oda numarası en fazla 20 karakter olabilir.")]
    [Display(Name = "Oda Numarası")]
    public string RoomNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kat bilgisi zorunludur.")]
    [Range(-5, 200, ErrorMessage = "Kat bilgisi -5 ile 200 arasında olmalıdır.")]
    [Display(Name = "Kat")]
    public int Floor { get; set; }
}