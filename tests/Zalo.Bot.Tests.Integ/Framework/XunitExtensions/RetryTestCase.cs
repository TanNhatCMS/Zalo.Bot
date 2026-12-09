using System.ComponentModel;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Zalo.Bot.Tests.Integ.Framework.XunitExtensions;

[Serializable]
public sealed class RetryTestCase : XunitTestCase
{
    private int _maxRetries;
    private int _delaySeconds;
    private string _exceptionTypeFullName = default!;

    [EditorBrowsable(EditorBrowsableState.Never)]
    [Obsolete("Called by the de-serializer", true)]
    public RetryTestCase()
    { }

    public RetryTestCase(
        IMessageSink diagnosticMessageSink,
        Xunit.Sdk.TestMethodDisplay testMethodDisplay,
        ITestMethod testMethod,
        int maxRetries,
        int delaySeconds,
        string exceptionTypeFullName)
        : base(
            diagnosticMessageSink,
            testMethodDisplay,
            Xunit.Sdk.TestMethodDisplayOptions.All,
            testMethod)
    {
        _maxRetries = maxRetries;
        _delaySeconds = delaySeconds;
        _exceptionTypeFullName = exceptionTypeFullName ??
                                 throw new ArgumentNullException(nameof(exceptionTypeFullName));
    }

    protected override string? GetSkipReason(IAttributeInfo factAttribute)
    {
        string? configuredSkip = base.GetSkipReason(factAttribute);
        if (!string.IsNullOrEmpty(configuredSkip))
        {
            return configuredSkip;
        }

        return ConfigurationProvider.IsConfigured()
            ? null
            : Constants.MissingApiTokenSkipReason;
    }

    /// <inheritdoc cref="XunitTestCase"/>
    public override async Task<RunSummary> RunAsync(
        IMessageSink diagnosticMessageSink,
        IMessageBus messageBus,
        object[] constructorArguments,
        ExceptionAggregator aggregator,
        CancellationTokenSource cancellationTokenSource)
    {
        if (!string.IsNullOrEmpty(SkipReason))
        {
            return await base.RunAsync(
                diagnosticMessageSink,
                messageBus,
                constructorArguments,
                aggregator,
                cancellationTokenSource
            );
        }

        int runCount = 0;
        while (true)
        {
            DelayedMessageBus delayedMessageBus = new(messageBus);

            string testName = DisplayName;
            if (runCount > 0)
            {
                testName += $"\n\nRETRY:{runCount}";
            }

            try
            {
                if (TestsFixture.Instance.IsInitialized)
                {
                    await TestsFixture.Instance.SendTestCaseNotificationAsync(testName);
                }
            }
            catch (Exception e)
            {
                Xunit.Sdk.DiagnosticMessage message = new(
                    format: $"Couldn't send test name notification for test '{{0}}'.\n\n{e}",
                    DisplayName
                );
                diagnosticMessageSink.OnMessage(message);
            }

            RunSummary summary = await base.RunAsync(
                diagnosticMessageSink,
                delayedMessageBus,
                constructorArguments,
                aggregator,
                cancellationTokenSource
            );

            runCount += 1;

            bool testRunHasUnexpectedErrors = aggregator.HasExceptions || summary.Failed is 0;
            bool retryExceeded = runCount > _maxRetries;
            bool testRunHasExpectedException = summary.Failed is 1 &&
                                               !delayedMessageBus.ContainsException(_exceptionTypeFullName);

            if (testRunHasUnexpectedErrors || retryExceeded || testRunHasExpectedException)
            {
                delayedMessageBus.Dispose();
                return summary;
            }

            diagnosticMessageSink.OnMessage(new Xunit.Sdk.DiagnosticMessage(
                format: "Execution of '{0}' failed (attempt #{1}), retrying in {2} seconds...",
                DisplayName,
                runCount,
                _delaySeconds
            ));

            await Task.Delay(_delaySeconds * 1_000, cancellationTokenSource.Token);
        }
    }

    public override void Serialize(IXunitSerializationInfo data)
    {
        base.Serialize(data);

        data.AddValue(nameof(OrderedFactAttribute.MaxRetries), _maxRetries);
        data.AddValue(nameof(OrderedFactAttribute.DelaySeconds), _delaySeconds);
        data.AddValue(nameof(OrderedFactAttribute.ExceptionTypeFullName), _exceptionTypeFullName);
    }

    public override void Deserialize(IXunitSerializationInfo data)
    {
        base.Deserialize(data);

        _maxRetries = data.GetValue<int>(nameof(OrderedFactAttribute.MaxRetries));
        _delaySeconds = data.GetValue<int>(nameof(OrderedFactAttribute.DelaySeconds));
        _exceptionTypeFullName = data.GetValue<string>(nameof(OrderedFactAttribute.ExceptionTypeFullName));
    }
}
