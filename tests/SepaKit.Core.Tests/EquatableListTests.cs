namespace SepaKit.Tests;

public class EquatableListTests
{
    [Fact]
    public void Equality_ComparesItemsInOrder()
    {
        EquatableList<string> list = ["a", "b"];
        EquatableList<string> same = ["a", "b"];

        list.Equals(same).ShouldBeTrue();
        list.Equals((object)same).ShouldBeTrue();
        list.GetHashCode().ShouldBe(same.GetHashCode());

        list.Equals(["b", "a"]).ShouldBeFalse();
        list.Equals(["a"]).ShouldBeFalse();
        list.Equals(null).ShouldBeFalse();
    }

    [Fact]
    public void Create_CopiesItems()
    {
        int[] source = [1, 2];
        var list = EquatableList.Create<int>(source);

        source[0] = 9;

        list.Count.ShouldBe(2);
        list[0].ShouldBe(1);
        list.ToList().ShouldBe([1, 2]);
    }
}
