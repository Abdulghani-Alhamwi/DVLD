using System;
using System.Configuration;
using System.Diagnostics;

namespace Utility_Library
{
    public class clsConfigurationManager
    {
        public enum enProtectionProvider : byte { DPAPI_DataProtectionConfigurationProvider = 0, RsaProtectedConfigurationProvider = 1 };

        /// <summary>
        /// This method is to encrypt a section physically in the configuration file that is used in runtime.
        /// </summary>
        
        public static bool EncryptSectionInAppConfigFile(ConfigurationUserLevel Level, string SectionName, enProtectionProvider Provider)
        {
            if (string.IsNullOrEmpty(SectionName?.Trim()))
                return false;

            try
            {
                Configuration Config = ConfigurationManager.OpenExeConfiguration(Level);

                ConfigurationSection Section = Config?.GetSection(SectionName);

                if (Section != null)
                {
                    if (Section.SectionInformation.IsProtected)
                        return true;

                    string ProtectionProvider = (Provider == enProtectionProvider.DPAPI_DataProtectionConfigurationProvider) ? "DataProtectionConfigurationProvider" : "RsaProtectedConfigurationProvider";

                    Section.SectionInformation.ProtectSection(ProtectionProvider);

                    Config.Save(ConfigurationSaveMode.Minimal);
                    ConfigurationManager.RefreshSection(SectionName);

                    return true;
                }

                else
                    return false;
            }

            catch(Exception ex)
            {
                EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                return false;
            }
        }

        /// <summary>
        /// This method is to decrypt a section physically in the configuration file that is used in runtime.
        /// </summary>
        public static bool DecryptSectionInAppConfigFile(ConfigurationUserLevel Level, string SectionName)
        {
            if (string.IsNullOrEmpty(SectionName.Trim()))
                return false;

            Configuration Config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);

            ConfigurationSection Section = Config?.GetSection(SectionName);

            if (Section != null)
            {
                if (!Section.SectionInformation.IsProtected)
                    return true;

                Section.SectionInformation.UnprotectSection();

                Config.Save(ConfigurationSaveMode.Minimal);

                ConfigurationManager.RefreshSection(SectionName);

                return true;
            }

            else
                return false;
        }
    }
}