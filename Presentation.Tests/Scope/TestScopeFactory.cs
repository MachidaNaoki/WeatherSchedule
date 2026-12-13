using Moq;
using Presentation;

namespace Presentation.Tests;

internal static class TestScopeFactory
{
    public static IScopeFactory<T> Of<T>(T instance)
        where T : class
    {
        return CreateMock(instance, new Mock<IScope<T>>()).Object;
    }

    public static Mock<IScopeFactory<T>> CreateMock<T>(T instance, Mock<IScope<T>> scopeMock)
        where T : class
    {
        scopeMock.Setup(s => s.Instance).Returns(instance);
        var scopeFactoryMock = new Mock<IScopeFactory<T>>();
        scopeFactoryMock.Setup(f => f.Create()).Returns(scopeMock.Object);
        return scopeFactoryMock;
    }
}
