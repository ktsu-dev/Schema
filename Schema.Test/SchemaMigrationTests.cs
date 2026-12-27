// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Schema.Tests;

using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using ktsu.Schema.Models;
using ktsu.Schema.Models.Metadata;
using ktsu.Schema.Models.Names;
using ktsu.Semantics.Strings;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SchemaTypes = Models.Types;

/// <summary>
/// Covers the three parts of migrating bound data between schema versions: the rename history a
/// schema records, the diff read over it, and the data migrated across the diff.
/// </summary>
[TestClass]
public class SchemaMigrationTests
{
	private const string PlayerData = """
		[
			{ "Name": "Ada", "Hp": 10, "Class": "Wizard", "Level": "3", "Notes": "kept", "Home": { "X": 1 } },
			{ "Name": "Bo", "Hp": 7, "Class": "Rogue", "Level": "4.5", "Home": { "X": 2 } }
		]
		""";

	private static Schema CreatePrevious()
	{
		Schema schema = new();

		SchemaEnum job = schema.AddEnum("Job".As<EnumName>())!;
		job.TryAddValue("Wizard".As<EnumValueName>());
		job.TryAddValue("Rogue".As<EnumValueName>());

		SchemaClass place = schema.AddClass("Place".As<ClassName>())!;
		place.AddMember("X".As<MemberName>())!.SetType(new SchemaTypes.Int());

		SchemaClass player = schema.AddClass("Player".As<ClassName>())!;
		player.AddMember("Name".As<MemberName>())!.SetType(new SchemaTypes.String());
		player.AddMember("Hp".As<MemberName>())!.SetType(new SchemaTypes.Int());
		player.AddMember("Class".As<MemberName>())!.SetType(new SchemaTypes.Enum { EnumName = "Job".As<EnumName>() });
		player.AddMember("Level".As<MemberName>())!.SetType(new SchemaTypes.String());
		player.AddMember("Home".As<MemberName>())!.SetType(new SchemaTypes.Object { ClassName = "Place".As<ClassName>() });
		return schema;
	}

	private static Schema Copy(Schema schema) => SchemaSerializer.Load(SchemaSerializer.Serialize(schema)).Schema!;

	/// <summary>
	/// The previous version with every kind of change applied: a class, member and enum value
	/// renamed, a member retyped, one removed and one added with a default.
	/// </summary>
	private static Schema CreateCurrent(Schema previous)
	{
		Schema schema = Copy(previous);

		SchemaClass player = schema.GetClass("Player".As<ClassName>())!;
		Assert.IsTrue(schema.TryRenameClass(player, "Hero".As<ClassName>()));
		Assert.IsTrue(player.TryRenameMember(player.Members.First(m => m.Name == "Hp"), "Health".As<MemberName>()));
		Assert.IsTrue(player.TryRenameMember(player.Members.First(m => m.Name == "Class"), "Job".As<MemberName>()));
		player.Members.First(m => m.Name == "Level").SetType(new SchemaTypes.Int());
		Assert.IsTrue(player.RemoveMember("Name".As<MemberName>()));
		SchemaMember gold = player.AddMember("Gold".As<MemberName>())!;
		gold.SetType(new SchemaTypes.Int());
		gold.DefaultValue = new NumberDefault { Value = 50 };

		SchemaEnum job = schema.GetEnum("Job".As<EnumName>())!;
		Assert.IsTrue(job.TryRenameValue("Wizard".As<EnumValueName>(), "Mage".As<EnumValueName>()));
		return schema;
	}

	[TestMethod]
	public void RenamesAreRecordedInTheOrderTheyWereMade()
	{
		Schema current = CreateCurrent(CreatePrevious());

		string[] recorded = [.. current.RenameHistory.Select(rename => rename.ToString())];

		Assert.HasCount(4, recorded, string.Join("; ", recorded));
		Assert.AreEqual(SchemaRenameKind.Class, current.RenameHistory[0].Kind);
		Assert.AreEqual(SchemaRenameKind.EnumValue, current.RenameHistory[3].Kind);
		Assert.AreEqual("Hero", current.RenameHistory[1].Owner, "A member rename names its class as it was called at the time.");
	}

	[TestMethod]
	public void RenamingBackUndoesTheRenameRatherThanRecordingTwo()
	{
		Schema schema = CreatePrevious();
		SchemaClass player = schema.GetClass("Player".As<ClassName>())!;

		schema.TryRenameClass(player, "Hero".As<ClassName>());
		schema.TryRenameClass(player, "Player".As<ClassName>());

		Assert.HasCount(0, schema.RenameHistory);
	}

	[TestMethod]
	public void AnEmptyHistoryIsLeftOutOfTheFile()
	{
		string json = SchemaSerializer.Serialize(CreatePrevious());

		Assert.DoesNotContain("\"renames\"", json);
	}

	[TestMethod]
	public void TheHistorySurvivesARoundTrip()
	{
		Schema current = CreateCurrent(CreatePrevious());

		Schema reloaded = Copy(current);

		Assert.AreSequenceEqual(current.RenameHistory, reloaded.RenameHistory);
	}

	[TestMethod]
	public void TheDiffReportsEveryChangeThatAffectsData()
	{
		Schema previous = CreatePrevious();
		SchemaDiff diff = SchemaDiff.Compare(previous, CreateCurrent(previous));

		SchemaChangeKind[] kinds = [.. diff.Changes.Select(change => change.Kind).Order()];
		SchemaChangeKind[] expected =
		[
			SchemaChangeKind.ClassRenamed,
			SchemaChangeKind.MemberRenamed,
			SchemaChangeKind.MemberRenamed,
			SchemaChangeKind.MemberRemoved,
			SchemaChangeKind.MemberAdded,
			SchemaChangeKind.MemberRetyped,
			SchemaChangeKind.EnumValueRenamed,
		];

		Assert.AreSequenceEqual(expected.Order(), kinds, string.Join("; ", diff.Changes));
		Assert.IsTrue(diff.HasDataChanges);
		Assert.HasCount(0, diff.Warnings);
	}

	[TestMethod]
	public void ARenameIsNotReportedAsARemovalAndAnAddition()
	{
		Schema previous = CreatePrevious();
		SchemaDiff diff = SchemaDiff.Compare(previous, CreateCurrent(previous));

		Assert.IsFalse(diff.Changes.Any(change => change.Kind == SchemaChangeKind.ClassRemoved));
		Assert.IsFalse(diff.Changes.Any(change => change.Kind == SchemaChangeKind.EnumValueRemoved));
	}

	[TestMethod]
	public void TwoIdenticalVersionsHaveNoChanges()
	{
		Schema previous = CreatePrevious();

		SchemaDiff diff = SchemaDiff.Compare(previous, Copy(previous));

		Assert.HasCount(0, diff.Changes);
		Assert.IsFalse(diff.HasDataChanges);
	}

	[TestMethod]
	public void AHistoryThatDivergedIsWarnedAbout()
	{
		Schema previous = CreatePrevious();
		Schema current = Copy(previous);
		previous.TryRenameClass(previous.GetClass("Place".As<ClassName>())!, "Town".As<ClassName>());

		SchemaDiff diff = SchemaDiff.Compare(previous, current);

		Assert.HasCount(1, diff.Warnings);
	}

	[TestMethod]
	public void MigratedDataValidatesCleanAgainstTheCurrentSchema()
	{
		Schema previous = CreatePrevious();
		Schema current = CreateCurrent(previous);
		SchemaDiff diff = SchemaDiff.Compare(previous, current);

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(diff, previous.GetClass("Player".As<ClassName>())!, PlayerData, "players");

		Assert.IsTrue(result.Succeeded, string.Join("; ", result.Issues));
		Collection<SchemaValidationIssue> issues = SchemaDataValidator.ValidateData(current.GetClass("Hero".As<ClassName>())!, result.Json, "players");
		Assert.IsFalse(issues.Any(issue => issue.Severity == SchemaValidationSeverity.Error), string.Join("; ", issues));
	}

	[TestMethod]
	public void MigrationCarriesRenamedValuesAndConvertsRetypedOnes()
	{
		Schema previous = CreatePrevious();
		SchemaDiff diff = SchemaDiff.Compare(previous, CreateCurrent(previous));

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(diff, previous.GetClass("Player".As<ClassName>())!, PlayerData, "players");
		JsonArray players = JsonNode.Parse(result.Json)!.AsArray();
		JsonObject ada = players[0]!.AsObject();
		JsonObject bo = players[1]!.AsObject();

		Assert.AreEqual(10, ada["Health"]!.GetValue<int>());
		Assert.AreEqual("Mage", ada["Job"]!.GetValue<string>(), "A renamed enum value is rewritten.");
		Assert.AreEqual("Rogue", bo["Job"]!.GetValue<string>());
		Assert.AreEqual(3, ada["Level"]!.GetValue<int>(), "A whole number written as text converts.");
		Assert.AreEqual(0, bo["Level"]!.GetValue<int>(), "A fraction cannot become an Int, so it takes the default.");
		Assert.AreEqual(50, ada["Gold"]!.GetValue<int>(), "An added member takes its declared default.");
		Assert.IsFalse(ada.ContainsKey("Name"), "A removed member's value is dropped.");
		Assert.AreEqual("kept", ada["Notes"]!.GetValue<string>(), "A property neither version models is left alone.");
		Assert.AreEqual(1, ada["Home"]!["X"]!.GetValue<int>());
	}

	[TestMethod]
	public void EveryValueGivenUpIsReported()
	{
		Schema previous = CreatePrevious();
		SchemaDiff diff = SchemaDiff.Compare(previous, CreateCurrent(previous));

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(diff, previous.GetClass("Player".As<ClassName>())!, PlayerData, "players");
		string[] paths = [.. result.Issues.Select(issue => issue.Path).Order(StringComparer.Ordinal)];
		string[] expected = ["players[0].Gold", "players[0].Name", "players[1].Gold", "players[1].Level", "players[1].Name"];

		Assert.AreSequenceEqual(expected, paths, string.Join("; ", result.Issues));
	}

	/// <summary>
	/// A value the current member's range refuses is not carried across: it is reported and takes
	/// the default, as a value of the wrong type does, so migrated data still validates clean.
	/// </summary>
	[TestMethod]
	public void AValueOutsideTheCurrentRangeIsReportedAndTakesTheDefault()
	{
		Schema previous = CreatePrevious();
		Schema current = CreateCurrent(previous);
		SchemaMember health = current.GetClass("Hero".As<ClassName>())!.Members.First(m => m.Name == "Health");
		health.Range = new MemberRange { Minimum = 0, Maximum = 8 };
		health.DefaultValue = new NumberDefault { Value = 5 };

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(SchemaDiff.Compare(previous, current), previous.GetClass("Player".As<ClassName>())!, PlayerData, "players");
		JsonArray players = JsonNode.Parse(result.Json)!.AsArray();

		Assert.AreEqual(5, players[0]!["Health"]!.GetValue<int>(), "Ada's 10 is above the new maximum.");
		Assert.AreEqual(7, players[1]!["Health"]!.GetValue<int>(), "Bo's 7 is inside it and is kept.");
		SchemaValidationIssue reported = result.Issues.Single(issue => issue.Path == "players[0].Hp");
		Assert.Contains("outside the range", reported.Message);

		Collection<SchemaValidationIssue> issues = SchemaDataValidator.ValidateData(current.GetClass("Hero".As<ClassName>())!, result.Json, "players");
		Assert.IsFalse(issues.Any(issue => issue.Severity == SchemaValidationSeverity.Error), string.Join("; ", issues));
	}

	/// <summary>
	/// A string that parses only to a non-finite double cannot be written as JSON, so retyping it
	/// to a number gives it up with a warning instead of aborting the migration.
	/// </summary>
	[TestMethod]
	[DataRow("NaN", "Double")]
	[DataRow("Infinity", "Double")]
	[DataRow("-Infinity", "Double")]
	[DataRow("1e400", "Double")]
	[DataRow("NaN", "Int")]
	[DataRow("Infinity", "Int")]
	[DataRow("1e400", "Int")]
	public void AStringThatIsNotAFiniteNumberIsReportedAndTakesTheDefault(string text, string target)
	{
		Schema previous = new();
		SchemaClass reading = previous.AddClass("Reading".As<ClassName>())!;
		reading.AddMember("Value".As<MemberName>())!.SetType(new SchemaTypes.String());

		Schema current = Copy(previous);
		current.GetClass("Reading".As<ClassName>())!.Members[0].SetType(target == "Int" ? new SchemaTypes.Int() : new SchemaTypes.Double());

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(SchemaDiff.Compare(previous, current), reading, $$"""{ "Value": "{{text}}" }""", "r");

		Assert.AreEqual(0, JsonNode.Parse(result.Json)!["Value"]!.GetValue<double>(), result.Json);
		SchemaValidationIssue reported = result.Issues.Single(issue => issue.Path == "r.Value");
		Assert.Contains($"is not a '{target}'", reported.Message);
		Collection<SchemaValidationIssue> issues = SchemaDataValidator.ValidateData(current.GetClass("Reading".As<ClassName>())!, result.Json, "r");
		Assert.IsFalse(issues.Any(issue => issue.Severity == SchemaValidationSeverity.Error), string.Join("; ", issues));
	}

	[TestMethod]
	public void DataBoundToARemovedClassIsRefused()
	{
		Schema previous = CreatePrevious();
		Schema current = Copy(previous);
		Assert.IsTrue(current.GetClass("Place".As<ClassName>())!.TryRemove());
		SchemaDiff diff = SchemaDiff.Compare(previous, current);

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(diff, previous.GetClass("Place".As<ClassName>())!, """{ "X": 1 }""", "place");

		Assert.IsFalse(result.Succeeded);
		Assert.AreEqual("""{ "X": 1 }""", result.Json);
	}

	[TestMethod]
	public void AKeyedMapIsRekeyedByTheMigratedKey()
	{
		Schema previous = new();
		SchemaClass item = previous.AddClass("Item".As<ClassName>())!;
		item.AddMember("Id".As<MemberName>())!.SetType(new SchemaTypes.String());
		SchemaClass bag = previous.AddClass("Bag".As<ClassName>())!;
		bag.AddMember("Items".As<MemberName>())!.SetType(new SchemaTypes.Array
		{
			ElementType = new SchemaTypes.Object { ClassName = "Item".As<ClassName>() },
			Container = SchemaTypes.Array.MapContainer.As<ContainerName>(),
			Key = "Id".As<MemberName>(),
		});

		Schema current = Copy(previous);
		SchemaClass currentItem = current.GetClass("Item".As<ClassName>())!;
		Assert.IsTrue(currentItem.TryRenameMember(currentItem.Members[0], "Key".As<MemberName>()));
		SchemaDiff diff = SchemaDiff.Compare(previous, current);

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(diff, bag, """{ "Items": { "a": { "Id": "a" } } }""", "bag");

		Assert.AreEqual("a", JsonNode.Parse(result.Json)!["Items"]!["a"]!["Key"]!.GetValue<string>(), result.Json);
		Collection<SchemaValidationIssue> issues = SchemaDataValidator.ValidateData(current.GetClass("Bag".As<ClassName>())!, result.Json, "bag");
		Assert.HasCount(0, issues, string.Join("; ", issues));
	}

	/// <summary>
	/// A member retyped to a ranged semantic type is bounded by that type's range, and by the range
	/// of everything it refines, as the validator bounds it, so migrated data still validates clean.
	/// </summary>
	[TestMethod]
	[DataRow(false, "Percent")]
	[DataRow(true, "Ratio")]
	public void AValueOutsideTheRangeOfTheCurrentSemanticTypeIsReportedAndTakesTheDefault(bool refines, string bounding)
	{
		Schema previous = new();
		SchemaClass player = previous.AddClass("Player".As<ClassName>())!;
		player.AddMember("Score".As<MemberName>())!.SetType(new SchemaTypes.Int());

		Schema current = Copy(previous);
		SchemaSemanticType percent = current.AddSemanticType("Percent".As<SemanticTypeName>())!;
		if (refines)
		{
			SchemaSemanticType ratio = current.AddSemanticType("Ratio".As<SemanticTypeName>())!;
			ratio.SetUnderlyingType(new SchemaTypes.Int());
			ratio.Range = new MemberRange { Minimum = 0, Maximum = 100 };
			percent.SetUnderlyingType(new SchemaTypes.Semantic { SemanticTypeName = "Ratio".As<SemanticTypeName>() });
			percent.Range = new MemberRange { Minimum = 0, Maximum = 1000 };
		}
		else
		{
			percent.SetUnderlyingType(new SchemaTypes.Int());
			percent.Range = new MemberRange { Minimum = 0, Maximum = 100 };
		}

		SchemaClass currentPlayer = current.GetClass("Player".As<ClassName>())!;
		currentPlayer.Members[0].SetType(new SchemaTypes.Semantic { SemanticTypeName = "Percent".As<SemanticTypeName>() });

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(SchemaDiff.Compare(previous, current), player, """[{ "Score": 150 }, { "Score": 40 }]""", "p");
		JsonArray players = JsonNode.Parse(result.Json)!.AsArray();

		Assert.AreEqual(0, players[0]!["Score"]!.GetValue<int>(), result.Json);
		Assert.AreEqual(40, players[1]!["Score"]!.GetValue<int>(), "A value inside every range is kept.");
		SchemaValidationIssue reported = result.Issues.Single(issue => issue.Path == "p[0].Score");
		Assert.Contains($"outside the range [0, 100] of semantic type '{bounding}'", reported.Message);
		Collection<SchemaValidationIssue> issues = SchemaDataValidator.ValidateData(currentPlayer, result.Json, "p");
		Assert.IsFalse(issues.Any(issue => issue.Severity == SchemaValidationSeverity.Error), string.Join("; ", issues));
	}
	/// <summary>
	/// A member added with a range that excludes its type's default, and no default of its own,
	/// starts at the nearest value the range allows rather than at a zero the validator refuses.
	/// </summary>
	[TestMethod]
	[DataRow("Int", 1.0, 99.0, null, "1")]
	[DataRow("Int", -10.0, -2.0, null, "-2")]
	[DataRow("Int", 0.5, 3.5, null, "1")]
	[DataRow("Float", 2.5, 9.0, null, "2.5")]
	[DataRow("Vector3", 2.0, 5.0, null, "[2,2,2]")]
	[DataRow("Percent", 0.0, 1000.0, 10.0, "10")]
	public void AnAddedMemberWithNoDefaultStartsInsideItsRange(string type, double minimum, double maximum, double? semanticMinimum, string expected)
	{
		Schema previous = new();
		SchemaClass player = previous.AddClass("Player".As<ClassName>())!;
		player.AddMember("Name".As<MemberName>())!.SetType(new SchemaTypes.String());

		Schema current = Copy(previous);
		if (semanticMinimum is double bound)
		{
			SchemaSemanticType percent = current.AddSemanticType("Percent".As<SemanticTypeName>())!;
			percent.SetUnderlyingType(new SchemaTypes.Int());
			percent.Range = new MemberRange { Minimum = bound, Maximum = 100 };
		}

		SchemaClass currentPlayer = current.GetClass("Player".As<ClassName>())!;
		SchemaMember level = currentPlayer.AddMember("Level".As<MemberName>())!;
		level.SetType(type switch
		{
			"Int" => new SchemaTypes.Int(),
			"Float" => new SchemaTypes.Float(),
			"Vector3" => new SchemaTypes.Vector3 { ElementType = new SchemaTypes.Int() },
			_ => new SchemaTypes.Semantic { SemanticTypeName = type.As<SemanticTypeName>() },
		});
		level.Range = new MemberRange { Minimum = minimum, Maximum = maximum };

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(SchemaDiff.Compare(previous, current), player, """{ "Name": "Ada" }""", "p");

		Assert.IsTrue(result.Succeeded, string.Join("; ", result.Issues));
		Assert.AreEqual(expected, JsonNode.Parse(result.Json)!["Level"]!.ToJsonString(), result.Json);
		Collection<SchemaValidationIssue> issues = SchemaDataValidator.ValidateData(currentPlayer, result.Json, "p");
		Assert.IsFalse(issues.Any(issue => issue.Severity == SchemaValidationSeverity.Error), string.Join("; ", issues));
	}

	/// <summary>
	/// An out-of-range value replaced with the default is never replaced with another out-of-range
	/// value: with no declared default, the replacement is the nearest value the range allows.
	/// </summary>
	[TestMethod]
	public void AnOutOfRangeValueIsNeverReplacedWithAnotherOne()
	{
		Schema previous = CreatePrevious();
		Schema current = CreateCurrent(previous);
		SchemaClass hero = current.GetClass("Hero".As<ClassName>())!;
		hero.Members.First(m => m.Name == "Health").Range = new MemberRange { Minimum = 8, Maximum = 9 };

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(SchemaDiff.Compare(previous, current), previous.GetClass("Player".As<ClassName>())!, PlayerData, "players");
		JsonArray players = JsonNode.Parse(result.Json)!.AsArray();

		// Both take the default, which is the type default 0 moved to the nearest value the range
		// allows. Before, both became 0, which the range refuses as well.
		Assert.AreEqual(8, players[0]!["Health"]!.GetValue<int>(), "Ada's 10 is above the maximum.");
		Assert.AreEqual(8, players[1]!["Health"]!.GetValue<int>(), "Bo's 7 is below the minimum.");
		Collection<SchemaValidationIssue> issues = SchemaDataValidator.ValidateData(hero, result.Json, "players");
		Assert.IsFalse(issues.Any(issue => issue.Severity == SchemaValidationSeverity.Error), string.Join("; ", issues));
	}

	private static Schema CreatePoint()
	{
		Schema schema = new();
		SchemaClass point = schema.AddClass("Point".As<ClassName>())!;
		point.AddMember("x".As<MemberName>())!.SetType(new SchemaTypes.Int());
		point.AddMember("X".As<MemberName>())!.SetType(new SchemaTypes.Int());
		return schema;
	}

	/// <summary>
	/// Members whose names differ only in case each keep their own value: an exact name is matched
	/// before a case-insensitive one, whichever order the properties are written in.
	/// </summary>
	[TestMethod]
	[DataRow("""[{ "x": 1, "X": 2 }]""")]
	[DataRow("""[{ "X": 2, "x": 1 }]""")]
	public void MembersDifferingOnlyInCaseKeepTheirOwnValues(string data)
	{
		Schema previous = CreatePoint();
		Schema current = Copy(previous);
		SchemaClass point = previous.GetClass("Point".As<ClassName>())!;

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(SchemaDiff.Compare(previous, current), point, data, "p");
		JsonObject migrated = JsonNode.Parse(result.Json)!.AsArray()[0]!.AsObject();

		Assert.AreEqual(1, migrated["x"]!.GetValue<int>(), result.Json);
		Assert.AreEqual(2, migrated["X"]!.GetValue<int>(), result.Json);
		Assert.AreEqual(2, migrated.Count, result.Json);
		Assert.IsEmpty(result.Issues, string.Join("; ", result.Issues));
	}

	/// <summary>
	/// Data written in a different case from its one member still migrates onto it.
	/// </summary>
	[TestMethod]
	public void APropertyInADifferentCaseFromItsMemberStillMigrates()
	{
		Schema previous = CreatePrevious();
		SchemaClass player = previous.GetClass("Player".As<ClassName>())!;

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(SchemaDiff.Compare(previous, Copy(previous)), player, """[{ "name": "Ada", "Hp": 10, "Class": "Wizard", "Level": "3", "Home": { "X": 1 } }]""", "p");
		JsonObject migrated = JsonNode.Parse(result.Json)!.AsArray()[0]!.AsObject();

		Assert.AreEqual("Ada", migrated["name"]!.GetValue<string>(), result.Json);
		Assert.IsFalse(migrated.ContainsKey("Name"), result.Json);
		Assert.IsEmpty(result.Issues, string.Join("; ", result.Issues));
	}

	/// <summary>
	/// Two properties that both match one member never both land on it: the exact spelling keeps
	/// its value and the other is reported rather than overwriting it.
	/// </summary>
	[TestMethod]
	public void ASecondPropertyMatchingAClaimedMemberOnlyByCaseIsReported()
	{
		Schema previous = CreatePrevious();
		SchemaClass player = previous.GetClass("Player".As<ClassName>())!;

		SchemaMigrationResult result = SchemaDataMigrator.Migrate(SchemaDiff.Compare(previous, Copy(previous)), player, """[{ "name": "Bo", "Name": "Ada", "Hp": 10, "Class": "Wizard", "Level": "3", "Home": { "X": 1 } }]""", "p");
		JsonObject migrated = JsonNode.Parse(result.Json)!.AsArray()[0]!.AsObject();

		Assert.AreEqual("Ada", migrated["Name"]!.GetValue<string>(), result.Json);
		Assert.AreEqual("p[0].name", result.Issues.Single().Path, string.Join("; ", result.Issues));
	}
}
