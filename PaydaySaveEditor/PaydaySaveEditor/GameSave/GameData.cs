using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace PD2.GameSave
{
	public static class GameData
	{
		public enum DataType : byte
		{
			String = 0x01,
			Float = 0x02,
			Empty = 0x03,
			Byte = 0x04,
			Short = 0x05,
			Bool = 0x06,
			Dictionary = 0x07
		}

		public static byte[] SerializeData(object? obj)
		{
			using var ms = new MemoryStream();
			using var bw = new BinaryWriter(ms);
			WriteData(bw, obj);
			return ms.ToArray();
		}

		private static void WriteData(BinaryWriter bw, object? obj)
		{
			switch (obj)
			{
				case string str:
					bw.Write((byte)DataType.String);
					bw.Write(Encoding.ASCII.GetBytes(str));
					bw.Write((byte)0x00);
					break;

				case UnencodedString encoded:
					bw.Write((byte)DataType.String);
					bw.Write(Encryption.EncodeString(encoded.Value));
					bw.Write((byte)0x00);
					break;

				case float singleVal:
					bw.Write((byte)DataType.Float);
					bw.Write(singleVal);
					break;

				case byte byteVal:
					bw.Write((byte)DataType.Byte);
					bw.Write(byteVal);
					break;

				case short shortVal:
					bw.Write((byte)DataType.Short);
					bw.Write(shortVal);
					break;

				case bool boolVal:
					bw.Write((byte)DataType.Bool);
					bw.Write(boolVal);
					break;

				case Dictionary<object, object> dict:
					bw.Write((byte)DataType.Dictionary);
					bw.Write(dict.Count);
					foreach (var pair in dict)
					{
						WriteData(bw, pair.Key);
						WriteData(bw, pair.Value);
					}
					break;

				default:
					bw.Write((byte)DataType.Empty);
					break;
			}
		}

		public static object? DeserializeData(BinaryReader br)
		{
			byte dataType = br.ReadByte();

			return (DataType)dataType switch
			{
				DataType.String => ReadCString(br),
				DataType.Float => br.ReadSingle(),
				DataType.Empty => null,
				DataType.Byte => br.ReadByte(),
				DataType.Short => br.ReadInt16(),
				DataType.Bool => br.ReadBoolean(),
				DataType.Dictionary => ReadDictionary(br),
				_ => null
			};
		}

		private static Dictionary<object, object> ReadDictionary(BinaryReader br)
		{
			int nodes = br.ReadInt32();
			if (nodes < 0)
			{
				throw new InvalidDataException($"Negative dictionary count: {nodes}");
			}

			var dictionary = new Dictionary<object, object>(Math.Min(nodes, 4096));

			for (int i = 0; i < nodes; i++)
			{
				object? key = DeserializeData(br);
				object? value = DeserializeData(br);
				if (key != null)
				{
					dictionary[key] = value!;
				}
			}

			return dictionary;
		}

		private static object ReadCString(BinaryReader br)
		{
			var bytes = new List<byte>(32);

			byte c;
			while (br.BaseStream.Position < br.BaseStream.Length && (c = br.ReadByte()) != 0x00)
			{
				bytes.Add(c);
			}

			byte[] data = bytes.ToArray();
			UnencodedString? es = Encryption.UnencodeString(data);
			return es != null ? es : Encoding.ASCII.GetString(data);
		}

		public static int CountNodes(object? obj)
		{
			if (obj is not Dictionary<object, object> dict)
				return 1;

			int total = 1;
			foreach (var kv in dict)
			{
				total += CountNodes(kv.Value);
			}
			return total;
		}

		public static string ExportJson(Dictionary<object, object> root)
		{
			using var ms = new MemoryStream();
			using (var writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = true }))
			{
				WriteJsonValue(writer, root);
			}
			return Encoding.UTF8.GetString(ms.ToArray());
		}

		private static void WriteJsonValue(Utf8JsonWriter writer, object? value)
		{
			switch (value)
			{
				case null:
					writer.WriteNullValue();
					break;
				case string s:
					writer.WriteStringValue(s);
					break;
				case UnencodedString u:
					writer.WriteStartObject();
					writer.WriteString("_type", "encoded");
					writer.WriteString("value", u.Value);
					writer.WriteEndObject();
					break;
				case float f:
					if (float.IsNaN(f) || float.IsInfinity(f))
						writer.WriteStringValue(f.ToString(CultureInfo.InvariantCulture));
					else
						writer.WriteNumberValue(f);
					break;
				case byte b:
					writer.WriteNumberValue(b);
					break;
				case short s16:
					writer.WriteNumberValue(s16);
					break;
				case bool bo:
					writer.WriteBooleanValue(bo);
					break;
				case Dictionary<object, object> dict:
					writer.WriteStartObject();
					foreach (var pair in dict)
					{
						string propName = FormatKey(pair.Key);
						writer.WritePropertyName(propName);
						WriteJsonValue(writer, pair.Value);
					}
					writer.WriteEndObject();
					break;
				default:
					writer.WriteStringValue(value.ToString());
					break;
			}
		}

		public static string FormatKey(object? key) => key switch
		{
			null => "<null>",
			UnencodedString u => u.Value,
			float f => f.ToString(CultureInfo.InvariantCulture),
			IFormattable fmt => fmt.ToString(null, CultureInfo.InvariantCulture),
			_ => key.ToString() ?? string.Empty
		};
	}
}
