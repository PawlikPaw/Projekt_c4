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
                    return ImageSource.FromFile("profileinactive.png");

                // Obrazki Base64 mają > 500 znaków i nie zaczynają się od ścieżki plików "/"
                if (ProfileImagePath.Length > 500 && !ProfileImagePath.StartsWith("/"))
                {
                    try
                    {
                        byte[] imageBytes = Convert.FromBase64String(ProfileImagePath);
                        return ImageSource.FromStream(() => new MemoryStream(imageBytes));
                    }
                    catch
                    {
                        return ImageSource.FromFile("profileinactive.png");
                    }
                }

                // Stare lokalne ścieżki z telefonów ignorujemy na rzecz domyślnego awatara
                return ImageSource.FromFile("profileinactive.png");
            }
        }
    }
}