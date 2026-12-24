// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Schema.Tests;

using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using ktsu.Schema.Models;
using ktsu.Schema.Models.Metadata;
using ktsu.Schema.Models.Names;
using ktsu.Schema.Models.Types;
using ktsu.Semantics.Strings;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// A default that schema validation accepts has to be one data validation accepts too, so a
/// default is held to the range of every semantic type that bounds the value: the member's own
/// semantic type, each type that one refines, and the semantic type of a vector's components.
/// </summary>
[TestClass]
public class SemanticDefaultRangeTests
{
	private static readonly MemberRange Percent = new() { Minimum = 0, Maximum = 100 };

	private static Semantic SemanticNamed(string name) => new() { SemanticTypeName = name.As<SemanticTypeName>() };

	/// <summary>
	/// Declares <c>Percent</c> over a <c>Float</c> with the range [0, 100], and <c>Half</c>, which
	/// refines it with no range of its own.
	/// </summary>
	private static Schema WithPercent()
	{
		Schema schema = new();
		SchemaSemanticType percent = schema.AddSemanticType("Percent".As<SemanticTypeName>())!;
		percent.SetUnderlyingType(new Float());
		percent.Range = Percent;
		schema.AddSemanticType("Half".As<SemanticTypeName>())!.SetUnderlyingType(SemanticNamed("Percent"));
		return schema;
	}

	private static SchemaClass ThingWith(Schema schema, BaseType type, double defaultValue)
	{
		SchemaClass thing = schema.AddClass("Thing".As<ClassName>())!;
		SchemaMember level = thing.AddMember("Level".As<MemberName>())!;
		level.SetType(type);
		level.DefaultValue = new NumberDefault { Value = defaultValue };
		return thing;
	}

	private static Collection<SchemaValidationIssue> Errors(Schema schema) =>
		new([.. schema.Validate().Where(issue => issue.Severity == SchemaValidationSeverity.Error)]);

	private static string Describe(Collection<SchemaValidationIssue> issues) =>
		string.Join(" | ", issues.Select(issue => issue.Message));

	/// <summary>
	/// The default as data validation would see it: one number, or one per component.
	/// </summary>
	private static string DataFor(BaseType type, double value)
	{
		string number = value.ToString("R", CultureInfo.InvariantCulture);
		int components = type switch
		{
			Vector2 => 2,
			Vector3 => 3,
			Vector4 => 4,
			_ => 0,
		};

		return components == 0 ? number : $"[{string.Join(", ", Enumerable.Repeat(number, components))}]";
	}

	/// <summary>
	/// Asserts the contract the issue asks for: a default schema validation accepts is one data
	/// validation accepts.
	/// </summary>
	private static void AssertDataAgreesWithTheSchema(Schema schema, SchemaClass thing, BaseType type, double value)
	{
		Collection<SchemaValidationIssue> schemaErrors = Errors(schema);
		Collection<SchemaValidationIssue> dataErrors = new([..
			SchemaDataValidator.ValidateData(thing, $"{{ \"Level\": {DataFor(type, value)} }}", "d")
				.Where(issue => issue.Severity == SchemaValidationSeverity.Error)]);

		Assert.AreEqual(
			schemaErrors.Count == 0,
			dataErrors.Count == 0,
			$"schema validation: [{Describe(schemaErrors)}], data validation: [{Describe(dataErrors)}]");
	}

	[TestMethod]
	public void AMembersDefaultOutsideItsSemanticTypesRangeIsAnError()
	{
		Schema schema = WithPercent();
		SchemaClass thing = ThingWith(schema, SemanticNamed("Percent"), 150);

		Collection<SchemaValidationIssue> errors = Errors(schema);

		Assert.HasCount(1, errors, Describe(errors));
		Assert.Contains("150", errors[0].Message);
		Assert.Contains("semantic type 'Percent'", errors[0].Message);
		Assert.AreEqual("Thing.Level", errors[0].Path);
		AssertDataAgreesWithTheSchema(schema, thing, SemanticNamed("Percent"), 150);
	}

	[TestMethod]
	public void AMembersDefaultOutsideTheRangeOfATypeItsSemanticTypeRefinesIsAnError()
	{
		Schema schema = WithPercent();
		SchemaClass thing = ThingWith(schema, SemanticNamed("Half"), 150);

		Collection<SchemaValidationIssue> errors = Errors(schema);

		Assert.HasCount(1, errors, Describe(errors));
		Assert.Contains("semantic type 'Percent'", errors[0].Message);
		AssertDataAgreesWithTheSchema(schema, thing, SemanticNamed("Half"), 150);
	}

	[TestMethod]
	public void ASemanticTypesOwnDefaultOutsideTheRangeOfATypeItRefinesIsAnError()
	{
		Schema schema = WithPercent();
		_ = schema.TryGetSemanticType("Half".As<SemanticTypeName>(), out SchemaSemanticType? half);
		half!.DefaultValue = new NumberDefault { Value = 250 };

		Collection<SchemaValidationIssue> errors = Errors(schema);

		Assert.HasCount(1, errors, Describe(errors));
		Assert.Contains("250", errors[0].Message);
		Assert.Contains("semantic type 'Percent'", errors[0].Message);
		Assert.AreEqual("Half", errors[0].Path);
	}

	[TestMethod]
	public void AVectorsDefaultOutsideItsComponentsSemanticTypeRangeIsAnError()
	{
		Schema schema = WithPercent();
		Vector3 type = new() { ElementType = SemanticNamed("Half") };
		SchemaClass thing = ThingWith(schema, type, 150);

		Collection<SchemaValidationIssue> errors = Errors(schema);

		Assert.HasCount(1, errors, Describe(errors));
		Assert.Contains("semantic type 'Percent'", errors[0].Message);
		AssertDataAgreesWithTheSchema(schema, thing, type, 150);
	}

	[TestMethod]
	public void ADefaultOfASemanticTypeOverAVectorOfARangedSemanticTypeIsHeldToItsComponentsRange()
	{
		Schema schema = new();
		SchemaSemanticType unit = schema.AddSemanticType("UnitComponent".As<SemanticTypeName>())!;
		unit.SetUnderlyingType(new Float());
		unit.Range = new MemberRange { Minimum = -1, Maximum = 1 };
		schema.AddSemanticType("Direction".As<SemanticTypeName>())!
			.SetUnderlyingType(new Vector3 { ElementType = SemanticNamed("UnitComponent") });
		_ = ThingWith(schema, SemanticNamed("Direction"), 2);

		Collection<SchemaValidationIssue> errors = Errors(schema);

		Assert.HasCount(1, errors, Describe(errors));
		Assert.Contains("semantic type 'UnitComponent'", errors[0].Message);
	}

	[TestMethod]
	public void DefaultsInsideEverySemanticRangeValidateCleanAndSoDoesTheirData()
	{
		foreach (BaseType type in (BaseType[])[SemanticNamed("Percent"), SemanticNamed("Half"), new Vector2 { ElementType = SemanticNamed("Half") }])
		{
			Schema schema = WithPercent();
			SchemaClass thing = ThingWith(schema, type, 50);

			Collection<SchemaValidationIssue> errors = Errors(schema);

			Assert.HasCount(0, errors, $"{type.DisplayName}: {Describe(errors)}");
			AssertDataAgreesWithTheSchema(schema, thing, type, 50);
		}
	}

	[TestMethod]
	public void ADefaultOutsideAWrappingSemanticRangeIsFine()
	{
		// A wrapping range is a period, not a bound, as it is for a member's own range: data
		// validation accepts 7 radians in [0, 2π), so a default of 7 is not refused either.
		Schema schema = new();
		SchemaSemanticType angle = schema.AddSemanticType("Angle".As<SemanticTypeName>())!;
		angle.SetUnderlyingType(new Float());
		angle.Range = new MemberRange { Minimum = 0, Maximum = 6.28, Wrap = true };
		SchemaClass thing = ThingWith(schema, SemanticNamed("Angle"), 7);

		Collection<SchemaValidationIssue> errors = Errors(schema);

		Assert.HasCount(0, errors, Describe(errors));
		AssertDataAgreesWithTheSchema(schema, thing, SemanticNamed("Angle"), 7);
	}
}
