using System.Reflection;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Zalo.Bot.Tests.Integ.Framework.XunitExtensions;

public sealed class XunitTestAssemblyRunnerWithAssemblyFixture(
    ITestAssembly testAssembly,
    IEnumerable<IXunitTestCase> testCases,
    IMessageSink diagnosticMessageSink,
    IMessageSink executionMessageSink,
    ITestFrameworkExecutionOptions executionOptions)
    : XunitTestAssemblyRunner(
        testAssembly,
        testCases,
        diagnosticMessageSink,
        executionMessageSink,
        executionOptions)
{
    private readonly Dictionary<Type, object> _assemblyFixtureMappings = [];

    protected override async Task AfterTestAssemblyStartingAsync()
    {
        await base.AfterTestAssemblyStartingAsync();

        Aggregator.Run(() =>
        {
            List<AssemblyFixtureAttribute> fixturesAttrs = ((IReflectionAssemblyInfo)TestAssembly.Assembly)
                .Assembly
                .GetCustomAttributes<AssemblyFixtureAttribute>()
                .ToList();

            foreach (AssemblyFixtureAttribute fixtureAttr in fixturesAttrs)
            {
                Type type = fixtureAttr.FixtureType;

                ConstructorInfo[] ctors = type.GetConstructors();
                if (ctors.Length > 1)
                {
                    throw new InvalidOperationException("Assembly fixture can only have a single constructor");
                }

                ConstructorInfo ctor = ctors.Single();
                ParameterInfo[] parameters = ctor.GetParameters();
                if (parameters.Length > 1)
                {
                    throw new InvalidOperationException(
                        $"Assembly fixture constructor can only have a single parameter of type {nameof(IMessageSink)}"
                    );
                }

                ParameterInfo? parameter = parameters.SingleOrDefault();
                if (parameter is not null && parameter.ParameterType != typeof(IMessageSink))
                {
                    throw new InvalidOperationException(
                        $"Assembly fixture constructor can only have a parameter of type {nameof(IMessageSink)}"
                    );
                }

                object fixture = ctor.Invoke(parameters.Length == 1
                    ? [DiagnosticMessageSink]
                    : []
                );

                _assemblyFixtureMappings[fixtureAttr.FixtureType] = fixture;
            }
        });
    }

    protected override Task BeforeTestAssemblyFinishedAsync()
    {
        foreach (IDisposable disposable in _assemblyFixtureMappings.Values.OfType<IDisposable>())
        {
            Aggregator.Run(disposable.Dispose);
        }

        return base.BeforeTestAssemblyFinishedAsync();
    }

    protected override async Task<RunSummary> RunTestCollectionAsync(
        IMessageBus messageBus,
        ITestCollection testCollection,
        IEnumerable<IXunitTestCase> testCases,
        CancellationTokenSource cancellationTokenSource)
    {
        ExceptionAggregator exceptionAggregator = new(Aggregator);
        XunitTestCollectionRunnerWithAssemblyFixture runner = new(
            _assemblyFixtureMappings,
            testCollection,
            testCases,
            DiagnosticMessageSink,
            messageBus,
            TestCaseOrderer,
            exceptionAggregator,
            cancellationTokenSource
        );

        RunSummary runSummary = await runner.RunAsync();

        if (_assemblyFixtureMappings.TryGetValue(typeof(TestsFixture), out object? value)
            && value is TestsFixture testsFixture)
        {
            testsFixture.RunSummary.Aggregate(runSummary);
        }

        return runSummary;
    }
}
