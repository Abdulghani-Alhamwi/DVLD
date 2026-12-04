using System;
using System.Configuration;

namespace DVLDDataAccessLayer
{
    internal static class clsDataAccessSettings
    {
        internal static string ConnectionString = ConfigurationManager.ConnectionStrings["DVLD_ConnectionString"].ConnectionString;
    }
}
