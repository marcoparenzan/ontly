namespace Ontly.Domain;

public interface ICodeGenerator
{
    string Generate(ContractDocument document);
}
