using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using Utility_Library;

namespace DVLDDataAccessLayer
{
    public class clsTestTypeData
    {
        private static readonly string _PrimaryKeyColumnName = "TestTypeID";

        private enum _enUpdatableColumns : byte
        {
            TestTypeTitle, TestTypeDescription, TestTypeFees
        }

        public class clsOldTestTypeData
        {
            public string TestTypeTitle;
            public string TestTypeDescription;
            public float TestTypeFees;

            public clsOldTestTypeData(string OldTestTypeTitle,string OldTestTypeDescription,
            float OldTestTypeFees)
            {
                this.TestTypeTitle = OldTestTypeTitle;
                this.TestTypeDescription = OldTestTypeDescription;
                this.TestTypeFees = OldTestTypeFees;
            }
        }

        public static DataTable GetTestTypes()
        {
            DataTable dtTestTypes = null;
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {

                string query = "SELECT * FROM TestTypes_View";

                using (SqlCommand command = new SqlCommand(query, connection))
                {

                    try
                    {
                        connection.Open();
                        using (SqlDataReader reader = command.ExecuteReader())
                        {

                            if (reader.HasRows)
                            {
                                dtTestTypes = new DataTable();
                                dtTestTypes.Load(reader);
                            }
                        }
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return dtTestTypes;
        }

        private static void _ResetChangedOldValues(string TestTypeTitle, string TestTypeDescription, float TestTypeFees, clsOldTestTypeData OldTestTypeData)
        {
            if (TestTypeTitle != OldTestTypeData.TestTypeTitle)
                OldTestTypeData.TestTypeTitle = null;

            if (TestTypeDescription != OldTestTypeData.TestTypeDescription)
                OldTestTypeData.TestTypeDescription = null;

            if (TestTypeFees != OldTestTypeData.TestTypeFees)
                OldTestTypeData.TestTypeFees = -1;
        }

        private static string _GetColumnValueSetPartForUpdate(_enUpdatableColumns UpdatableColumn)
        {
            switch(UpdatableColumn)
            {
                case _enUpdatableColumns.TestTypeTitle:
                    return " TestTypeTitle = @Title";

                case _enUpdatableColumns.TestTypeDescription:
                    return " TestTypeDescription = @Description";

                case _enUpdatableColumns.TestTypeFees:
                    return " TestTypeFees = @Fees";
            }

            return null;
        }

        private static string _GetUpdateQuery(string TestTypeTitle, string TestTypeDescription, float TestTypeFees, clsOldTestTypeData OldTestTypeData,bool HasOldDataChangedFully)
        {
            string query = "UPDATE TestTypes SET";

            if (!HasOldDataChangedFully)
            {
                if (TestTypeTitle != OldTestTypeData.TestTypeTitle)
                {
                    query += _GetColumnValueSetPartForUpdate(_enUpdatableColumns.TestTypeTitle);

                    if (TestTypeDescription != OldTestTypeData.TestTypeDescription)
                        query += "," + _GetColumnValueSetPartForUpdate(_enUpdatableColumns.TestTypeDescription);

                    if (TestTypeFees != OldTestTypeData.TestTypeFees)
                        query += "," + _GetColumnValueSetPartForUpdate(_enUpdatableColumns.TestTypeFees);
                }

                else if (TestTypeDescription != OldTestTypeData.TestTypeDescription)
                {
                    if (TestTypeDescription != OldTestTypeData.TestTypeDescription)
                        query += _GetColumnValueSetPartForUpdate(_enUpdatableColumns.TestTypeDescription);

                    if (TestTypeFees != OldTestTypeData.TestTypeFees)
                        query += "," + _GetColumnValueSetPartForUpdate(_enUpdatableColumns.TestTypeFees);
                }

                else
                    query += _GetColumnValueSetPartForUpdate(_enUpdatableColumns.TestTypeFees);

            }

            else
                query += @" TestTypeTitle = @Title, TestTypeDescription = @Description, TestTypeFees = @Fees";

            query += $" WHERE {_PrimaryKeyColumnName} = @TestTypeID";

            _ResetChangedOldValues(TestTypeTitle, TestTypeDescription, TestTypeFees, OldTestTypeData);

            return query;
        }

        public static bool UpdateTestType(int TestTypeID,string TestTypeTitle,string TestTypeDescription, float TestTypeFees, clsOldTestTypeData OldTestTypeData,bool HasOldDataChangedFully)
        {
            byte AffectedRows = 0;

            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {

                string query = _GetUpdateQuery(TestTypeTitle, TestTypeDescription, TestTypeFees, OldTestTypeData, HasOldDataChangedFully);

                using (SqlCommand command = new SqlCommand(query, connection))
                {

                    command.Parameters.AddWithValue("@TestTypeID", TestTypeID);

                    if (OldTestTypeData.TestTypeTitle == null)
                        command.Parameters.AddWithValue("@Title", TestTypeTitle);

                    if (OldTestTypeData.TestTypeDescription == null)
                        command.Parameters.AddWithValue("@Description", TestTypeDescription);

                    if (OldTestTypeData.TestTypeFees == -1)
                        command.Parameters.AddWithValue("@Fees", TestTypeFees);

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

        public static float GetTestTypeFees(byte TestTypeID)
        {
            using (SqlConnection connection = new SqlConnection(clsDataAccessSettings.ConnectionString))
            {
                string query = $@"SELECT TestTypeFees FROM TestTypes WHERE {_PrimaryKeyColumnName} = @TestTypeId";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@TestTypeID", TestTypeID);

                    try
                    {
                        connection.Open();

                        object result = command.ExecuteScalar();

                        if (result != null)
                            return Convert.ToSingle(result);
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    }
                }
            }

            return -1;
        }

    }
}