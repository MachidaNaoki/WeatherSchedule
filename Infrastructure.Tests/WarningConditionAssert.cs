using Domain;
using Xunit;

namespace Infrastructure.Tests;

public static class WarningConditionAssert
{
    public static void SameConditions<TKey>(
        IReadOnlyDictionary<TKey, WarningConditionSet> expected,
        IReadOnlyDictionary<TKey, WarningConditionSet> actual)
        where TKey : notnull
    {
        Assert.Equal(expected.Count, actual.Count);
        foreach (var (key, expectedSet) in expected)
        {
            Assert.True(actual.TryGetValue(key, out var actualSet));
            Assert.True(actualSet!.Value.SetEquals(expectedSet.Value));
        }
    }
}
