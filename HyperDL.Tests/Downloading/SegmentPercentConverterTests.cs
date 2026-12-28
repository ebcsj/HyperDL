using System.Globalization;
using System.Windows;
using HyperDL;
using Xunit;

namespace HyperDL.Tests.Downloading;

public sealed class SegmentPercentConverterTests
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    [Fact]
    public void Convert_ComputesClampedPercentage()
    {
        var converter = new SegmentPercentConverter();
        var value = converter.Convert(
            new object?[] { 250L, 1000L },
            typeof(double),
            null,
            Culture);
        Assert.Equal(25d, Assert.IsType<double>(value));
    }

    [Theory]
    [InlineData(1500L, 1000L, 100d)]
    [InlineData(0L, 0L, 0d)]
    [InlineData(500L, 0L, 0d)]
    [InlineData(-10L, 1000L, 0d)]
    public void Convert_NormalizesEdgeInputs(long bytes, long expected, double result)
    {
        var converter = new SegmentPercentConverter();
        var value = converter.Convert(
            new object?[] { bytes, expected },
            typeof(double),
            null,
            Culture);
        Assert.Equal(result, Assert.IsType<double>(value));
    }

    [Fact]
    public void Convert_RejectsUnexpectedValueTypes()
    {
        var converter = new SegmentPercentConverter();
        Assert.Equal(0d, Assert.IsType<double>(converter.Convert(
            new object?[] { "250", 1000L }, typeof(double), null, Culture)));
        Assert.Equal(0d, Assert.IsType<double>(converter.Convert(
            Array.Empty<object?>(), typeof(double), null, Culture)));
    }

    [Fact]
    public void ConvertBack_IsExplicitlyUnsupported()
    {
        var converter = new SegmentPercentConverter();
        Assert.Throws<NotSupportedException>(() => converter.ConvertBack(
            25d,
            [typeof(long), typeof(long)],
            null,
            Culture));
    }
}

public sealed class NullToCollapsedConverterTests
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    [Fact]
    public void Null_Collapses_AndValue_IsVisible()
    {
        var converter = new NullToCollapsedConverter();
        Assert.Equal(Visibility.Collapsed, converter.Convert(null, typeof(Visibility), null, Culture));
        Assert.Equal(Visibility.Visible, converter.Convert("x", typeof(Visibility), null, Culture));
    }

    [Fact]
    public void ConvertBack_IsExplicitlyUnsupported()
    {
        var converter = new NullToCollapsedConverter();
        Assert.Throws<NotSupportedException>(() => converter.ConvertBack(
            Visibility.Visible, typeof(object), null, Culture));
    }
}

public sealed class NullToBoolConverterTests
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    [Fact]
    public void Null_IsTrue_AndValue_IsFalse()
    {
        var converter = new NullToBoolConverter();
        Assert.True(Assert.IsType<bool>(converter.Convert(null, typeof(bool), null, Culture)));
        Assert.False(Assert.IsType<bool>(converter.Convert(50d, typeof(bool), null, Culture)));
    }

    [Fact]
    public void ConvertBack_IsExplicitlyUnsupported()
    {
        var converter = new NullToBoolConverter();
        Assert.Throws<NotSupportedException>(() => converter.ConvertBack(
            true, typeof(object), null, Culture));
    }
}
