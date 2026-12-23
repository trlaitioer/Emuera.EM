using MinorShift.Emuera.Runtime.Config;

namespace MinorShift.Emuera.Forms;

internal readonly record struct WindowGeometry(int Width, int Height, int FontSize, int LineHeight)
{
	internal static WindowGeometry FromSettings(ConfigData settings) =>
		new(settings.GetConfigValue<int>(ConfigCode.WindowX), settings.GetConfigValue<int>(ConfigCode.WindowY),
			settings.GetConfigValue<int>(ConfigCode.FontSize), settings.GetConfigValue<int>(ConfigCode.LineHeight));

	internal bool ApplyTo(ConfigData settings)
	{
		WindowGeometry previous = FromSettings(settings);
		settings.GetRequiredConfigItem(ConfigCode.WindowX).SetValue(Width);
		settings.GetRequiredConfigItem(ConfigCode.WindowY).SetValue(Height);
		settings.GetRequiredConfigItem(ConfigCode.FontSize).SetValue(FontSize);
		settings.GetRequiredConfigItem(ConfigCode.LineHeight).SetValue(LineHeight);
		return previous != FromSettings(settings);
	}
}
