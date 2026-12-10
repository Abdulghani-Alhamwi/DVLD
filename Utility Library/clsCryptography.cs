using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Utility_Library
{
    public class clsCryptography
    {
        public enum CryptographicStringOutputFormat : byte { HexaDecimalUsingBitConverter = 0, Base64String = 1}

        public static string HashDataWithSaltUsingSHA256(string Data, ref byte[] Salt, int IterationsNumber, CryptographicStringOutputFormat OutputStringFormat)
        {
            if (Salt == null)
            {
                Salt = new byte[32];
                
                using (RandomNumberGenerator rn = RandomNumberGenerator.Create())
                {
                    rn.GetBytes(Salt);
                }
            }

            using (Rfc2898DeriveBytes PBKDF2 = new Rfc2898DeriveBytes(Data, Salt, IterationsNumber, HashAlgorithmName.SHA256))
            {
                byte[] HashBytes = PBKDF2.GetBytes(32);

                if (OutputStringFormat == CryptographicStringOutputFormat.Base64String)
                    return Convert.ToBase64String(HashBytes);

                else
                    return BitConverter.ToString(HashBytes).Replace("-", "");
            }
        }

        public static string HashDataWithSaltUsingSHA256(string Data, ref byte[] Salt, CryptographicStringOutputFormat OutputStringFormat)
        {
            return HashDataWithSaltUsingSHA256(Data, ref Salt, 50000, OutputStringFormat);
        }

        public static string HashDataWithSaltUsingSHA256(string Data, ref byte[] Salt)
        {
            return HashDataWithSaltUsingSHA256(Data, ref Salt, CryptographicStringOutputFormat.Base64String);
        }

        public static string HashDataUsingSHA256(string Data, CryptographicStringOutputFormat OutputStringFormat)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] HashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(Data));

                if (OutputStringFormat == CryptographicStringOutputFormat.Base64String)
                    return Convert.ToBase64String(HashBytes);

                else
                    return BitConverter.ToString(HashBytes).Replace("-", "");
            }
        }

        public static string HashDataUsingSHA256(string Data)
        {
            return HashDataUsingSHA256(Data, CryptographicStringOutputFormat.Base64String);
        }

        private static void _GetAppriateEnKeySize(ref byte KeySize)
        {
            if (KeySize > 32 || KeySize > 16)
                KeySize = 32;

            else if (KeySize > 8)
                KeySize = 16;

            else
                KeySize = 8;
        }

        /// <summary>
        /// Generate encryption key for one time and store it in credntial manager using CredentialManager class and reuse the encryption key when you want.
        /// </summary>
        public static byte[] GenerateEncryptionKey(byte KeySize)
        {
            _GetAppriateEnKeySize(ref KeySize);
            byte[] EncryptionKey = new byte[KeySize];

            RandomNumberGenerator rn = RandomNumberGenerator.Create();
            rn.GetBytes(EncryptionKey);
            rn.Dispose();

            return EncryptionKey;
        }

        /// <summary>
        /// Generates a new IV for each encrypted field and each time that field's value is updated, following security best practices.
        /// </summary>
        public static byte[] GenerateNewInitializationVector()
        {
            byte[] IV = new byte[16];

            RandomNumberGenerator rn = RandomNumberGenerator.Create();
            rn.GetBytes(IV);
            rn.Dispose();

            return IV;
        }

        public static class CredentialManager
        {
            private const int Credential_GenericType = 1;
            private const int CredentialLocation_LocalMachine = 2;

            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
            private struct Credential
            {
                public int Flags;
                public int Type;

                public string TargetName;
                public string Comment;

                public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;

                public int CredentialBlobSize;
                public IntPtr CredentialBlob_Ptr;

                public int CredentialPersistLocation;

                public int AttributeCount;
                public IntPtr Attributes;

                public string TargetAlias;
                public string UserName;
            }

            [DllImport("Advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            private static extern bool CredWrite(ref Credential Credential, uint Flags);

            [DllImport("Advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            private static extern bool CredRead(string TargetName, int Type, int Flags, out IntPtr Credential);

            [DllImport("Advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
            private static extern bool CredDelete(string TargetName, int Type, int Flags);

            [DllImport("Advapi32.dll")]
            private static extern void CredFree(IntPtr Credential);

            /// <summary>
            /// Store encryption key securly in windows credintial manager one time and re use in application using GetEncryptionKeyMethod.
            /// </summary>
            public static bool StoreCredential(string TargetName, byte[] CredentialToStore)
            {
                IntPtr CredentialBlob_Ptr = Marshal.AllocCoTaskMem(CredentialToStore.Length);

                Marshal.Copy(CredentialToStore, 0, CredentialBlob_Ptr, CredentialToStore.Length);

                Credential credential = new Credential
                {
                    Type = Credential_GenericType,
                    TargetName = TargetName,
                    CredentialBlobSize = CredentialToStore.Length,
                    CredentialBlob_Ptr = CredentialBlob_Ptr,
                    CredentialPersistLocation = CredentialLocation_LocalMachine
                };

                try
                {
                    if (!CredWrite(ref credential, 0))
                    {
                        throw new Win32Exception(Marshal.GetLastWin32Error());
                    }

                    else
                    {
                        Marshal.FreeCoTaskMem(CredentialBlob_Ptr);
                        return true;
                    }
                }

                catch(Win32Exception ex)
                {
                    EventLog.WriteEntry(clsLogManager.EventLogSourceName, ex.Message, EventLogEntryType.Error);
                    return false;
                }
            }

            public static bool StoreCredential(string TargetName, string Credential)
            {
                byte[] CredentialByteArray = Encoding.UTF8.GetBytes(Credential);
                return StoreCredential(TargetName, CredentialByteArray);
            }

            public static bool GetStoredCredential(string TargetName, out byte[] Credential)
            {
                IntPtr credentialPointer;

                if (!CredRead(TargetName, Credential_GenericType, 0, out credentialPointer))
                {
                    Credential = new byte[] { };
                    return false;
                }

                Credential credential = Marshal.PtrToStructure<Credential>(credentialPointer);

                Credential = new byte[credential.CredentialBlobSize];

                Marshal.Copy(credential.CredentialBlob_Ptr, Credential, 0, credential.CredentialBlobSize);

                CredFree(credentialPointer);

                return true;
            }

            public static string GetStoredCredential(string TargetName)
            {
                if (GetStoredCredential(TargetName, out byte[] StoredCredential))
                {
                    return Encoding.UTF8.GetString(StoredCredential);
                }

                else
                    return null;
            }

            public static bool DeleteStoredCredential(string TargetName)
            {
                return CredDelete(TargetName, Credential_GenericType, 0);
            }
        }

        public static string EncryptString(byte[] EncryptionKey, string StringToEncrypt, out byte[] IV)
        {
            byte[] SendedStringInBytes = Encoding.UTF8.GetBytes(StringToEncrypt);

            Aes aes = Aes.Create();
            aes.Key = EncryptionKey;

            IV = GenerateNewInitializationVector();
            aes.IV = IV;

            ICryptoTransform Encryptor = aes.CreateEncryptor();
            aes.Dispose();

            byte[] EncryptedString = Encryptor.TransformFinalBlock(SendedStringInBytes, 0, SendedStringInBytes.Length);
            Encryptor.Dispose();

            return Convert.ToBase64String(EncryptedString);
        }

        public static string DecryptString(byte[] EncryptionKey, string StringToDecrypt, string IV)
        {
            byte[] EncryptedString = Convert.FromBase64String(StringToDecrypt);

            Aes aes = Aes.Create();
            aes.Key = EncryptionKey;

            byte[] OriginalIV = Convert.FromBase64String(IV);
            aes.IV = OriginalIV;

            ICryptoTransform Decryptor = aes.CreateDecryptor();
            aes.Dispose();

            byte[] DecryptedString = Decryptor.TransformFinalBlock(EncryptedString, 0, EncryptedString.Length);
            Decryptor.Dispose();

            return Encoding.UTF8.GetString(DecryptedString);
        }

        public static void AddEncryptionKeyForTheSystem(string EncryptionKeyName, out byte[] EncryptionKey)
        {
            if (!CredentialManager.GetStoredCredential(EncryptionKeyName, out byte[] SavedEncryptionKey))
            {
                EncryptionKey = GenerateEncryptionKey(16);
                CredentialManager.StoreCredential(EncryptionKeyName, EncryptionKey);
            }
            else
            {
                EncryptionKey = SavedEncryptionKey;
            }
        }

    }
}
