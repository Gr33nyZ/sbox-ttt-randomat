# Randomat for TTT (s&box)

![Randomat](images/randomat.jpg)

The **Randomat** is an addon for [Trouble in Terrorist Town](https://three-thieves.github.io/ttt-wiki/) (`thieves.terrortown`) in s&box.
Traitors and detectives can buy a big red button. Whoever presses it starts a random event for everyone.

Inspired by the Garry's Mod addon [TTT Randomat](https://steamcommunity.com/sharedfiles/filedetails/?id=662342819) by Catboy. This is a new implementation for s&box.

**AI disclosure:** AI tools were used in making these addons and this documentation.

The core addon contains **no events**. Events come from separate addons, and anyone can write one.
This page shows how.

- [For server owners](#for-server-owners)
- [Write your own event](#write-your-own-event)
- [How the core works](#how-the-core-works)
- [Recipes](#recipes)
- [Testing](#testing)
- [Publishing your events](#publishing-your-events)
- [Problems and solutions](#problems-and-solutions)

## For server owners

You need the core addon **and at least one event addon**:

- Core: [\[TTT\] Randomat](https://steamcommunity.com/sharedfiles/filedetails/?id=3865379287)
- Starter pack with three events: [\[TTT\] Randomat Events](https://steamcommunity.com/sharedfiles/filedetails/?id=3865380457)
- One more event, Big Head Mode: [\[TTT\] Randomat: Big Head Mode](https://steamcommunity.com/sharedfiles/filedetails/?id=3865427981)
- One more event, Doppelganger: [\[TTT\] Randomat: Doppelganger](https://steamcommunity.com/sharedfiles/filedetails/?id=3865466878)
- One more event, Exploding Corpses: [\[TTT\] Randomat: Exploding Corpses](https://steamcommunity.com/sharedfiles/filedetails/?id=3865712290)
- One more event, Small Heads: [\[TTT\] Randomat: Small Heads](https://steamcommunity.com/sharedfiles/filedetails/?id=3865763054)

Without events, pressing the button does nothing and the player gets their credits back.

**Dedicated server:** put the addons into a Steam Workshop collection and start the server with `+host_workshop_collection <collection id>`.
Alternatively, list the item IDs in `config/workshop.json`, for example `[3865379287, 3865380457, 3865427981, 3865466878, 3865712290, 3865763054]`. Restart the server after a change.

Settings are in the Mod Menu under **Server > Addons**. The switches are listed under the addon that brings the event, everything else under the Randomat:

| Setting | Default | Meaning |
|---|---|---|
| Events per round | 1 | How often the Randomat can go off each round. 0 = unlimited. |
| No repeats in a row | on | The same event never comes twice in a row while others are available. |
| Event: *name* | on | One switch per installed event. Switched off, the Randomat never picks it. |
| Test command !randomat | off | **Lets every player start events by chat.** Only for testing. |

The core adds the switches by itself, so event authors do not have to do anything. Event addons can also add their own settings.

## Write your own event

An event is just two files in the folder `randomat_events/` of your addon. The core finds them on its own, there is nothing to register.

```
Assets/
  randomat_events/
    yourname_glass_bones.item          name, description and weight
    yourname_glass_bones.server.csx    what happens
```

The folder [`example-addon`](example-addon) is a complete, working addon with one event. Copy it and start from there.

### 1. Create the project

Create an addon project in s&box and set **Parent Package** to `thieves.terrortown`. Or copy `example-addon` and change `Title` and `Ident` in the `.sbproj`.

### 2. The item

`Assets/randomat_events/example_glass_bones.item`

```json
{
  "Name": "Glass Bones",
  "Description": "Everyone is fragile until the end of the round.",
  "Icon": null,
  "PreviewModel": null,
  "IsPurchasable": false,
  "Shops": 0,
  "Price": 1,
  "ShowOnHud": false,
  "__references": [],
  "__version": 0
}
```

| Field | Use |
|---|---|
| `Name`, `Description` | Announced to everyone when the event starts. |
| `Price` | **The weight, not a price.** 2 is picked twice as often as 1. With 0 the event is never picked. |
| `IsPurchasable` | Must be `false`, or the event shows up in shops. |
| `ShowOnHud` | `false`, or the player who pressed the button sees the event as an item. |

### 3. The script

`Assets/randomat_events/example_glass_bones.server.csx`

```csharp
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
```

That is a complete event.

### Rules

1. **Use unique file names.** All event addons share the folder `randomat_events/`, so put your name in front: `yourname_event.item`.
2. **Use unique keys** for event handlers and settings too (`"yourname_event.start"`). The same key replaces the other handler.
3. **Name the script `.server.csx`**, so it runs only on the host.
4. **Check the path of the item** first. Your handler is called for every passive item anyone gets.
5. **Clean up after yourself.** Undo effects at the end of the event or round, unless the game resets them.
6. **Register methods, not lambdas.** `Add( "key", e => { ... } )` stops working on maps that bring their own scripts, such as Joecity. The console then says `The script closure is no longer current`. A method of an object, as in the example above, keeps working.
7. **Give every setting a `description` and a `sourceFile`** (the path of your script). Without `sourceFile` the Mod Menu lists the setting apart from your event's switch. Without `description` it can show the text of another setting.
8. **Do not reveal who pressed the button.** `e.Player` is that player. Naming them could expose a traitor. For the same reason, never show roles.

## How the core works

1. A player buys the button and presses it.
2. The core checks that a round is running and that the limit per round is not reached.
3. It collects all `.item` files whose path starts with `randomat_events/`, from all addons.
4. It skips disabled events, events with weight 0 and, if possible, the last event. Then it picks one by weight.
5. It gives that item to the player who pressed the button. This raises `PlayerItemAdded`, and **your script does the rest**.
6. It announces `Name` and `Description` to everyone.

If no event could be started, the player gets the price of the button back.

If an event is picked twice in one round, the core first removes the old item, so `PlayerItemAdded` is raised again. Your script has to cope with being started while it is still running.

### Start the Randomat from your own addon

Give a player the trigger item. The limit per round applies as usual.

```csharp
player.GiveItem( "randomat/randomat.item" );
```

### Sell the button in a custom shop

The button has the shop tag `randomat`. Add `randomat` to **Accepts Tags** of your `.shop` file.

## Recipes

Everything in the [TTT.V1 API](https://three-thieves.github.io/ttt-wiki/addons/api/) can be used in an event.

### Something that ends after a while

Create a component that counts down and undoes the effect. It also has to stop when the round ends.

```csharp
new YourNameEvent().Register();

public sealed class YourNameEvent
{
	public void Register() => TTT.V1.Events.PlayerItemAdded.Add( "yourname_event.start", OnItemAdded );

	void OnItemAdded( TTT.V1.PlayerItemArgs e )
	{
		if ( e.Item?.ResourcePath != "randomat_events/yourname_event.item" )
			return;

		var go = new GameObject( true, "My Randomat Event" );
		go.NetworkMode = NetworkMode.Never;
		go.AddComponent<YourNameEventTimer>().Begin( 30f );
	}
}

public sealed class YourNameEventTimer : Component
{
	TimeUntil _end;
	bool _done;

	public void Begin( float seconds )
	{
		_end = seconds;
		// start the effect here
	}

	protected override void OnUpdate()
	{
		if ( _done || (_end > 0f && TTT.V1.Round.IsActive) )
			return;

		_done = true;
		// undo the effect here
		DestroyGameObject();
	}
}
```

This simple version starts a second timer if the event comes again while it is running. *Caffeine Rush* in the starter pack
(`double_speed.server.csx`) shows how to restart the existing timer instead, and how to handle role changes.

### Something that lasts until the end of the round

`SetMaxHealth` and `SetSpeedMultiplier` are reset by the game in the next round. For your own state, keep a field in your event class and reset it in `RoundStarted`:

```csharp
new YourNameState().Register();

public sealed class YourNameState
{
	bool _active;

	public void Register() => TTT.V1.Events.RoundStarted.Add( "yourname_event.reset", OnRoundStarted );

	void OnRoundStarted()
	{
		_active = false;
	}
}
```

`PlayerItemRemoved` is **not** raised when a new round clears the items, so do not rely on it.

## Testing

1. Your test project needs the core **and** your event. Copy the folder `randomat/` of the core into the `Assets` folder of a project that you use only for testing. Never publish that copy.
2. Press Play, load a map and add bots with the console command `bot 5`.
3. Turn on **Test command !randomat** in the Mod Menu under Server > Addons.
4. Once the round is running, type `!randomat yourname_event` in the chat. This ignores weights, limits and disabled events. `!randomat` alone picks a random one.

Also test what happens when the event starts twice in a round, when the round ends in the middle of it, and when a player dies or leaves.

## Publishing your events

1. Open your addon in the s&box editor, click its name in the title bar and choose **Publish..**.
2. Choose a picture, set the visibility and upload. It becomes an item in the Steam Workshop.
3. On the Steam page, add the [Randomat core](https://steamcommunity.com/sharedfiles/filedetails/?id=3865379287) under **Add/Remove Required Items**.

**Check the Files tab before you upload.** Exclusion rules in the project settings had no effect on addons when we tried them, so everything in `Assets` is uploaded, including test scripts.

## Problems and solutions

| Problem | Solution |
|---|---|
| The event never comes | The path must start with `randomat_events/`, `Price` must be at least 1 and its switch in the Mod Menu must be on. |
| The event is announced, but nothing happens | The path in the script does not match the item, or the script has an error. Look at the console. |
| Works on some maps, but on others nothing happens (`The script closure is no longer current`) | Register a method instead of a lambda, see the rules above. |
| Scripts stop working after saving one of them | Stop the game, save all scripts again and press Play. |
| `const` at the top of the script does not compile | Use a `var` or a method: `string Path() => "...";` |
| `(a, b) = (b, a)` does not compile | Use a temporary variable. |
| `async void` does not compile | Use `async Task`. |
| Healing has no effect | `Heal` does not always work after a script lowered the health with `SetHealth`. Use `SetHealth( player.MaxHealth )`. |

Some errors only appear when the code runs for the first time, so start your event at least once before you publish it.
