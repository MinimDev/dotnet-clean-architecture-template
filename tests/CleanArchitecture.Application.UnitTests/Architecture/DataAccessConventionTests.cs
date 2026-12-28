using System.Reflection;
using CleanArchitecture.Application.Common.Interfaces;
using Mediator;
using Shouldly;

namespace CleanArchitecture.Application.UnitTests.Architecture;

/// <summary>
/// Architecture tests (reflection-based, zero external packages) yang menegakkan
/// konvensi CQRS Data Access (Opsi A — R1, R2, R3, REL-03) secara otomatis di CI.
/// </summary>
public class DataAccessConventionTests
{
    private static readonly Assembly ApplicationAssembly = typeof(CleanArchitecture.Application.DependencyInjection).Assembly;

    [Fact]
    public void R1_CommandHandlers_MustNotDependOnIApplicationDbContext()
    {
        var commandHandlers = GetRequestHandlers()
            .Where(t => t.Namespace != null && t.Namespace.Contains(".Commands.", StringComparison.Ordinal))
            .ToList();

        commandHandlers.ShouldNotBeEmpty();

        var violations = new List<string>();
        foreach (var handler in commandHandlers)
        {
            foreach (var ctor in handler.GetConstructors())
            {
                if (ctor.GetParameters().Any(p => p.ParameterType == typeof(IApplicationDbContext)))
                {
                    violations.Add($"{handler.FullName} injects IApplicationDbContext (must use IUnitOfWork / IRepository<T>)");
                }
            }
        }

        violations.ShouldBeEmpty(string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void R2_QueryHandlers_MustNotDependOnIUnitOfWorkOrIRepository()
    {
        var queryHandlers = GetRequestHandlers()
            .Where(t => t.Namespace != null && t.Namespace.Contains(".Queries.", StringComparison.Ordinal))
            .ToList();

        queryHandlers.ShouldNotBeEmpty();

        var violations = new List<string>();
        foreach (var handler in queryHandlers)
        {
            foreach (var ctor in handler.GetConstructors())
            {
                foreach (var param in ctor.GetParameters())
                {
                    var pType = param.ParameterType;
                    var isUow = pType == typeof(IUnitOfWork);
                    var isRepo = (pType.IsGenericType && pType.GetGenericTypeDefinition() == typeof(IRepository<>))
                                 || pType.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRepository<>));

                    if (isUow || isRepo)
                    {
                        violations.Add($"{handler.FullName} injects {pType.Name} (must use read-only IApplicationDbContext)");
                    }
                }
            }
        }

        violations.ShouldBeEmpty(string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void R3_IApplicationDbContext_MustBeReadOnlyAndNotExposeSaveChanges()
    {
        var methods = typeof(IApplicationDbContext).GetMethods(BindingFlags.Public | BindingFlags.Instance);
        var saveMethods = methods
            .Where(m => m.Name.Contains("SaveChanges", StringComparison.OrdinalIgnoreCase))
            .Select(m => m.Name)
            .ToList();

        saveMethods.ShouldBeEmpty("IApplicationDbContext must remain read-only; mutations must go through IUnitOfWork.SaveChangesAsync.");
    }

    [Fact]
    public void REL03_IUnitOfWork_MustNotImplementIDisposable()
    {
        typeof(IDisposable).IsAssignableFrom(typeof(IUnitOfWork)).ShouldBeFalse(
            "Scoped DbContext lifetime is owned by the DI container; IUnitOfWork must not dispose it.");
    }

    private static IEnumerable<Type> GetRequestHandlers() =>
        ApplicationAssembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } &&
                        t.GetInterfaces().Any(i =>
                            i.IsGenericType &&
                            i.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)));
}
