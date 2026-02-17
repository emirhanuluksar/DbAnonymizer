using Bogus;

namespace DbAnonymizer.Strategies;

public class EmailMaskingStrategy : IMaskingStrategy
{
    private static readonly Faker _faker = new();

    public object GenerateMaskedValue(object? originalValue)
    {
        return _faker.Internet.Email();
    }
}

public class NameMaskingStrategy : IMaskingStrategy
{
    private static readonly Faker _faker = new();

    public object GenerateMaskedValue(object? originalValue)
    {
        return _faker.Name.FullName();
    }
}

public class PhoneMaskingStrategy : IMaskingStrategy
{
    private static readonly Faker _faker = new();

    public object GenerateMaskedValue(object? originalValue)
    {
        return _faker.Phone.PhoneNumber();
    }
}

public class AddressMaskingStrategy : IMaskingStrategy
{
    private static readonly Faker _faker = new();

    public object GenerateMaskedValue(object? originalValue)
    {
        return _faker.Address.FullAddress();
    }
}

public class RandomStringStrategy : IMaskingStrategy
{
    private static readonly Faker _faker = new();

    public object GenerateMaskedValue(object? originalValue)
    {
        return _faker.Random.AlphaNumeric(10);
    }
}

public class FixedValueStrategy : IMaskingStrategy
{
    private readonly string _fixedValue;

    public FixedValueStrategy(string fixedValue)
    {
        _fixedValue = fixedValue;
    }

    public object GenerateMaskedValue(object? originalValue)
    {
        return _fixedValue;
    }
}
