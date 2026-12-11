using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Utility_Library
{
    public class clsCryptography
    {
        public enum CryptographicStringOutputFormat : byte { HexaDecimalUsingBitConverter = 0, Base64String = 1}

        /// <summary>
        /// Hash data with salt using SHA-256
        /// </summary>
        /// <param name="Data"></param>
        /// <param name="Salt"></param>
        /// <param name="IterationsNumber">The iteration number that is used to compute a hash, when you have same input and want to compute hash then you have to send the same iteration number to have identical hash value for the one that you have compute previously for that same input with same salt</param>
        /// <param name="OutputStringFormat">The string format depends on you whether you choose base 64 string and you will have an output string length of 44 characters or if you choose HexaDecimalString format then you will have upper case output string its length 64 characters.</param>
        /// <returns>a string contains the hash with salt result.</returns>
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

        /// <summary>
        /// Hash data with salt using SHA-256
        /// </summary>
        /// <param name="Data"></param>
        /// <param name="Salt"></param>
        /// <param name="OutputStringFormat">The string format depends on you whether you choose base 64 string and you will have an output string length of 44 characters or if you choose HexaDecimalString format then you will have upper case output string its length 64 characters.</param>
        /// <returns>a string contains the hash with salt result, the default iterations number is 50000.</returns>
        public static string HashDataWithSaltUsingSHA256(string Data, ref byte[] Salt, CryptographicStringOutputFormat OutputStringFormat)
        {
            return HashDataWithSaltUsingSHA256(Data, ref Salt, 50000, OutputStringFormat);
        }

        /// <summary>
        /// Hash data with salt using SHA-256
        /// </summary>
        /// <param name="Data"></param>
        /// <param name="Salt"></param>
        /// <returns>a string contains the hash with salt result and the output string format will be base64 string therefore you will have an output string length of 44 characters.</returns>
        public static string HashDataWithSaltUsingSHA256(string Data, ref byte[] Salt)
        {
            return HashDataWithSaltUsingSHA256(Data, ref Salt, CryptographicStringOutputFormat.Base64String);
        }

        /// <summary>
        /// Hash data using SHA-256
        /// </summary>
        /// <param name="Data"></param>
        /// <param name="OutputStringFormat">The string format depends on you whether you choose base 64 string and you will have an output string length of 44 characters or if you choose HexaDecimalString format then you will have upper case output string its length 64 characters.</param>
        /// <returns>a string contains the hash and the string format is based on the string format you choose.</returns>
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

        /// <summary>
        /// Hash data using SHA-256
        /// </summary>
        /// <param name="Data"></param>
        /// <returns>a string contains the hash and the output string format will be base64 string therefore you will have an output string length of 44 characters.</returns>
        public static string HashDataUsingSHA256(string Data)
        {
            return HashDataUsingSHA256(Data, CryptographicStringOutputFormat.Base64String);
        }
        
        public enum enAESKeySize : byte { Base128Bit = 0, Base192Bit = 1, Base256Bit = 2}
        private static byte _GetAppriateAESKeySize(enAESKeySize KeySize)
        {
            if(KeySize == enAESKeySize.Base128Bit)
                return 16;

            else if (KeySize == enAESKeySize.Base192Bit)
                return 24;

            else
                return 32;
        }

        /// <summary>
        /// Generate encryption key for one time and store it in credntial manager using CredentialManager class and reuse the encryption key when you want.
        /// </summary>
        public static byte[] GenerateEncryptionKey(enAESKeySize Size)
        {
            byte KeySize = _GetAppriateAESKeySize(Size);

            byte[] EncryptionKey = new byte[KeySize];

            using (RandomNumberGenerator rn = RandomNumberGenerator.Create())
            {
                rn.GetBytes(EncryptionKey);

                return EncryptionKey;
            }
        }

        /// <summary>
        /// Generates a new IV for each encrypted field and each time that field's value is updated, following security best practices.
        /// </summary>
        public static byte[] GenerateNewInitializationVector()
        {
            byte[] IV = new byte[16];

            using (RandomNumberGenerator rn = RandomNumberGenerator.Create())
            {
                rn.GetBytes(IV);
                return IV;
            }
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
                    Marshal.FreeCoTaskMem(CredentialBlob_Ptr);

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

        public static string EncryptString(byte[] EncryptionKey, string PlainText, out byte[] IV)
        {
            byte[] SendedStringInBytes = Encoding.UTF8.GetBytes(PlainText);

            using (Aes aes = Aes.Create())
            {
                aes.Key = EncryptionKey;

                IV = GenerateNewInitializationVector();
                aes.IV = IV;

                using (ICryptoTransform Encryptor = aes.CreateEncryptor())
                {
                    using (MemoryStream msEncrypt = new MemoryStream())
                    {
                        using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, Encryptor, CryptoStreamMode.Write))
                        {
                            using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
                            {
                                swEncrypt.Write(PlainText);

                                return Convert.ToBase64String(msEncrypt.ToArray());
                            }
                        }
                    }
                }
            }
        }

        public static string DecryptString(byte[] EncryptionKey, string CipherText, string IV)
        {
            byte[] EncryptedString = Convert.FromBase64String(CipherText);

            using (Aes aes = Aes.Create())
            {
                aes.Key = EncryptionKey;

                byte[] OriginalIV = Convert.FromBase64String(IV);
                aes.IV = OriginalIV;

                using (ICryptoTransform Decryptor = aes.CreateDecryptor())
                {
                    using (MemoryStream msDecrypt = new MemoryStream(Convert.FromBase64String(CipherText)))
                    {
                        using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, Decryptor, CryptoStreamMode.Read))
                        {
                            using (StreamReader srDecrypt = new StreamReader(csDecrypt))
                            {
                                return srDecrypt.ReadToEnd();
                            }
                        }
                    }
                }
            }
        }

        public static void AddEncryptionKeyForTheSystem(string EncryptionKeyName, out byte[] EncryptionKey, enAESKeySize KeySize = enAESKeySize.Base128Bit)
        {
            if (!CredentialManager.GetStoredCredential(EncryptionKeyName, out byte[] SavedEncryptionKey))
            {
                EncryptionKey = GenerateEncryptionKey(KeySize);
                CredentialManager.StoreCredential(EncryptionKeyName, EncryptionKey);
            }
            else
            {
                EncryptionKey = SavedEncryptionKey;
            }
        }

    }
}
