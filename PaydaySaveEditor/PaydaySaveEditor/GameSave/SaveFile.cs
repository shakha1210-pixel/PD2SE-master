using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PD2.GameSave
{
	/*
	GameSave struct is as follows:

	struct GameSave
	{
		int VERSION
		Block header
		Block gamedata
		Block footer
		byte[16] Padding
		byte[16] Special MD5
	}
	*/

	public class SaveFile
	{
		public const int SAVE_VERSION = 10; // BETA = 9, RETAIL = 10

		private string filePath;
		private readonly DataBlock header;
		private readonly GameDataBlock gamedata;
		private readonly DataBlock footer;

		public string FilePath => filePath;
		public bool WasEncryptedOnLoad { get; }
		public int SaveVersion { get; }
		public long OriginalFileBytes { get; }
		public bool IsHeaderChecksumValid => header.IsChecksumValid;
		public bool IsGameDataChecksumValid => gamedata.IsChecksumValid;
		public bool IsFooterChecksumValid => footer.IsChecksumValid;
		public bool IsMasterHashValid { get; }

		public int HeaderSize => header.DataLength;
		public int GameDataSize => gamedata.DataLength;
		public int FooterSize => footer.DataLength;

		public Dictionary<object, object> GameData
		{
			get => gamedata.Dictionary;
			set => gamedata.Dictionary = value;
		}

		public SaveFile(string filePath, bool? encrypted = null)
		{
			this.filePath = filePath;
			byte[] file = File.ReadAllBytes(filePath);
			OriginalFileBytes = file.Length;

			bool useEncrypted = encrypted ?? DetectEncrypted(file);
			WasEncryptedOnLoad = useEncrypted;

			byte[] data = useEncrypted ? Encryption.TransformData(file) : file;

			if (data.Length < 40)
			{
				throw new InvalidDataException("File is too small to be a valid PAYDAY 2 save file.");
			}

			using var ms = new MemoryStream(data);
			using var br = new BinaryReader(ms);

			int version = br.ReadInt32();
			if (version != SAVE_VERSION)
			{
				throw new InvalidDataException($"Unsupported save version: 0x{version:X4}");
			}
			SaveVersion = version;

			header = new DataBlock(br);
			gamedata = new GameDataBlock(br);
			footer = new DataBlock(br);

			// Check trailing 16-byte special MD5 hash when full save layout is present
			if (data.Length >= 32)
			{
				byte[] bodyWithoutHash = data.AsSpan(0, data.Length - 16).ToArray();
				byte[] expectedHash = Encryption.GenerateSaveHash(bodyWithoutHash);
				byte[] actualHash = data.AsSpan(data.Length - 16, 16).ToArray();
				IsMasterHashValid = expectedHash.SequenceEqual(actualHash);
			}
		}

		public static bool DetectEncrypted(byte[] rawBytes)
		{
			if (LooksLikeUnencryptedSave(rawBytes))
				return false;

			byte[] transformed = Encryption.TransformData(rawBytes);
			if (LooksLikeUnencryptedSave(transformed))
				return true;

			// Fallback: default PAYDAY 2 retail saves are encrypted
			return true;
		}

		private static bool LooksLikeUnencryptedSave(byte[] candidate)
		{
			if (candidate.Length < 36)
				return false;

			int version = BitConverter.ToInt32(candidate, 0);
			if (version != SAVE_VERSION)
				return false;

			int firstBlockSize = BitConverter.ToInt32(candidate, 4);
			int firstBlockVersion = BitConverter.ToInt32(candidate, 8);

			return firstBlockVersion == SAVE_VERSION
				&& firstBlockSize >= 20
				&& firstBlockSize <= candidate.Length - 8;
		}

		public void Save() => Save(filePath);

		public void Save(string targetPath, bool encrypt = true)
		{
			byte[] data = ToArray(encrypt);
			File.WriteAllBytes(targetPath, data);
			filePath = targetPath;
		}

		public byte[] ToArray(bool encrypt = true)
		{
			using var ms = new MemoryStream();
			using var bw = new BinaryWriter(ms);

			bw.Write(SAVE_VERSION);
			bw.Write(header.ToArray());
			bw.Write(gamedata.ToArray());
			bw.Write(footer.ToArray());
			bw.Write(new byte[16]);
			bw.Write(Encryption.GenerateSaveHash(ms.ToArray()));

			byte[] data = ms.ToArray();
			return encrypt ? Encryption.TransformData(data) : data;
		}
	}
}
