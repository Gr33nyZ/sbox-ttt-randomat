// Randomat event "Glass Bones": everyone alive has very little health until the end of the round.

// Shown to server staff in the Mod Menu under Server > Addons.
var health = TTT.V1.Settings.Int( "example_glass_bones.health", "Glass Bones: health", 25, min: 1, max: 100,
	description: "Health of everyone during the event.",
	sourceFile: "randomat_events/example_glass_bones.server.csx" );

new ExampleGlassBones { Health = health }.Register();

public sealed class ExampleGlassBones
{
	public TTT.V1.Setting<int> Health;

	// Use a method here, not a lambda. Lambdas stop working on maps that bring their own scripts.
	public void Register() => TTT.V1.Events.PlayerItemAdded.Add( "example_glass_bones.start", OnItemAdded );

	void OnItemAdded( TTT.V1.PlayerItemArgs e )
	{
		// Only react to this event's own item.
		if ( e.Item?.ResourcePath != "randomat_events/example_glass_bones.item" )
			return;

		// The game resets the maximum health itself when the next round starts.
		foreach ( var player in TTT.V1.Players.Alive )
			player.SetMaxHealth( Health.Value );
	}
}
