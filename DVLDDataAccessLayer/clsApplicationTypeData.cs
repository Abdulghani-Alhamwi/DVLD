using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using Utility_Library;

namespace DVLDDataAccessLayer
{
    public class clsApplicationTypeData
    {
        private static readonly string _PrimaryKeyColumnName = "ApplicationTypeID";

        private enum _enUpdatableColumns : byte { ApplicationTypeTitle, ApplicationTypeFees }

        public class clsOldApplicationTypeData
        {
            public string ApplicationTypeTitle;
            public float ApplicationTypeFees;

            public clsOldApplicationTypeData(string ApplicationTypeTitle, float ApplicationTypeFees)
            {
                this.ApplicationTypeTitle = ApplicationTypeTitle;
                this.ApplicationTypeFees = ApplicationTypeFees;
            }
        }

        public static DataTable GetApplicationTypes()
        {
            DataTable dtApplicationTypes = null;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = "SELECT * FROM ApplicationTypes_View";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    try
                    {
                        connection.Open();
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.HasRows)
                            {
                                dtApplicationTypes = new DataTable();
                                dtApplicationTypes.Load(reader);
                            }
                        }
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return dtApplicationTypes;
        }

        private static void _ResetChangedOldValues(string ApplicationTypeTitle, float ApplicationTypeFees, clsOldApplicationTypeData OldApplicationTypeData)
        {
            if (ApplicationTypeTitle != OldApplicationTypeData.ApplicationTypeTitle)
                OldApplicationTypeData.ApplicationTypeTitle = null;

            if (ApplicationTypeFees != OldApplicationTypeData.ApplicationTypeFees)
                OldApplicationTypeData.ApplicationTypeFees = -1;
        }

        private static string _GetColumnValueSetPartForUpdate(_enUpdatableColumns UpdatableColumn)
        {
            switch (UpdatableColumn)
            {
                case _enUpdatableColumns.ApplicationTypeTitle:
                    return " ApplicationTypeTitle = @Title";

                case _enUpdatableColumns.ApplicationTypeFees:
                    return " ApplicationFees = @Fees";
            }

            return null;
        }

        private static string _GetUpdateQuery(string ApplicationTypeTitle, float ApplicationTypeFees, clsOldApplicationTypeData OldApplicationTypeData, bool HasOldDataChangedFully)
        {
            string query = "UPDATE ApplicationTypes SET";

            if (!HasOldDataChangedFully)
            {
                if (ApplicationTypeTitle != OldApplicationTypeData.ApplicationTypeTitle)
                {
                    query += _GetColumnValueSetPartForUpdate(_enUpdatableColumns.ApplicationTypeTitle);
                }

                else
                {
                    query += _GetColumnValueSetPartForUpdate(_enUpdatableColumns.ApplicationTypeFees);
                }

            }

            else
                query += @" ApplicationTypeTitle = @Title, ApplicationFees = @Fees";

            query += $" WHERE {_PrimaryKeyColumnName} = @ID";

            _ResetChangedOldValues(ApplicationTypeTitle, ApplicationTypeFees, OldApplicationTypeData);

            return query;
        }

        public static bool UpdateApplicationType(byte ApplicationTypeID, string ApplicationTypeTitle, float ApplicationTypeFees, clsOldApplicationTypeData OldApplicationTypeData, bool HasOldDataChangedFully)
        {
            byte AffectedRows = 0;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = _GetUpdateQuery(ApplicationTypeTitle, ApplicationTypeFees, OldApplicationTypeData, HasOldDataChangedFully);

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ID", ApplicationTypeID);

                    if (OldApplicationTypeData.ApplicationTypeTitle == null)
                        command.Parameters.AddWithValue("@Title", ApplicationTypeTitle);

                    if (OldApplicationTypeData.ApplicationTypeFees == -1)
                        command.Parameters.AddWithValue("@Fees", ApplicationTypeFees);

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

        public static float GetApplicationTypeFees(byte ApplicationTypeID)
        {
            float ApplicationTypeFees = -1;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT ApplicationFees FROM ApplicationTypes
                              WHERE {_PrimaryKeyColumnName} = @ApplicationTypeID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationTypeID", ApplicationTypeID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                            ApplicationTypeFees = Convert.ToSingle(result);

                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return ApplicationTypeFees;
        }

        public static string GetApplicationTypeTitle(byte ApplicationTypeID)
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT ApplicationTypeTitle FROM ApplicationTypes
                              WHERE {_PrimaryKeyColumnName} = @ApplicationTypeID";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ApplicationTypeID", ApplicationTypeID);

                    try
                    {
                        connection.Open();
                        object result = command.ExecuteScalar();

                        if (result != null)
                            return result.ToString();
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return null;
        }
    }
}