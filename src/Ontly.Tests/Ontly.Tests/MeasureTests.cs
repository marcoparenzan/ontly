using Ontly.Domain;
using Ontly.CSharp;

namespace Ontly.Tests;

public sealed class MeasureTests
{
    [Fact]
    public void Compile_GeneratesSevenDimensionVectorGenericMathAndImperialConversions()
    {
        var yaml = """
            context: Physics
            namespace: Acme.Physics
            dimensions:
              Length: { length: 1 }
              Temperature: { temperature: 1 }
            units:
              Metre: { symbol: m, dimension: Length, scale: 1 }
              Foot: { symbol: ft, dimension: Length, scale: 0.3048, system: Imperial }
              Kelvin: { symbol: K, dimension: Temperature, scale: 1 }
              Fahrenheit: { symbol: °F, dimension: Temperature, scale: 0.5555555555555556, offset: 255.3722222222222, system: Imperial }
            quantities:
              Distance:
                dimension: Length
                canonicalUnit: Metre
                units: [Foot]
              TemperatureValue:
                dimension: Temperature
                canonicalUnit: Kelvin
                units: [Fahrenheit]
            types:
              Trip:
                attributes:
                  distance: Distance
            """;

        var result = new ContractCompiler().Compile(yaml, new CSharpGenerator());

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        Assert.Contains("InternationalSystemMeasureUnit(int Length, int Mass, int Time, int ElectricCurrent, int Temperature, int AmountOfSubstance, int LuminousIntensity)", result.Code);
        Assert.Contains("Distance<TNumber>(TNumber Value) where TNumber : INumber<TNumber>", result.Code);
        Assert.Contains("TNumber.CreateChecked(0.3048)", result.Code);
        Assert.Contains("TNumber.CreateChecked(255.3722222222222)", result.Code);
        Assert.Contains("record Trip(Distance<double> Distance)", result.Code);
    }

    [Fact]
    public void Validate_RejectsUnitWithWrongDimension()
    {
        var yaml = """
            context: Physics
            namespace: Acme.Physics
            dimensions:
              Length: { length: 1 }
              Time: { time: 1 }
            units:
              Second: { symbol: s, dimension: Time }
            quantities:
              Distance:
                dimension: Length
                canonicalUnit: Second
            """;

        var result = new ContractCompiler().Compile(yaml, new CSharpGenerator());

        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "BCM005");
    }
}
