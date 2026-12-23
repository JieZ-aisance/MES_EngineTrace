namespace EngineTrace.Domain.Tests;

public class ProcessParameterTests
{
    [Fact]
    public void BoreGrade_IsStoredAsUppercaseText_AndNotJudged()
    {
        var p = new ProcessParameter("缸孔 1 等级", ParameterType.BoreGrade, " b ");

        Assert.True(p.IsText);
        Assert.Equal("B", p.TextValue);
        Assert.Null(p.Value);
        Assert.Null(p.Unit);
        Assert.False(p.IsJudged);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("A1")]
    [InlineData("A-")]
    public void BoreGrade_NonLetter_IsRejected(string grade)
    {
        Assert.Throws<ValidationException>(() =>
            new ProcessParameter("缸孔 1 等级", ParameterType.BoreGrade, grade));
    }

    [Fact]
    public void BoreGrade_AsNumber_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            new ProcessParameter("缸孔 1 等级", ParameterType.BoreGrade, 2m, "-"));
    }

    [Fact]
    public void NumericType_AsText_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            new ProcessParameter("预热温度", ParameterType.Temperature, "117"));
    }

    [Theory]
    [InlineData(50, InspectionResult.OK)]   // 等于下限
    [InlineData(55, InspectionResult.OK)]   // 等于上限
    [InlineData(55.01, InspectionResult.NG)]
    [InlineData(49.99, InspectionResult.NG)]
    public void Numeric_WithLimits_IsJudged(double value, InspectionResult expected)
    {
        var p = new ProcessParameter("螺栓 1 扭矩", ParameterType.BoltTorque, (decimal)value, "N·m", 50m, 55m);

        Assert.False(p.IsText);
        Assert.Equal(expected, p.Result);
    }
}
