using System;

namespace FromSoftware;

/// <summary>The game's table of objects: how much each of them withstands.</summary>
static class ObjectParam
{
	const int RowSize = 16;

	/// <summary>What has this much health or more does not break. What takes less than this to dent breaks at any blow, and the rest only when a script says so.</summary>
	const int Unbreakable = 100, Sturdy = 50;

	/// <summary>The numbers of the objects that break at any blow, such as crates and pots.</summary>
	public static HashSet<int> ReadFragile( ArchiveData data )
	{
		var file = Bnd3.Read( data ).FirstOrDefault( x => x.Name.EndsWith( "\\ObjectParam.param", StringComparison.OrdinalIgnoreCase ) );
		if ( file.Name is null ) throw new InvalidDataException( "It is missing" );

		var fragile = new HashSet<int>();
		int count = data.UInt16( file.Offset + 0x0A );
		for ( var i = 0; i < count; i++ )
		{
			var entry = file.Offset + 0x30 + i * 12L;
			var row = data.UInt32( entry + 4 );
			if ( row + RowSize > file.Size ) throw new InvalidDataException( "It has a row outside the file" );
			if ( data.Int16( file.Offset + row ) is > 0 and < Unbreakable && data.UInt16( file.Offset + row + 2 ) < Sturdy ) fragile.Add( data.Int32( entry ) );
		}

		return fragile;
	}
}
