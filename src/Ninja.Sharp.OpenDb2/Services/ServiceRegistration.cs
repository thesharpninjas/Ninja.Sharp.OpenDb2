// (c) 2024 thesharpninjas
// This code is licensed under MIT license (see LICENSE.txt for details)

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Ninja.Sharp.OpenDb2.Interfaces;
using Ninja.Sharp.OpenDb2.Utilities;
using OpenDb2.Interfaces;
using OpenDb2.Drivers.Linux;
using OpenDb2.Drivers.Windows;
using OpenDb2.Interfaces.Linux;
using OpenDb2.Interfaces.Windows;
using System.Runtime.InteropServices;

namespace OpenDb2.Services
{
    /// <summary>
    /// Provides extension methods on <see cref="IServiceCollection"/> for registering DB2 connection services.
    /// </summary>
    /// <remarks>
    /// Registrations use <c>TryAdd</c> semantics: calling a registration method more than once
    /// keeps the first registration instead of adding duplicates.
    /// </remarks>
    public static class ServiceRegistration
    {
        private const string MacOsNotSupportedMessage =
            "macOS is not supported: this package ships the Linux IBM DB2 driver (Net.IBM.Data.Db2-lnx), " +
            "which cannot run on macOS.";

        /// <summary>
        /// Registers the appropriate DB2 connection as a scoped service based on the current operating system.
        /// On Windows it registers <see cref="IWinDb2Connection"/>; on Linux it registers <see cref="ILnxDb2Connection"/>.
        /// In both cases <see cref="IDb2Connection"/> resolves to the same scoped instance.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/> to add the service to.</param>
        /// <param name="connectionString">The DB2 connection string.</param>
        /// <param name="config">The application configuration (reserved for future use; may be <see langword="null"/>).</param>
        /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
        /// <exception cref="NotSupportedException">Thrown when the current OS platform is not supported (including macOS).</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is null, empty, or whitespace.</exception>
        public static IServiceCollection AddDb2Services(
            this IServiceCollection services,
            string connectionString,
            IConfiguration? config = null)
        {
            return AddDb2Services(services, connectionString, config, new EnvironmentDetector());
        }

        /// <summary>
        /// Registers the appropriate DB2 connection as a scoped service based on the detected operating system.
        /// This overload accepts an <see cref="IEnvironmentDetector"/> for testability.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/> to add the service to.</param>
        /// <param name="connectionString">The DB2 connection string.</param>
        /// <param name="config">The application configuration (reserved for future use; may be <see langword="null"/>).</param>
        /// <param name="environmentDetector">The detector used to identify the current OS platform.</param>
        /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
        /// <exception cref="NotSupportedException">Thrown when the current OS platform is not supported (including macOS).</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> or <paramref name="environmentDetector"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is null, empty, or whitespace.</exception>
        public static IServiceCollection AddDb2Services(
            this IServiceCollection services,
            string connectionString,
            IConfiguration? config,
            IEnvironmentDetector environmentDetector)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
            ArgumentNullException.ThrowIfNull(environmentDetector);

            var os = environmentDetector.GetCurrentOSPlatform();

            if (os == OSPlatform.Windows)
                return AddWinDb2Services(services, connectionString, config);

            if (os == OSPlatform.Linux)
                return AddLnxDb2Services(services, connectionString, config);

            if (os == OSPlatform.OSX)
                throw new NotSupportedException(MacOsNotSupportedMessage);

            throw new NotSupportedException("Unsupported operating system platform.");
        }

        /// <summary>
        /// Registers <see cref="IWinDb2Connection"/> (and <see cref="IDb2Connection"/>) as a scoped service for Windows environments.
        /// Use this method when the application is known to run exclusively on Windows.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/> to add the service to.</param>
        /// <param name="connectionString">The OleDb connection string for the DB2 instance.</param>
        /// <param name="config">The application configuration (reserved for future use; may be <see langword="null"/>).</param>
        /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is null, empty, or whitespace.</exception>
        /// <remarks>
        /// Resolving the connection on a non-Windows OS throws <see cref="PlatformNotSupportedException"/>.
        /// </remarks>
        public static IServiceCollection AddWinDb2Services(this IServiceCollection services, string connectionString, IConfiguration? config = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            services.TryAddScoped<IWinDb2Connection>(_ => CreateWinConnection(connectionString));
            services.TryAddScoped<IDb2Connection>(sp => sp.GetRequiredService<IWinDb2Connection>());

            return services;
        }

        /// <summary>
        /// Registers <see cref="ILnxDb2Connection"/> (and <see cref="IDb2Connection"/>) as a scoped service for Linux environments.
        /// Use this method when the application is known to run exclusively on Linux.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/> to add the service to.</param>
        /// <param name="connectionString">The IBM DB2 connection string for the DB2 instance.</param>
        /// <param name="config">The application configuration (reserved for future use; may be <see langword="null"/>).</param>
        /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionString"/> is null, empty, or whitespace.</exception>
        /// <remarks>
        /// Resolving the connection on an OS other than Linux throws <see cref="PlatformNotSupportedException"/>.
        /// </remarks>
        public static IServiceCollection AddLnxDb2Services(this IServiceCollection services, string connectionString, IConfiguration? config = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            services.TryAddScoped<ILnxDb2Connection>(_ => CreateLnxConnection(connectionString));
            services.TryAddScoped<IDb2Connection>(sp => sp.GetRequiredService<ILnxDb2Connection>());

            return services;
        }

        /// <summary>
        /// The connection string name used by the configuration-based registration methods when none is specified:
        /// <c>ConnectionStrings:Db2</c>.
        /// </summary>
        public const string DefaultConnectionStringName = "Db2";

        /// <summary>
        /// Registers the appropriate DB2 connection for the current operating system, reading the connection string
        /// from the <c>ConnectionStrings</c> section of the configuration.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/> to add the service to.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="connectionStringName">The name of the connection string; defaults to <see cref="DefaultConnectionStringName"/>.</param>
        /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
        /// <remarks>
        /// The connection string is read once, at registration time, so a missing value is reported at startup.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> or <paramref name="configuration"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionStringName"/> is null, empty, or whitespace.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the connection string is missing or empty.</exception>
        /// <exception cref="NotSupportedException">Thrown when the current OS platform is not supported (including macOS).</exception>
        public static IServiceCollection AddDb2Services(this IServiceCollection services, IConfiguration configuration, string connectionStringName = DefaultConnectionStringName)
        {
            ArgumentNullException.ThrowIfNull(services);
            return AddDb2Services(services, GetConnectionString(configuration, connectionStringName), configuration);
        }

        /// <summary>
        /// Registers <see cref="IWinDb2Connection"/> (and <see cref="IDb2Connection"/>) for Windows, reading the connection string
        /// from the <c>ConnectionStrings</c> section of the configuration.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/> to add the service to.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="connectionStringName">The name of the connection string; defaults to <see cref="DefaultConnectionStringName"/>.</param>
        /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> or <paramref name="configuration"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionStringName"/> is null, empty, or whitespace.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the connection string is missing or empty.</exception>
        public static IServiceCollection AddWinDb2Services(this IServiceCollection services, IConfiguration configuration, string connectionStringName = DefaultConnectionStringName)
        {
            ArgumentNullException.ThrowIfNull(services);
            return AddWinDb2Services(services, GetConnectionString(configuration, connectionStringName), configuration);
        }

        /// <summary>
        /// Registers <see cref="ILnxDb2Connection"/> (and <see cref="IDb2Connection"/>) for Linux, reading the connection string
        /// from the <c>ConnectionStrings</c> section of the configuration.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/> to add the service to.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="connectionStringName">The name of the connection string; defaults to <see cref="DefaultConnectionStringName"/>.</param>
        /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> or <paramref name="configuration"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="connectionStringName"/> is null, empty, or whitespace.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the connection string is missing or empty.</exception>
        public static IServiceCollection AddLnxDb2Services(this IServiceCollection services, IConfiguration configuration, string connectionStringName = DefaultConnectionStringName)
        {
            ArgumentNullException.ThrowIfNull(services);
            return AddLnxDb2Services(services, GetConnectionString(configuration, connectionStringName), configuration);
        }

        private static string GetConnectionString(IConfiguration configuration, string connectionStringName)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionStringName);

            var connectionString = configuration.GetConnectionString(connectionStringName);

            return string.IsNullOrWhiteSpace(connectionString)
                ? throw new InvalidOperationException($"Connection string '{connectionStringName}' was not found or is empty (configuration key 'ConnectionStrings:{connectionStringName}').")
                : connectionString;
        }

        private static WinDb2Connection CreateWinConnection(string connectionString)
        {
            if (!OperatingSystem.IsWindows())
                throw new PlatformNotSupportedException("IWinDb2Connection relies on System.Data.OleDb and is only supported on Windows.");

            return new WinDb2Connection(connectionString);
        }

        private static LnxDb2Connection CreateLnxConnection(string connectionString)
        {
            if (OperatingSystem.IsMacOS())
                throw new PlatformNotSupportedException(MacOsNotSupportedMessage);

            if (!OperatingSystem.IsLinux())
                throw new PlatformNotSupportedException("ILnxDb2Connection relies on the Linux IBM DB2 driver and is only supported on Linux.");

            return new LnxDb2Connection(connectionString);
        }
    }
}
