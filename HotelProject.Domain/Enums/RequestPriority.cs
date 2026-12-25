using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace HotelProject.Domain.Enums
{
    public enum RequestPriority
    {
        [Display(Name = "Düşük")]
        Low = 1,

        [Display(Name = "Normal")]
        Normal = 2,

        [Display(Name = "Yüksek")]
        High = 3,

        [Display(Name = "Acil")]
        Urgent = 4
    }
}
