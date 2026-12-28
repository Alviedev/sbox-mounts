namespace FromSoftware;

/// <summary>
/// The triangles of a map collision file, and what each is made of.
/// </summary>
static class HavokCollision
{
	public static (List<Vector3> Vertices, List<int> Indices, List<byte> Kinds) Read( byte[] bytes )
	{
		using var file = new HavokFile( bytes );
		var vertices = new List<Vector3>();
		var indices = new List<int>();
		var kinds = new List<byte>();

		// Each part of the mesh has settings of its own, in the same order
		var settings = file.OfType( "CustomMeshParameter" ).ToArray();
		var storages = file.OfType( "hkpStorageExtendedMeshShape::MeshSubpartStorage" ).ToArray();
		for ( var part = 0; part < storages.Length; part++ )
		{
			var storage = storages[part];

			// The hundreds say something else about it
			var kind = settings.Length == storages.Length ? (byte)((uint)file.Int32( settings[part].Offset + 64 ) % 100) : (byte)0;
			var points = file.Follow( storage.Offset + 16 );
			var first = vertices.Count;
			for ( var i = 0; i < points.Count; i++ )
				vertices.Add( Space.Position( file.Vector3( points.Offset + i * 16L ) ) );

			// Each triangle takes four indices, the last of which is unused
			var narrow = file.Follow( storage.Offset + 48 );
			var wide = file.Follow( storage.Offset + 64 );
			var count = narrow.Count > 0 ? narrow.Count : wide.Count;
			int Index( int i ) => narrow.Count > 0 ? file.UInt16( narrow.Offset + i * 2L ) : file.Int32( wide.Offset + i * 4L );

			for ( var i = 0; i + 3 < count; i += 4 )
			{
				int a = Index( i ), b = Index( i + 1 ), c = Index( i + 2 );
				if ( a == b || b == c || a == c || (uint)a >= (uint)points.Count || (uint)b >= (uint)points.Count || (uint)c >= (uint)points.Count ) continue;
				indices.Add( first + a );
				indices.Add( first + b );
				indices.Add( first + c );
				kinds.Add( kind );
			}
		}

		return (vertices, indices, kinds);
	}
}
