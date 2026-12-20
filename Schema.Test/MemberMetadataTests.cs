// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Schema.Tests;

using System.Collections.ObjectModel;
using System.Linq;
using ktsu.Schema.Generation;
using ktsu.Schema.Models;
using ktsu.Schema.Models.Metadata;
using ktsu.Schema.Models.Names;
using ktsu.Semantics.Quantities;
using ktsu.Semantics.Strings;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SchemaTypes = Models.Types;

/// <summary>
/// Covers the semantic metadata a member can carry: its unit, range, default, interpolation
/// and network encoding.
/// </summary>
[TestClass]
public class MemberMetadataTests
{
	private static SchemaMember MemberWith(SchemaTypes.BaseType type, out Schema schema)
	{
		schema = new Schema();
		SchemaClass owner = schema.AddClass("Body".As<ClassName>())!;
		SchemaMember member = owner.AddMember("Value".As<MemberName>())!;
		member.SetType(type);
		return member;
	}

	private static Collection<SchemaValidationIssue> Errors(Schema schema) =>
		new([.. schema.Validate().Where(issue => issue.Severity == SchemaValidationSeverity.Error)]);

	private static void AssertMentions(Collection<SchemaValidationIssue> issues, string fragment)
	{
		Assert.IsTrue(
			issues.Any(issue => issue.Message.Contains(fragment, System.StringComparison.OrdinalIgnoreCase)),
			$"expected an issue mentioning '{fragment}', got: {string.Join(" | ", issues.Select(i => i.Message))}");
	}

	// ------------------------------------------------------------------- units

	[TestMethod]
	public void ASymbolResolvesToItsUnit()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out _);
		member.Unit = "m/s".As<UnitSymbol>();

		Assert.IsTrue(member.TryResolveUnit(out IUnit? unit, out string error), error);
		Assert.AreEqual("MeterPerSecond", unit!.Name);
		Assert.AreEqual(1, unit.Dimension.DimensionalFormula["length"]);
		Assert.AreEqual(-1, unit.Dimension.DimensionalFormula["time"]);
	}

	[TestMethod]
	public void AUnitNameResolvesToo()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out _);
		member.Unit = "MeterPerSecond".As<UnitSymbol>();

		Assert.IsTrue(member.TryResolveUnit(out IUnit? unit, out _));
		Assert.AreEqual("MeterPerSecond", unit!.Name);
	}

	[TestMethod]
	public void AnAmbiguousSymbolIsRefusedAndNamesTheCandidates()
	{
		// 'rad' is the symbol of both Radian and Rad, which are different dimensions
		// entirely -- an angle and an absorbed radiation dose. Picking one silently would
		// be the worst available outcome.
		Assert.IsFalse(UnitRegistry.TryResolve("rad", out IUnit? unit, out string error));
		Assert.IsNull(unit);
		StringAssert.Contains(error, "Radian");
		StringAssert.Contains(error, "Rad");
		StringAssert.Contains(error, "name");
	}

	[TestMethod]
	public void TheNameEscapesTheAmbiguousSymbol()
	{
		Assert.IsTrue(UnitRegistry.TryResolve("Radian", out IUnit? radian, out _));
		Assert.IsTrue(UnitRegistry.TryResolve("Rad", out IUnit? rad, out _));
		Assert.AreNotEqual(radian!.Dimension.Name, rad!.Dimension.Name);
	}

	[TestMethod]
	public void AnUnknownUnitIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out Schema schema);
		member.Unit = "furlong".As<UnitSymbol>();

		AssertMentions(Errors(schema), "not a known unit");
	}

	[TestMethod]
	public void AUnitOnSomethingThatMeasuresNothingIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.String(), out Schema schema);
		member.Unit = "m".As<UnitSymbol>();

		AssertMentions(Errors(schema), "meaningless");
	}

	[TestMethod]
	public void AVectorMayCarryAUnit()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Vector3(), out Schema schema);
		member.Unit = "m/s".As<UnitSymbol>();

		Assert.AreEqual(0, Errors(schema).Count);
	}

	[TestMethod]
	public void TheTextToWriteForAUnitIsItsSymbolUnlessThatIsShared()
	{
		// What a picker writes when the user has chosen a unit rather than typed one. The symbol
		// reads better and is right for all but the shared two, and the point of choosing per unit
		// is that those two are the only ones that have to be spelled out.
		Assert.IsTrue(UnitRegistry.TryResolve("MeterPerSecond", out IUnit? metersPerSecond, out _));
		Assert.AreEqual("m/s", UnitRegistry.PreferredText(metersPerSecond!));

		Assert.IsTrue(UnitRegistry.TryResolve("Radian", out IUnit? radian, out _));
		Assert.AreEqual("Radian", UnitRegistry.PreferredText(radian!));

		Assert.IsTrue(UnitRegistry.TryResolve("Gram", out IUnit? gram, out _));
		Assert.AreEqual("Gram", UnitRegistry.PreferredText(gram!));
	}

	/// <summary>
	/// The property that matters: whatever text is written for a unit has to name that same unit
	/// when it is read back. Asserted over the whole registry rather than a sample, since the
	/// spellings that do not round-trip are exactly the ones nobody thinks to sample.
	/// </summary>
	[TestMethod]
	public void EveryUnitsPreferredTextResolvesBackToIt()
	{
		foreach (IUnit unit in UnitRegistry.All)
		{
			string text = UnitRegistry.PreferredText(unit);
			Assert.IsTrue(UnitRegistry.TryResolve(text, out IUnit? resolved, out string error), $"'{text}' for {unit.Name}: {error}");
			Assert.AreEqual(unit.Name, resolved!.Name, $"'{text}' was written for {unit.Name}");
		}
	}

	[TestMethod]
	public void TheRegistryIsNotEmpty()
	{
		// Guards the reflection that builds it: a registry that silently found nothing
		// would make every unit unresolvable and every unit test above fail confusingly.
		Assert.IsTrue(UnitRegistry.All.Count > 100, $"registry holds only {UnitRegistry.All.Count} units");
	}

	// ------------------------------------------------------------------ ranges

	[TestMethod]
	public void ABackwardsRangeIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out Schema schema);
		member.Range = new MemberRange { Minimum = 10.0, Maximum = 1.0 };

		AssertMentions(Errors(schema), "no value satisfies");
	}

	[TestMethod]
	public void ARangeOnAStringIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.String(), out Schema schema);
		member.Range = new MemberRange { Minimum = 0.0, Maximum = 1.0 };

		AssertMentions(Errors(schema), "meaningless");
	}

	[TestMethod]
	public void AZeroWidthWrappingRangeIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out Schema schema);
		member.Range = new MemberRange { Minimum = 1.0, Maximum = 1.0, Wrap = true };

		AssertMentions(Errors(schema), "wrap into");
	}

	/// <summary>
	/// A backwards range has no width to ask about, so it is one mistake and one message.
	/// </summary>
	[TestMethod]
	public void ABackwardsWrappingRangeIsReportedOnce()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out Schema schema);
		member.Range = new MemberRange { Minimum = 10.0, Maximum = 1.0, Wrap = true };

		Collection<SchemaValidationIssue> errors = Errors(schema);

		Assert.AreEqual(1, errors.Count, string.Join(" | ", errors.Select(issue => issue.Message)));
		AssertMentions(errors, "no value satisfies");
	}

	// ---------------------------------------------------------------- defaults

	[TestMethod]
	public void ADefaultOutsideItsRangeIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out Schema schema);
		member.Range = new MemberRange { Minimum = 0.0, Maximum = 1.0 };
		member.DefaultValue = new NumberDefault { Value = 2.0 };

		AssertMentions(Errors(schema), "outside the member's own range");
	}

	[TestMethod]
	public void ADefaultOutsideAWrappingRangeIsFine()
	{
		// A wrapping range is a period, not a bound: 7 radians is un-normalised rather
		// than wrong. This is the case a range-only reading gets backwards.
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out Schema schema);
		member.Range = new MemberRange { Minimum = 0.0, Maximum = 6.2831853, Wrap = true };
		member.DefaultValue = new NumberDefault { Value = 7.0 };

		Assert.AreEqual(0, Errors(schema).Count);
	}

	[TestMethod]
	public void AFractionalDefaultOnAnIntegralMemberIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Int(), out Schema schema);
		member.DefaultValue = new NumberDefault { Value = 1.5 };

		AssertMentions(Errors(schema), "not a whole number");
	}

	/// <summary>
	/// An infinity cannot be narrowed to a whole number, and before that it cannot be written to a
	/// schema file at all, which is what it is reported as (#379).
	/// </summary>
	[TestMethod]
	public void AnInfiniteDefaultOnAnIntegralMemberIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Int(), out Schema schema);
		member.DefaultValue = new NumberDefault { Value = double.PositiveInfinity };

		AssertMentions(Errors(schema), "not a finite number");
	}

	[TestMethod]
	public void ADefaultOutsideInt32RangeOnAnIntMemberIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Int(), out Schema schema);
		member.DefaultValue = new NumberDefault { Value = 5_000_000_000.0 };

		AssertMentions(Errors(schema), "outside the 32-bit range");
	}

	/// <summary>
	/// 9223372036854775807 is long.MaxValue as written, but as a double it rounds to 2^63, which
	/// no Long can hold.
	/// </summary>
	[TestMethod]
	[DataRow(1e19)]
	[DataRow(-1e19)]
	[DataRow(9223372036854775807.0)]
	public void ADefaultOutsideInt64RangeOnALongMemberIsAnError(double value)
	{
		SchemaMember member = MemberWith(new SchemaTypes.Long(), out Schema schema);
		member.DefaultValue = new NumberDefault { Value = value };

		AssertMentions(Errors(schema), "outside the 64-bit range");
	}

	/// <summary>
	/// Every integer up to 2^53 - 1 is a double, so a default of that size means what it says.
	/// </summary>
	[TestMethod]
	[DataRow(9007199254740991.0)]
	[DataRow(-9007199254740991.0)]
	[DataRow(0.0)]
	public void ADefaultInsideInt64RangeOnALongMemberIsAccepted(double value)
	{
		SchemaMember member = MemberWith(new SchemaTypes.Long(), out Schema schema);
		member.DefaultValue = new NumberDefault { Value = value };

		Assert.AreEqual(0, Errors(schema).Count);
	}

	/// <summary>
	/// A literal past float's range does not compile in either generated language, so it is
	/// refused before generation rather than by the compiler of whoever generates. The same holds
	/// for every component of a vector of floats, a colour included.
	/// </summary>
	[TestMethod]
	public void ADefaultOutsideFloatRangeIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out Schema schema);
		member.DefaultValue = new NumberDefault { Value = 1e39 };

		AssertMentions(Errors(schema), "outside the range of Float");
	}

	/// <summary>
	/// 3.4028235e38 is how float.MaxValue is spelled, and it compiles to float.MaxValue in both
	/// languages, though as a double it is a little past (double)float.MaxValue.
	/// </summary>
	[TestMethod]
	[DataRow(3.4028235e38)]
	[DataRow(-3.4028235e38)]
	public void ADefaultAtFloatsLimitIsAccepted(double value)
	{
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out Schema schema);
		member.DefaultValue = new NumberDefault { Value = value };

		Assert.AreEqual(0, Errors(schema).Count, string.Join("; ", Errors(schema)));
	}

	[TestMethod]
	public void ADefaultOutsideFloatRangeOnAFloatVectorIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Vector3(), out Schema schema);
		member.DefaultValue = new NumberDefault { Value = -1e39 };

		AssertMentions(Errors(schema), "outside the range of Float");
	}

	/// <summary>
	/// A vector's default is written into each component, so an Int vector holds its default to
	/// what an Int can hold: a whole number in the 32-bit range.
	/// </summary>
	[TestMethod]
	public void ADefaultOutsideInt32RangeOnAnIntVectorIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Vector2 { ElementType = new SchemaTypes.Int() }, out Schema schema);
		member.DefaultValue = new NumberDefault { Value = 3e9 };

		AssertMentions(Errors(schema), "outside the 32-bit range");
	}

	[TestMethod]
	public void AFractionalDefaultOnAnIntVectorIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Vector2 { ElementType = new SchemaTypes.Int() }, out Schema schema);
		member.DefaultValue = new NumberDefault { Value = 1.5 };

		AssertMentions(Errors(schema), "not a whole number");
	}

	[TestMethod]
	public void AnInvalidVectorDefaultIsNotGenerated()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Vector2 { ElementType = new SchemaTypes.Int() }, out Schema schema);
		member.DefaultValue = new NumberDefault { Value = 1.5 };
		SchemaCodeGenerator generator = schema.AddCodeGenerator("CSharp".As<CodeGeneratorName>())!;
		generator.Language = CSharpCodeGenerator.LanguageId.As<LanguageName>();

		Assert.AreEqual(SchemaGenerationStatus.SchemaInvalid, SchemaGenerator.Generate(schema, generator).Status);
	}

	/// <summary>
	/// The new checks are on the components' own range, so ordinary defaults still pass.
	/// </summary>
	[TestMethod]
	public void DefaultsTheComponentsCanHoldAreAccepted()
	{
		SchemaMember intVector = MemberWith(new SchemaTypes.Vector2 { ElementType = new SchemaTypes.Int() }, out Schema schema);
		intVector.DefaultValue = new NumberDefault { Value = 2 };
		Assert.AreEqual(0, Errors(schema).Count);

		SchemaMember single = MemberWith(new SchemaTypes.Float(), out schema);
		single.DefaultValue = new NumberDefault { Value = 2.5 };
		Assert.AreEqual(0, Errors(schema).Count);

		SchemaMember colour = MemberWith(new SchemaTypes.ColorRGBA(), out schema);
		colour.DefaultValue = new NumberDefault { Value = 0.5 };
		Assert.AreEqual(0, Errors(schema).Count);
	}

	/// <summary>
	/// Inside the range of Long but past 2^53, where a double no longer holds every integer, so the
	/// value validated may not be the one written.
	/// </summary>
	[TestMethod]
	[DataRow(9007199254740992.0)]
	[DataRow(-9007199254740992.0)]
	[DataRow(9223372036854774784.0)]
	[DataRow(-9223372036854775808.0)]
	public void ADefaultADoubleCannotHoldExactlyOnALongMemberIsAnError(double value)
	{
		SchemaMember member = MemberWith(new SchemaTypes.Long(), out Schema schema);
		member.DefaultValue = new NumberDefault { Value = value };

		AssertMentions(Errors(schema), "cannot hold it exactly");
	}

	/// <summary>
	/// 9007199254740993 is not a double: the file says it, and loading it gives 9007199254740992.
	/// Validation sees only the loaded value, which is why the bound refuses 2^53 itself.
	/// </summary>
	[TestMethod]
	public void ALongDefaultPast2To53InAFileIsAnError()
	{
		MemberWith(new SchemaTypes.Long(), out Schema schema).DefaultValue = new NumberDefault { Value = 12345 };
		string json = SchemaSerializer.Serialize(schema);
		Assert.Contains("12345", json);

		Assert.IsTrue(SchemaSerializer.TryDeserialize(json.Replace("12345", "9007199254740993", StringComparison.Ordinal), out Schema? loaded));

		AssertMentions(Errors(loaded!), "cannot hold it exactly");
	}

	[TestMethod]
	public void ADefaultOfTheWrongKindIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out Schema schema);
		member.DefaultValue = new BooleanDefault { Value = true };

		AssertMentions(Errors(schema), "does not fit");
	}

	[TestMethod]
	public void AnEnumDefaultMustNameAValueOfThatEnum()
	{
		Schema schema = new();
		SchemaEnum kind = schema.AddEnum("Kind".As<EnumName>())!;
		kind.TryAddValue("Sphere".As<EnumValueName>());
		kind.TryAddValue("Box".As<EnumValueName>());

		SchemaClass owner = schema.AddClass("Collider".As<ClassName>())!;
		SchemaMember member = owner.AddMember("Kind".As<MemberName>())!;
		member.SetType(new SchemaTypes.Enum { EnumName = "Kind".As<EnumName>() });

		member.DefaultValue = new TextDefault { Value = "Sphere" };
		Assert.AreEqual(0, Errors(schema).Count);

		member.DefaultValue = new TextDefault { Value = "Capsule" };
		AssertMentions(Errors(schema), "not a value of enum");
	}

	// ----------------------------------------------------------- interpolation

	[TestMethod]
	public void AnEnumCannotBeInterpolated()
	{
		Schema schema = new();
		SchemaEnum kind = schema.AddEnum("Kind".As<EnumName>())!;
		kind.TryAddValue("Sphere".As<EnumValueName>());

		SchemaClass owner = schema.AddClass("Collider".As<ClassName>())!;
		SchemaMember member = owner.AddMember("Kind".As<MemberName>())!;
		member.SetType(new SchemaTypes.Enum { EnumName = "Kind".As<EnumName>() });
		member.Interpolation = Interpolation.Linear;

		AssertMentions(Errors(schema), "no meaningful value between two states");
	}

	[TestMethod]
	public void AVectorMayBeInterpolated()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Vector3(), out Schema schema);
		member.Interpolation = Interpolation.Linear;

		Assert.AreEqual(0, Errors(schema).Count);
	}

	// --------------------------------------------------------------- networking

	[TestMethod]
	public void ANegativeQuantisationStepIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out Schema schema);
		member.Network = new MemberNetwork { Quantise = -0.5 };

		AssertMentions(Errors(schema), "must not be negative");
	}

	[TestMethod]
	public void QuantisingAStringIsAnError()
	{
		SchemaMember member = MemberWith(new SchemaTypes.String(), out Schema schema);
		member.Network = new MemberNetwork { Quantise = 0.5 };

		AssertMentions(Errors(schema), "no numeric value to quantise");
	}

	[TestMethod]
	public void AStepWiderThanTheRangeIsAWarning()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Float(), out Schema schema);
		member.Range = new MemberRange { Minimum = 0.0, Maximum = 1.0 };
		member.Network = new MemberNetwork { Quantise = 10.0 };

		Collection<SchemaValidationIssue> issues = schema.Validate();
		Assert.AreEqual(0, Errors(schema).Count, "a coarse step is suspicious, not invalid");
		Assert.IsTrue(issues.Any(issue =>
			issue.Severity == SchemaValidationSeverity.Warning &&
			issue.Message.Contains("wider than", System.StringComparison.Ordinal)));
	}

	// ------------------------------------------------------------- round trip

	[TestMethod]
	public void MetadataSurvivesASaveAndLoad()
	{
		// The metadata is polymorphic, and polymorphic JSON is exactly where a private
		// setter or a missing discriminator silently drops data on load rather than
		// failing. So the round trip is asserted rather than assumed.
		Schema schema = new();
		SchemaClass owner = schema.AddClass("RigidBody".As<ClassName>())!;

		SchemaMember velocity = owner.AddMember("Velocity".As<MemberName>())!;
		velocity.SetType(new SchemaTypes.Vector3());
		velocity.Unit = "m/s".As<UnitSymbol>();
		velocity.Interpolation = Interpolation.Linear;
		velocity.Network = new MemberNetwork { Quantise = 0.01, Delta = true };

		SchemaMember heading = owner.AddMember("Heading".As<MemberName>())!;
		heading.SetType(new SchemaTypes.Float());
		heading.Unit = "Radian".As<UnitSymbol>();
		heading.Range = new MemberRange { Minimum = 0.0, Maximum = 6.2831853, Wrap = true };
		heading.DefaultValue = new NumberDefault { Value = 0.0 };
		heading.Editor = "dial".As<EditorHint>();

		string json = SchemaSerializer.Serialize(schema);
		Assert.IsTrue(SchemaSerializer.TryDeserialize(json, out Schema? loaded), "the schema did not deserialize");

		SchemaClass reloaded = loaded!.Classes.Single();
		SchemaMember loadedVelocity = reloaded.Members.First(m => m.Name == "Velocity");
		SchemaMember loadedHeading = reloaded.Members.First(m => m.Name == "Heading");

		Assert.AreEqual("m/s", loadedVelocity.Unit?.ToString());
		Assert.AreEqual(Interpolation.Linear, loadedVelocity.Interpolation);
		Assert.AreEqual(0.01, loadedVelocity.Network?.Quantise);
		Assert.IsTrue(loadedVelocity.Network?.Delta);

		Assert.AreEqual("Radian", loadedHeading.Unit?.ToString());
		Assert.AreEqual(6.2831853, loadedHeading.Range?.Maximum);
		Assert.IsTrue(loadedHeading.Range?.Wrap);
		Assert.AreEqual("dial", loadedHeading.Editor?.ToString());

		// The polymorphic case: a NumberDefault must come back as a NumberDefault, not as
		// the abstract base or as null.
		Assert.IsInstanceOfType<NumberDefault>(loadedHeading.DefaultValue);
		Assert.AreEqual(0.0, ((NumberDefault)loadedHeading.DefaultValue!).Value);
	}

	[TestMethod]
	public void TheFileHoldsNoDerivedStateAndNoEnumOrdinals()
	{
		// A round trip cannot see either of these: a derived property written to the file
		// reads back consistently, and an ordinal deserializes to the same value it was
		// written from. Both are still wrong. A derived property is a second, independently
		// editable copy of a fact the file already states, and an ordinal means inserting a
		// mode into the enum silently changes what every existing schema says.
		Schema schema = new();
		SchemaClass owner = schema.AddClass("Body".As<ClassName>())!;
		SchemaMember member = owner.AddMember("Heading".As<MemberName>())!;
		member.SetType(new SchemaTypes.Float());
		member.Range = new MemberRange { Minimum = 0.0, Maximum = 1.0 };
		member.Network = new MemberNetwork { Quantise = 0.25 };
		member.Interpolation = Interpolation.Spherical;

		string json = SchemaSerializer.Serialize(schema);

		StringAssert.Contains(json, "\"interpolation\": \"Spherical\"");
		Assert.IsFalse(json.Contains("isWellFormed", System.StringComparison.OrdinalIgnoreCase), json);
		Assert.IsFalse(json.Contains("isQuantised", System.StringComparison.OrdinalIgnoreCase), json);
	}

	[TestMethod]
	public void AMemberWithNoMetadataStaysThatWay()
	{
		SchemaMember member = MemberWith(new SchemaTypes.Int(), out Schema schema);

		Assert.IsNull(member.Unit);
		Assert.IsNull(member.Range);
		Assert.IsNull(member.DefaultValue);
		Assert.IsNull(member.Network);
		Assert.IsNull(member.Editor);
		Assert.AreEqual(Interpolation.None, member.Interpolation);
		Assert.AreEqual(0, Errors(schema).Count);
	}

	// ------------------------------------------- metadata through a semantic type

	/// <summary>
	/// Declares a semantic type over <paramref name="underlying"/> and a member of it.
	/// </summary>
	private static SchemaMember MemberOfSemanticType(string name, SchemaTypes.BaseType underlying, out Schema schema)
	{
		Schema built = new();
		built.AddSemanticType(name.As<SemanticTypeName>())!.SetUnderlyingType(underlying);

		SchemaClass owner = built.AddClass("Body".As<ClassName>())!;
		SchemaMember member = owner.AddMember("Value".As<MemberName>())!;
		member.SetType(new SchemaTypes.Semantic { SemanticTypeName = name.As<SemanticTypeName>() });

		schema = built;
		return member;
	}

	/// <summary>
	/// The case the whole fix is about, and the one Holotype's target document specifies: a mass
	/// in kilograms, bounded, with a default.
	/// </summary>
	/// <remarks>
	/// A semantic type over a <c>Float</c> is a number. Before this, all three of these were
	/// reported "meaningless on a Semantic member" - while the identical metadata on
	/// <c>Kilograms</c> itself was accepted, because semantic types were already validated
	/// against their representation.
	/// </remarks>
	[TestMethod]
	public void MetadataOnASemanticMemberIsJudgedByItsRepresentation()
	{
		SchemaMember member = MemberOfSemanticType("Kilograms", new SchemaTypes.Float(), out Schema schema);
		member.Unit = "kg".As<UnitSymbol>();
		member.Range = new MemberRange { Minimum = 0.001, Maximum = 1000000 };
		member.DefaultValue = new NumberDefault { Value = 1.0 };
		member.Interpolation = Interpolation.Linear;
		member.Network = new MemberNetwork { Quantise = 0.01, Delta = true };

		Collection<SchemaValidationIssue> errors = Errors(schema);

		Assert.AreEqual(0, errors.Count, string.Join(" | ", errors.Select(issue => issue.Message)));
	}

	/// <summary>
	/// A semantic type over a vector is still a vector, which is the shape a dimensional 3D
	/// value takes: <c>Semantic("Velocity3D")</c> rather than a <c>Vector3</c> of a speed.
	/// </summary>
	[TestMethod]
	public void MetadataIsJudgedThroughASemanticTypeOverAVector()
	{
		SchemaMember member = MemberOfSemanticType(
			"Velocity3D",
			new SchemaTypes.Vector3 { ElementType = new SchemaTypes.Float() },
			out Schema schema);
		member.Unit = "m/s".As<UnitSymbol>();
		member.Interpolation = Interpolation.Linear;
		member.Network = new MemberNetwork { Quantise = 0.01, Delta = true };

		Collection<SchemaValidationIssue> errors = Errors(schema);

		Assert.AreEqual(0, errors.Count, string.Join(" | ", errors.Select(issue => issue.Message)));
	}

	/// <summary>
	/// Resolution follows the whole chain, not just the first link.
	/// </summary>
	[TestMethod]
	public void MetadataIsJudgedThroughAChainOfRefinement()
	{
		Schema schema = new();
		schema.AddSemanticType("ForceMagnitude".As<SemanticTypeName>())!.SetUnderlyingType(new SchemaTypes.Float());
		schema.AddSemanticType("Weight".As<SemanticTypeName>())!
			.SetUnderlyingType(new SchemaTypes.Semantic { SemanticTypeName = "ForceMagnitude".As<SemanticTypeName>() });

		SchemaClass owner = schema.AddClass("Body".As<ClassName>())!;
		SchemaMember member = owner.AddMember("Value".As<MemberName>())!;
		member.SetType(new SchemaTypes.Semantic { SemanticTypeName = "Weight".As<SemanticTypeName>() });
		member.Unit = "N".As<UnitSymbol>();
		member.Range = new MemberRange { Minimum = 0, Maximum = 1000 };

		Collection<SchemaValidationIssue> errors = Errors(schema);

		Assert.AreEqual(0, errors.Count, string.Join(" | ", errors.Select(issue => issue.Message)));
	}

	/// <summary>
	/// Resolving is not the same as permitting: a semantic type over something with no magnitude
	/// still cannot carry a unit, and the message names the representation, which is the fact
	/// that decides it.
	/// </summary>
	[TestMethod]
	public void ASemanticTypeOverAStringStillCannotCarryAUnit()
	{
		SchemaMember member = MemberOfSemanticType("PlayerName", new SchemaTypes.String(), out Schema schema);
		member.Unit = "kg".As<UnitSymbol>();

		Collection<SchemaValidationIssue> errors = Errors(schema);

		Assert.AreEqual(1, errors.Count, string.Join(" | ", errors.Select(issue => issue.Message)));
		AssertMentions(errors, "String");
	}

	/// <summary>
	/// A default still has to be of the representation's kind.
	/// </summary>
	[TestMethod]
	public void AWholeNumberIsStillRequiredThroughASemanticTypeOverAnInt()
	{
		SchemaMember member = MemberOfSemanticType("EntityId", new SchemaTypes.Int(), out Schema schema);
		member.DefaultValue = new NumberDefault { Value = 1.5 };

		AssertMentions(Errors(schema), "not a whole number");
	}

	/// <summary>
	/// A name that does not resolve is one mistake, so it gets one message rather than one for
	/// the reference and another for every property hanging off it.
	/// </summary>
	[TestMethod]
	public void AnUnresolvedSemanticTypeIsReportedOnceRatherThanPerProperty()
	{
		Schema schema = new();
		SchemaClass owner = schema.AddClass("Body".As<ClassName>())!;
		SchemaMember member = owner.AddMember("Value".As<MemberName>())!;
		member.SetType(new SchemaTypes.Semantic { SemanticTypeName = "Nowhere".As<SemanticTypeName>() });
		member.Unit = "kg".As<UnitSymbol>();
		member.Range = new MemberRange { Minimum = 0, Maximum = 1 };
		member.DefaultValue = new NumberDefault { Value = 0.5 };

		Collection<SchemaValidationIssue> errors = Errors(schema);

		Assert.AreEqual(1, errors.Count, string.Join(" | ", errors.Select(issue => issue.Message)));
		AssertMentions(errors, "does not declare");
	}
}
