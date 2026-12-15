using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Storage;
using Projekt_c4.ViewModels;
using Projekt_c4.Services;
using Projekt_c4.Views;

namespace Projekt_c4;

public partial class AppShell : Shell
{
    private IDispatcherTimer? _friendCheckTimer;

    public AppShell()
    {
        InitializeComponent();
        StartFriendRequestChecker();
    }

    private void StartFriendRequestChecker()
    {
        _friendCheckTimer = Dispatcher.CreateTimer();
        _friendCheckTimer.Interval = TimeSpan.FromSeconds(8);
        _friendCheckTimer.Tick += async (s, e) => await CheckForNewFriendRequestsAsync();
        _friendCheckTimer.Start();
    }

    private async Task CheckForNewFriendRequestsAsync()
    {
        int myId = MainViewModel.Instance.CurrentUserId;
        if (myId == 0)
        {
            MessagesTab.Title = "Wiadomości";
            return;
        }

        // 1. ZAPROSZENIA DO ZNAJOMYCH
        var pendingRequests = await App.FirebaseCloud.GetPendingRequestsAsync(myId);

        foreach (var req in pendingRequests)
        {
            string notifiedKey = $"NotifiedReq_{req.Id}";
            if (!Preferences.Default.Get(notifiedKey, false))
            {
                Preferences.Default.Set(notifiedKey, true);

                await NotificationService.RequestNotificationPermissionAsync();
                NotificationService.ShowFriendRequestNotification(req.SenderName);

                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    if (Shell.Current?.CurrentPage != null)
                    {
                        bool goToInbox = await Shell.Current.CurrentPage.DisplayAlert(
                            "Nowe zaproszenie 👥",
                            $"{req.SenderName} przesłał Ci zaproszenie do znajomych!",
                            "Otwórz Skrzynkę",
                            "Później"
                        );

                        if (goToInbox)
                        {
                            await Navigation.PushModalAsync(new InboxPage());
                        }
                    }
                });
            }
        }

        // 2. NOWE WIADOMOŚCI CZATOWE OD ZNAJOMYCH
        var friends = await App.FirebaseCloud.GetFriendsAsync(myId);

        foreach (var friend in friends)
        {
            var msgs = await App.FirebaseCloud.GetChatMessagesAsync(myId, friend.Id);
            var lastMsg = msgs.LastOrDefault(m => m.ReceiverId == myId);

            if (lastMsg != null)
            {
                string msgKey = $"NotifiedMsg_{lastMsg.Id}";
                if (!Preferences.Default.Get(msgKey, false))
                {
                    Preferences.Default.Set(msgKey, true);

                    await NotificationService.RequestNotificationPermissionAsync();
                    NotificationService.ShowChatMessageNotification(friend.FullName, lastMsg.Text);

                    MainThread.BeginInvokeOnMainThread(async () =>
                    {
                        if (Shell.Current?.CurrentPage != null)
                        {
                            bool openChat = await Shell.Current.CurrentPage.DisplayAlert(
                                "Nowa wiadomość 💬",
                                $"{friend.FullName}: \"{lastMsg.Text}\"",
                                "Odpowiedz",
                                "Zamknij"
                            );

                            if (openChat)
                            {
                                await Navigation.PushModalAsync(new ChatPage(friend));
                            }
                        }
                    });
                }
            }
        }

        MessagesTab.Title = pendingRequests.Count > 0 ? $"Wiadomości ({pendingRequests.Count})" : "Wiadomości";
    }

    protected override void OnNavigated(ShellNavigatedEventArgs args)
    {
        base.OnNavigated(args);

        // Reset wszystkich ikon na nieaktywne
        RunningTab.Icon = "runinactive.png";
        RoutesTab.Icon = "routesinactive.png";
        SearchTab.Icon = "searchinactive.png";
        MessagesTab.Icon = "icon_chat_inactive.svg";
        ProfileTab.Icon = "profileinactive.png";

        // Ustalanie aktywnej zakładki na podstawie aktualnej ścieżki
        var currentRoute = Shell.Current.CurrentState.Location.OriginalString;

        if (currentRoute.Contains("RunningTab"))
        {
            RunningTab.Icon = "runactive.png";
        }
        else if (currentRoute.Contains("RoutesTab"))
        {
            RoutesTab.Icon = "routesactive.png";
        }
        else if (currentRoute.Contains("SearchTab"))
        {
            SearchTab.Icon = "searchactive.png";
        }
        else if (currentRoute.Contains("MessagesTab"))
        {
            MessagesTab.Icon = "icon_chat_active.svg";
        }
        else if (currentRoute.Contains("ProfileTab") || currentRoute.Contains("MainPage"))
        {
            ProfileTab.Icon = "profileactive.png";
        }
    }
}
