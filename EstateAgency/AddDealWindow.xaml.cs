using EstateAgency.Data;
using EstateAgency.Models;
using EstateAgency.Services;
using EstateAgency.Enums;
using System.Globalization;
using System.Windows;

namespace EstateAgency
{
    public partial class AddDealWindow : Window
    {
        private readonly DealService _dealService;
        private readonly PropertyService _propertyService;
        private readonly ClientService _clientService;

        public AddDealWindow(DealService dealService, PropertyService propertyService, ClientService clientService)
        {
            InitializeComponent();

            _dealService = dealService;
            _propertyService = propertyService;
            _clientService = clientService;

            Loaded += OnWindowLoaded;
        }

        private async void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                DealDatePicker.SelectedDate = DateTime.Today;
                var properties = await _propertyService.GetAllPropertiesAsync();
                PropertyCombo.ItemsSource = properties
                    .Where(p => p.Status != PropertyStatus.Sold)
                    .ToList();
                PropertyCombo.DisplayMemberPath = "Address";

                ClientCombo.ItemsSource = await _clientService.GetAllClientsAsync();
                ClientCombo.DisplayMemberPath = "FullName";

                DealTypeCombo.ItemsSource = await _dealService.GetDealTypesAsync();
                DealTypeCombo.DisplayMemberPath = "Name";

                if (CurrentUserService.CurrentUser is not Realtor)
                {
                    MessageBox.Show("Оформлять сделки может только риелтор.",
                        "Недостаточно прав", MessageBoxButton.OK, MessageBoxImage.Warning);
                    SaveButton.IsEnabled = false;
                }
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Подготовка формы сделки");
            }
        }

        private async void OnSaveClick(object sender, RoutedEventArgs e)
        {
            if (CurrentUserService.CurrentUser is not Realtor realtor)
            {
                MessageBox.Show("Оформлять сделки может только риелтор.",
                    "Недостаточно прав", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (PropertyCombo.SelectedItem is not Property property)
            {
                MessageBox.Show("Выберите объект недвижимости.", "Проверьте данные",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (ClientCombo.SelectedItem is not Client client)
            {
                MessageBox.Show("Выберите клиента.", "Проверьте данные",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (DealTypeCombo.SelectedItem is not DealType dealType)
            {
                MessageBox.Show("Выберите тип сделки.", "Проверьте данные",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string normalized = AmountBox.Text.Trim().Replace(" ", string.Empty).Replace(',', '.');

            if (!decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal amount)
                || amount <= 0)
            {
                MessageBox.Show("Сумма должна быть числом больше нуля.", "Проверьте данные",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DateTime dealDate = DealDatePicker.SelectedDate ?? DateTime.Today;

            SaveButton.IsEnabled = false;

            try
            {
                Deal deal = EntityFactory.CreateDeal(client, property, realtor, dealType, amount);
                deal.DealDate = dealDate;
                await _dealService.CreateDealAsync(deal);

                DialogResult = true;
                Close();
            }
            catch (Exception exception)
                when (exception is ArgumentException or InvalidOperationException or KeyNotFoundException)
            {
                MessageBox.Show(exception.Message, "Не удалось оформить сделку",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Оформление сделки");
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
    }
}
