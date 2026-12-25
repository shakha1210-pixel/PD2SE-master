using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PD2.Helpers
{
	public class BoolToVisibilityConverter : IValueConverter
	{
		public bool Invert { get; set; }

		public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			bool flag = value is bool b && b;
			if (Invert) flag = !flag;
			return flag ? Visibility.Visible : Visibility.Collapsed;
		}

		public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
			=> throw new NotSupportedException();
	}

	public class NullToVisibilityConverter : IValueConverter
	{
		public bool Invert { get; set; }

		public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		{
			bool hasValue = value != null && (value is not string s || !string.IsNullOrEmpty(s));
			if (Invert) hasValue = !hasValue;
			return hasValue ? Visibility.Visible : Visibility.Collapsed;
		}

		public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
			=> throw new NotSupportedException();
	}

	public class EqualityConverter : IValueConverter
	{
		public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
			=> Equals(value?.ToString(), parameter?.ToString());

		public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
			=> (value is bool b && b && parameter != null) ? parameter.ToString()! : Binding.DoNothing;
	}
}
