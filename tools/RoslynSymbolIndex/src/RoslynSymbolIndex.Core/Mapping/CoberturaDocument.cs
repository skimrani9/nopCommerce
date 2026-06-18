using System.Xml.Linq;

namespace RoslynSymbolIndex.Core.Mapping;

public static class CoberturaDocument
{
  public static IEnumerable<XElement> GetPackages(XElement root) =>
    root.Element("packages")?.Elements("package") ?? root.Elements("package");
}
