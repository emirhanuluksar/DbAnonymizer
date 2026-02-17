namespace DbAnonymizer.Strategies;

public interface IMaskingStrategy
{
    object GenerateMaskedValue(object? originalValue);
}
