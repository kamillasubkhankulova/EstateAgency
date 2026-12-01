using EstateAgency.Data;
using EstateAgency.Enums;
using EstateAgency.Models;
using EstateAgency.Services;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using System.Data;
using System.Net;

namespace EstateAgency.Tests
{
    [TestFixture]
    public class AppTests
    {
        // ХЕШИРОВАНИЕ

        /// <summary>
        /// Проверяет, что PasswordHasher.Hash не возвращает пароль в открытом виде
        /// и что полученный хеш успешно проверяется методом Verify.
        /// </summary>
        [Test]
        public void PasswordHasher_Hash_ReturnsVerifiableHash()
        {
            string password = "admin123";

            string hash = PasswordHasher.Hash(password);

            Assert.That(hash, Is.Not.EqualTo(password));
            Assert.That(hash, Does.Contain("."));
            Assert.That(PasswordHasher.Verify(password, hash), Is.True);
        }

        /// <summary>
        /// Проверяет, что при хешировании одного и того же пароля получаются
        /// разные строки за счёт случайной соли.
        /// </summary>
        [Test]
        public void PasswordHasher_Hash_ProducesDifferentSalts()
        {
            string first = PasswordHasher.Hash("admin123");
            string second = PasswordHasher.Hash("admin123");

            Assert.That(second, Is.Not.EqualTo(first));
        }

        /// <summary>
        /// Проверяет, что проверка неверного пароля возвращает false.
        /// </summary>
        [Test]
        public void PasswordHasher_Verify_WrongPassword_ReturnsFalse()
        {
            string hash = PasswordHasher.Hash("admin123");

            Assert.That(PasswordHasher.Verify("admin124", hash), Is.False);
        }

        // ---------------------------------------------------------------- ПАТТЕРН «СОСТОЯНИЕ»

        /// <summary>
        /// Проверяет, что из конечного состояния «Продан» объект нельзя
        /// перевести обратно в «Свободен».
        /// </summary>
        [Test]
        public void PropertyState_Sold_CannotBecomeFree()
        {
            Property property = EntityFactory.CreateProperty(
                new Address { City = "Екатеринбург", Street = "Ленина", House = "1" },
                PropertyType.Apartment, 54, 2, 5, 5_200_000m, CreateRealtor());

            Assert.That(property.ChangeStatus(PropertyStatus.Sold), Is.True);

            Assert.That(property.ChangeStatus(PropertyStatus.Free), Is.False);
            Assert.That(property.Status, Is.EqualTo(PropertyStatus.Sold));
        }

        /// <summary>
        /// Проверяет, что из состояния «Свободен» объект можно перевести
        /// в «Забронирован» и вернуть обратно в «Свободен».
        /// </summary>
        [Test]
        public void PropertyState_Free_CanBecomeReserved()
        {
            Property property = EntityFactory.CreateProperty(
                new Address { City = "Екатеринбург", Street = "Мира", House = "7" },
                PropertyType.House, 120, 4, 2, 8_900_000m, CreateRealtor());

            Assert.That(property.ChangeStatus(PropertyStatus.Reserved), Is.True);
            Assert.That(property.Status, Is.EqualTo(PropertyStatus.Reserved));

            Assert.That(property.ChangeStatus(PropertyStatus.Free), Is.True);
            Assert.That(property.Status, Is.EqualTo(PropertyStatus.Free));
        }

        // ---------------------------------------------------------------- ПАТТЕРН «ФАБРИКА»

        /// <summary>
        /// Проверяет, что фабрика создаёт объект недвижимости
        /// в начальном статусе «Свободен» и с переданными характеристиками.
        /// </summary>
        [Test]
        public void EntityFactory_CreateProperty_SetsFreeStatusAndData()
        {
            Realtor realtor = CreateRealtor();

            Property property = EntityFactory.CreateProperty(
                new Address { City = "Екатеринбург", Street = "Гагарина", House = "15", Apartment = "42" },
                PropertyType.Apartment, 48.5, 2, 9, 4_750_000m, realtor);

            Assert.That(property.Status, Is.EqualTo(PropertyStatus.Free));
            Assert.That(property.Address.City, Is.EqualTo("Екатеринбург"));
            Assert.That(property.Address.Apartment, Is.EqualTo("42"));
            Assert.That(property.Rooms, Is.EqualTo(2));
            Assert.That(property.Price, Is.EqualTo(4_750_000m));
            Assert.That(property.Realtor, Is.EqualTo(realtor));
        }

        /// <summary>
        /// Проверяет, что фабрика создаёт клиента с хешированным паролем,
        /// заполненной датой регистрации и указанным типом запроса.
        /// </summary>
        [Test]
        public void EntityFactory_CreateClient_HashesPasswordAndFillsDates()
        {
            var requestType = new RequestType { Name = "Покупка" };

            Client client = EntityFactory.CreateClient(
                "Кузнецов Владислав Андреевич",
                "+7 900 000-00-03",
                "client",
                "client123",
                new Role { Name = "Клиент" },
                requestType);

            Assert.That(client.FullName, Is.EqualTo("Кузнецов Владислав Андреевич"));
            Assert.That(client.PasswordHash, Is.Not.EqualTo("client123"));
            Assert.That(PasswordHasher.Verify("client123", client.PasswordHash), Is.True);
            Assert.That(client.RequestType, Is.EqualTo(requestType));
            Assert.That(client.RegistrationDate, Is.Not.EqualTo(default(DateTime)));
        }

        // ---------------------------------------------------------------- ВАЛИДАЦИЯ

        /// <summary>
        /// Проверяет, что PropertyService не позволяет сохранить объект
        /// с отрицательной ценой и выбрасывает ArgumentException.
        /// </summary>
        [Test]
        public void PropertyService_AddProperty_WithNegativePrice_ThrowsArgumentException()
        {
            using var context = CreateContext();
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
        /// Проверяет, что PropertyService не позволяет сохранить объект
        /// с нулевой площадью.
        /// </summary>
        [Test]
        public void PropertyService_AddProperty_WithZeroArea_ThrowsArgumentException()
        {
            using var context = CreateContext();
            var service = new PropertyService(context);

            var property = new Property
            {
                Address = new Address { City = "Екатеринбург", Street = "Мира", House = "2" },
                Type = PropertyType.House,
                Area = 0,
                Rooms = 3,
                Floor = 1,
                Price = 3_000_000m
            };

            Assert.ThrowsAsync<ArgumentException>(
                async () => await service.AddPropertyAsync(property));
        }

        // ---------------------------------------------------------------- МОДЕЛЬ КЛИЕНТА

        /// <summary>
        /// Проверяет, что модель Client корректно сохраняет ФИО и телефон.
        /// </summary>
        [Test]
        public void Client_StoresFullNameAndPhone()
        {
            var client = new Client
            {
                FullName = "Петров Пётр Петрович",
                Phone = "+7 900 000-00-03"
            };

            Assert.That(client.FullName, Is.EqualTo("Петров Пётр Петрович"));
            Assert.That(client.Phone, Is.EqualTo("+7 900 000-00-03"));
        }

        // ---------------------------------------------------------------- ВСПОМОГАТЕЛЬНЫЕ

        private static Realtor CreateRealtor() => new()
        {
            FullName = "Мукашова Алина Серикбаевна",
            Phone = "+7 900 000-00-02",
            Login = "realtor",
            PasswordHash = "hash",
            Role = new Role { Name = "Риелтор" }
        };

        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }
    }
}