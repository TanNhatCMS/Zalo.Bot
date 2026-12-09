using System.Runtime.CompilerServices;
using Xunit.Sdk;

namespace Zalo.Bot.Tests.Integ.Framework;

/// <summary>
/// Attribute applied to integration test methods. Tests within a collection execute in source line order
/// and retry once on transient <see cref="TaskCanceledException"/> when configured.
/// </summary>
[XunitTestCaseDiscoverer(Constants.TestCaseDiscoverer, Constants.AssemblyName)]
[AttributeUsage(AttributeTargets.Method)]
public sealed class OrderedFactAttribute : FactAttribute
{
    private readonly int _maxRetries = 1;
    private readonly int _delaySeconds = 30;
    private readonly Type _exceptionType = typeof(TaskCanceledException);

    public int LineNumber { get; }

    public int MaxRetries
    {
        get => _maxRetries;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _maxRetries = value;
        }
    }

    public int DelaySeconds
    {
        get => _delaySeconds;
        init
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            _delaySeconds = value;
        }
    }

    public Type ExceptionType
    {
        get => _exceptionType;
        init
        {
            if (!typeof(Exception).IsAssignableFrom(value))
            {
                throw new ArgumentException("Type should be an Exception", nameof(ExceptionType));
            }

            _exceptionType = value;
        }
    }

    internal string? ExceptionTypeFullName => _exceptionType.FullName;

    public OrderedFactAttribute(string description, [CallerLineNumber] int line = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(line, 1);
        if (!string.IsNullOrWhiteSpace(description))
        {
            DisplayName = description;
        }

        LineNumber = line;
    }
}
