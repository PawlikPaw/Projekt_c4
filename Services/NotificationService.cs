using System;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;

#if ANDROID
using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
#endif

namespace Projekt_c4.Services
{
    public static class NotificationService
    {
        public static async Task RequestNotificationPermissionAsync()
        {
            try
            {
                if (OperatingSystem.IsAndroidVersionAtLeast(33))
                {
                    var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
                    if (status != PermissionStatus.Granted)
                    {
                        await Permissions.RequestAsync<Permissions.PostNotifications>();
                    }
                }
            }
            catch { }
        }

        public static void ShowFriendRequestNotification(string senderName)
        {
            string title = "Nowe zaproszenie do znajomych! 👥";
            string message = $"{senderName} chce zostać Twoim znajomym. Sprawdź Skrzynkę!";

#if ANDROID
            try
            {
                var context = Android.App.Application.Context;
                var channelId = "runnner_friend_requests";

                var notificationManager = context.GetSystemService(Context.NotificationService) as NotificationManager;

                if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
                {
                    var channel = new NotificationChannel(channelId, "Zaproszenia do znajomych", NotificationImportance.High)
                    {
                        Description = "Powiadomienia o nowych zaproszeniach od innych biegaczy"
                    };
                    notificationManager?.CreateNotificationChannel(channel);
                }

                var intent = new Intent(context, typeof(Projekt_c4.MainActivity));
                intent.AddFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
                var pendingIntent = PendingIntent.GetActivity(context, 0, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

                var builder = new NotificationCompat.Builder(context, channelId)
                    .SetSmallIcon(Microsoft.Maui.Resource.Drawable.dotnet_bot)
                    .SetContentTitle(title)
                    .SetContentText(message)
                    .SetAutoCancel(true)
                    .SetPriority(NotificationCompat.PriorityHigh)
                    .SetDefaults((int)NotificationDefaults.All)
                    .SetContentIntent(pendingIntent);

                int notificationId = (int)(DateTime.Now.Ticks % int.MaxValue);
                notificationManager?.Notify(notificationId, builder.Build());
            }
            catch { }
#endif
        }

        public static void ShowChatMessageNotification(string senderName, string messageText)
        {
            string title = $"Nowa wiadomość od: {senderName} 💬";
            string message = $"\"{messageText}\"";

#if ANDROID
            try
            {
                var context = Android.App.Application.Context;
                var channelId = "runnner_chat_messages";

                var notificationManager = context.GetSystemService(Context.NotificationService) as NotificationManager;

                if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
                {
                    var channel = new NotificationChannel(channelId, "Wiadomości czatu", NotificationImportance.High)
                    {
                        Description = "Powiadomienia o nowych wiadomościach od znajomych"
                    };
                    notificationManager?.CreateNotificationChannel(channel);
                }

                var intent = new Intent(context, typeof(Projekt_c4.MainActivity));
                intent.AddFlags(ActivityFlags.ClearTop | ActivityFlags.SingleTop);
                var pendingIntent = PendingIntent.GetActivity(context, 0, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

                var builder = new NotificationCompat.Builder(context, channelId)
                    .SetSmallIcon(Microsoft.Maui.Resource.Drawable.dotnet_bot)
                    .SetContentTitle(title)
                    .SetContentText(message)
                    .SetAutoCancel(true)
                    .SetPriority(NotificationCompat.PriorityHigh)
                    .SetDefaults((int)NotificationDefaults.All)
                    .SetContentIntent(pendingIntent);

                int notificationId = (int)(DateTime.Now.Ticks % int.MaxValue);
                notificationManager?.Notify(notificationId, builder.Build());
            }
            catch { }
#endif
        }
    }
}
