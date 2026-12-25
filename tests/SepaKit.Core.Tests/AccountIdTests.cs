namespace SepaKit.Tests;

public class AccountIdTests
{
    private static readonly Iban ValidIban = Iban.Parse("DE89370400440532013000");

    [Fact]
    public void FromIban_HasIban()
    {
        var account = AccountId.FromIban(ValidIban);

        account.IsIban.ShouldBeTrue();
        account.Iban.ShouldBe(ValidIban);
        account.ToString().ShouldBe(ValidIban.Value);
        account.ShouldBe(AccountId.FromUncheckedIban(ValidIban.Value));
    }

    [Fact]
    public void FromUncheckedIban_InvalidIban_KeepsText()
    {
        var account = AccountId.FromUncheckedIban("DE00123");

        account.IsIban.ShouldBeTrue();
        account.Iban.ShouldBeNull();
        account.Value.ShouldBe("DE00123");
    }

    [Fact]
    public void FromOther_IsNeverAnIban()
    {
        var account = AccountId.FromOther(ValidIban.Value);

        account.IsIban.ShouldBeFalse();
        account.Iban.ShouldBeNull();
        account.ShouldNotBe(AccountId.FromIban(ValidIban));
    }
}
