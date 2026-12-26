using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

internal static class BuiltInRules
{
    /// <summary>Creates an editable set with all built-in rules.</summary>
    public static RuleSet<IValidationRule<Pain001Message>> Create() =>
        new RuleSet<IValidationRule<Pain001Message>>()
            .Add(new TransactionCountRule())
            .Add(new ControlSumRule())
            .Add(new IdentifierLengthRule())
            .Add(new IdentifierSlashesRule())
            .Add(new UniqueBatchIdRule())
            .Add(new UniqueEndToEndIdRule())
            .Add(new PaymentMethodRule())
            .Add(new ServiceLevelRule())
            .Add(new ChargeBearerRule())
            .Add(new ExecutionDateRule())
            .Add(new AmountRule())
            .Add(new CurrencyRule())
            .Add(new IbanRule())
            .Add(new RequiredPartiesRule())
            .Add(new NameLengthRule())
            .Add(new AddressLinesRule())
            .Add(new UnstructuredAddressRule())
            .Add(new RemittanceRule())
            .Add(new CharacterSetRule());
}
