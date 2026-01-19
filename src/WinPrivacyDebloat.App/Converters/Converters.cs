using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using WinPrivacyDebloat.Core.Models;

namespace WinPrivacyDebloat.App.Converters;

/// <summary>
/// Converts boolean to visibility.
/// </summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var invert = parameter?.ToString() == "Invert";
        var boolValue = value is bool b && b;

        if (invert) boolValue = !boolValue;

        return boolValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is Visibility v && v == Visibility.Visible;
    }
}

/// <summary>
/// Converts RiskLevel to a color.
/// </summary>
public class RiskLevelToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is RiskLevel risk)
        {
            return risk switch
            {
                RiskLevel.Low => new SolidColorBrush(Color.FromRgb(16, 124, 16)),     // Green
                RiskLevel.Medium => new SolidColorBrush(Color.FromRgb(255, 140, 0)),  // Orange
                RiskLevel.High => new SolidColorBrush(Color.FromRgb(209, 52, 56)),    // Red
                _ => new SolidColorBrush(Color.FromRgb(102, 102, 102))                // Gray
            };
        }
        return new SolidColorBrush(Colors.Gray);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converts TweakResultStatus to a color.
/// </summary>
public class StatusToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is TweakResultStatus status)
        {
            return status switch
            {
                TweakResultStatus.Success => new SolidColorBrush(Color.FromRgb(16, 124, 16)),
                TweakResultStatus.Failed => new SolidColorBrush(Color.FromRgb(209, 52, 56)),
                TweakResultStatus.Skipped => new SolidColorBrush(Color.FromRgb(255, 140, 0)),
                TweakResultStatus.NotSupported => new SolidColorBrush(Color.FromRgb(102, 102, 102)),
                TweakResultStatus.RequiresReboot => new SolidColorBrush(Color.FromRgb(0, 120, 212)),
                _ => new SolidColorBrush(Colors.Gray)
            };
        }
        return new SolidColorBrush(Colors.Transparent);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converts null to visibility.
/// </summary>
public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var invert = parameter?.ToString() == "Invert";
        var isNull = value == null || (value is string s && string.IsNullOrEmpty(s));

        if (invert) isNull = !isNull;

        return isNull ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converts category enum to display string.
/// </summary>
public class CategoryToStringConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is TweakCategory category)
        {
            return category switch
            {
                TweakCategory.Copilot => "Copilot",
                TweakCategory.Telemetry => "Telemetry & Diagnostics",
                TweakCategory.CloudFeatures => "Cloud Features",
                TweakCategory.ConsumerFeatures => "Consumer Features",
                TweakCategory.StartupApps => "Startup Apps",
                TweakCategory.Services => "Services",
                TweakCategory.AppRemoval => "App Removal",
                _ => value.ToString() ?? ""
            };
        }
        return value?.ToString() ?? "All Categories";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Inverts a boolean value.
/// </summary>
public class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is bool b && !b;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is bool b && !b;
    }
}
