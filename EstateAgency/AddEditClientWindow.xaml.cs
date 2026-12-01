using System;
using System.Windows;
using System.Windows.Controls;
using EstateAgency.Models;
using EstateAgency.Services;

namespace EstateAgency
{
    public partial class AddEditClientWindow : Window
    {
        private readonly ClientService _clientService;
        private readonly Client? _client;

        private bool IsEdit => _client is not null;

        public AddEditClientWindow(ClientService clientService, Client? client)
        {
            InitializeComponent();

            _clientService = clientService;
            _client = client;

            Title = IsEdit ? "Редактирование клиента" : "Новый клиент";
            Loaded += OnWindowLoaded;
        }

        private async void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                RequestTypeCombo.ItemsSource = await _clientService.GetRequestTypesAsync();
                RequestTypeCombo.DisplayMemberPath = "Name";

                if (IsEdit)
                {
                    FullNameBox.Text = _client!.FullName;
                    PhoneBox.Text = _client.Phone;
                    RequestTypeCombo.SelectedValuePath = "Id";
                    RequestTypeCombo.SelectedValue = _client.RequestTypeId;

                    CredentialsPanel.Visibility = Visibility.Collapsed;
                }
                else if (RequestTypeCombo.Items.Count > 0)
                {
                    RequestTypeCombo.SelectedIndex = 0;
                }
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Подготовка формы клиента");
            }
        }

        private async void OnSaveClick(object sender, RoutedEventArgs e)
        {
            if (!TryBuildClient(out Client? client, out string error))
            {
                MessageBox.Show(error, "Проверьте данные",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveButton.IsEnabled = false;

            try
            {
                if (IsEdit)
                {
                    client!.Id = _client!.Id;
                    await _clientService.UpdateClientAsync(client);
                }
                else
                {
                    await _clientService.AddClientAsync(client!);
                }

                DialogResult = true;
                Close();
            }
            catch (Exception exception)
                when (exception is ArgumentException or InvalidOperationException or KeyNotFoundException)
            {
                MessageBox.Show(exception.Message, "Не удалось сохранить",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Сохранение клиента");
            }
            finally
            {
                SaveButton.IsEnabled = true;
            }
        }

        private void OnCancelClick(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private bool TryBuildClient(out Client? client, out string error)
        {
            client = null;
            error = string.Empty;

            string fullName = FullNameBox.Text.Trim();
            string phone = PhoneBox.Text.Trim();

            if (fullName.Length == 0)
            {
                error = "Укажите ФИО клиента.";
                return false;
            }

            if (phone.Length == 0)
            {
                error = "Укажите телефон клиента.";
                return false;
            }

            if (RequestTypeCombo.SelectedItem is not RequestType requestType)
            {
                error = "Выберите тип запроса.";
                return false;
            }

            if (!IsEdit)
            {
                string login = LoginBox.Text.Trim();
                string password = PasswordBox.Password;

                if (login.Length < 3)
                {
                    error = "Логин должен быть не короче 3 символов.";
                    return false;
                }

                if (password.Length < 6)
                {
                    error = "Пароль должен быть не короче 6 символов.";
                    return false;
                }

                client = new Client
                {
                    FullName = fullName,
                    Phone = phone,
                    Login = login,
                    PasswordHash = PasswordHasher.Hash(password),
                    RequestType = requestType,
                    RegistrationDate = DateTime.Now
                };

                return true;
            }
            client = new Client
            {
                FullName = fullName,
                Phone = phone,
                RequestType = requestType
            };

            return true;
        }
    }
}
