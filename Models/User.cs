using System;
using System.IO;
using Microsoft.Maui.Controls;
using Newtonsoft.Json;

namespace Projekt_c4.Models
{
    public class User
    {
        public int Id { get; set; }

        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = string.Empty;

        public bool UseBiometrics { get; set; } = false;

        public bool IsPrivate { get; set; } = false;

        public int DailyStepGoal { get; set; } = 10000;

        public string ProfileImagePath { get; set; } = string.Empty;

        [JsonIgnore]
        public string FullName => $"{FirstName} {LastName}".Trim();
        [JsonIgnore]
        public bool HasProfileImage => !string.IsNullOrEmpty(ProfileImagePath);
        [JsonIgnore]
        public bool HasNoProfileImage => string.IsNullOrEmpty(ProfileImagePath);

        [JsonIgnore]
        public ImageSource ProfileImageSource
        {
            get
            {
                if (string.IsNullOrEmpty(ProfileImagePath))
                    return ImageSource.FromFile("default_avatar.png");

                if (ProfileImagePath.Length > 200)
                {
                    try
                    {
                        byte[] imageBytes = Convert.FromBase64String(ProfileImagePath);
                        if (imageBytes.Length > 100)
                        {
                            return ImageSource.FromStream(() => new MemoryStream(imageBytes));
                        }
                    }
                    catch
                    {
                        return ImageSource.FromFile("default_avatar.png");
                    }
                }

                try
                {
                    if (File.Exists(ProfileImagePath))
                    {
                        var fileInfo = new FileInfo(ProfileImagePath);
                        if (fileInfo.Length > 100)
                        {
                            return ImageSource.FromFile(ProfileImagePath);
                        }
                    }
                }
                catch { }

                return ImageSource.FromFile("default_avatar.png");
            }
        }
    }
}