using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Application.Common;

public static class ErrorMessages
{
    // Oda
    public const string RoomNotFound = "Oda bulunamadı.";
    public const string SelectedRoomNotFound = "Seçilen oda bulunamadı.";
    public const string RoomNumberRequired = "Oda numarası boş olamaz.";
    public const string RoomHasOpenRequests = "Açık talebi olan oda silinemez.";
    public static string RoomAlreadyExists(string roomNumber) => $"'{roomNumber}' numaralı oda zaten mevcut.";

    // Misafir
    public const string InvalidRoomLink = "Geçersiz oda bağlantısı.";

    // Talep
    public const string RequestNotFound = "Talep bulunamadı.";
    public const string TitleRequired = "Talep başlığı zorunludur.";
    public const string DescriptionRequired = "Talep açıklaması zorunludur.";
    public const string StaffRequired = "Lütfen atanacak personeli seçin.";
    public const string SelectedStaffNotFound = "Seçilen personel bulunamadı.";

    // İş Kuralları
    public const string InvalidStatusTransition =
        "Durum sırası Yeni → Devam Ediyor → Tamamlandı şeklindedir; adım atlanamaz veya geri alınamaz.";
    public const string RequestAlreadyInStatus = "Talep zaten seçilen durumda.";
    public const string OnlyAdminCanCancel = "Sadece yönetici bir talebi iptal edebilir.";
    public const string CannotModifyClosedRequest = "Tamamlanan veya iptal edilen talep bir daha değiştirilemez.";
    public const string ForbiddenRequestAccess = "Başka bir personele atanmış talebe erişim yetkiniz yoktur.";
    public const string ForbiddenRequestStatusChange = "Başka bir personele atanmış talebin durumunu değiştiremezsiniz.";
    public const string MustClaimBeforeStatusChange = "Durum değiştirmeden önce talebi üzerinize almalısınız.";
    public const string AlreadyClaimedBySelf = "Bu talep zaten sizin üzerinizde.";
    public const string AlreadyClaimedByOther = "Bu talep başka bir personel tarafından üzerine alınmış.";
    public const string ConcurrentClaimConflict =
        "Bu talep az önce başka bir personel tarafından üzerine alındı. Lütfen sayfayı yenileyin.";
    public const string ConcurrentUpdateConflict =
        "Talep başka bir kullanıcı tarafından güncellendi. Lütfen sayfayı yenileyin.";
    public const string AssignedUserMustBeStaff = "Talep yalnızca Personel rolündeki kullanıcılara atanabilir.";
    public const string NoteTooLong = "Not en fazla 500 karakter olabilir.";
}
