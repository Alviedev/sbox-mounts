using System;

namespace FromSoftware;

/// <summary>
/// A character with its skeleton, all of its animations under their own names, and joints to fall over with.
/// <paramref name="parts"/> has a bit for each optional part it shows.
/// </summary>
class CharacterLoader( string character, ulong parts ) : ResourceLoader<GameMount>
{
	public static string AnimationsOf( string character ) => $"chr/{character}.anibnd.dcx";

	/// <summary>Where the numbers of animations end that go on for as long as someone stands, walks or runs.</summary>
	const int FirstAction = 700;

	protected override object Load()
	{
		Flver model;
		using ( var data = Host.OpenArchive( $"chr/{character}.chrbnd.dcx" ) ) model = GameMount.ReadModel( data );
		if ( model is null ) return Model.Builder.WithName( Path ).Create();

		ArchiveData archive = null;
		try
		{
			Dictionary<string, Bnd3.Entry> files;
			HavokSkeleton skeleton;
			try
			{
				archive = Host.OpenArchive( AnimationsOf( character ) );
				files = Bnd3.Read( archive ).Where( x => x.Name.EndsWith( ".hkx", StringComparison.OrdinalIgnoreCase ) )
					.DistinctBy( NameOf ).ToDictionary( NameOf, StringComparer.OrdinalIgnoreCase );
				if ( !files.Remove( "skeleton", out var frame ) ) throw new InvalidDataException( "It is missing" );
				skeleton = HavokSkeleton.Read( archive.Slice( frame.Offset, frame.Size ).ToArray() );
			}
			catch ( Exception e )
			{
				// A statue is better than nothing
				Log.Warning( $"No skeleton of {character}: {e.Message}" );
				return ModelLoader.Build( Host, Path, model, TextureFolders, null, parts );
			}

			return Build( model, skeleton, archive, files );
		}
		finally
		{
			archive?.Dispose();
		}
	}

	string[] TextureFolders => [$"chr/{character}"];

	Model Build( Flver model, HavokSkeleton skeleton, ArchiveData archive, Dictionary<string, Bnd3.Entry> files )
	{
		var builder = Model.Builder.WithName( Path );
		skeleton = CharacterRig.Bind( CharacterRig.Arrange( skeleton, model ), model );
		var bones = CharacterRig.MapBones( skeleton, model );
		var meshes = model.Meshes.Select( x => x.Vertices.Select( y => ModelMeshes.Convert( y, bones ) ).ToArray() ).ToArray();
		CharacterRig.AddBones( builder, skeleton, model, bones );
		ModelMeshes.Add( builder, model, new MaterialLibrary( Host, Path, TextureFolders ), meshes, parts );
		Ragdoll.Add( builder, skeleton, meshes.Where( ( _, i ) => !ModelMeshes.IsHidden( model.Materials[model.Meshes[i].Material].Name, parts ) ) );

		var failed = new List<string>();
		string reason = null;
		foreach ( var (name, file) in files.OrderBy( x => x.Key, StringComparer.Ordinal ) )
		{
			try
			{
				var loops = int.TryParse( name.AsSpan( name.IndexOf( '_' ) + 1 ), out var number ) && number < FirstAction;
				CharacterRig.AddClip( builder, skeleton, name, HavokAnimation.Read( archive.Slice( file.Offset, file.Size ).ToArray() ), loops );
			}
			catch ( Exception e )
			{
				failed.Add( name );
				reason ??= e.Message;
			}
		}

		if ( failed.Count > 0 ) Log.Warning( $"{failed.Count} of {files.Count} animations of {character} are missing, such as {failed[0]}: {reason}" );
		return builder.Create().KeepMaterials();
	}

	static string NameOf( Bnd3.Entry entry ) => System.IO.Path.GetFileNameWithoutExtension( entry.Name[(entry.Name.LastIndexOf( '\\' ) + 1)..] ).ToLowerInvariant();
}
