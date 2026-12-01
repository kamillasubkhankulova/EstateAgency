using System.Windows;
using EstateAgency.Models;
using EstateAgency.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EstateAgency
{
    public partial class MainWindow : Window
    {
        private readonly IServiceProvider _services;

        public bool LogoutRequested { get; private set; }

        public MainWindow(Employee currentUser, IServiceProvider services)
        {
            InitializeComponent();

            _services = services;

            UserFullNameText.Text = currentUser.FullName;
            UserRoleText.Text = currentUser.GetRoleName();
            WelcomeText.Text = $"Вы вошли как {currentUser.FullName}";

            ApplyRolePermissions(currentUser);
        }

        /// <summary>
        /// Клиент видит только «Объекты» и «Сделки»
        /// </summary>
        private void ApplyRolePermissions(Employee user)
        {
            bool isClient = user is Client;

            ClientsButton.Visibility = isClient ? Visibility.Collapsed : Visibility.Visible;
            ReportsButton.Visibility = isClient ? Visibility.Collapsed : Visibility.Visible;
        }

        private void OnPropertiesClick(object sender, RoutedEventArgs e) =>
            ShowView(() => _services.GetRequiredService<PropertiesView>());

        private void OnClientsClick(object sender, RoutedEventArgs e) =>
            ShowView(() => _services.GetRequiredService<ClientsView>());

        private void OnDealsClick(object sender, RoutedEventArgs e) =>
            ShowView(() => _services.GetRequiredService<DealsView>());

        private void OnReportsClick(object sender, RoutedEventArgs e) =>
            ShowView(() => _services.GetRequiredService<ReportsView>());

        private void ShowView(Func<object> viewFactory)
        {
            try
            {
                WelcomePanel.Visibility = Visibility.Collapsed;
                ContentHost.Content = viewFactory();
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Открытие раздела");
            }
        }

        private void OnLogoutClick(object sender, RoutedEventArgs e)
        {
            CurrentUserService.SignOut();

            LogoutRequested = true;
            Close();

            ((App)Application.Current).ShowLogin();
        }
    }
}