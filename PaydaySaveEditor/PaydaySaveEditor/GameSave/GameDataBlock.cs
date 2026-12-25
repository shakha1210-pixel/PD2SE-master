using System;
using System.Collections.Generic;
using System.IO;

namespace PD2.GameSave
{
	public class GameDataBlock : DataBlock
	{
		public Dictionary<object, object> Dictionary { get; set; }

		public GameDataBlock(BinaryReader br) : base(br)
		{
			using var ms = new MemoryStream(data);
			using var dataBr = new BinaryReader(ms);

			var parsed = GameData.DeserializeData(dataBr);
			Dictionary = parsed as Dictionary<object, object>
				?? throw new InvalidDataException("Root game data block is not a dictionary.");
		}

		public new byte[] ToArray()
		{
			data = GameData.SerializeData(Dictionary);
			return base.ToArray();
		}
	}
}
