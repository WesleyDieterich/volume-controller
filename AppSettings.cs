using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;

namespace VolumeController
{
    [DataContract]
    public sealed class AppSettings
    {
        public const string DefaultPassword = "1234";

        [DataMember]
        public int MaxVolume { get; set; }

        [DataMember]
        public int UnlockDurationMinutes { get; set; }

        [DataMember]
        public string PasswordSalt { get; set; }

        [DataMember]
        public string PasswordHash { get; set; }

        [DataMember]
        public bool IsDefaultPassword { get; set; }

        public AppSettings()
        {
            MaxVolume = 50;
            UnlockDurationMinutes = 5;
            PasswordSalt = string.Empty;
            PasswordHash = string.Empty;
            IsDefaultPassword = true;
        }

        private static string SettingsDirectory
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "VolumeController");
            }
        }

        public static string SettingsFilePath
        {
            get { return Path.Combine(SettingsDirectory, "settings.json"); }
        }

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppSettings));
                    using (FileStream stream = File.OpenRead(SettingsFilePath))
                    {
                        AppSettings loaded = serializer.ReadObject(stream) as AppSettings;
                        if (loaded != null)
                        {
                            loaded.MaxVolume = Clamp(loaded.MaxVolume, 0, 100);
                            loaded.UnlockDurationMinutes = Clamp(loaded.UnlockDurationMinutes, 1, 1440);
                            if (string.IsNullOrWhiteSpace(loaded.PasswordSalt) ||
                                string.IsNullOrWhiteSpace(loaded.PasswordHash))
                            {
                                loaded.SetPassword(DefaultPassword, true);
                                loaded.Save();
                            }
                            return loaded;
                        }
                    }
                }
            }
            catch
            {
                // Se o arquivo estiver corrompido, recria com configuracoes padrao.
            }

            AppSettings defaults = new AppSettings();
            defaults.SetPassword(DefaultPassword, true);
            defaults.Save();
            return defaults;
        }

        public void Save()
        {
            Directory.CreateDirectory(SettingsDirectory);
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppSettings));
            using (FileStream stream = File.Create(SettingsFilePath))
            {
                serializer.WriteObject(stream, this);
            }
        }

        public void SetPassword(string plainPassword, bool isDefault)
        {
            byte[] saltBytes = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(saltBytes);
            }

            PasswordSalt = Convert.ToBase64String(saltBytes);
            PasswordHash = ComputeHash(plainPassword, saltBytes);
            IsDefaultPassword = isDefault;
        }

        public bool VerifyPassword(string candidatePassword)
        {
            if (string.IsNullOrEmpty(PasswordSalt) || string.IsNullOrEmpty(PasswordHash))
            {
                return candidatePassword == DefaultPassword;
            }

            try
            {
                byte[] saltBytes = Convert.FromBase64String(PasswordSalt);
                string candidateHash = ComputeHash(candidatePassword, saltBytes);
                return FixedTimeEquals(
                    Encoding.UTF8.GetBytes(candidateHash),
                    Encoding.UTF8.GetBytes(PasswordHash));
            }
            catch
            {
                return false;
            }
        }

        private static string ComputeHash(string password, byte[] saltBytes)
        {
            byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
            byte[] combined = new byte[saltBytes.Length + passwordBytes.Length];
            Buffer.BlockCopy(saltBytes, 0, combined, 0, saltBytes.Length);
            Buffer.BlockCopy(passwordBytes, 0, combined, saltBytes.Length, passwordBytes.Length);

            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(combined);
                return Convert.ToBase64String(hash);
            }
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }

            return diff == 0;
        }

        public static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
