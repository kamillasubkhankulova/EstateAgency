using System.Windows;
using System.Windows.Controls;
using EstateAgency.Models;
using EstateAgency.Services;

namespace EstateAgency
{
    public partial class DealsView : UserControl
    {
        private readonly DealService _dealService;
        private readonly PropertyService _propertyService;
        private readonly ClientService _clientService;

        public DealsView(DealService dealService, PropertyService propertyService, ClientService clientService)
        {
            InitializeComponent();

            _dealService = dealService;
            _propertyService = propertyService;
            _clientService = clientService;

            ApplyRolePermissions();
        }

        private void ApplyRolePermissions()
        {
            CreateDealButton.Visibility = CurrentUserService.IsClient
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e) => await LoadDataAsync();

        private async Task LoadDataAsync()
        {
            try
            {
                List<Deal> deals = await _dealService.GetAllDealsAsync(
                    FromDatePicker.SelectedDate, ToDatePicker.SelectedDate);
                if (CurrentUserService.CurrentUser is Client client)
                    deals = deals.Where(d => d.ClientId == client.Id).ToList();

                DealsGrid.ItemsSource = deals;
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Загрузка сделок");
            }
        }

        private async void OnSearchClick(object sender, RoutedEventArgs e) => await LoadDataAsync();

        private async void OnResetClick(object sender, RoutedEventArgs e)
        {
            FromDatePicker.SelectedDate = null;
            ToDatePicker.SelectedDate = null;
            await LoadDataAsync();
        }

        private async void OnCreateDealClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var window = new AddDealWindow(_dealService, _propertyService, _clientService)
                {
                    Owner = Window.GetWindow(this)
                };

                if (window.ShowDialog() == true)
                    await LoadDataAsync();
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Оформление сделки");
            }
        }
    }
}