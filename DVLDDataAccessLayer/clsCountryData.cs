using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using Utility_Library;

namespace DVLDDataAccessLayer
{
    public class clsCountryData
    {
        private static readonly string _PrimaryKeyColumnName = "CountryID";

        public static DataTable GetAllCountries()
        {
            DataTable dtCountries = null;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = "SELECT CountryName FROM Countries";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    try
                    {
                        connection.Open();
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.HasRows)
                            {
                                dtCountries = new DataTable();
                                dtCountries.Load(reader);
                            }

                        }
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return dtCountries;
        }

        public static bool Find(byte CountryID, ref string CountryName)
        {
            bool IsFound = false;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT CountryName FROM Countries WHERE {_PrimaryKeyColumnName} = @CountryID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@CountryID", CountryID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                        {
                            IsFound = true;
                            CountryName = result.ToString();
                        }

                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return IsFound;
        }

        public static bool Find(string CountryName, ref byte CountryID)
        {
            bool IsFound = false;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT {_PrimaryKeyColumnName} FROM Countries WHERE CountryName = @CountryName";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@CountryName", CountryName);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                        {
                            IsFound = true;
                            CountryID = Convert.ToByte(result);
                        }

                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return IsFound;
        }
    }
}