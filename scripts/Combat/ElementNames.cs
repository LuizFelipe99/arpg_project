namespace ArpgBase.Combat;

public static class ElementNames
{
    private static readonly Dictionary<Element, string> NamesByElement = new()
    {
        [Element.Physical] = "Físico",
        [Element.Fire] = "Fogo",
        [Element.Ice] = "Gelo",
        [Element.Lightning] = "Raio",
        [Element.Death] = "Morte",
        [Element.Poison] = "Veneno"
    };

    public static string Describe(Element element) => NamesByElement.GetValueOrDefault(element, element.ToString());
}
