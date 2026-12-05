using System;

namespace MinorShift.Emuera.Runtime.Config;

internal readonly record struct ScriptParseOptions(bool IgnoreCase, bool AllowFullWidthSpace, bool IgnoreTripleSymbol)
{
	public StringComparer NameComparer => IgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
	public StringComparison NameComparison => IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
}
