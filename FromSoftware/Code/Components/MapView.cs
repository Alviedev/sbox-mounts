namespace FromSoftware;

/// <summary>Ground that people walk on, which decides what is seen from it and in which light.</summary>
[Hide]
public sealed class MapGround : Component
{
	/// <summary>The groups that are seen from here.</summary>
	[Property] public string Shown { get; set; }

	/// <summary>Which of the captured surroundings everything is lit by, or -1.</summary>
	[Property] public int Capture { get; set; } = -1;

	/// <summary>How the eye adapts here. Without a key it is as before.</summary>
	[Property] public AreaLight Area { get; set; }

	/// <summary>How far below someone in the air the ground may be.</summary>
	const float Reach = 4000;

	/// <summary>The ground someone is on or above, or null where there is none that decides anything.</summary>
	internal static MapGround Below( Scene scene, Vector3 position )
	{
		foreach ( var hit in scene.Trace.Ray( position + Vector3.Up * 20, position + Vector3.Down * Reach ).WithTag( "world" ).RunAll() )
			if ( hit.GameObject?.GetComponent<MapGround>() is { } ground && !DrawGroups.Parse( ground.Shown ).IsEmpty ) return ground;
		return null;
	}
}

/// <summary>Something of a map that is drawn, and the groups it is in.</summary>
[Hide]
public sealed class MapPiece : Component
{
	[Property] public string Groups { get; set; }

	/// <summary>Where the map has it. Once it was moved from there, it is seen from everywhere.</summary>
	[Property] public Vector3 Place { get; set; }

	const float Moved = 8;

	DrawGroups? groups;

	internal void Show( DrawGroups seen )
	{
		groups ??= DrawGroups.Parse( Groups );
		if ( GetComponent<ModelRenderer>()?.SceneObject is { } drawn ) drawn.RenderingEnabled = seen.Shares( groups.Value ) || !WorldPosition.AlmostEqual( Place, Moved );
	}
}

/// <summary>
/// Draws what can be seen from where the player of this screen is. Maps have rough versions of what is far away in the same
/// place as the real ones, so everything at once would not look right.
/// </summary>
sealed class MapView : GameObjectSystem<MapView>
{
	/// <summary>For how long what was seen from the last ground stays, so that nothing comes and goes at the border of two.</summary>
	const float FadeTime = 1;
	const float Interval = 0.1f, RefreshTime = 0.5f;

	MapGround before;
	RealTimeSince timeSinceChange;
	RealTimeUntil nextLook, nextRefresh;

	/// <summary>The ground that decides now. Over a drop without any it stays the last one.</summary>
	internal MapGround Ground { get; private set; }

	public MapView( Scene scene ) : base( scene ) => Listen( Stage.FinishUpdate, 0, Update, "Dark Souls map view" );

	void Update()
	{
		if ( nextLook > 0 ) return;
		nextLook = Interval;
		if ( Scene.GetAll<MapGround>().FirstOrDefault() is null || Viewer is not { } viewer ) return;

		var found = MapGround.Below( Scene, viewer ) ?? Ground;
		if ( !found.IsValid() ) return;
		if ( found != Ground ) (before, Ground, timeSinceChange, nextRefresh) = (Ground, found, 0, 0);
		if ( nextRefresh > 0 ) return;
		nextRefresh = RefreshTime;

		var seen = DrawGroups.Parse( Ground.Shown );
		if ( before.IsValid() && timeSinceChange < FadeTime ) seen |= DrawGroups.Parse( before.Shown );
		foreach ( var piece in Scene.GetAll<MapPiece>() ) piece.Show( seen );
	}

	Vector3? Viewer => Scene.GetAll<PlayerController>().FirstOrDefault( x => !x.IsProxy )?.WorldPosition ?? (Scene.Camera.IsValid() ? Scene.Camera.WorldPosition : null);
}
