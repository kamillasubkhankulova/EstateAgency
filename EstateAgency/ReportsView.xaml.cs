using EstateAgency.Models;
using EstateAgency.Services;
using EstateAgency.Enums;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace EstateAgency
{
    public partial class ReportsView : UserControl
    {
        private readonly DealService _dealService;
        private readonly PropertyService _propertyService;
        private readonly ClientService _clientService;

        public ReportsView(DealService dealService, PropertyService propertyService, ClientService clientService)
        {
            InitializeComponent();

            _dealService = dealService;
            _propertyService = propertyService;
            _clientService = clientService;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                RequestTypeCombo.ItemsSource = await _clientService.GetRequestTypesAsync();

                if (RequestTypeCombo.Items.Count > 0)
                    RequestTypeCombo.SelectedIndex = 0;

                UpdateParameterVisibility();
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Подготовка отчётов");
            }
        }

        private void OnReportTypeChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateParameterVisibility();
        }

        private void UpdateParameterVisibility()
        {
            if (DatePanel is null || RequestTypePanel is null)
                return;

            int index = ReportCombo.SelectedIndex;

            DatePanel.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            RequestTypePanel.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void OnBuildClick(object sender, RoutedEventArgs e)
        {
            try
            {
                ReportGrid.Columns.Clear();
                ReportGrid.ItemsSource = null;
                SummaryText.Text = string.Empty;

                switch (ReportCombo.SelectedIndex)
                {
                    case 0:
                        await BuildDealsReportAsync();
                        break;

                    case 1:
                        await BuildFreePropertiesReportAsync();
                        break;

                    case 2:
                        await BuildClientsReportAsync();
                        break;
                }
            }
            catch (Exception exception)
            {
                ExceptionHandler.Handle(exception, "Формирование отчёта");
            }
        }

        // ---------- Отчёт 1: сделки за период ----------
        private async Task BuildDealsReportAsync()
        {
            List<Deal> deals = await _dealService.GetAllDealsAsync(
                FromDatePicker.SelectedDate, ToDatePicker.SelectedDate);

            AddColumn("Дата", "DealDate", 100, "dd.MM.yyyy");
            AddColumn("Объект", "Property.Address", 0);
            AddColumn("Клиент", "Client.FullName", 170);
            AddColumn("Сумма", "Amount", 120, "N0");
            AddColumn("Статус", "StatusTitle", 110);
            AddColumn("Риелтор", "Realtor.FullName", 170);

            ReportGrid.ItemsSource = deals;

            SummaryText.Text = deals.Count == 0
                ? "Сделок за выбранный период не найдено."
                : $"Сделок: {deals.Count}. Общая сумма: {deals.Sum(d => d.Amount):N0} ₽.";
        }

        // ---------- Отчёт 2: свободные объекты ----------
        private async Task BuildFreePropertiesReportAsync()
        {
            List<Property> all = await _propertyService.GetAllPropertiesAsync();
            List<Property> free = all.Where(p => p.Status == PropertyStatus.Free).ToList();

            AddColumn("Адрес", "Address", 0);
            AddColumn("Тип", "TypeTitle", 110);
            AddColumn("Площадь", "Area", 90, "N1");
            AddColumn("Комнат", "Rooms", 80);
            AddColumn("Этаж", "Floor", 70);
            AddColumn("Цена", "Price", 130, "N0");

            ReportGrid.ItemsSource = free;

            SummaryText.Text = free.Count == 0
                ? "Свободных объектов нет."
                : $"Свободных объектов: {free.Count}.";
        }

        // ---------- Отчёт 3: клиенты по типу запроса ----------
        private async Task BuildClientsReportAsync()
        {
            if (RequestTypeCombo.SelectedItem is not RequestType requestType)
            {
                MessageBox.Show("Выберите тип запроса.", "Проверьте параметры",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            List<Client> clients = await _clientService.GetAllClientsAsync();
            List<Client> filtered = clients
                .Where(c => c.RequestTypeId == requestType.Id)
                .ToList();

            AddColumn("ФИО", "FullName", 0);
            AddColumn("Телефон", "Phone", 170);
            AddColumn("Тип запроса", "RequestType.Name", 150);

            ReportGrid.ItemsSource = filtered;

            SummaryText.Text = $"Клиентов с запросом «{requestType.Name}»: {filtered.Count}.";
        }

        /// <summary>
        /// Добавляет колонку. width = 0 означает «растянуть»
        /// </summary>
        private void AddColumn(string header, string path, double width, string? stringFormat = null)
        {
            var binding = new Binding(path);

            if (!string.IsNullOrWhiteSpace(stringFormat))
                binding.StringFormat = stringFormat;

            ReportGrid.Columns.Add(new DataGridTextColumn
            {
                Header = header,
                Binding = binding,
                Width = width > 0 ? new DataGridLength(width) : new DataGridLength(1, DataGridLengthUnitType.Star)
            });
        }
    }
}