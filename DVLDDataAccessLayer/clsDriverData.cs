using System;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Diagnostics;
using Utility_Library;

namespace DVLDDataAccessLayer
{
    public class clsDriverData
    {
        private static readonly string _PrimaryKeyColumnName = "Drivers.DriverID";

        private static readonly string _PrimaryKeyViewedColumnName = "Driver ID";

        private static readonly string _DefaultColumnNameToOrderBy = "Full Name";

        private static readonly string _FixedQueryPart = "* FROM Drivers_View";

        private static readonly string _QueryWithoutPagination = "SELECT TOP (@WantedNumOfRecords) " + _FixedQueryPart;

        private static readonly string _QueryForOffsetPagination = "SELECT " + _FixedQueryPart;

        private static readonly string _OffsetPaginationQueryPart = clsSqlQueryBuilder.GetOffsetPaginationQueryPart();

        public static DataTable GetDriversInfo(byte WantedNumOfRecords, int LastBroughtDriverID = -1, string ColumnNameToOrderBy = null
            , int NumberOfRowsToOffset = -1, string SortDirection = "DESC")
        {
            DataTable dtDrivers = null;

            if (ColumnNameToOrderBy == null)
                ColumnNameToOrderBy = _DefaultColumnNameToOrderBy;

            string query;

            if (ColumnNameToOrderBy == _PrimaryKeyViewedColumnName)
            {
                query = _GetQueryForCursorPagination(LastBroughtDriverID, ColumnNameToOrderBy, SortDirection);
            }

            else
            {
                query = _GetQueryForOffsetPagination(NumberOfRowsToOffset, ColumnNameToOrderBy, SortDirection);
            }

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@WantedNumOfRecords", WantedNumOfRecords);

                    if (NumberOfRowsToOffset != -1 && ColumnNameToOrderBy != _PrimaryKeyViewedColumnName)
                        command.Parameters.AddWithValue("@NumberOfRowsToOffset", NumberOfRowsToOffset);

                    try
                    {
                        connection.Open();
                        using (SqlDataReader reader = command.ExecuteReader())
                        {

                            if (reader.HasRows)
                            {
                                dtDrivers = new DataTable();
                                dtDrivers.Load(reader);
                            }

                        }
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return dtDrivers;
        }

        private static string _GetQueryForCursorPagination(int LastBroughtDriverID, string ColumnNameToOrderBy, string SortDirection)
        {
            string query;
            if (LastBroughtDriverID != -1)
            {
                query = _QueryWithoutPagination;
                query += clsSqlQueryBuilder.GetLastQueryPart(_PrimaryKeyViewedColumnName, ColumnNameToOrderBy, SortDirection, false, LastBroughtDriverID, true,true);
            }

            else
            {
                query = _QueryWithoutPagination;
                query += clsSqlQueryBuilder.GetOrderByQueryPart(ColumnNameToOrderBy, SortDirection, true);
            }

            return query;
        }

        private static string _GetQueryForOffsetPagination(int NumberOfRowsToOffset, string ColumnNameToOrderBy, string SortDirection)
        {
            string query;

            if (NumberOfRowsToOffset == -1)
            {
                query = _QueryWithoutPagination;
                query += clsSqlQueryBuilder.GetOrderByQueryPart(ColumnNameToOrderBy, SortDirection, true);
            }

            else
            {
                query = _QueryForOffsetPagination;
                query += clsSqlQueryBuilder.GetOrderByQueryPart(ColumnNameToOrderBy, SortDirection, true);
                query += _OffsetPaginationQueryPart;
            }

            return query;
        }

        public static int AddNewDriver(int PersonID, int CreatedByUserID)
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = @"INSERT INTO Drivers VALUES (@PersonID,@CreatedByUserID,@CreationDate);
                             SELECT SCOPE_IDENTITY();";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@PersonID", PersonID);
                    command.Parameters.AddWithValue("@CreatedByUserID", CreatedByUserID);
                    command.Parameters.AddWithValue("@CreationDate", DateTime.Now);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                            return Convert.ToInt32(result);
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return -1;
        }

        public static bool UpdateDriver(int DriverID, int PersonID)
        {
            byte AffectedRows = 0;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = "UPDATE Drivers SET PersonID = @PersonID WHERE DriverID = @DriverID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@PersonID", PersonID);
                    command.Parameters.AddWithValue("@DriverID", DriverID);

                    try
                    {
                        connection.Open();
                        AffectedRows = Convert.ToByte(command.ExecuteNonQuery());
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return (AffectedRows != 0);
        }

        public static bool IsPersonAlreadyADriver(int PersonID)
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = @"SELECT Found = 1 FROM Drivers WHERE PersonID = @PersonID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@PersonID", PersonID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                            return true;
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return false;
        }

        public static int GetDriverID(int PersonID)
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT {_PrimaryKeyColumnName} FROM Drivers WHERE PersonID = @PersonID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@PersonID", PersonID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                            return Convert.ToInt32(result);
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return -1;
        }

        public static int GetDriverPersonID(int DriverID)
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT PersonID FROM Drivers WHERE {_PrimaryKeyColumnName} = @DriverID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@DriverID", DriverID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                            return Convert.ToInt32(result);
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return -1;
        }

        public static int GetTotalDriversCount()
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT Count({_PrimaryKeyColumnName}) FROM Drivers";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    try
                    {
                        connection.Open();

                        object result = command.ExecuteScalar();

                        if (result != null)
                            return Convert.ToInt32(result);

                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return -1;
        }

        private static string _GetDataFilteringQuery(byte WantedNumberOfRecords, string ColumnNameToFilterBy, string ValueToFilterBy,
                string ColumnNameToOrderBy, string SortDirection,int LastBroughtDriverID = -1, int NumberOfRowsToOffset = -1, char? WildChar = null)
        {
            string query;

            if (ColumnNameToOrderBy == null)
                ColumnNameToOrderBy = _DefaultColumnNameToOrderBy;

            if (string.IsNullOrEmpty(ValueToFilterBy))
            {
                if (ColumnNameToOrderBy == _PrimaryKeyViewedColumnName)
                {
                    query = _GetQueryForCursorPagination(LastBroughtDriverID, ColumnNameToOrderBy, SortDirection);
                }

                else
                {
                    query = _GetQueryForOffsetPagination(NumberOfRowsToOffset, ColumnNameToOrderBy, SortDirection);
                }
            }

            else
            {
                if (ColumnNameToOrderBy == _PrimaryKeyViewedColumnName)
                {
                    query = _QueryWithoutPagination;
                    query += clsSqlQueryBuilder.GetFilterQueryPart_ValueCondition(ColumnNameToFilterBy, WildChar,true);
                    query += clsSqlQueryBuilder.GetLastQueryPart(_PrimaryKeyViewedColumnName, ColumnNameToOrderBy, SortDirection, true, LastBroughtDriverID,true,true);
                }

                else
                {
                    query = _QueryForOffsetPagination;
                    query += clsSqlQueryBuilder.GetFilterQueryPart_ValueCondition(ColumnNameToFilterBy, WildChar,true);
                    query += clsSqlQueryBuilder.GetLastQueryPart(_PrimaryKeyViewedColumnName, ColumnNameToOrderBy, SortDirection, true, LastBroughtDriverID, true, true);
                    query += _OffsetPaginationQueryPart;
                }
            }

            return query;
        }

        public static DataTable GetFilteredData(byte WantedNumOfRecords, string ColumnNameToFilter, string ValueToFilterBy, string ColumnNameToOrderBy
             , string SortDirection, int LastBroughtDriverID = -1, int NumberOfRowsToOffset = -1, char? WildChar = null)
        {
            DataTable dtFilteredData = null;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = _GetDataFilteringQuery(WantedNumOfRecords, ColumnNameToFilter, ValueToFilterBy, ColumnNameToOrderBy, SortDirection
                    , LastBroughtDriverID, NumberOfRowsToOffset, WildChar);

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@WantedNumOfRecords", WantedNumOfRecords);

                    if (!string.IsNullOrEmpty(ValueToFilterBy))
                        command.Parameters.AddWithValue("@Value", ValueToFilterBy);

                    if (WildChar != null)
                        command.Parameters.AddWithValue("@WildChar", WildChar);

                    if (NumberOfRowsToOffset != -1 && ColumnNameToOrderBy != _PrimaryKeyViewedColumnName)
                        command.Parameters.AddWithValue("@NumberOfRowsToOffset", NumberOfRowsToOffset);

                    try
                    {
                        connection.Open();

                        using (SqlDataReader reader = command.ExecuteReader())
                        {

                            if (reader.HasRows)
                            {
                                dtFilteredData = new DataTable();
                                dtFilteredData.Load(reader);
                            }

                        }
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return dtFilteredData;
        }

        public static bool HasActiveLicenseFromClass(int DriverID, int LicenseClassID, out int LicenseID)
        {
            LicenseID = -1;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT LicenseID FROM LocalLicenses WHERE DriverID = @DriverID
                             AND LicenseClassID = @LicenseClassID AND IsActive = 1";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@DriverID", DriverID);
                    command.Parameters.AddWithValue("@LicenseClassID", LicenseClassID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                        {
                            LicenseID = Convert.ToInt32(result);
                            return true;
                        }
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return false;
        }

        public static bool FindByDriverID(int DriverID, ref int PersonID, ref int CreatedByUserID, ref DateTime CreatedDate)
        {
            bool IsFound = false;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT PersonID, CreatedByUserID, CreatedDate FROM Drivers WHERE DriverID = @DriverID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@DriverID", DriverID);

                    try
                    {
                        connection.Open();
                        using (SqlDataReader reader = command.ExecuteReader())
                        {

                            if (reader.Read())
                            {
                                PersonID = (int)reader["PersonID"];
                                CreatedByUserID = (int)reader["CreatedByUserID"];
                                CreatedDate = (DateTime)reader["CreatedDate"];

                                IsFound = true;
                            }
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

        public static bool FindByPersonID(int PersonID, ref int DriverID, ref int CreatedByUserID, ref DateTime CreatedDate)
        {
            bool IsFound = false;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {

                string query = $@"SELECT DriverID, CreatedByUserID, CreatedDate FROM Drivers WHERE PersonID = @PersonID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@PersonID", PersonID);

                    try
                    {
                        connection.Open();

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                DriverID = (int)reader["DriverID"];
                                CreatedByUserID = (int)reader["CreatedByUserID"];
                                CreatedDate = (DateTime)reader["CreatedDate"];

                                IsFound = true;
                            }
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

        public static short GetDriverLocalLicensesCount(int DriverID)
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = "SELECT Count(LicenseID) FROM LocalLicenses WHERE DriverID = @DriverID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@DriverID", DriverID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                            return Convert.ToInt16(result);
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return -1;
        }

        public static short GetDriverInternationalLicensesCount(int DriverID)
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = "SELECT Count(InternationalLicenseID) FROM InternationalLicenses WHERE DriverID = @DriverID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@DriverID", DriverID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                            return Convert.ToInt16(result);
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return -1;
        }

        private static string _GetDataSortingQuery(string ColumnNameToOrderBy, string SortDirection, string ColumnNameToFilterBy, ref string ValueToFilterBy, char? WildChar = null)
        {
            string query = _QueryWithoutPagination;

            if (!string.IsNullOrEmpty(ValueToFilterBy))
            {
                query += clsSqlQueryBuilder.GetFilterQueryPart_ValueCondition(ColumnNameToFilterBy, WildChar, true);
            }

            if (ColumnNameToOrderBy == "Date Created")
            {
                ColumnNameToOrderBy = "CONVERT(DATETIME,[Date Created],103)";
                query += clsSqlQueryBuilder.GetLastSortQueryPart(ColumnNameToOrderBy, SortDirection, false);
            }
            else
                query += clsSqlQueryBuilder.GetLastSortQueryPart(ColumnNameToOrderBy, SortDirection, true);

            return query;
        }

        public static DataTable GetSortedInfo(byte WantedNumOfRecords, string ColumnNameToOrderBy, string SortDirection,
               string ColumnNameToFilterBy = null, string ValueToFilterBy = null, char? WildChar = null)
        {
            return clsSqlQueryBuilder.GetSortedInfoFromYourQueryAndArgs(clsDataAccessSettings.ConnectionString, _GetDataSortingQuery(ColumnNameToOrderBy, SortDirection, ColumnNameToFilterBy, ref ValueToFilterBy, WildChar),
                WantedNumOfRecords, ColumnNameToOrderBy, SortDirection, ColumnNameToFilterBy, ValueToFilterBy, WildChar);
        }
    }
}