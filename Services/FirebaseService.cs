using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Firebase.Database;
using Firebase.Database.Query;
using Projekt_c4.Models;

namespace Projekt_c4.Services
{
    public class FirebaseService
    {
        // Publiczny, testowy projekt bazy danych Firebase
        private readonly string FirebaseUrl = "https://aplikacja-1ced8-default-rtdb.europe-west1.firebasedatabase.app/";
        private FirebaseClient firebaseClient;

        public FirebaseService()
        {
            firebaseClient = new FirebaseClient(FirebaseUrl);
        }

        // METODA: PUSH - wysyłanie nowo skończonego treningu do chmury (internet)
        public async Task PushWorkoutAsync(Workout workout)
        {
            if (workout == null || workout.UserId == 0) return;

            try
            {
                await firebaseClient
                    .Child("Workouts")
                    .Child(workout.UserId.ToString()) // Sortowanie folderów chmury po ID użytkownika!
                    .Child(workout.Id) // Unikalne ID treningu
                    .PutAsync(workout);
            }
            catch { /* Ignorujemy błędy, by nie crasHować aplikacji gdy jesteś offline (bieg w lesie) */ }
        }

        public async Task DeleteWorkoutAsync(Workout workout)
        {
            if (workout == null || workout.UserId == 0) return;

            try
            {
                await firebaseClient
                    .Child("Workouts")
                    .Child(workout.UserId.ToString())
                    .Child(workout.Id)
                    .DeleteAsync();
            }
            catch { }
        }

        // METODA: PULL - zaciąganie historii biegów danego gracza z chmury po zalogowaniu na nowym telefonie!
        public async Task<List<Workout>> PullWorkoutsAsync(int userId)
        {
            try
            {
                var cloudWorkouts = await firebaseClient
                    .Child("Workouts")
                    .Child(userId.ToString())
                    .OnceAsync<Workout>();

                return cloudWorkouts.Select(item => item.Object).ToList();
            }
            catch
            {
                return new List<Workout>(); // Gdy brak neta - oddaj pustą listę zamiast wywalać
            }
        }

        // --- FUNKCJE UŻYTKOWNIKÓW (FIREBASE) ---
        public async Task<User?> RegisterUserAsync(User user)
        {
            try
            {
                await firebaseClient
                    .Child("Users")
                    .Child(user.Id.ToString())
                    .PutAsync(user);

                return user;
            }
            catch { return null; }
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            try
            {
                var user = await firebaseClient
                    .Child("Users")
                    .Child(id.ToString())
                    .OnceSingleAsync<User>();
                return user;
            }
            catch { return null; }
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            try
            {
                var users = await firebaseClient
                    .Child("Users")
                    .OnceAsync<User>();

                return users.Select(x => x.Object).FirstOrDefault(u => u.Email == email);
            }
            catch { return null; }
        }

        public async Task<User?> LoginUserAsync(string email, string password)
        {
            try
            {
                var users = await firebaseClient
                    .Child("Users")
                    .OnceAsync<User>();

                return users.Select(x => x.Object).FirstOrDefault(u => u.Email == email && u.PasswordHash == password);
            }
            catch { return null; }
        }

        public async Task UpdateUserAsync(User user)
        {
            try
            {
                await firebaseClient
                    .Child("Users")
                    .Child(user.Id.ToString())
                    .PutAsync(user);
            }
            catch { }
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            try
            {
                var users = await firebaseClient
                    .Child("Users")
                    .OnceAsync<User>();

                return users.Select(x => x.Object).ToList();
            }
            catch { return new List<User>(); }
        }

        public async Task DeleteUserAsync(int userId)
        {
            try
            {
                await firebaseClient
                    .Child("Users")
                    .Child(userId.ToString())
                    .DeleteAsync();
            }
            catch { }
        }

        public async Task DeleteUserWorkoutsAsync(int userId)
        {
            try
            {
                await firebaseClient
                    .Child("Workouts")
                    .Child(userId.ToString())
                    .DeleteAsync();
            }
            catch { }
        }

        // --- FUNKCJE ZNAJOMYCH (ZAPROSZENIA) ---
        public async Task SendFriendRequestAsync(FriendRequest request)
        {
            try
            {
                await firebaseClient
                    .Child("FriendRequests")
                    .Child(request.Id)
                    .PutAsync(request);
            }
            catch { }
        }

        public async Task<List<FriendRequest>> GetPendingRequestsAsync(int receiverId)
        {
            try
            {
                var reqs = await firebaseClient
                    .Child("FriendRequests")
                    .OnceAsync<FriendRequest>();

                return reqs.Select(x => x.Object)
                           .Where(r => r.ReceiverId == receiverId && r.Status == "Pending")
                           .ToList();
            }
            catch { return new List<FriendRequest>(); }
        }

        public async Task UpdateFriendRequestAsync(FriendRequest request)
        {
            try
            {
                await firebaseClient
                    .Child("FriendRequests")
                    .Child(request.Id)
                    .PutAsync(request);
            }
            catch { }
        }

        public async Task<List<FriendRequest>> GetAllFriendRequestsForUserAsync(int userId)
        {
            try
            {
                var reqs = await firebaseClient
                    .Child("FriendRequests")
                    .OnceAsync<FriendRequest>();

                return reqs.Select(x => x.Object)
                           .Where(r => r.SenderId == userId || r.ReceiverId == userId)
                           .ToList();
            }
            catch { return new List<FriendRequest>(); }
        }

        public async Task<List<User>> GetFriendsAsync(int myUserId)
        {
            try
            {
                var reqs = await firebaseClient
                    .Child("FriendRequests")
                    .OnceAsync<FriendRequest>();

                var accepted = reqs.Select(x => x.Object)
                                   .Where(r => r.Status == "Accepted" && (r.SenderId == myUserId || r.ReceiverId == myUserId))
                                   .ToList();

                var friendIds = accepted.Select(r => r.SenderId == myUserId ? r.ReceiverId : r.SenderId).Distinct().ToList();

                var allUsers = await GetAllUsersAsync();
                return allUsers.Where(u => friendIds.Contains(u.Id)).ToList();
            }
            catch { return new List<User>(); }
        }

        // --- FUNKCJE CZATU / WIADOMOŚCI ---
        private string GetChatRoomId(int user1Id, int user2Id)
        {
            return user1Id < user2Id ? $"{user1Id}_{user2Id}" : $"{user2Id}_{user1Id}";
        }

        public async Task SendChatMessageAsync(ChatMessage message)
        {
            try
            {
                string roomId = GetChatRoomId(message.SenderId, message.ReceiverId);
                await firebaseClient
                    .Child("Chats")
                    .Child(roomId)
                    .Child(message.Id)
                    .PutAsync(message);
            }
            catch { }
        }

        public async Task<List<ChatMessage>> GetChatMessagesAsync(int user1Id, int user2Id)
        {
            try
            {
                string roomId = GetChatRoomId(user1Id, user2Id);
                var messages = await firebaseClient
                    .Child("Chats")
                    .Child(roomId)
                    .OnceAsync<ChatMessage>();

                return messages.Select(m => m.Object)
                               .OrderBy(m => m.Timestamp)
                               .ToList();
            }
            catch { return new List<ChatMessage>(); }
        }

        public async Task RemoveFriendshipAsync(int user1Id, int user2Id)
        {
            try
            {
                var reqs = await firebaseClient
                    .Child("FriendRequests")
                    .OnceAsync<FriendRequest>();

                var matches = reqs.Where(r =>
                    (r.Object.SenderId == user1Id && r.Object.ReceiverId == user2Id) ||
                    (r.Object.SenderId == user2Id && r.Object.ReceiverId == user1Id));

                foreach (var match in matches)
                {
                    await firebaseClient
                        .Child("FriendRequests")
                        .Child(match.Key)
                        .DeleteAsync();
                }
            }
            catch { }
        }

        public async Task DeleteChatRoomAsync(int user1Id, int user2Id)
        {
            try
            {
                string roomId = GetChatRoomId(user1Id, user2Id);
                await firebaseClient
                    .Child("Chats")
                    .Child(roomId)
                    .DeleteAsync();
            }
            catch { }
        }
    }
}