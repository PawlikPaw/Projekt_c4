using System;
using System.Collections.Generic;
using Microsoft.Maui.Devices.Sensors;
using System.Text.Json;
using System.Linq;
using Newtonsoft.Json;

namespace Projekt_c4.Models
{
    public class Workout
    {
        public string Id { get; set; } = Guid.NewGuid().ToString(); // Zamiana na String dla Firebase

        public int UserId { get; set; }

        public string Title { get; set; } = string.Empty;
        public DateTime Date { get; set; } = DateTime.Now;
        public double DistanceKm { get; set; }
        public TimeSpan Duration { get; set; }
        public string PaceString { get; set; } = string.Empty;

        public bool IsDownloaded { get; set; } = false;
        public string OriginalAuthor { get; set; } = string.Empty;

        // Kompresja koordynatów GPS do bazy danych (jako zwykły tekst JSON)
        public string RouteJson { get; set; } = string.Empty;

        // "Tymczasowa" właściwość, z której aplikacja pobiera gotowe punkty na mapę
        [JsonIgnore]
        public List<Location> Route
        {
            get
            {
                if (string.IsNullOrEmpty(RouteJson)) return new List<Location>();
                var points = System.Text.Json.JsonSerializer.Deserialize<List<RoutePoint>>(RouteJson);
                return points?.Select(p => new Location(p.Latitude, p.Longitude)).ToList() ?? new List<Location>();
            }
            set
            {
                var points = value.Select(loc => new RoutePoint { Latitude = loc.Latitude, Longitude = loc.Longitude }).ToList();
                RouteJson = System.Text.Json.JsonSerializer.Serialize(points);
            }
        }
    }
}