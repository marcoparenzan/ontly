using Ontly.Domain;
using Ontly.CSharp;

namespace Ontly.Tests;

public sealed class CompilerTests
{
    [Fact]
    public void Compile_GeneratesDomainTypesAndInterface()
    {
        var result = new ContractCompiler().Compile(ValidContract, new CSharpGenerator());

        Assert.True(result.Success);
        Assert.Contains("record struct CustomerName", result.Code);
        Assert.Contains("record Customer(CustomerName Name, OrderCount Orders)", result.Code);
        Assert.Contains("Task<Customer> GetAsync(CustomerId input", result.Code);
    }

    [Fact]
    public void Compile_RejectsPrimitiveAttribute()
    {
        var yaml = ValidContract.Replace("CustomerName\n      orders: OrderCount", "string\n      orders: OrderCount");

        var result = new ContractCompiler().Compile(yaml, new CSharpGenerator());

        Assert.False(result.Success);
        Assert.Contains(result.Diagnostics, d => d.Code == "BCS100" && d.Message.Contains("Customer.name"));
    }

    [Fact]
    public void Compile_RejectsLegacyFieldsKeyword()
    {
        var yaml = ValidContract.Replace("attributes:", "fields:");

        var result = new ContractCompiler().Compile(yaml, new CSharpGenerator());

        Assert.False(result.Success);
        Assert.Contains(result.Diagnostics, d => d.Code == "BCS009" && d.Message.Contains("rename it to 'attributes'"));
    }

    [Fact]
    public void Compile_RejectsUnknownDomainType()
    {
        var yaml = ValidContract.Replace("orders: OrderCount", "orders: MissingCount");

        var result = new ContractCompiler().Compile(yaml, new CSharpGenerator());

        Assert.Contains(result.Diagnostics, d => d.Code == "BCS101");
    }

    [Fact]
    public void Compile_GeneratesScalarConstraints()
    {
        var result = new ContractCompiler().Compile(ValidContract, new CSharpGenerator());

        Assert.Contains("if (value.Length < 1)", result.Code);
        Assert.Contains("if (value > 1000)", result.Code);
    }

    private const string ValidContract = """
        context: Sales
        namespace: Acme.Sales.Contracts
        scalars:
          CustomerId:
            base: guid
          CustomerName:
            base: string
            minLength: 1
            maxLength: 100
          OrderCount:
            base: int
            min: 0
            max: 1000
        types:
          Customer:
            kind: model
            attributes:
              name: CustomerName
              orders: OrderCount
        interfaces:
          CustomerReader:
            operations:
              Get:
                input: CustomerId
                output: Customer
        """;
}
