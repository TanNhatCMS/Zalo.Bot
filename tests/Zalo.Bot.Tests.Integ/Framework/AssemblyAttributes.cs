using Zalo.Bot.Tests.Integ.Framework;
using Zalo.Bot.Tests.Integ.Framework.XunitExtensions;

[assembly: TestFramework(Constants.TestFramework, Constants.AssemblyName)]
[assembly: AssemblyFixture(typeof(TestsFixture))]
[assembly: TestCollectionOrderer(Constants.TestCollectionOrderer, Constants.AssemblyName)]
[assembly: CollectionBehavior(DisableTestParallelization = true)]
