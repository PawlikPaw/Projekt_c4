using System;
using System.IO;
using Microsoft.Maui.Controls;
using Projekt_c4.Services;

namespace Projekt_c4
{
    public partial class App : Application
    {
        // Globalny dostęp do serwisu synchronizacji z chmurą
        public static FirebaseService FirebaseCloud { get; private set; } = null!;

        public App()
        {
            InitializeComponent();
            FirebaseCloud = new FirebaseService();
            MainPage = new AppShell();
        }
    }
}