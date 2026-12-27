using HotelProject.Domain.Entities;
using HotelProject.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Application.Extensions;

public static class ServiceRequestQueryExtensions
{
    public static IQueryable<ServiceRequest> WhereOpen(this IQueryable<ServiceRequest> query)
       => query.Where(r => r.Status == RequestStatus.New || r.Status == RequestStatus.InProgress);
}
