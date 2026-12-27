namespace ArpgBase.Combat;

public static class ElementNames
{
    private static readonly Dictionary<Element, string> NamesByElement = new()
    {
        [Element.Physical] = Localizable("Físico"),
        [Element.Fire] = Localizable("Fogo"),
        [Element.Ice] = Localizable("Gelo"),
        [Element.Lightning] = Localizable("Raio"),
        [Element.Death] = Localizable("Morte"),
        [Element.Poison] = Localizable("Veneno")
    };

    public static string Describe(Element element) => Localize(NamesByElement.GetValueOrDefault(element, element.ToString()));
}
