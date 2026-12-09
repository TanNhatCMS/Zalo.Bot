using System.Reflection;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Zalo.Bot.Tests.Integ.Framework.XunitExtensions;

public sealed class XunitTestFrameworkWithAssemblyFixture(IMessageSink messageSink) : XunitTestFramework(messageSink)
{
    protected override ITestFrameworkExecutor CreateExecutor(AssemblyName assemblyName)
        => new XunitTestFrameworkExecutorWithAssemblyFixture(
            assemblyName,
            SourceInformationProvider,
            DiagnosticMessageSink
        );
}
