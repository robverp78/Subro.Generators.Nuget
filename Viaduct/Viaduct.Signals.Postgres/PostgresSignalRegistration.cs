using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using System;

namespace Viaduct.Signals
{
    /// <summary>Choosing PostgreSQL for signals.</summary>
    public static class PostgresSignalRegistration
    {
        /// <summary>
        /// Keeps signals in PostgreSQL and tells every server over <c>LISTEN</c>/<c>NOTIFY</c>, for several servers. The
        /// store and the bus are registered separately, so either can be replaced afterwards.
        /// </summary>
        /// <remarks>
        /// This makes a data source, and so a connection pool, of its own beside any the application has, each allowed the
        /// connection string's <c>Maximum Pool Size</c>. Where the server's connections are counted (a hosted plan's limit),
        /// prefer <see cref="UsePostgres(SignalServerBuilder, Func{IServiceProvider, NpgsqlDataSource}, Action{PostgresSignalOptions}?)"/>
        /// with the application's own.
        /// </remarks>
        public static SignalServerBuilder UsePostgres(this SignalServerBuilder builder, string connectionString, Action<PostgresSignalOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(connectionString);
            return builder.UsePostgresCore(_ => (NpgsqlDataSource.Create(connectionString), true), configure);
        }

        /// <summary>As <see cref="UsePostgres(SignalServerBuilder, string, Action{PostgresSignalOptions}?)"/>, on the application's own data source.</summary>
        public static SignalServerBuilder UsePostgres(this SignalServerBuilder builder, NpgsqlDataSource dataSource, Action<PostgresSignalOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(dataSource);
            return builder.UsePostgresCore(_ => (dataSource, false), configure);
        }

        /// <summary>
        /// As <see cref="UsePostgres(SignalServerBuilder, string, Action{PostgresSignalOptions}?)"/>, on a data source the
        /// application registers, such as the one its other database code uses, so the signals share its pool rather than
        /// keeping one of their own. The application disposes it. The listener holds one of its connections while it runs.
        /// </summary>
        /// <example>
        /// <code>
        /// signals.UsePostgres(services => services.GetRequiredKeyedService&lt;NpgsqlDataSource&gt;("main"))
        /// </code>
        /// </example>
        public static SignalServerBuilder UsePostgres(this SignalServerBuilder builder, Func<IServiceProvider, NpgsqlDataSource> dataSource,
            Action<PostgresSignalOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(dataSource);
            return builder.UsePostgresCore(provider => (dataSource(provider), false), configure);
        }

        static SignalServerBuilder UsePostgresCore(this SignalServerBuilder builder, Func<IServiceProvider, (NpgsqlDataSource Source, bool Owned)> source,
            Action<PostgresSignalOptions>? configure)
        {
            ArgumentNullException.ThrowIfNull(builder);
            var options = new PostgresSignalOptions();
            configure?.Invoke(options);

            builder.Services.TryAddSingleton(provider =>
            {
                var (dataSource, owned) = source(provider);
                return new PostgresSignalDatabase(dataSource, options, owned);
            });
            builder.UseStore<PostgresSignalStore>();
            builder.UseBus<PostgresSignalBus>();
            return builder;
        }
    }
}
