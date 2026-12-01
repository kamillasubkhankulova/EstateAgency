using System.Windows;
using EstateAgency.Models;
using EstateAgency.Services;

namespace EstateAgency
{
    public partial class RegisterWindow : Window
    {
        private readonly AuthService _authService;

        /// <summary>
        /// Логин, который подставится в форму входа после регистрации
        /// </summary>
        public string? RegisteredLogin { get; private set; }

        public RegisterWindow(AuthService authService)
        {
            InitializeComponent();

            _authService = authService;
            Loaded += OnWindowLoaded;
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                RequestTypeCombo.ItemsSource = _authService.GetRequestTypes();

                if (RequestTypeCombo.Items.Count > 0)
                    RequestTypeCombo.SelectedIndex = 0;

                FullNameBox.Focus();
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Подготовка формы регистрации");
            }
        }

        private async void OnRegisterClick(object sender, RoutedEventArgs e)
        {
            string fullName = FullNameBox.Text.Trim();
            string phone = PhoneBox.Text.Trim();
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password;
            string confirm = PasswordConfirmBox.Password;

            if (fullName.Length == 0 || phone.Length == 0 || login.Length == 0)
            {
                MessageBox.Show("Заполните ФИО, телефон и логин.", "Проверьте данные",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (password.Length < 6)
            {
                MessageBox.Show("Пароль должен быть не короче 6 символов.", "Проверьте данные",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (password != confirm)
            {
                MessageBox.Show("Пароли не совпадают.", "Проверьте данные",
                    MessageBoxButton.OK, MessageBoxImage.Warning);

                PasswordBox.Clear();
                PasswordConfirmBox.Clear();
                PasswordBox.Focus();
                return;
            }

            if (RequestTypeCombo.SelectedItem is not RequestType requestType)
            {
                MessageBox.Show("Выберите тип запроса.", "Проверьте данные",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            RegisterButton.IsEnabled = false;

            try
            {
                var result = await _authService.RegisterClientAsync(
                    fullName, phone, login, password, requestType.Id);

                if (!result.Success)
                {
                    MessageBox.Show(result.Error ?? "Не удалось зарегистрироваться.",
                        "Регистрация", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                RegisteredLogin = result.Client?.Login;

                MessageBox.Show("Регистрация завершена. Теперь войдите со своим логином и паролем.",
                    "Готово", MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Регистрация клиента");
            }
            finally
            {
                RegisterButton.IsEnabled = true;
            }
        }

        private void OnCancelClick(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}