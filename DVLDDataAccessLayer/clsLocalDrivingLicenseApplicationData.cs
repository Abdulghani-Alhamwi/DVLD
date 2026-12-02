using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using Utility_Library;

namespace DVLDDataAccessLayer
{
    public class clsLocalDrivingLicenseApplicationData
    {
        private static readonly string _PrimaryKeyColumnName = "LocalDrivingLicenseApplications.LocalDrivingLicenseApplicationID";

        private static readonly string _PrimaryKeyViewedColumnName = "L.D.L.AppID";

        private static readonly string _FixedQueryPart =
            $@"{_PrimaryKeyColumnName} AS [L.D.L.AppID] , LicenseClasses.ClassName AS [Driving Class] ,
           People.NationalNo As [National No.] ,(CASE WHEN People.ThirdName IS NOT NULL THEN People.FirstName +' '+ People.SecondName +' '+ People.ThirdName + ' ' + People.LastName
           ELSE People.FirstName +' '+ People.SecondName +' '+ People.LastName END) AS [Full Name] , FORMAT(ApplicationDate , '{clsFormat.GetCustomDateFormat(clsFormat.enCustomDateFormat.DateTimeCustomFormat)}') AS [Application Date] ,
           (CASE WHEN SUM(CAST(Tests.TestResult AS tinyINT)) IS NOT NULL THEN SUM(CAST(Tests.TestResult AS tinyINT)) ELSE 0 END) AS [Passed Tests] ,
           (CASE WHEN Applications.ApplicationStatus = 1 THEN 'New' WHEN Applications.ApplicationStatus = 2 THEN 'Canceled' ELSE 'Completed' END) AS Status
           FROM LocalDrivingLicenseApplications INNER JOIN LicenseClasses
           ON LocalDrivingLicenseApplications.LicenseClassID = LicenseClasses.LicenseClassID 
           INNER JOIN Applications ON LocalDrivingLicenseApplications.ApplicationID = Applications.ApplicationID
           INNER JOIN People ON Applications.ApplicantPersonID = People.PersonID
           LEFT JOIN TestAppointments ON {_PrimaryKeyColumnName} = TestAppointments.LocalDrivingLicenseApplicationID 
           LEFT JOIN Tests ON TestAppointments.TestAppointmentID = Tests.TestAppointmentID";

        private static readonly string _QueryWithoutPagination = "SELECT TOP (@WantedNumOfRecords) " + _FixedQueryPart;

        private static readonly string _QueryForOffsetPagination = "SELECT " + _FixedQueryPart;

        private static readonly string _GroupByQueryPart=
            $@" GROUP BY {_PrimaryKeyColumnName}, LicenseClasses.ClassName, People.NationalNo,
                (CASE WHEN People.ThirdName IS NOT NULL THEN People.FirstName + ' ' + People.SecondName + ' ' + People.ThirdName + ' ' + People.LastName ELSE People.FirstName + ' ' + People.SecondName + ' ' + People.LastName END),
                FORMAT(ApplicationDate , '{clsFormat.GetCustomDateFormat(clsFormat.enCustomDateFormat.DateTimeCustomFormat)}'),
                (CASE WHEN Applications.ApplicationStatus = 1 THEN 'New' WHEN Applications.ApplicationStatus = 2 THEN 'Canceled' ELSE 'Completed' END)";

        private static readonly string _OffsetPaginationQueryPart = clsSqlQueryBuilder.GetOffsetPaginationQueryPart();

        public static DataTable GetLocalDrivingLicenseApplications(byte WantedNumOfRecords, int LastBroughtLDLAppID = -1, string ColumnNameToOrderBy = null
             , int NumberOfRowsToOffset = -1, string SortDirection = "DESC")
        {
            DataTable dtLDLApplications = null;

            if (ColumnNameToOrderBy == null)
                ColumnNameToOrderBy = _PrimaryKeyViewedColumnName;

            string query;

            if (ColumnNameToOrderBy == _PrimaryKeyViewedColumnName)
            {
                query = _GetQueryForCursorPagination(LastBroughtLDLAppID, ColumnNameToOrderBy, SortDirection);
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
                                dtLDLApplications = new DataTable();
                                dtLDLApplications.Load(reader);
                            }
                        }
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }

                }
            }
            return dtLDLApplications;
        }

        private static string _GetQueryForCursorPagination(int LastBroughtLDLAppID, string ColumnNameToOrderBy, string SortDirection)
        {
            string query;
            if (LastBroughtLDLAppID != -1)
            {
                query = _QueryWithoutPagination;
                query += clsSqlQueryBuilder.GetLastQueryPart(_PrimaryKeyColumnName, ColumnNameToOrderBy, SortDirection, false, LastBroughtLDLAppID, true, false);
                query += _GroupByQueryPart;
                query += clsSqlQueryBuilder.GetOrderByQueryPart(ColumnNameToOrderBy, SortDirection, true);
            }

            else
            {
                query = _QueryWithoutPagination;
                query += _GroupByQueryPart;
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
                query += _GroupByQueryPart;
                query += clsSqlQueryBuilder.GetOrderByQueryPart(ColumnNameToOrderBy, SortDirection, true);
            }

            else
            {
                query = _QueryForOffsetPagination;
                query += _GroupByQueryPart;
                query += clsSqlQueryBuilder.GetOrderByQueryPart(ColumnNameToOrderBy, SortDirection);
                query += _OffsetPaginationQueryPart;
            }

            return query;
        }

        public static DataTable GetColumnsNamesForView()
        {
            DataTable dtLDLApplications = null;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {

                using (SqlCommand command = new SqlCommand(_QueryWithoutPagination, connection))
                {
                    command.Parameters.AddWithValue("@WantedNumOfRecords", 0);

                    try
                    {
                        connection.Open();
                        using (SqlDataReader reader = command.ExecuteReader())
                        {

                            dtLDLApplications = new DataTable();
                            dtLDLApplications.Load(reader);
                        }
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return dtLDLApplications;
        }

        public static int _AddNewLocalDrivingLicenseApplication(int ApplicationID, int LicenseClassID)
        {
            int LDLApplicationID = -1;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = @"INSERT INTO LocalDrivingLicenseApplications VALUES
                             (@ApplicationID,@LicenseClassID); SELECT SCOPE_IDENTITY();";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);
                    command.Parameters.AddWithValue("@LicenseClassID", LicenseClassID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                            LDLApplicationID = Convert.ToInt32(result);
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return LDLApplicationID;
        }

        private static void _ResetChangedOldValues(int LicenseClassID,ref int _OldLicenseClassID)
        {
            if (LicenseClassID != _OldLicenseClassID)
                _OldLicenseClassID = -1;
        }

        private static string _GetUpdateQuery(int LicenseClassID,ref int OldLicenseClassID)
        {
            string query = "UPDATE LocalDrivingLicenseApplications SET";

            if (LicenseClassID != OldLicenseClassID)
            {
                query += " LicenseClassID = @LicenseClassID";
            }

            query += $" WHERE {_PrimaryKeyColumnName} = @LocalDrivingLicenseApplicationID";

            _ResetChangedOldValues(LicenseClassID,ref OldLicenseClassID);

            return query;
        }

        public static bool UpdateLocalDrivingLicenseApplication(int LocalDrivingLicenseApplicationID, int LicenseClassID, int OldLicenseClassID)
        {
            byte AffectedRows = 0;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = _GetUpdateQuery(LicenseClassID, ref OldLicenseClassID);

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@LocalDrivingLicenseApplicationID", LocalDrivingLicenseApplicationID);

                    if (OldLicenseClassID == -1)
                        command.Parameters.AddWithValue("@LicenseClassID", LicenseClassID);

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

            return (AffectedRows > 0);
        }

        public static bool FindByLocalDrivingLicenseAppID(int LocalDrivingLicenseApplicationID, ref int ApplicationID, ref byte LicenseClassID)
        {
            bool IsFound = false;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT * FROM LocalDrivingLicenseApplications
                             WHERE {_PrimaryKeyColumnName} = @LDLApplicationID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@LDLApplicationID", LocalDrivingLicenseApplicationID);

                    try
                    {
                        connection.Open();

                        using (SqlDataReader reader = command.ExecuteReader())
                        {

                            if (reader.Read())
                            {
                                ApplicationID = (int)reader["ApplicationID"];
                                LicenseClassID = Convert.ToByte(reader["LicenseClassID"]);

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

        public static bool FindByApplicationID(int ApplicationID, ref int LocalDrivingLicenseApplicationID, ref byte LicenseClassID)
        {
            bool IsFound = false;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT * , LicenseClasses.ClassName FROM LocalDrivingLicenseApplications
                             WHERE ApplicationID = @ApplicationID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);

                    try
                    {
                        connection.Open();

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                LocalDrivingLicenseApplicationID = (int)reader[_PrimaryKeyColumnName];
                                LicenseClassID = Convert.ToByte(reader["LicenseClassID"]);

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

        public static bool DeleteLocalDrivingLicenseApplication(int LocalDrivingLicenseApplicationID)
        {
            byte AffectedRows = 0;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"DELETE FROM LocalDrivingLicenseApplications
                             WHERE {_PrimaryKeyColumnName} = @LDLApplicationID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@LDLApplicationID", LocalDrivingLicenseApplicationID);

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

            return (AffectedRows > 0);
        }

        public static int GetApplicationID(int LDLApplicationID)
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT ApplicationID FROM LocalDrivingLicenseApplications
                             WHERE {_PrimaryKeyColumnName} = @LDLApplicationID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@LDLApplicationID", LDLApplicationID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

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

        public static bool HasPersonApplied(int ApplicantPersonID, byte LicenseClassID, ref byte ApplicationStatus)
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = @"SELECT TOP (1) Applications.ApplicationStatus FROM Applications INNER JOIN LocalDrivingLicenseApplications
                             ON Applications.ApplicationID = LocalDrivingLicenseApplications.ApplicationID
                             WHERE Applications.ApplicantPersonID = @ApplicantPersonID AND LocalDrivingLicenseApplications.LicenseClassID = @LicenseClassID
                             ORDER BY Applications.ApplicationID DESC";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ApplicantPersonID", ApplicantPersonID);
                    command.Parameters.AddWithValue("@LicenseClassID", LicenseClassID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                        {
                            ApplicationStatus = Convert.ToByte(result);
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

        public static bool IsPersonAgeAppropriate(int PersonID, byte LicenseClassID)
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = @"SELECT Valid = 1 WHERE (SELECT DATEDIFF(Year,DateOfBirth,GetDate()) FROM People WHERE PersonID = @PersonID)
                             >= (SELECT MinimumAllowedAge FROM LicenseClasses WHERE LicenseClassID = @LicenseClassID)";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@PersonID", PersonID);
                    command.Parameters.AddWithValue("@LicenseClassID", LicenseClassID);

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

        public static int GetLocalDrivingLicenseApplicationID(int ApplicantPersonID)
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT {_PrimaryKeyColumnName} FROM LocalDrivingLicenseApplications INNER JOIN Applications
                             ON Applications.ApplicantPersonID = @ApplicantPersonID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ApplicantPersonID", ApplicantPersonID);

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

        public static int GetTotalLDLApplicationsCount()
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT Count({_PrimaryKeyColumnName}) FROM LocalDrivingLicenseApplications";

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

            return 0;
        }

        public static bool DoesAttendTestType(int LocalDrivingLicenseApplicationID, byte TestTypeID)
        {
            bool IsFound = false;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT TOP (1) Found = 1 FROM LocalDrivingLicenseApplications INNER JOIN
                              TestAppointments ON LocalDrivingLicenseApplications.LocalDrivingLicenseApplicationID = TestAppointments.LocalDrivingLicenseApplicationID
                              INNER JOIN Tests ON TestAppointments.TestAppointmentID = Tests.TestAppointmentID
                              WHERE LocalDrivingLicenseApplications.LocalDrivingLicenseApplicationID = @LocalDrivingLicenseApplicationID
                              AND TestAppointments.TestTypeID = @TestTypeID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@LocalDrivingLicenseApplicationID", LocalDrivingLicenseApplicationID);
                    command.Parameters.AddWithValue("@TestTypeID", TestTypeID);

                    try
                    {
                        connection.Open();

                        object result = command.ExecuteScalar();

                        if (result != null)
                            IsFound = true;
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return IsFound;
        }

        private static string _GetOriginalColumnName(string SendedColumnName)
        {
            switch(SendedColumnName)
            {
                case "L.D.L.AppID":
                    return _PrimaryKeyColumnName;

                case "Full Name":
                    return "CASE WHEN People.ThirdName IS NOT NULL THEN People.FirstName +' '+ People.SecondName +' '+ People.ThirdName + ' ' + People.LastName\r\n                             ELSE People.FirstName +' '+ People.SecondName +' '+ People.LastName END";

                case "National No.":
                    return "People.NationalNo";

                case "Status":
                    return "Applications.ApplicationStatus";

                default:
                    return null;
            }
        }

        private static string _GetStatusNumericValue(string FitlerValue)
        {
                switch (FitlerValue)
                {
                case "New":
                    return "1";

                case "Canceled":
                    return "2";

                case "Completed":
                    return "3";

                default:
                    return null;
                }
        }

        private static string _GetDataFilteringQuery(byte WantedNumOfRecords, string ColumnNameToFilterBy, ref string ValueToFilterBy,
             string ColumnNameToOrderBy, string SortDirection, int LastBroughtLDLAppID = -1, int NumberOfRowsToOffset = -1, char? WildChar = null)
        {
            string query;

            if (ColumnNameToOrderBy == null)
                ColumnNameToOrderBy = _PrimaryKeyViewedColumnName;

            ColumnNameToFilterBy = _GetOriginalColumnName(ColumnNameToFilterBy);

            if (string.IsNullOrEmpty(ValueToFilterBy)
                || (ColumnNameToFilterBy == "Applications.ApplicationStatus" && ValueToFilterBy == "All"))
            {
                if (ColumnNameToOrderBy == _PrimaryKeyViewedColumnName)
                {
                    query = _GetQueryForCursorPagination(LastBroughtLDLAppID, ColumnNameToOrderBy, SortDirection);
                }

                else
                {
                    query = _GetQueryForOffsetPagination(NumberOfRowsToOffset, ColumnNameToOrderBy, SortDirection);
                }
            }
            else
            {

                if (ColumnNameToFilterBy == "Applications.ApplicationStatus")
                {
                    if (ValueToFilterBy != "All")
                        ValueToFilterBy = _GetStatusNumericValue(ValueToFilterBy);
                }

                if (ColumnNameToOrderBy == _PrimaryKeyViewedColumnName)
                {
                    query = _QueryWithoutPagination;
                    query += clsSqlQueryBuilder.GetFilterQueryPart_ValueCondition(ColumnNameToFilterBy, WildChar);
                    query += clsSqlQueryBuilder.GetLastQueryPart(_PrimaryKeyColumnName, ColumnNameToOrderBy, SortDirection, true, LastBroughtLDLAppID, true, false);
                    query += _GroupByQueryPart;
                    query += clsSqlQueryBuilder.GetOrderByQueryPart(ColumnNameToOrderBy, SortDirection, true);
                }

                else
                {
                    query = _QueryForOffsetPagination;
                    query += clsSqlQueryBuilder.GetFilterQueryPart_ValueCondition(ColumnNameToFilterBy, WildChar);
                    query += _GroupByQueryPart;
                    query += clsSqlQueryBuilder.GetOrderByQueryPart(ColumnNameToOrderBy, SortDirection, true);
                    query += _OffsetPaginationQueryPart;
                }
            }

            return query;
        }

        public static DataTable GetFilteredData(byte WantedNumOfRecords, string ColumnNameToFilterBy, string ValueToFilterBy, string ColumnNameToOrderBy, string SortDirection,
               int LastBroughtLDLAppID = -1, int NumberOfRowsToOffset = -1, char? WildChar = null)
        {
            DataTable dtFilteredData = null;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = _GetDataFilteringQuery(WantedNumOfRecords, ColumnNameToFilterBy, ref ValueToFilterBy,
                                ColumnNameToOrderBy, SortDirection, LastBroughtLDLAppID, NumberOfRowsToOffset, WildChar);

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

        private static string _GetDataSortingQuery(string ColumnNameToOrderBy, string SortDirection, string ColumnNameToFilterBy, ref string ValueToFilterBy, char? WildChar = null)
        {
            string query = _QueryWithoutPagination;

            ColumnNameToFilterBy = _GetOriginalColumnName(ColumnNameToFilterBy);

            if (string.IsNullOrEmpty(ValueToFilterBy)
                || (ColumnNameToFilterBy == "Applications.ApplicationStatus" && ValueToFilterBy == "All"))
            {
                query += _GroupByQueryPart;
                query += clsSqlQueryBuilder.GetOrderByQueryPart(ColumnNameToOrderBy, SortDirection, true);
            }

            else
            {
                if (ColumnNameToFilterBy == "Applications.ApplicationStatus")
                {
                    if(ValueToFilterBy != "All")
                    ValueToFilterBy = _GetStatusNumericValue(ValueToFilterBy);
                }

                query += clsSqlQueryBuilder.GetFilterQueryPart_ValueCondition(ColumnNameToFilterBy, WildChar);
                query += _GroupByQueryPart;
                query += clsSqlQueryBuilder.GetOrderByQueryPart(ColumnNameToOrderBy, SortDirection, true);
            }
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