using System;

namespace PD2.GameSave
{
	public class UnencodedString
	{
		public string Value { get; set; }

		public UnencodedString(string value)
		{
			Value = value ?? string.Empty;
		}

		public override string ToString()
		{
			return Value;
		}
	}
}
