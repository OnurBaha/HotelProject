using System;
using System.Collections.Generic;
using System.Text;

namespace HotelProject.Application.Interfaces;

public interface IAccessTokenGenerator
{
    string Generate();
}
