using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using PD2.GameSave;

namespace PD2.ViewModels
{
	public class SaveTreeNodeViewModel : INotifyPropertyChanged
	{
		private object? valueObject;
		private bool isExpanded;
		private bool isSelected;
		private bool isHighlighted;
		private bool childrenLoaded;

		public object KeyObject { get; }
		public Dictionary<object, object>? ParentDictionary { get; }
		public SaveTreeNodeViewModel? ParentNode { get; }
		public bool IsPlaceholder { get; }

		public ObservableCollection<SaveTreeNodeViewModel> Children { get; } = new();

		public event PropertyChangedEventHandler? PropertyChanged;

		private SaveTreeNodeViewModel()
		{
			KeyObject = string.Empty;
			IsPlaceholder = true;
		}

		public SaveTreeNodeViewModel(
			object keyObject,
			object? valueObject,
			Dictionary<object, object>? parentDictionary,
			SaveTreeNodeViewModel? parentNode,
			bool isFilteredBranch = false)
		{
			KeyObject = keyObject;
			this.valueObject = valueObject;
			ParentDictionary = parentDictionary;
			ParentNode = parentNode;

			if (valueObject is Dictionary<object, object> dict && dict.Count > 0 && !isFilteredBranch)
			{
				Children.Add(new SaveTreeNodeViewModel());
			}
		}

		public object? ValueObject
		{
			get => valueObject;
			private set
			{
				valueObject = value;
				OnPropertyChanged();
				OnPropertyChanged(nameof(TypeCode));
				OnPropertyChanged(nameof(TypeDisplay));
				OnPropertyChanged(nameof(PreviewValue));
				OnPropertyChanged(nameof(EditableText));
				OnPropertyChanged(nameof(IsDictionary));
				OnPropertyChanged(nameof(IsScalar));
				OnPropertyChanged(nameof(IsEncodedString));
				OnPropertyChanged(nameof(IsPlainString));
				OnPropertyChanged(nameof(IsStringLike));
			}
		}

		public string KeyDisplay => IsPlaceholder ? "..." : GameData.FormatKey(KeyObject);

		public string KeyTypeTag => KeyObject switch
		{
			UnencodedString => "ENC",
			string => "STR",
			float => "FLT",
			short => "INT16",
			byte => "BYTE",
			bool => "BOOL",
			_ => "KEY"
		};

		public string TypeCode => ValueObject switch
		{
			Dictionary<object, object> => "DICT",
			UnencodedString => "ENC",
			string => "STR",
			float => "FLT",
			short => "INT16",
			byte => "BYTE",
			bool => "BOOL",
			null => "NULL",
			_ => "OBJ"
		};

		public string TypeDisplay => ValueObject switch
		{
			Dictionary<object, object> => "Dictionary",
			UnencodedString => "EncodedString",
			string => "String",
			float => "Float (Single)",
			short => "Short (Int16)",
			byte => "Byte (UInt8)",
			bool => "Boolean",
			null => "Empty (Null)",
			_ => ValueObject.GetType().Name
		};

		public string PreviewValue => ValueObject switch
		{
			Dictionary<object, object> d => $"{{ {d.Count} }}",
			UnencodedString u => u.Value,
			string s => s,
			float f => f.ToString("G9", CultureInfo.InvariantCulture),
			short s16 => s16.ToString(CultureInfo.InvariantCulture),
			byte b => b.ToString(CultureInfo.InvariantCulture),
			bool bo => bo ? "true" : "false",
			null => "null",
			_ => ValueObject.ToString() ?? string.Empty
		};

		public string EditableText => ValueObject switch
		{
			Dictionary<object, object> => string.Empty,
			null => string.Empty,
			_ => PreviewValue
		};

		public bool IsDictionary => ValueObject is Dictionary<object, object>;
		public bool IsScalar => !IsDictionary;
		public bool IsEncodedString => ValueObject is UnencodedString;
		public bool IsPlainString => ValueObject is string;
		public bool IsStringLike => IsEncodedString || IsPlainString;
		public bool CanDelete => ParentDictionary != null;

		public string FullPath
		{
			get
			{
				var parts = new Stack<string>();
				var cur = this;
				while (cur != null)
				{
					parts.Push(cur.KeyDisplay);
					cur = cur.ParentNode;
				}
				return string.Join("  ›  ", parts);
			}
		}

		public bool IsExpanded
		{
			get => isExpanded;
			set
			{
				if (isExpanded == value) return;
				isExpanded = value;
				if (value) EnsureChildrenLoaded();
				OnPropertyChanged();
			}
		}

		public bool IsSelected
		{
			get => isSelected;
			set
			{
				if (isSelected == value) return;
				isSelected = value;
				OnPropertyChanged();
			}
		}

		public bool IsHighlighted
		{
			get => isHighlighted;
			set
			{
				if (isHighlighted == value) return;
				isHighlighted = value;
				OnPropertyChanged();
			}
		}

		public void EnsureChildrenLoaded()
		{
			if (childrenLoaded || ValueObject is not Dictionary<object, object> dict) return;
			childrenLoaded = true;
			Children.Clear();

			foreach (var pair in dict.OrderBy(p => GameData.FormatKey(p.Key), StringComparer.OrdinalIgnoreCase))
			{
				Children.Add(new SaveTreeNodeViewModel(pair.Key, pair.Value, dict, this));
			}
		}

		public void MarkChildrenPreloaded()
		{
			childrenLoaded = true;
		}

		public (bool ok, string? errorKey) UpdateValue(string rawInput, string targetTypeCode)
		{
			if (ParentDictionary == null) return (false, "ErrInvalidValue");

			var (parsedOk, parsedValue, errKey) = ParseTypedValue(rawInput, targetTypeCode);
			if (!parsedOk) return (false, errKey);

			ParentDictionary[KeyObject] = parsedValue!;
			ValueObject = parsedValue;
			return (true, null);
		}

		public (bool ok, string? errorKey) ToggleStringEncoding()
		{
			if (ParentDictionary == null) return (false, "ErrInvalidValue");

			if (ValueObject is UnencodedString u)
			{
				ParentDictionary[KeyObject] = u.Value;
				ValueObject = u.Value;
				return (true, null);
			}
			if (ValueObject is string s)
			{
				if (!IsAscii(s)) return (false, "ErrNonAscii");
				var encoded = new UnencodedString(s);
				ParentDictionary[KeyObject] = encoded;
				ValueObject = encoded;
				return (true, null);
			}

			return (false, "ErrInvalidValue");
		}

		public (bool ok, string? errorKey, SaveTreeNodeViewModel? createdNode) AddChildEntry(
			string keyText, string valueText, string targetTypeCode)
		{
			if (ValueObject is not Dictionary<object, object> dict)
				return (false, "ErrInvalidValue", null);

			if (string.IsNullOrWhiteSpace(keyText) || !IsAscii(keyText))
				return (false, "ErrNonAscii", null);

			string trimmedKey = keyText.Trim();
			bool exists = dict.Keys.Any(k => string.Equals(GameData.FormatKey(k), trimmedKey, StringComparison.Ordinal));
			if (exists) return (false, "ErrDuplicateKey", null);

			var (parsedOk, parsedVal, errKey) = ParseTypedValue(valueText, targetTypeCode);
			if (!parsedOk) return (false, errKey, null);

			EnsureChildrenLoaded();
			dict[trimmedKey] = parsedVal!;
			var child = new SaveTreeNodeViewModel(trimmedKey, parsedVal, dict, this);
			Children.Add(child);
			IsExpanded = true;
			OnPropertyChanged(nameof(PreviewValue));
			return (true, null, child);
		}

		public bool DeleteSelf()
		{
			if (ParentDictionary == null) return false;
			ParentDictionary.Remove(KeyObject);
			ParentNode?.Children.Remove(this);
			ParentNode?.NotifyPreviewChanged();
			return true;
		}

		public void NotifyPreviewChanged()
		{
			OnPropertyChanged(nameof(PreviewValue));
			OnPropertyChanged(nameof(EditableText));
		}

		public static (bool ok, object? value, string? errorKey) ParseTypedValue(string rawInput, string targetTypeCode)
		{
			string input = rawInput ?? string.Empty;
			switch (targetTypeCode)
			{
				case "STR":
					if (!IsAscii(input)) return (false, null, "ErrNonAscii");
					return (true, input, null);

				case "ENC":
					if (!IsAscii(input)) return (false, null, "ErrNonAscii");
					return (true, new UnencodedString(input), null);

				case "FLT":
					if (float.TryParse(input.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float fv))
						return (true, fv, null);
					return (false, null, "ErrInvalidValue");

				case "INT16":
					if (short.TryParse(input.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out short sv))
						return (true, sv, null);
					return (false, null, "ErrInvalidValue");

				case "BYTE":
					if (byte.TryParse(input.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out byte bv))
						return (true, bv, null);
					return (false, null, "ErrInvalidValue");

				case "BOOL":
					string trimmed = input.Trim().ToLowerInvariant();
					if (trimmed is "true" or "1" or "yes") return (true, true, null);
					if (trimmed is "false" or "0" or "no") return (true, false, null);
					return (false, null, "ErrInvalidValue");

				case "NULL":
					return (true, null, null);

				case "DICT":
					return (true, new Dictionary<object, object>(), null);

				default:
					return (false, null, "ErrInvalidValue");
			}
		}

		private static bool IsAscii(string s)
		{
			foreach (char c in s)
			{
				if (c > 0x7F) return false;
			}
			return true;
		}

		protected void OnPropertyChanged([CallerMemberName] string? name = null)
			=> PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}
}
