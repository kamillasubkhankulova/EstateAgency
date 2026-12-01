using System.Windows;
using System.Windows.Controls;
using EstateAgency.Models;
using EstateAgency.Services;

namespace EstateAgency
{
    public partial class ClientsView : UserControl
    {
        private readonly ClientService _clientService;

        public ClientsView(ClientService clientService)
        {
            InitializeComponent();
            _clientService = clientService;

            ApplyRolePermissions();
        }

        private void ApplyRolePermissions()
        {
            bool canEdit = CurrentUserService.CanManageProperties;
            bool canDelete = CurrentUserService.CanDeleteRecords;

            AddButton.Visibility = canEdit ? Visibility.Visible : Visibility.Collapsed;
            EditButton.Visibility = canEdit ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.Visibility = canDelete ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e) => await LoadDataAsync();

        private async Task LoadDataAsync()
        {
            try
            {
                ClientsGrid.ItemsSource = await _clientService.GetAllClientsAsync();
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Загрузка клиентов");
            }
        }

        private async void OnAddClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var window = new AddEditClientWindow(_clientService, null)
                {
                    Owner = Window.GetWindow(this)
                };

                if (window.ShowDialog() == true)
                    await LoadDataAsync();
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Добавление клиента");
            }
        }

        private async void OnEditClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (ClientsGrid.SelectedItem is not Client selected)
                {
                    MessageBox.Show("Выберите клиента в таблице.", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var window = new AddEditClientWindow(_clientService, selected)
                {
                    Owner = Window.GetWindow(this)
                };

                if (window.ShowDialog() == true)
                    await LoadDataAsync();
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Редактирование клиента");
            }
        }

        private async void OnDeleteClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (ClientsGrid.SelectedItem is not Client selected)
                {
                    MessageBox.Show("Выберите клиента в таблице.", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                MessageBoxResult confirm = MessageBox.Show(
                    $"Удалить клиента «{selected.FullName}»?",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (confirm != MessageBoxResult.Yes)
                    return;

                await _clientService.DeleteClientAsync(selected.Id);
                await LoadDataAsync();
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Удаление клиента");
            }
        }
    }
}