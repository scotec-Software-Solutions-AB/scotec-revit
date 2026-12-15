// Copyright © 2023 - 2026 Olaf Meyer
// Copyright © 2023 - 2026 scotec Software Solutions AB, www.scotec.com
// This file is licensed to you under the MIT license.

using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;

namespace Scotec.Revit;

/// <summary>
///     Extension methods for registering the application-lifetime Revit context singletons
///     (<see cref="Scotec.Revit.IGlobalRevitContext" /> / <see cref="Scotec.Revit.IGlobalRevitUiContext" />) into an
///     <see cref="Microsoft.Extensions.DependencyInjection.IServiceCollection" />.
/// </summary>
public static class RevitGlobalContextServiceExtensions
{
    /// <summary>
    ///     Registers <see cref="Scotec.Revit.GlobalRevitContext" /> as <see cref="Scotec.Revit.IGlobalRevitContext" /> in the
    ///     service collection. Use this overload for DB-level add-ins (<see cref="Scotec.Revit.RevitDbApp" />)
    ///     that do not have a <see cref="Autodesk.Revit.UI.UIApplication" />.
    /// </summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="application">
    ///     The <see cref="Autodesk.Revit.ApplicationServices.ControlledApplication" /> provided by Revit at add-in startup.
    /// </param>
    /// <returns>The same <see cref="Microsoft.Extensions.DependencyInjection.IServiceCollection" /> for chaining.</returns>
    /// <exception cref="System.ArgumentNullException">
    ///     Thrown when <paramref name="services" /> or <paramref name="application" /> is <c>null</c>.
    /// </exception>
    public static IServiceCollection AddGlobalRevitContext(
        this IServiceCollection services,
        ControlledApplication application)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(application);

        var context = new GlobalRevitContext(application);
        services.TryAddSingleton<IGlobalRevitContext>(context);

        return services;
    }

    /// <summary>
    ///     Registers <see cref="Scotec.Revit.GlobalRevitUiContext" /> as both <see cref="Scotec.Revit.IGlobalRevitUiContext" />
    ///     and <see cref="Scotec.Revit.IGlobalRevitContext" /> in the service collection, sharing a single instance.
    ///     Use this overload for UI add-ins (<see cref="Scotec.Revit.RevitApp" />) that have a
    ///     <see cref="Autodesk.Revit.UI.UIApplication" />.
    /// </summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="application">
    ///     The <see cref="Autodesk.Revit.UI.UIControlledApplication" /> provided by Revit at add-in startup.
    /// </param>
    /// <returns>The same <see cref="Microsoft.Extensions.DependencyInjection.IServiceCollection" /> for chaining.</returns>
    /// <exception cref="System.ArgumentNullException">
    ///     Thrown when <paramref name="services" /> or <paramref name="application" /> is <c>null</c>.
    /// </exception>
    public static IServiceCollection AddGlobalRevitContext(
        this IServiceCollection services,
        UIControlledApplication application)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(application);

        var context = new GlobalRevitUiContext(application);
        services.TryAddSingleton<IGlobalRevitUiContext>(context);
        services.TryAddSingleton<IGlobalRevitContext>(context);

        return services;
    }
}

/// <summary>
///     Extension methods for registering <see cref="Scotec.Revit.RevitTaskDispatcher" /> and the obsolete
///     <see cref="Scotec.Revit.RevitTask" /> into an
///     <see cref="Microsoft.Extensions.DependencyInjection.IServiceCollection" />.
/// </summary>
public static class RevitTaskServiceExtensions
{
    /// <summary>
    ///     Registers <see cref="Scotec.Revit.RevitTaskDispatcher" /> as a singleton in the service collection.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="Scotec.Revit.RevitTaskDispatcher" /> wraps a Revit <c>ExternalEvent</c> and marshals work onto the Revit
    ///         API thread. Because <c>ExternalEvent</c> must be created inside a valid Revit API context, the instance is created
    ///         eagerly during add-in startup: the framework resolves it right after the host has been built, before the add-in's
    ///         startup method runs. It receives an optional <see cref="Microsoft.Extensions.Logging.ILoggerFactory" /> from the
    ///         container to log failures of work scheduled with <c>Post</c>. Its <see cref="RevitTaskDispatcherOptions" /> are taken
    ///         from <see cref="Microsoft.Extensions.Options.IOptions{TOptions}" />, so they can be configured with
    ///         <c>services.Configure&lt;RevitTaskDispatcherOptions&gt;(...)</c>, configuration binding or the overload that takes a callback.
    ///     </para>
    ///     <para>
    ///         <see cref="Scotec.Revit.IRevitTaskDispatcher{TService}" /> is registered as an open generic that delegates to
    ///         this dispatcher, so consumers can state the service they need on the Revit thread in their constructor.
    ///         It is backed by the typed <c>RunWith</c> / <c>PostWith</c> methods of the dispatcher.
    ///     </para>
    ///     <para>
    ///         Nothing is registered if a <see cref="Scotec.Revit.RevitTaskDispatcher" /> registration already exists.
    ///         The container owns the instance and disposes it when the host is disposed; <c>Dispose</c> can safely be called
    ///         more than once.
    ///     </para>
    /// </remarks>
    /// <param name="services">The service collection to register into.</param>
    /// <returns>The same <see cref="Microsoft.Extensions.DependencyInjection.IServiceCollection" /> for chaining.</returns>
    /// <exception cref="System.ArgumentNullException">
    ///     Thrown when <paramref name="services" /> is <c>null</c>.
    /// </exception>
    public static IServiceCollection AddRevitTaskDispatcher(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddOptions<RevitTaskDispatcherOptions>();
        EagerSingletonRegistration.TryAddEagerSingleton(
            services,
            serviceProvider => new RevitTaskDispatcher(
                null,
                serviceProvider.GetService<ILoggerFactory>(),
                serviceProvider.GetService<IOptions<RevitTaskDispatcherOptions>>()?.Value));
        services.TryAddSingleton(typeof(IRevitTaskDispatcher<>), typeof(RevitTaskDispatcher<>));

        return services;
    }

    /// <summary>
    ///     Registers a <see cref="Scotec.Revit.RevitTaskDispatcher" /> like <see cref="AddRevitTaskDispatcher(IServiceCollection)" />
    ///     and configures <see cref="RevitTaskDispatcherOptions" /> with <paramref name="configure" />.
    /// </summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="configure">A callback that configures the dispatcher options.</param>
    /// <returns>The same <see cref="Microsoft.Extensions.DependencyInjection.IServiceCollection" /> for chaining.</returns>
    /// <exception cref="System.ArgumentNullException">
    ///     Thrown when <paramref name="services" /> or <paramref name="configure" /> is <c>null</c>.
    /// </exception>
    public static IServiceCollection AddRevitTaskDispatcher(this IServiceCollection services, Action<RevitTaskDispatcherOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.Configure(configure);

        return services.AddRevitTaskDispatcher();
    }

    /// <summary>
    ///     Obsolete. Use <see cref="AddRevitTaskDispatcher(IServiceCollection)" /> instead.
    /// </summary>
    [Obsolete("AddRevitTask has been renamed to AddRevitTaskDispatcher. This method will be removed in a future version.")]
    public static IServiceCollection AddRevitTask(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        EagerSingletonRegistration.TryAddEagerSingleton(
            services,
            serviceProvider => new RevitTask(null, serviceProvider.GetService<ILoggerFactory>()));

        return services;
    }
}

/// <summary>
///     Extension methods for registering <see cref="Scotec.Revit.IRevitScopeFactory" /> into an
///     <see cref="Microsoft.Extensions.DependencyInjection.IServiceCollection" />.
/// </summary>
public static class RevitScopeFactoryServiceExtensions
{
    /// <summary>
    ///     Registers <see cref="Scotec.Revit.RevitScopeFactory" /> as <see cref="Scotec.Revit.IRevitScopeFactory" />
    ///     and <see cref="Scotec.Revit.IRevitDocumentScopeFactory" /> in the service collection, together with
    ///     <see cref="Scotec.Revit.IRevitContextFreeScopeFactory" /> and the
    ///     open generic <see cref="Scotec.Revit.IScopedServiceFactory{TService}" />.
    /// </summary>
    /// <remarks>
    ///     Call this method in <c>OnConfigure</c> to opt in to Revit-aware scope creation. When
    ///     registered, <see cref="Scotec.Revit.IRevitScopeFactory" /> (and the standard
    ///     <see cref="Microsoft.Extensions.DependencyInjection.IServiceScopeFactory" />) will resolve
    ///     to <see cref="Scotec.Revit.RevitScopeFactory" />, which automatically manages
    ///     <see cref="Scotec.Revit.IRevitContext" /> registration based on the active entry point kind.
    ///     Add-ins that do not require cross-add-in context sharing do not need to call this method.
    ///     All registrations have a scoped lifetime so that the factories observe the Revit context of the scope they
    ///     are resolved in. A registration that already exists is not replaced.
    /// </remarks>
    /// <param name="services">The service collection to register into.</param>
    /// <returns>The same <see cref="Microsoft.Extensions.DependencyInjection.IServiceCollection" /> for chaining.</returns>
    /// <exception cref="System.ArgumentNullException">
    ///     Thrown when <paramref name="services" /> is <c>null</c>.
    /// </exception>
    public static IServiceCollection AddRevitScopeFactory(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddScoped<IRevitScopeFactory, RevitScopeFactory>();
        services.TryAddScoped<IRevitDocumentScopeFactory>(sp =>
            sp.GetRequiredService<IRevitScopeFactory>() as IRevitDocumentScopeFactory
            ?? throw new InvalidOperationException(
                $"The registered {nameof(IRevitScopeFactory)} does not implement {nameof(IRevitDocumentScopeFactory)}."));
        services.TryAddScoped<IRevitContextFreeScopeFactory, RevitContextFreeScopeFactory>();
        services.TryAddScoped(typeof(IScopedServiceFactory<>), typeof(ScopedServiceFactory<>));

        return services;
    }
}
