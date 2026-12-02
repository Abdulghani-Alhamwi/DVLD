using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Utility_Library
{
    public class clsLogManager
    {
        public static string EventLogSourceName { get; set; }

        public enum enRegistryKey : byte { Local_Machine = 0, Current_User = 1 }

        private static bool _SetValueInRegistry(string KeyPath, string ValueName, object ValueData, RegistryValueKind ValueKind)
        {
            try
            {
                Registry.SetValue(KeyPath, ValueName, ValueData, ValueKind);
                return true;
            }

            catch (Exception ex)
            {
                EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
            }

            return false;
        }

        private static object _GetValueFromRegistry(string KeyPath, string ValueName, object DefaultValue)
        {
            try
            {
                return Registry.GetValue(KeyPath, ValueName, DefaultValue);
            }

catch (Exception ex)
{
    EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
}

            return DefaultValue;
        }

        /// <summary>
        ///  This method saves an entry to the windows registry.
        /// </summary>
        /// <param name="RegistryKey">The Key</param>
        /// <param name="SubKey">This subkey is under the software subkey, you can choose the overloaded method if you dont wont to save your subkey under the software subkey and provide it with the key path you want</param>
        /// <param name="ValueName"></param>
        /// <param name="ValueData"></param>
        /// <param name="ValueKind">The value type</param>
        /// <returns>true if saving succeeded</returns>
        public static bool SaveValueInWindowsRegistry(enRegistryKey RegistryKey, string SubKey, string ValueName, string ValueData, RegistryValueKind ValueKind)
        {
            string KeyPath = (RegistryKey == enRegistryKey.Local_Machine) ? "HKEY_LOCAL_MACHINE" : "HKEY_CURRENT_USER";
            KeyPath = KeyPath + @"\SOFTWARE\" + SubKey;

            return _SetValueInRegistry(KeyPath, ValueName, ValueData, ValueKind);
        }

        public static bool SaveValueInWindowsRegistry(string KeyPath, string ValueName, object ValueData, RegistryValueKind ValueKind)
        {
            return _SetValueInRegistry(KeyPath, ValueName, ValueData, ValueKind);
        }

        public static object GetValueFromWindowsRegistry(enRegistryKey RegistryKey, string SubKey, string ValueName, object DefaultValue)
        {
            string KeyPath = (RegistryKey == enRegistryKey.Local_Machine) ? "HKEY_LOCAL_MACHINE" : "HKEY_CURRENT_USER";
            KeyPath = KeyPath + @"\SOFTWARE\" + SubKey;

            return _GetValueFromRegistry(KeyPath, ValueName, DefaultValue);
        }

        public static object GetValueFromWindowsRegistry(string KeyPath, string ValueName, object DefaultValue)
        {
            return _GetValueFromRegistry(KeyPath, ValueName, DefaultValue);
        }

        /// <summary>
        ///  This method deletes a value from windows registry.
        /// </summary>
        /// <param name="Hive"></param>
        /// <param name="SubKeyName">here the main sub key after base key is the software subkey and under it is that sub key</param>
        /// <param name="ValueName"></param>
        /// <returns></returns>
        public static bool DeleteValueFromWindowsRegistry(RegistryHive Hive, string SubKeyName, string ValueName)
        {
            if (string.IsNullOrEmpty(SubKeyName.Trim()) || ValueName.Trim() == null)
                return false;

            SubKeyName = @"Software\" + SubKeyName;

            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(Hive, RegistryView.Default))
            using (RegistryKey SubKey = baseKey?.OpenSubKey(SubKeyName, writable: true))
            {
                try
                {
                    if (baseKey == null || SubKey == null)
                        return false;

                    SubKey.DeleteValue(ValueName, true);
                }

                catch (Exception ex)
                {
                    EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    return false;
                }

                return true;
            }
        }

        /// <summary>
        /// Deletes a subkey exists under the software subkey under the provided base key
        /// </summary>
        /// <param name="Hive"></param>
        /// <param name="SubKeyName"></param>
        /// <returns></returns>
        public static bool DeleteSubKeyFromWindowsRegistry(RegistryHive Hive, string SubKeyName)
        {
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(Hive, RegistryView.Default))
            {
                using (RegistryKey SoftwareSubKey = baseKey?.OpenSubKey("Software", writable: true))
                {
                    try
                    {
                        if (baseKey == null || SoftwareSubKey == null)
                            return false;

                        SoftwareSubKey.DeleteSubKey(SubKeyName, true);
                    }

                    catch (Exception ex)
                    {
                        EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                        return false;
                    }

                    return true;
                }
            }
        }

        private static void CreateEventSource(string SourceName, string LogName)
        {
            if (!EventLog.SourceExists(SourceName))
            {
                EventLog.CreateEventSource(SourceName, LogName);
            }
        }

        public static bool CreateEventLogSourceForTheSystem(string SourceName, string LogName)
        {
            string RegistryValueName = "Application Event Source";

            if (GetValueFromWindowsRegistry(enRegistryKey.Local_Machine, SourceName, RegistryValueName, null) == null)
            {
                using (WindowsIdentity CurrentIdentity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal Principal = new WindowsPrincipal(CurrentIdentity);

                    if (Principal.IsInRole(WindowsBuiltInRole.Administrator))
                    {
                        if (SaveValueInWindowsRegistry(enRegistryKey.Local_Machine, SourceName, RegistryValueName, SourceName, RegistryValueKind.String))
                        {
                            CreateEventSource(SourceName, LogName);
                            return true;
                        }

                        else
                        {
                            return false;
                        }
                    }

                    else
                    {
                        ProcessStartInfo StartInfo = new ProcessStartInfo
                        {
                            FileName = Application.ExecutablePath,
                            UseShellExecute = true,
                            Verb = "runas"
                        };

                        try
                        {
                            Process process = Process.Start(StartInfo);
                        }

                        catch (Win32Exception)
                        {
                        }

                        return false;
                    }
                }
            }

            return true;
        }
    }
}