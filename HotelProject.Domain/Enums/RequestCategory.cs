using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace HotelProject.Domain.Enums
{
    public enum RequestCategory
    {
        [Display(Name = "Havlu / Tekstil")]
        Towel = 1,

        [Display(Name = "Temizlik")]
        Cleaning = 2,

        [Display(Name = "Teknik Arıza")]
        Maintenance = 3,

        [Display(Name = "Oda Servisi")]
        RoomService = 4,

        [Display(Name = "Diğer")]
        Other = 5
    }
}
