using System;
using System.Data.SqlClient;
using System.Diagnostics;
using Utility_Library;

namespace DVLDDataAccessLayer
{
    public class clsApplicationData
    {
        private static string _PrimaryKeyColumnName = "ApplicationID";

        private enum _enUpdatableColumns : byte { ApplicantPersonID, ApplicationStatus, LastStatusDate }

        public class clsOldApplicationData
        {
            public int ApplicantPersonID;
            public byte ApplicationStatus;

            public clsOldApplicationData(int ApplicantPersonID, byte ApplicationStatus)
            {
                this.ApplicantPersonID = ApplicantPersonID;
                this.ApplicationStatus = ApplicationStatus;
        }
        }

        public static int AddApplication(int ApplicantPersonID, DateTime ApplicationDate, int ApplicationTypeID, short ApplicationStatus, DateTime LastStatusDate, float PaidApplicationFees, int CreatedByUserID)
        {
            int ApplicationID = -1;
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = @"INSERT INTO Applications VALUES (@ApplicantPersonID, @ApplicationDate, @ApplicationTypeID,
                             @ApplicationStatus,@LastStatusDate,@PaidApplicationFees,@CreatedByUserID);
                             SELECT SCOPE_IDENTITY();";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ApplicantPersonID", ApplicantPersonID);
                    command.Parameters.AddWithValue("@ApplicationDate", ApplicationDate);
                    command.Parameters.AddWithValue("@ApplicationTypeID", ApplicationTypeID);
                    command.Parameters.AddWithValue("@ApplicationStatus", ApplicationStatus);
                    command.Parameters.AddWithValue("@LastStatusDate", LastStatusDate);
                    command.Parameters.AddWithValue("@PaidApplicationFees", PaidApplicationFees);
                    command.Parameters.AddWithValue("@CreatedByUserID", CreatedByUserID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                            ApplicationID = Convert.ToInt32(result);
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return ApplicationID;
        }

        private static void _ResetChangedOldValues(int ApplicantPersonID, byte ApplicationStatus, DateTime LastStatusDate,clsOldApplicationData oldApplicationData)
        {
            if (ApplicantPersonID != oldApplicationData.ApplicantPersonID)
                oldApplicationData.ApplicantPersonID = -1;

            if (ApplicationStatus != oldApplicationData.ApplicationStatus)
            {
                oldApplicationData.ApplicationStatus = 0;
            }
        }

        private static string _GetColumnValueSetPartForUpdate(_enUpdatableColumns UpdatableColumn)
        {
            switch (UpdatableColumn)
            {
                case _enUpdatableColumns.ApplicantPersonID:
                    return " ApplicantPersonID = @ApplicantPersonID";

                case _enUpdatableColumns.ApplicationStatus:
                    return " ApplicationStatus = @Status";

                case _enUpdatableColumns.LastStatusDate:
                    return ",LastStatusDate = @LastStatusDate";
            }

            return null;
        }

        private static string _GetUpdateQuery(int ApplicantPersonID, byte ApplicationStatus, DateTime LastStatusDate, clsOldApplicationData OldApplicationData)
        {
            string query = "UPDATE Applications SET";

                if (ApplicantPersonID != OldApplicationData.ApplicantPersonID)
                {
                    query += _GetColumnValueSetPartForUpdate(_enUpdatableColumns.ApplicantPersonID);
                }

                else
                {
                    query += _GetColumnValueSetPartForUpdate(_enUpdatableColumns.ApplicationStatus)
                           + _GetColumnValueSetPartForUpdate(_enUpdatableColumns.LastStatusDate);
                }

            query += $" WHERE {_PrimaryKeyColumnName} = @ApplicationID";

            _ResetChangedOldValues(ApplicantPersonID, ApplicationStatus, LastStatusDate, OldApplicationData);

            return query;
        }

        public static bool UpdateApplication(int ApplicationID, int ApplicantPersonID, byte ApplicationStatus, DateTime LastStatusDate, clsOldApplicationData OldApplicationData)
        {
            byte AffectedRows = 0;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = _GetUpdateQuery(ApplicantPersonID, ApplicationStatus, LastStatusDate, OldApplicationData);

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);

                    if (OldApplicationData.ApplicantPersonID == -1)
                        command.Parameters.AddWithValue("@ApplicantPersonID", ApplicantPersonID);

                    if (OldApplicationData.ApplicationStatus == 0)
                    {
                        command.Parameters.AddWithValue("@Status", ApplicationStatus);
                        command.Parameters.AddWithValue("@LastStatusDate", LastStatusDate);
                    }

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

        public static bool Find(int ApplicationID, ref int ApplicantPersonID, ref DateTime ApplicationDate, ref byte ApplicationTypeID, ref byte ApplicationStatus, ref DateTime LastStatusDate, ref float PaidApplicationFees, ref int CreatedByUserID)
        {
            bool IsFound = false;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT * FROM Applications WHERE {_PrimaryKeyColumnName} = @ApplicationID";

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
                                ApplicantPersonID = (int)reader["ApplicantPersonID"];
                                ApplicationDate = (DateTime)reader["ApplicationDate"];
                                ApplicationTypeID = Convert.ToByte(reader["ApplicationTypeID"]);
                                ApplicationStatus = Convert.ToByte(reader["ApplicationStatus"]);
                                LastStatusDate = (DateTime)reader["LastStatusDate"];
                                PaidApplicationFees = Convert.ToSingle(reader["PaidFees"]);
                                CreatedByUserID = (int)reader["CreatedByUserID"];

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

        public static bool DeleteApplication(int ApplicationID)
        {
            byte AffectedRows = 0;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"DELETE FROM Applications WHERE {_PrimaryKeyColumnName} = @ApplicationID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);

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

        public static bool ChangeApplicationStatus(int ApplicationID, byte TheNewStatus)
        {
            byte AffectedRows = 0;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"UPDATE Applications SET ApplicationStatus = @TheNewStatus, LastStatusDate = @LastStatusDate
                             WHERE {_PrimaryKeyColumnName} = @ApplicationID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@TheNewStatus", TheNewStatus);
                    command.Parameters.AddWithValue("@LastStatusDate", DateTime.Now);
                    command.Parameters.AddWithValue("@ApplicationID", ApplicationID);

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
    }
}