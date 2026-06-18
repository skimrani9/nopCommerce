using Microsoft.CodeAnalysis;

namespace RoslynSymbolIndex.Core.Indexing;

public static class SymbolIdFormatter
{
  public static string Format(IMethodSymbol symbol)
  {
    var display = symbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
    var paren = display.IndexOf('(');
    return paren >= 0 ? display[..paren] : display;
  }
}
