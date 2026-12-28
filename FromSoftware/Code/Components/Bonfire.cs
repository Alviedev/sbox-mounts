using System;

namespace FromSoftware;

/// <summary>The fire of a bonfire. It is only for show: nobody can rest at it.</summary>
[Title( "Bonfire" ), Category( "Dark Souls: Remastered" )]
public sealed class Bonfire : Component
{
	/// <summary>What the game calls the ashes with the sword.</summary>
	internal const string Source = "obj/o0200";

	const string Pictures = "mount://dsr/sfx/FRPG_SfxBnd_CommonEffects/";
	/// <summary>How far the fire is above the ground, on top of the ashes.</summary>
	const float Height = 7;

	const float LightHeight = 10, LightRadius = 150, Meter = 39.37f;
	static readonly Color LightColor = new Color( 1, 0.36f, 0.1f ) * 0.7f;

	/// <summary>
	/// One kind of particle of the game's own fire, effect 90001. Its picture has several frames next to each other. Sizes are in
	/// meters, and grow over the life of a particle by <paramref name="Growth"/>. Speeds are in units per second.
	/// </summary>
	record Layer( string Picture, int Columns, int Rows, int Level, float Rate, float Life, Vector2 Size, Vector2 Start, Vector2 Growth,
		float Spread, float Speed, float Rise, float Strength, bool Turns );

	static readonly Layer[] layers =
	[
		new( "s61617", 8, 8, 1, 5, 2, new( 0.4f, 0.2f ), new( 1, 0.5f ), new( 1, 2.5f ), 3, 1.2f, 0, 4, false ),
		new( "s20030", 8, 5, 2, 2, 2, new( 0.125f, 0.25f ), 1, new( 2.5f, 3.75f ), 0.5f, 3.9f, 3.9f, 2, false ),
		new( "s20030", 8, 5, 2, 6, 1, new( 0.0625f, 0.125f ), 1, 3.75f, 4, 3.9f, 3.9f, 2, true ),
		new( "s20016", 8, 4, 0, 12, 2, 0.025f, 1, 0.25f, 3, 9.8f, 9.8f, 5, true ),
		new( "s01036", 1, 1, 0, 1, 2, 1.25f, 1, 1, 0, 0, 0, 0.12f, false )
	];

	static readonly Dictionary<string, Sprite> sprites = [];

	PointLight _light;
	GameObject _fire;

	/// <summary>Everyone makes the fire for themselves, so that nothing of it is sent or saved.</summary>
	protected override void OnEnabled()
	{
		_fire = new GameObject( GameObject, true, "fire" ) { NetworkMode = NetworkMode.Never, Flags = GameObjectFlags.NotSaved, LocalPosition = Vector3.Up * Height };
		foreach ( var layer in layers ) Light( layer );

		_light = new GameObject( _fire, true, "light" ) { LocalPosition = Vector3.Up * LightHeight }.AddComponent<PointLight>();
		(_light.Radius, _light.LightColor, _light.Shadows) = (LightRadius, LightColor, false);
	}

	protected override void OnDisabled()
	{
		_fire?.Destroy();
		_fire = null;
	}

	protected override void OnUpdate()
	{
		if ( _light.IsValid() ) _light.LightColor = LightColor * (1 + 0.12f * MathF.Sin( Time.Now * 11 ) + 0.08f * MathF.Sin( Time.Now * 23.7f ));
	}

	void Light( Layer layer )
	{
		if ( SpriteOf( layer ) is not { } sprite ) return;
		var part = new GameObject( _fire, true, layer.Picture );
		var effect = part.AddComponent<ParticleEffect>();
		(effect.MaxParticles, effect.Lifetime, effect.PreWarm) = (64, layer.Life, layer.Life);
		(effect.ApplyShape, effect.ApplyColor, effect.ApplyAlpha) = (false, false, false);
		(effect.SheetSequence, effect.SequenceFitToLifetime) = (true, true);
		effect.InitialVelocity = Vector3.Up * layer.Speed;
		(effect.Force, effect.ForceDirection, effect.ForceScale) = (layer.Rise > 0, Vector3.Up * layer.Rise, 1);
		if ( layer.Turns ) (effect.ApplyRotation, effect.InitialRoll) = (true, new ParticleFloat( 0, 360 ));
		effect.OnStep += ( particle, _ ) => Shape( layer, particle );

		var renderer = part.AddComponent<ParticleSpriteRenderer>();
		(renderer.Sprite, renderer.Additive, renderer.Lighting, renderer.Scale) = (sprite, true, false, 1);
		var emitter = part.AddComponent<ParticleSphereEmitter>();
		(emitter.Radius, emitter.Velocity, emitter.Rate, emitter.Loop) = (layer.Spread, 0, layer.Rate, true);
	}

	static void Shape( Layer layer, Particle particle )
	{
		var life = particle.LifeDelta;
		var size = layer.Size * Vector2.Lerp( layer.Start, layer.Growth, life ) * (Meter * (0.75f + 0.5f * particle.Rand( 1 )));
		particle.Size = new Vector3( size.x, size.y, 0 );
		particle.Color = new Color( 1, 0.28f, 0.047f ) * layer.Strength;
		particle.Alpha = MathF.Min( 1, MathF.Min( life * 5, (1 - life) * 2.5f ) );
	}

	/// <summary>The frames of a picture, cut out of one of its smaller sizes.</summary>
	static Sprite SpriteOf( Layer layer )
	{
		if ( sprites.TryGetValue( layer.Picture, out var known ) && known.IsValid() ) return known;
		if ( Texture.Load( Pictures + layer.Picture + ".vtex" ) is not { IsError: false } sheet ) return null;
		int width = Math.Max( 1, sheet.Width >> layer.Level ), height = Math.Max( 1, sheet.Height >> layer.Level );
		int across = width / layer.Columns, down = height / layer.Rows;
		var pixels = sheet.GetPixels( layer.Level );
		if ( pixels is null || pixels.Length < width * height ) return null;

		var frames = new List<Texture>();
		for ( var i = 0; i < layer.Columns * layer.Rows; i++ )
		{
			var frame = new Color32[across * down];
			for ( var y = 0; y < down; y++ )
				Array.Copy( pixels, (i / layer.Columns * height / layer.Rows + y) * width + i % layer.Columns * across, frame, y * across, across );
			frames.Add( Texture.Create( across, down ).WithData( frame.SelectMany( x => new[] { x.r, x.g, x.b, x.a } ).ToArray() ).Finish() );
		}

		return sprites[layer.Picture] = frames.Count == 1 ? Sprite.FromTexture( frames[0] ) : Sprite.FromTextures( frames, 15 );
	}
}
