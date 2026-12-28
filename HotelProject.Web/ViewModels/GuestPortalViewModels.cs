using System.ComponentModel.DataAnnotations;
using HotelProject.Domain.Enums;

namespace HotelProject.Web.ViewModels;

public class GuestPortalViewModel
{
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public CreateGuestRequestViewModel CreateForm { get; set; } = new();
    public List<GuestOpenRequestItemViewModel> OpenRequests { get; set; } = [];
}

public class CreateGuestRequestViewModel
{
    [Required(ErrorMessage = "Kategori seçimi zorunludur.")]
    [Display(Name = "Talep Kategorisi")]
    public RequestCategory Category { get; set; } = RequestCategory.Towel;

    [Required(ErrorMessage = "Öncelik seçimi zorunludur.")]
    [Display(Name = "Öncelik")]
    public RequestPriority Priority { get; set; } = RequestPriority.Normal;

    [Required(ErrorMessage = "Başlık zorunludur.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Başlık 3 ile 150 karakter arasında olmalıdır.")]
    [Display(Name = "Konu / Başlık")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(2000, MinimumLength = 5, ErrorMessage = "Açıklama en az 5 karakter olmalıdır.")]
    [Display(Name = "Açıklama")]
    public string Description { get; set; } = string.Empty;
}

public class GuestOpenRequestItemViewModel
{
    public int Id { get; set; }
    public RequestCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RequestPriority Priority { get; set; }
    public RequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime DueDate { get; set; }
}