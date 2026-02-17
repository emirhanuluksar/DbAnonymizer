
using DbAnonymizer.Constants;

namespace DbAnonymizer.Strategies;

public class StrategyFactory
{
    private static readonly Dictionary<string, IMaskingStrategy> _strategies = new()
    {
        { AppConstants.StrategyEmail, new EmailMaskingStrategy() },
        { AppConstants.StrategyName, new NameMaskingStrategy() },
        { AppConstants.StrategyPhone, new PhoneMaskingStrategy() },
        { AppConstants.StrategyPhoneNumber, new PhoneMaskingStrategy() },
        { AppConstants.StrategyAddress, new AddressMaskingStrategy() },
        { AppConstants.StrategyRandomString, new RandomStringStrategy() }
    };

    public IMaskingStrategy GetStrategy(string strategyName, string? fixedValue = null)
    {
        if (strategyName.Equals(AppConstants.StrategyFixed, StringComparison.OrdinalIgnoreCase) && fixedValue is not null)
        {
            return new FixedValueStrategy(fixedValue);
        }

        var key = strategyName.ToLowerInvariant();
        if (_strategies.TryGetValue(key, out var strategy))
        {
            return strategy;
        }

        // Default or unknown strategy fallback
        return new RandomStringStrategy();
    }
}
