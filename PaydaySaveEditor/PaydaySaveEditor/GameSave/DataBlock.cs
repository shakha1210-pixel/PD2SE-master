using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace PD2.GameSave
{
	/*
	struct Block
	{
		int SIZE
		int VERSION
		byte[size - 20] data
		byte[16] MD5(data)
	}
	*/

	public class DataBlock
	{
		protected const int BLOCK_VERSION = 10; // BETA = 9, RETAIL = 10

		protected const int BLOCK_SIZE_LENGTH = 4;
		protected const int BLOCK_VERSION_LENGTH = 4;
		protected const int BLOCK_CHECKSUM_LENGTH = 16;

		protected byte[] data;

		public int Size => BLOCK_VERSION_LENGTH + data.Length + BLOCK_CHECKSUM_LENGTH;
		public int DataLength => data.Length;
		public bool IsChecksumValid { get; protected set; }

		public DataBlock(BinaryReader br)
		{
			int blockSize = br.ReadInt32();
			int version = br.ReadInt32();

			if (version != BLOCK_VERSION)
			{
				throw new InvalidDataException($"Unsupported block version: 0x{version:X4}");
			}

			int payloadLength = blockSize - BLOCK_CHECKSUM_LENGTH - BLOCK_SIZE_LENGTH;
			if (payloadLength < 0 || br.BaseStream.Position + payloadLength + BLOCK_CHECKSUM_LENGTH > br.BaseStream.Length)
			{
				throw new InvalidDataException($"Invalid block size: {blockSize}");
			}

			data = br.ReadBytes(payloadLength);
			byte[] checksum = br.ReadBytes(BLOCK_CHECKSUM_LENGTH);
			byte[] computed = MD5.HashData(data);
			IsChecksumValid = checksum.SequenceEqual(computed);
		}

		public byte[] ToArray()
		{
			using var ms = new MemoryStream(Size + BLOCK_SIZE_LENGTH);
			using var bw = new BinaryWriter(ms);

			bw.Write(Size);
			bw.Write(BLOCK_VERSION);
			bw.Write(data);
			bw.Write(MD5.HashData(data));

			return ms.ToArray();
		}
	}
}
