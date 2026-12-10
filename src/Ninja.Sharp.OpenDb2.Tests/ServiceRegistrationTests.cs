// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ninja.Sharp.OpenDb2.Interfaces;
using Ninja.Sharp.OpenDb2.Tests.Attribute;
using OpenDb2.Interfaces;
using OpenDb2.Interfaces.Linux;
using OpenDb2.Interfaces.Windows;
using OpenDb2.Services;
using System.Runtime.InteropServices;

namespace Ninja.Sharp.OpenDb2.Tests
{
    public class ServiceRegistrationTests
    {
        private const string TestConnectionString = "Provider=IBMDADB2;Database=TESTDB;Hostname=localhost;Port=50000;";

        // IBM.Data.Db2 validates the format when the connection is created, so Linux resolution tests need its own syntax.
        private const string LinuxConnectionString = "Server=localhost:50000;Database=TESTDB;";
        private readonly IConfiguration _configuration = new Mock<IConfiguration>().Object;

        private static IEnvironmentDetector Detector(OSPlatform platform)
        {
            var mock = new Mock<IEnvironmentDetector>();
            mock.Setup(e => e.GetCurrentOSPlatform()).Returns(platform);
            return mock.Object;
        }

        private static void AssertScopedFactory<TService>(IServiceCollection services)
        {
            var descriptor = Assert.Single(services, sd => sd.ServiceType == typeof(TService));
            Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
            Assert.NotNull(descriptor.ImplementationFactory);
        }

        // ---- AddDb2Services --------------------------------------------------------------

        [Fact]
        public void AddDb2Services_Should_Register_Windows_Connection_On_Windows()
        {
            var services = new ServiceCollection();

            services.AddDb2Services(TestConnectionString, _configuration, Detector(OSPlatform.Windows));

            AssertScopedFactory<IWinDb2Connection>(services);
            AssertScopedFactory<IDb2Connection>(services);
            Assert.DoesNotContain(services, sd => sd.ServiceType == typeof(ILnxDb2Connection));
        }

        [Fact]
        public void AddDb2Services_Should_Register_Linux_Connection_On_Linux()
        {
            var services = new ServiceCollection();

            services.AddDb2Services(TestConnectionString, _configuration, Detector(OSPlatform.Linux));

            AssertScopedFactory<ILnxDb2Connection>(services);
            AssertScopedFactory<IDb2Connection>(services);
            Assert.DoesNotContain(services, sd => sd.ServiceType == typeof(IWinDb2Connection));
        }

        [Fact]
        public void AddDb2Services_Should_Throw_NotSupportedException_On_OSX()
        {
            var services = new ServiceCollection();

            var ex = Assert.Throws<NotSupportedException>(() =>
                services.AddDb2Services(TestConnectionString, _configuration, Detector(OSPlatform.OSX)));

            Assert.Contains("macOS", ex.Message);
            Assert.Empty(services);
        }

        [Fact]
        public void AddDb2Services_Should_Throw_NotSupportedException_On_Unknown_Platform()
        {
            Assert.Throws<NotSupportedException>(() =>
                new ServiceCollection().AddDb2Services(TestConnectionString, _configuration, Detector(OSPlatform.Create("Other"))));
        }

        [Fact]
        public void AddDb2Services_Should_Throw_ArgumentNullException_When_Services_Is_Null()
        {
            IServiceCollection? services = null;

            Assert.Throws<ArgumentNullException>(() =>
                services!.AddDb2Services(TestConnectionString, _configuration));
        }

        [Fact]
        public void AddDb2Services_Should_Throw_ArgumentNullException_When_EnvironmentDetector_Is_Null()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new ServiceCollection().AddDb2Services(TestConnectionString, _configuration, null!));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AddDb2Services_Should_Throw_ArgumentException_When_ConnectionString_Is_Invalid(string? connectionString)
        {
            Assert.ThrowsAny<ArgumentException>(() =>
                new ServiceCollection().AddDb2Services(connectionString!, _configuration));
        }

        [Fact]
        public void AddDb2Services_Should_Return_Same_ServiceCollection()
        {
            var services = new ServiceCollection();

            var result = services.AddDb2Services(TestConnectionString, _configuration, Detector(OSPlatform.Windows));

            Assert.Same(services, result);
        }

        [Fact]
        public void AddDb2Services_Should_Accept_Null_Configuration()
        {
            var services = new ServiceCollection();

            services.AddDb2Services(TestConnectionString, null, Detector(OSPlatform.Linux));

            AssertScopedFactory<IDb2Connection>(services);
        }

        [Fact]
        public void AddDb2Services_Called_Twice_Should_Not_Register_Duplicates()
        {
            var services = new ServiceCollection();

            services.AddDb2Services(TestConnectionString, _configuration, Detector(OSPlatform.Windows));
            services.AddDb2Services(TestConnectionString, _configuration, Detector(OSPlatform.Windows));

            AssertScopedFactory<IWinDb2Connection>(services);
            AssertScopedFactory<IDb2Connection>(services);
        }

        // ---- AddWinDb2Services / AddLnxDb2Services ---------------------------------------

        [Fact]
        public void AddWinDb2Services_Should_Register_Windows_Connection()
        {
            var services = new ServiceCollection();

            var result = services.AddWinDb2Services(TestConnectionString, _configuration);

            Assert.Same(services, result);
            AssertScopedFactory<IWinDb2Connection>(services);
            AssertScopedFactory<IDb2Connection>(services);
        }

        [Fact]
        public void AddLnxDb2Services_Should_Register_Linux_Connection()
        {
            var services = new ServiceCollection();

            var result = services.AddLnxDb2Services(TestConnectionString, _configuration);

            Assert.Same(services, result);
            AssertScopedFactory<ILnxDb2Connection>(services);
            AssertScopedFactory<IDb2Connection>(services);
        }

        [Fact]
        public void AddWinDb2Services_Should_Throw_ArgumentNullException_When_Services_Is_Null()
        {
            IServiceCollection? services = null;

            Assert.Throws<ArgumentNullException>(() =>
                services!.AddWinDb2Services(TestConnectionString, _configuration));
        }

        [Fact]
        public void AddLnxDb2Services_Should_Throw_ArgumentNullException_When_Services_Is_Null()
        {
            IServiceCollection? services = null;

            Assert.Throws<ArgumentNullException>(() =>
                services!.AddLnxDb2Services(TestConnectionString, _configuration));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AddWinDb2Services_Should_Throw_ArgumentException_When_ConnectionString_Is_Invalid(string? connectionString)
        {
            Assert.ThrowsAny<ArgumentException>(() =>
                new ServiceCollection().AddWinDb2Services(connectionString!, _configuration));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AddLnxDb2Services_Should_Throw_ArgumentException_When_ConnectionString_Is_Invalid(string? connectionString)
        {
            Assert.ThrowsAny<ArgumentException>(() =>
                new ServiceCollection().AddLnxDb2Services(connectionString!, _configuration));
        }

        // ---- Configuration-based registration --------------------------------------------

        private static IConfiguration Configuration(params (string Name, string? Value)[] connectionStrings)
            => new ConfigurationBuilder()
                .AddInMemoryCollection(connectionStrings.Select(cs => new KeyValuePair<string, string?>($"ConnectionStrings:{cs.Name}", cs.Value)))
                .Build();

        private static string? RegisteredConnectionString<TService>(IServiceCollection services)
            where TService : class
        {
            // The factory captures the connection string: resolve it on the right OS and read it back.
            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            var connection = (IDb2Connection)scope.ServiceProvider.GetRequiredService<TService>();
            return connection.GetDbConnection().ConnectionString;
        }

        [WindowsOnlyFact]
        public void AddDb2Services_From_Configuration_Should_Use_Default_Connection_String_Name()
        {
            var services = new ServiceCollection().AddDb2Services(Configuration(("Db2", TestConnectionString)));

            AssertScopedFactory<IWinDb2Connection>(services);
            Assert.Equal(TestConnectionString, RegisteredConnectionString<IWinDb2Connection>(services));
        }

        [WindowsOnlyFact]
        public void AddWinDb2Services_From_Configuration_Should_Use_Named_Connection_String()
        {
            const string reporting = "Provider=IBMDADB2;Database=REPORTS;";
            var configuration = Configuration(("Db2", TestConnectionString), ("Reporting", reporting));

            var services = new ServiceCollection().AddWinDb2Services(configuration, "Reporting");

            Assert.Equal(reporting, RegisteredConnectionString<IWinDb2Connection>(services));
        }

        [Fact]
        public void Configuration_Overloads_Should_Register_Without_Resolving()
        {
            var configuration = Configuration(("Db2", TestConnectionString));

            AssertScopedFactory<IWinDb2Connection>(new ServiceCollection().AddWinDb2Services(configuration));
            AssertScopedFactory<ILnxDb2Connection>(new ServiceCollection().AddLnxDb2Services(configuration));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Configuration_Overloads_Should_Throw_InvalidOperationException_When_Connection_String_Is_Missing_Or_Empty(string? value)
        {
            var configuration = value is null ? Configuration() : Configuration(("Db2", value));

            var exception = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddDb2Services(configuration));
            Assert.Contains("ConnectionStrings:Db2", exception.Message, StringComparison.Ordinal);
            Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddWinDb2Services(configuration));
            Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddLnxDb2Services(configuration));
        }

        [Fact]
        public void Configuration_Overloads_Should_Validate_Arguments()
        {
            var configuration = Configuration(("Db2", TestConnectionString));

            Assert.Throws<ArgumentNullException>(() => ((IServiceCollection)null!).AddDb2Services(configuration));
            Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddDb2Services((IConfiguration)null!));
            Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddWinDb2Services((IConfiguration)null!));
            Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddLnxDb2Services((IConfiguration)null!));
            Assert.ThrowsAny<ArgumentException>(() => new ServiceCollection().AddDb2Services(configuration, " "));
        }

        // ---- Resolution ------------------------------------------------------------------

        [WindowsOnlyFact]
        public void Resolved_IDb2Connection_Should_Be_Same_Instance_As_IWinDb2Connection_Within_Scope()
        {
            using var provider = new ServiceCollection()
                .AddWinDb2Services(TestConnectionString)
                .BuildServiceProvider();

            using var scope = provider.CreateScope();
            var winConnection = scope.ServiceProvider.GetRequiredService<IWinDb2Connection>();
            var connection = scope.ServiceProvider.GetRequiredService<IDb2Connection>();

            Assert.Same(winConnection, connection);
        }

        [WindowsOnlyFact]
        public void Resolved_Connections_Should_Differ_Across_Scopes()
        {
            using var provider = new ServiceCollection()
                .AddWinDb2Services(TestConnectionString)
                .BuildServiceProvider();

            using var scope1 = provider.CreateScope();
            using var scope2 = provider.CreateScope();

            Assert.NotSame(
                scope1.ServiceProvider.GetRequiredService<IDb2Connection>(),
                scope2.ServiceProvider.GetRequiredService<IDb2Connection>());
        }

        [WindowsOnlyFact]
        public void Resolving_Linux_Connection_On_Windows_Should_Throw_PlatformNotSupportedException()
        {
            using var provider = new ServiceCollection()
                .AddLnxDb2Services(TestConnectionString)
                .BuildServiceProvider();

            using var scope = provider.CreateScope();

            Assert.Throws<PlatformNotSupportedException>(() =>
                scope.ServiceProvider.GetRequiredService<ILnxDb2Connection>());
        }

        [LinuxOnlyFact]
        public void Resolving_Windows_Connection_On_Linux_Should_Throw_PlatformNotSupportedException()
        {
            using var provider = new ServiceCollection()
                .AddWinDb2Services(TestConnectionString)
                .BuildServiceProvider();

            using var scope = provider.CreateScope();

            Assert.Throws<PlatformNotSupportedException>(() =>
                scope.ServiceProvider.GetRequiredService<IWinDb2Connection>());
        }

        [LinuxOnlyFact]
        public void Resolved_IDb2Connection_Should_Be_Same_Instance_As_ILnxDb2Connection_Within_Scope()
        {
            using var provider = new ServiceCollection()
                .AddDb2Services(Configuration(("Db2", LinuxConnectionString)))
                .BuildServiceProvider();

            using var scope1 = provider.CreateScope();
            using var scope2 = provider.CreateScope();
            var lnxConnection = scope1.ServiceProvider.GetRequiredService<ILnxDb2Connection>();

            Assert.Same(lnxConnection, scope1.ServiceProvider.GetRequiredService<IDb2Connection>());
            Assert.NotSame(lnxConnection, scope2.ServiceProvider.GetRequiredService<IDb2Connection>());
        }
    }
}
