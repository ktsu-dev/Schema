// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Schema.Tests;

using ktsu.Schema.Models;
using ktsu.Schema.Models.Metadata;
using ktsu.Schema.Models.Names;
using ktsu.Semantics.Strings;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using SchemaTypes = Models.Types;

/// <summary>
/// NaN and the infinities have no JSON spelling, so a schema holding one in a default, a range
/// bound or a quantisation step cannot be saved. Validation refuses them (#379).
/// </summary>
[TestClass]
public sealed class NonFiniteNumberValidationTests
{
	private static SchemaMember AddMember(Schema schema, SchemaTypes.BaseType type)
	{
		SchemaMember member = schema.AddClass("Body".As<ClassName>())!.AddMember("Speed".As<MemberName>())!;
		member.SetType(type);
		return member;
	}

	private static SchemaValidationIssue SingleNonFiniteError(Schema schema) =>
		schema.Validate().Single(issue => issue.Severity == SchemaValidationSeverity.Error && issue.Message.Contains("not a finite number", StringComparison.Ordinal));

	[TestMethod]
	[DataRow(double.NaN)]
	[DataRow(double.PositiveInfinity)]
	[DataRow(double.NegativeInfinity)]
	public void ANonFiniteFloatDefaultIsAnError(double value)
	{
		Schema schema = new();
		SchemaMember member = AddMember(schema, new SchemaTypes.Float());
		member.DefaultValue = new NumberDefault { Value = value };

		Assert.AreSame(member, SingleNonFiniteError(schema).Element);
	}

	[TestMethod]
	public void ADoubleDefaultParsedFromAnOutOfRangeLiteralIsAnError()
	{
		Schema schema = new();
		SchemaMember member = AddMember(schema, new SchemaTypes.Double());
		member.DefaultValue = new NumberDefault { Value = double.Parse("1e400", System.Globalization.CultureInfo.InvariantCulture) };

		Assert.Contains("default", SingleNonFiniteError(schema).Message);
	}

	[TestMethod]
	public void AnInfiniteRangeMaximumIsAnError()
	{
		Schema schema = new();
		SchemaMember member = AddMember(schema, new SchemaTypes.Double());
		member.Range = new MemberRange { Minimum = 0, Maximum = double.PositiveInfinity };

		Assert.Contains("range maximum", SingleNonFiniteError(schema).Message);
	}

	/// <summary>
	/// A NaN bound fails every comparison, so it is reported once as what it is rather than as a
	/// backwards range as well.
	/// </summary>
	[TestMethod]
	public void ANaNRangeMinimumIsReportedOnce()
	{
		Schema schema = new();
		SchemaMember member = AddMember(schema, new SchemaTypes.Double());
		member.Range = new MemberRange { Minimum = double.NaN, Maximum = 1 };

		Assert.Contains("range minimum", SingleNonFiniteError(schema).Message);
		Assert.HasCount(1, schema.Validate().Where(issue => issue.Severity == SchemaValidationSeverity.Error));
	}

	[TestMethod]
	public void ANonFiniteQuantisationStepIsAnError()
	{
		Schema schema = new();
		SchemaMember member = AddMember(schema, new SchemaTypes.Float());
		member.Network = new MemberNetwork { Quantise = double.NaN };

		Assert.Contains("quantisation step", SingleNonFiniteError(schema).Message);
	}

	[TestMethod]
	public void ASemanticTypesNonFiniteDefaultIsAnError()
	{
		Schema schema = new();
		SchemaSemanticType percent = schema.AddSemanticType("Percent".As<SemanticTypeName>())!;
		percent.SetUnderlyingType(new SchemaTypes.Float());
		percent.DefaultValue = new NumberDefault { Value = double.PositiveInfinity };

		Assert.AreSame(percent, SingleNonFiniteError(schema).Element);
	}

	[TestMethod]
	public void FiniteValuesAreAllowed()
	{
		Schema schema = new();
		SchemaMember member = AddMember(schema, new SchemaTypes.Double());
		member.Range = new MemberRange { Minimum = 0, Maximum = 10 };
		member.DefaultValue = new NumberDefault { Value = 5 };
		member.Network = new MemberNetwork { Quantise = 0.5 };

		Assert.IsFalse(schema.Validate().Any(issue => issue.Message.Contains("not a finite number", StringComparison.Ordinal)));
	}
}
