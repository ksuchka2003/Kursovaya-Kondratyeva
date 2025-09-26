using ArtGallery.Data.Models;
using System;
using System.IO;
using System.Windows.Media.Imaging;

namespace ArtGallery.Data
{
    public static class Application
    {
        public static User CurrentUser { get; set; }

        public static bool IsUserLoggedIn => CurrentUser != null;

        public static BitmapImage CurrentUserAvatar { get; private set; }

        public static void Logout()
        {
            CurrentUser = null;
            CurrentUserAvatar = null;
        }

        public static void LoadUserAvatar()
        {
            // Если пользователь не авторизован, устанавливаем аватар по умолчанию
            if (CurrentUser == null)
            {
                SetDefaultAvatar();
                return;
            }

            // Если у пользователя есть фото, пытаемся загрузить его
            if (!string.IsNullOrEmpty(CurrentUser.PhotoUrl))
            {
                try
                {
                    string imagePath = GetUserImagePath(CurrentUser.PhotoUrl);

                    if (File.Exists(imagePath))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        CurrentUserAvatar = bitmap;
                        return; // Успешно загрузили аватар пользователя
                    }
                }
                catch
                {
                    // В случае ошибки загружаем аватар по умолчанию
                }
            }

            // Если фото нет или не удалось загрузить - устанавливаем аватар по умолчанию
            SetDefaultAvatar();
        }

        public static void SetDefaultAvatar()
        {
            try
            {
                string defaultAvatarPath = GetDefaultAvatarPath();

                if (File.Exists(defaultAvatarPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(defaultAvatarPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    CurrentUserAvatar = bitmap;
                }
                else
                {
                    CurrentUserAvatar = null;
                }
            }
            catch
            {
                CurrentUserAvatar = null;
            }
        }

        public static string GetDefaultAvatarPath()
        {
            string[] possiblePaths =
            {
                // Относительные пути
                Path.Combine("Pictures", "Avatars", "emptyAvatar.jpeg"),
                Path.Combine("Pictures", "Avatars", "emptyAvatar.jpg"),
                Path.Combine("Pictures", "Avatars", "emptyAvatar.png"),
                
                // Абсолютные пути от корня проекта
                Path.Combine(GetProjectRoot(), "Pictures", "Avatars", "emptyAvatar.jpeg"),
                Path.Combine(GetProjectRoot(), "Pictures", "Avatars", "emptyAvatar.jpg"),
                Path.Combine(GetProjectRoot(), "Pictures", "Avatars", "emptyAvatar.png"),
                
                // Абсолютные пути от базовой директории
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Pictures", "Avatars", "emptyAvatar.jpeg"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Pictures", "Avatars", "emptyAvatar.jpg"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Pictures", "Avatars", "emptyAvatar.png"),
                
                // Конкретный абсолютный путь
                @"C:\Users\Владимир\Desktop\Kursovaya Kondratyeva\ArtGallery\Pictures\Avatars\emptyAvatar.jpeg",
                @"C:\Users\Владимир\Desktop\Kursovaya Kondratyeva\ArtGallery\Pictures\Avatars\emptyAvatar.jpg",
                @"C:\Users\Владимир\Desktop\Kursovaya Kondratyeva\ArtGallery\Pictures\Avatars\emptyAvatar.png"
            };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            // Если файл по умолчанию не найден, возвращаем первый путь для создания
            return Path.Combine(GetProjectRoot(), "Pictures", "Avatars", "emptyAvatar.jpeg");
        }

        private static string GetProjectRoot()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            return Directory.GetParent(baseDir).Parent.Parent.Parent.FullName;
        }

        private static string GetUserImagePath(string imagePath)
        {
            // Если путь абсолютный и файл существует
            if (File.Exists(imagePath))
            {
                return imagePath;
            }

            // Извлекаем имя файла из URL или пути
            string fileName = Path.GetFileName(imagePath);

            // Пробуем разные возможные пути для аватаров
            string[] possiblePaths =
            {
                Path.Combine(GetProjectRoot(), "Pictures", "Avatars", fileName),
                Path.Combine(GetProjectRoot(), "Pictures", "Users", fileName),
                Path.Combine(GetProjectRoot(), "Pictures", "Content", fileName),
                Path.Combine("Pictures", "Avatars", fileName),
                Path.Combine("Pictures", "Users", fileName),
                Path.Combine("Pictures", "Content", fileName),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Pictures", "Avatars", fileName),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Pictures", "Users", fileName),
                @"C:\Users\Владимир\Desktop\Kursovaya Kondratyeva\ArtGallery\Pictures\Avatars\" + fileName,
                @"C:\Users\Владимир\Desktop\Kursovaya Kondratyeva\ArtGallery\Pictures\Users\" + fileName,
                imagePath // оригинальный путь
            };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return imagePath;
        }

        // Метод для обновления аватара (например, после изменения)
        public static void UpdateUserAvatar(string newImagePath)
        {
            if (CurrentUser != null)
            {
                CurrentUser.PhotoUrl = newImagePath;
                LoadUserAvatar();
            }
        }

        // Метод для принудительной установки аватара по умолчанию
        public static void SetDefaultAvatarForUser()
        {
            if (CurrentUser != null)
            {
                string defaultAvatarPath = GetDefaultAvatarPath();
                if (File.Exists(defaultAvatarPath))
                {
                    CurrentUser.PhotoUrl = defaultAvatarPath;
                }
                else
                {
                    CurrentUser.PhotoUrl = null;
                }
                LoadUserAvatar();
            }
        }

        public static void UpdateCurrentUser(User updatedUser)
        {
            if (CurrentUser != null && CurrentUser.UserId == updatedUser.UserId)
            {
                // Обновляем все свойства
                CurrentUser.FirstName = updatedUser.FirstName;
                CurrentUser.LastName = updatedUser.LastName;
                CurrentUser.Username = updatedUser.Username;
                CurrentUser.Email = updatedUser.Email;
                CurrentUser.PhotoUrl = updatedUser.PhotoUrl;
                CurrentUser.PaymentCredentials = updatedUser.PaymentCredentials;


                // Перезагружаем аватар
                LoadUserAvatar();
            }
        }

        public static event EventHandler UserUpdated;

        public static void RaiseUserUpdated()
        {
            UserUpdated?.Invoke(null, EventArgs.Empty);
        }

        public static event EventHandler<int> ArtistUpdated;

        public static void RaiseArtistUpdated(int artistId)
        {
            ArtistUpdated?.Invoke(null, artistId);
        }

        // В класс Application добавить
        public static event EventHandler<int> ExpertUpdated;

        public static void RaiseExpertUpdated(int expertId)
        {
            ExpertUpdated?.Invoke(null, expertId);
        }
    }
}