using System;

namespace FromSoftware;

/// <summary>An object with its skeleton and animations, for those that people can move.</summary>
class MovingObjectLoader( string file, string[] textureFolders ) : ResourceLoader<GameMount>
{
	public const string Suffix = "_moving";

	const string AnimationsEnd = ".anibnd", PiecesEnd = "_1.anibnd";

	public static string ClipName( int number ) => $"a00_{number:0000}";

	/// <summary>The animations of an object. Those of its broken version are in another file.</summary>
	static Bnd3.Entry Find( ArchiveData data ) => Bnd3.Read( data ).FirstOrDefault( x => x.Name.EndsWith( AnimationsEnd, StringComparison.OrdinalIgnoreCase ) && !x.Name.EndsWith( PiecesEnd, StringComparison.OrdinalIgnoreCase ) );

	public static bool Exists( ArchiveData data ) => Bnd3.IsBnd3( data ) && Find( data ).Name is not null;

	protected override object Load()
	{
		var builder = Model.Builder.WithName( Path );
		using var data = Host.OpenArchive( file );
		if ( GameMount.ReadModel( data ) is not { } model ) return builder.Create();

		var entry = Find( data );
		using var archive = ArchiveData.Open( new MemoryStream( data.Slice( entry.Offset, entry.Size ).ToArray() ) );
		var (skeleton, clips) = CharacterRig.ReadFiles( archive );
		skeleton = CharacterRig.Bind( CharacterRig.Arrange( skeleton, model ), model );
		var bones = CharacterRig.MapBones( skeleton, model );
		CharacterRig.AddBones( builder, skeleton, model, bones );
		ModelMeshes.Add( builder, model, new MaterialLibrary( Host, Path, textureFolders ), model.Meshes.Select( x => x.Vertices.Select( y => ModelMeshes.Convert( y, bones ) ).ToArray() ).ToArray() );
		CharacterRig.AddClips( builder, skeleton, archive, clips, _ => false, file );
		return builder.Create().KeepMaterials();
	}
}
