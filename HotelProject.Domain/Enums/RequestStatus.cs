using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace HotelProject.Domain.Enums
{
    public enum RequestStatus
    {
        [Display(Name = "Yeni")]
        New = 1,

        [Display(Name = "Devam Ediyor")]
        InProgress = 2,

        [Display(Name = "Tamamlandı")]
        Completed = 3,

        [Display(Name = "İptal Edildi")]
        Cancelled = 4
    }
}
