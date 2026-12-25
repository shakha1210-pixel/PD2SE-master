using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using PD2.GameSave;

namespace PD2.ViewModels
{
	public class QuickStatViewModel : INotifyPropertyChanged
	{
		private string editText;
		private readonly Dictionary<object, object> parentDict;
		private readonly object keyObject;

		public string ManagerName { get; }
		public string KeyName { get; }
		public string TypeCode { get; }
		public string Subtitle { get; }

		public event PropertyChangedEventHandler? PropertyChanged;

		public QuickStatViewModel(
			string managerName,
			string keyName,
			string subtitle,
			Dictionary<object, object> parentDict,
			object keyObject,
			object? currentValue)
		{
			ManagerName = managerName;
			KeyName = keyName;
			Subtitle = subtitle;
			this.parentDict = parentDict;
			this.keyObject = keyObject;

			TypeCode = currentValue switch
			{
				UnencodedString => "ENC",
				string => "STR",
				float => "FLT",
				short => "INT16",
				byte => "BYTE",
				bool => "BOOL",
				_ => "STR"
			};

			editText = currentValue switch
			{
				UnencodedString u => u.Value,
				float f => f.ToString("G9", CultureInfo.InvariantCulture),
				bool b => b ? "true" : "false",
				IFormattable fmt => fmt.ToString(null, CultureInfo.InvariantCulture),
				_ => currentValue?.ToString() ?? string.Empty
			};
		}

		public string EditText
		{
			get => editText;
			set
			{
				if (editText == value) return;
				editText = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EditText)));
			}
		}

		public (bool ok, string? errorKey) Apply()
		{
			var (ok, val, err) = SaveTreeNodeViewModel.ParseTypedValue(EditText, TypeCode);
			if (!ok) return (false, err);
			parentDict[keyObject] = val!;
			return (true, null);
		}
	}

	public class RootSectionCardViewModel
	{
		public string Name { get; }
		public int ItemCount { get; }
		public string TypeCode { get; }
		public string Preview { get; }

		public RootSectionCardViewModel(object key, object? value)
		{
			Name = GameData.FormatKey(key);
			if (value is Dictionary<object, object> d)
			{
				ItemCount = d.Count;
				TypeCode = "DICT";
				Preview = $"{d.Count}";
			}
			else
			{
				ItemCount = 1;
				TypeCode = value switch
				{
					UnencodedString => "ENC",
					string => "STR",
					float => "FLT",
					short => "INT16",
					byte => "BYTE",
					bool => "BOOL",
					null => "NULL",
					_ => "OBJ"
				};
				Preview = value?.ToString() ?? "null";
			}
		}
	}
}
