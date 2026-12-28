using System.ComponentModel.DataAnnotations;
using HotelProject.Application.Common;
using HotelProject.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelProject.Web.ViewModels;

public class RequestListViewModel
{
    public RequestStatus? Status { get; set; }
    public RequestCategory? Category { get; set; }
    public int? RoomId { get; set; }

    public PagedResult<RequestListItemViewModel> PagedRequests { get; set; } = new();
    public List<SelectListItem> RoomOptions { get; set; } = [];
    public bool IsAdmin { get; set; }
    public string CurrentUserId { get; set; } = string.Empty;
}

public class RequestListItemViewModel
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public RequestCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public RequestPriority Priority { get; set; }
    public RequestStatus Status { get; set; }
    public string? AssignedStaffId { get; set; }
    public string? AssignedStaffName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool IsOverdue { get; set; }
    public string RowVersionBase64 { get; set; } = string.Empty;
}

public class RequestDetailViewModel
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public RequestCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public RequestPriority Priority { get; set; }
    public RequestStatus Status { get; set; }
    public string? AssignedStaffId { get; set; }
    public string? AssignedStaffName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool IsOverdue { get; set; }
    public string RowVersionBase64 { get; set; } = string.Empty;

    public bool IsAdmin { get; set; }
    public string CurrentUserId { get; set; } = string.Empty;
    public bool IsOpen => Status is RequestStatus.New or RequestStatus.InProgress;
    public bool CanStaffClaim => !IsAdmin && IsOpen && AssignedStaffId is null;
    public bool CanAdvanceStatus => IsOpen && (IsAdmin || AssignedStaffId == CurrentUserId);

    public List<SelectListItem> StaffOptions { get; set; } = [];
    public List<RequestStatusHistoryViewModel> StatusHistories { get; set; } = [];
}

public class RequestStatusHistoryViewModel
{
    public RequestStatus? FromStatus { get; set; }
    public RequestStatus ToStatus { get; set; }
    public string ChangedByDisplayName { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
    public string? Note { get; set; }
}

public class CreateRequestViewModel
{
    [Required(ErrorMessage = "Oda seçimi zorunludur.")]
    [Display(Name = "Oda")]
    public int RoomId { get; set; }

    [Required(ErrorMessage = "Kategori seçimi zorunludur.")]
    [Display(Name = "Kategori")]
    public RequestCategory Category { get; set; } = RequestCategory.Towel;

    [Required(ErrorMessage = "Başlık zorunludur.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Başlık 3 ile 150 karakter arasında olmalıdır.")]
    [Display(Name = "Başlık")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(2000, MinimumLength = 5, ErrorMessage = "Açıklama en az 5 karakter olmalıdır.")]
    [Display(Name = "Açıklama")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Öncelik seçimi zorunludur.")]
    [Display(Name = "Öncelik")]
    public RequestPriority Priority { get; set; } = RequestPriority.Normal;

    [Required(ErrorMessage = "Son tarih zorunludur.")]
    [Display(Name = "Son Tarih")]
    public DateTime DueDateLocal { get; set; }

    [Display(Name = "Atanacak Personel (Opsiyonel)")]
    public string? AssignedStaffId { get; set; }

    public List<SelectListItem> RoomOptions { get; set; } = [];
    public List<SelectListItem> StaffOptions { get; set; } = [];
}

public class EditRequestViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Oda seçimi zorunludur.")]
    [Display(Name = "Oda")]
    public int RoomId { get; set; }

    [Required(ErrorMessage = "Kategori seçimi zorunludur.")]
    [Display(Name = "Kategori")]
    public RequestCategory Category { get; set; }

    [Required(ErrorMessage = "Başlık zorunludur.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Başlık 3 ile 150 karakter arasında olmalıdır.")]
    [Display(Name = "Başlık")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(2000, MinimumLength = 5, ErrorMessage = "Açıklama en az 5 karakter olmalıdır.")]
    [Display(Name = "Açıklama")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Öncelik seçimi zorunludur.")]
    [Display(Name = "Öncelik")]
    public RequestPriority Priority { get; set; }

    [Required(ErrorMessage = "Son tarih zorunludur.")]
    [Display(Name = "Son Tarih")]
    public DateTime DueDateLocal { get; set; }

    public List<SelectListItem> RoomOptions { get; set; } = [];
}