using System.Reflection;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Zalo.Bot.Tests.Integ.Framework;

public sealed class TestCaseOrderer : ITestCaseOrderer
{
    public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases)
        where TTestCase : ITestCase
    {
        return testCases
            .Select(tc =>
            {
                OrderedFactAttribute attribute = tc.TestMethod.Method
                    .ToRuntimeMethod()
                    .GetCustomAttribute<OrderedFactAttribute>()
                    ?? throw new InvalidOperationException(
                        $@"Test case ""{tc.DisplayName}"" doesn't have {nameof(OrderedFactAttribute)}."
                    );

                return new
                {
                    TestCase = tc,
                    Attribute = attribute,
                };
            })
            .OrderBy(x => x.Attribute.LineNumber)
            .Select(x => x.TestCase);
    }
}
