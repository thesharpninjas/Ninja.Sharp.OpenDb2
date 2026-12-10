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
    }
}
