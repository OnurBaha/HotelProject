using HotelProject.Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace HotelProject.Application.Services
{
    public class CryptoAccessTokenGenerator: IAccessTokenGenerator
    {
        public string Generate()
        => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
    }
}
