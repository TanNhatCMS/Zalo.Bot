using Xunit.Abstractions;
using Xunit.Sdk;

namespace Zalo.Bot.Tests.Integ.Framework.XunitExtensions;

public sealed class XunitTestCollectionRunnerWithAssemblyFixture(
    Dictionary<Type, object> assemblyFixtureMappings,
    ITestCollection testCollection,
    IEnumerable<IXunitTestCase> testCases,
    IMessageSink diagnosticMessageSink,
    IMessageBus messageBus,
    ITestCaseOrderer testCaseOrderer,
    ExceptionAggregator aggregator,
    CancellationTokenSource cancellationTokenSource)
    : XunitTestCollectionRunner(
        testCollection,
        testCases,
        diagnosticMessageSink,
        messageBus,
        testCaseOrderer,
        aggregator,
        cancellationTokenSource)
{
    private readonly IMessageSink _diagnosticMessageSink = diagnosticMessageSink;

    protected override async Task<RunSummary> RunTestClassAsync(
        ITestClass testClass,
        IReflectionTypeInfo @class,
        IEnumerable<IXunitTestCase> testCases)
    {
        Dictionary<Type, object> combinedFixtures = new(assemblyFixtureMappings);
        foreach ((Type key, object value) in CollectionFixtureMappings)
        {
            combinedFixtures[key] = value;
        }

        XunitTestClassRunner runner = new(
            testClass,
            @class,
            testCases,
            _diagnosticMessageSink,
            MessageBus,
            TestCaseOrderer,
            new(Aggregator),
            CancellationTokenSource,
            combinedFixtures
        );

        return await runner.RunAsync();
    }
}
