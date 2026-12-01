using EstateAgency.Data;
using EstateAgency.Enums;
using EstateAgency.Models;
using EstateAgency.Services;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using System;
using System.Net;

namespace AppTest
{
    /// <summary>
    /// Юнит-тесты проекта EstateAgency: хеширование паролей,
    /// паттерны «Состояние» и «Фабрика», валидация и модель клиента.
    /// </summary>
    [TestFixture]
    public class AppTests
    {
        // ------------------------------------------------------------------ ХЕШИРОВАНИЕ

        /// <summary>
        /// Проверяет, что PasswordHasher.Verify возвращает true
        /// для правильного пароля и сохранённого хеша.
        /// </summary>
        [Test]
        public void PasswordHasher_Verify_CorrectPassword_ReturnsTrue()
        {
            string hash = PasswordHasher.Hash("admin123");

            bool result = PasswordHasher.Verify("admin123", hash);

            Assert.That(result, Is.True);
        }

        /// <summary>
        /// Проверяет, что PasswordHasher.Verify возвращает false для неправильного
        /// пароля, а хеш не хранит пароль в открытом виде.
        /// </summary>
        [Test]
        public void PasswordHasher_Verify_WrongPassword_ReturnsFalse()
        {
            string hash = PasswordHasher.Hash("admin123");

            bool result = PasswordHasher.Verify("admin124", hash);

            Assert.That(result, Is.False);
            Assert.That(hash, Is.Not.EqualTo("admin123"));
        }

        // ------------------------------------------------------------------ ПАТТЕРН «СОСТОЯНИЕ»

        /// <summary>
        /// Проверяет, что из конечного состояния «Продан» объект нельзя
        /// перевести обратно в «Свободен».
        /// </summary>
        [Test]
        public void PropertyState_Sold_CannotBecomeFree()
        {
            Property property = CreateProperty();

            Assert.That(property.ChangeStatus(PropertyStatus.Sold), Is.True);

            bool movedBack = property.ChangeStatus(PropertyStatus.Free);

            Assert.That(movedBack, Is.False);
            Assert.That(property.Status, Is.EqualTo(PropertyStatus.Sold));
        }

        /// <summary>
        /// Проверяет, что из состояния «Свободен» объект можно перевести
        /// в «Забронирован».
        /// </summary>
        [Test]
        public void PropertyState_Free_CanBecomeReserved()
        {
            Property property = CreateProperty();

            bool moved = property.ChangeStatus(PropertyStatus.Reserved);

            Assert.That(moved, Is.True);
            Assert.That(property.Status, Is.EqualTo(PropertyStatus.Reserved));
        }

        // ------------------------------------------------------------------ ПАТТЕРН «ФАБРИКА»

        /// <summary>
        /// Проверяет, что EntityFactory создаёт объект недвижимости
        /// в начальном статусе «Свободен» с переданными характеристиками.
        /// </summary>
        [Test]
        public void EntityFactory_CreateProperty_SetsInitialData()
        {
            Realtor realtor = CreateRealtor();

            Property property = EntityFactory.CreateProperty(
                new Address { City = "Екатеринбург", Street = "Ленина", House = "10", Apartment = "25" },
                PropertyType.Apartment,
                area: 54.5,
                rooms: 2,
                floor: 5,
                price: 5_200_000m,
                realtor);

            Assert.That(property.Status, Is.EqualTo(PropertyStatus.Free));
            Assert.That(property.Address.City, Is.EqualTo("Екатеринбург"));
            Assert.That(property.Address.Apartment, Is.EqualTo("25"));
            Assert.That(property.Type, Is.EqualTo(PropertyType.Apartment));
            Assert.That(property.Rooms, Is.EqualTo(2));
            Assert.That(property.Price, Is.EqualTo(5_200_000m));
            Assert.That(property.Realtor, Is.EqualTo(realtor));
        }

        // ------------------------------------------------------------------ ВАЛИДАЦИЯ

        /// <summary>
        /// Проверяет, что PropertyService не позволяет сохранить объект
        /// с отрицательной ценой и выбрасывает ArgumentException.
        /// Используется InMemoryDatabase, реальная БД не затрагивается.
        /// </summary>
        [Test]
        public void PropertyService_AddProperty_WithNegativePrice_ThrowsArgumentException()
        {
            using AppDbContext context = CreateContext();
            var service = new PropertyService(context);

            var property = new Property
            {
                Address = new Address { City = "Екатеринбург", Street = "Ленина", House = "1" },
                Type = PropertyType.Apartment,
                Area = 45,
                Rooms = 2,
                Floor = 3,
                Price = -100
            };

            Assert.ThrowsAsync<ArgumentException>(
                async () => await service.AddPropertyAsync(property));
        }

        /// <summary>
        /// Проверяет, что строка из пробелов в адресе считается невалидной:
        /// PropertyService выбрасывает ArgumentException.
        /// </summary>
        [Test]
        public void PropertyService_AddProperty_WithWhitespaceAddress_ThrowsArgumentException()
        {
            using AppDbContext context = CreateContext();
            var service = new PropertyService(context);

            var property = new Property
            {
                Address = new Address { City = "   ", Street = "Ленина", House = "1" },
                Type = PropertyType.Apartment,
                Area = 45,
                Rooms = 2,
                Floor = 3,
                Price = 5_000_000m
            };

            Assert.ThrowsAsync<ArgumentException>(
                async () => await service.AddPropertyAsync(property));
        }

        // ------------------------------------------------------------------ МОДЕЛЬ КЛИЕНТА

        /// <summary>
        /// Проверяет, что модель Client корректно сохраняет ФИО и телефон.
        /// </summary>
        [Test]
        public void Client_StoresFullName()
        {
            var client = new Client
            {
                FullName = "Кузнецов Владислав Андреевич",
                Phone = "+7 900 000-00-03"
            };

            Assert.That(client.FullName, Is.EqualTo("Кузнецов Владислав Андреевич"));
            Assert.That(client.Phone, Is.EqualTo("+7 900 000-00-03"));
        }

        // ------------------------------------------------------------------ ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ

        /// <summary>
        /// Создаёт объект недвижимости через фабрику для тестов состояния.
        /// </summary>
        private static Property CreateProperty() => EntityFactory.CreateProperty(
            new Address { City = "Екатеринбург", Street = "Мира", House = "7" },
            PropertyType.House,
            area: 120,
            rooms: 4,
            floor: 2,
            price: 8_900_000m,
            CreateRealtor());

        /// <summary>
        /// Создаёт тестового риелтора без сохранения в базу данных.
        /// </summary>
        private static Realtor CreateRealtor() => new()
        {
            FullName = "Мукашова Алина Серикбаевна",
            Phone = "+7 900 000-00-02",
            Login = "realtor",
            PasswordHash = "hash",
            Role = new Role { Name = "Риелтор" }
        };

        /// <summary>
        /// Создаёт изолированный AppDbContext на InMemory-провайдере.
        /// </summary>
        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }
    }
}