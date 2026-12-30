// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Schema.Models;

using System.Collections.ObjectModel;
using System.Globalization;
using ktsu.Semantics.Quantities;
using ktsu.Schema.Models.Metadata;
using ktsu.Schema.Models.Types;

/// <summary>
/// Validation support for <see cref="Schema"/>.
/// </summary>
public partial class Schema
{
	/// <summary>
	/// Validates the referential integrity of the schema and returns any issues found.
	/// </summary>
	/// <remarks>
	/// Checks that enum, class, and array key references resolve, that names are unique,
	/// and that data sources and code generators are fully configured. A schema with no
	/// <see cref="SchemaValidationSeverity.Error"/> issues is safe to consume for code
	/// generation or data validation.
	/// </remarks>
	/// <returns>The collection of issues found; empty if the schema is fully valid.</returns>
	public Collection<SchemaValidationIssue> Validate()
	{
		Collection<SchemaValidationIssue> issues = [];

		ValidateUniqueNames(issues);
		ValidateClasses(issues);
		ValidateEnums(issues);
		ValidateInterfaces(issues);
		ValidateSemanticTypes(issues);
		ValidateErrorType(issues);
		ValidateDataSources(issues);
		ValidateCodeGenerators(issues);

		return issues;
	}

	private void ValidateUniqueNames(Collection<SchemaValidationIssue> issues)
	{
		ReportDuplicates(issues, ClassesInternal.Select(c => c.Name.ToString()), "class");
		ReportDuplicates(issues, EnumsInternal.Select(e => e.Name.ToString()), "enum");
		ReportDuplicates(issues, InterfacesInternal.Select(i => i.Name.ToString()), "interface");
		ReportDuplicates(issues, SemanticTypesInternal.Select(t => t.Name.ToString()), "semantic type");
		ReportDuplicates(issues, DataSourcesInternal.Select(d => d.Name.ToString()), "data source");
		ReportDuplicates(issues, CodeGeneratorsInternal.Select(g => g.Name.ToString()), "code generator");
		ReportNamesDifferingOnlyInCase(issues);
		ReportNamesSharedAcrossKinds(issues);
		SchemaCodeGenerator.ReportSharedManifests(issues, CodeGeneratorsInternal);
	}

	/// <summary>
	/// Gets every element a generator names an output file after, with that name.
	/// </summary>
	internal IEnumerable<(string Name, ISchemaElement Element)> GeneratedFileNames() =>
		ClassesInternal.Select(c => (c.Name.ToString(), (ISchemaElement)c))
			.Concat(EnumsInternal.Select(e => (e.Name.ToString(), (ISchemaElement)e)))
			.Concat(InterfacesInternal.Select(i => (i.Name.ToString(), (ISchemaElement)i)))
			.Concat(SemanticTypesInternal.Select(t => (t.Name.ToString(), (ISchemaElement)t)));

	/// <summary>
	/// Reports generatable elements whose names are equal only when case is ignored.
	/// </summary>
	/// <remarks>
	/// Every generator names a file after each element, and Windows and macOS file systems ignore
	/// case, so <c>Player</c> and <c>player</c> write the same file and one class silently vanishes
	/// from the output. A name repeated exactly is not reported here: within one kind the duplicate
	/// check above already reports it, and across kinds it is a clash in its own right whatever the
	/// file system.
	/// </remarks>
	private void ReportNamesDifferingOnlyInCase(Collection<SchemaValidationIssue> issues)
	{
		IEnumerable<IGrouping<string, (string Name, ISchemaElement Element)>> groups = GeneratedFileNames()
			.GroupBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase);

		foreach (IGrouping<string, (string Name, ISchemaElement Element)> group in groups)
		{
			List<string> spellings = [.. group.Select(entry => entry.Name).Distinct(StringComparer.Ordinal)];
			if (spellings.Count < 2)
			{
				continue;
			}

			string quoted = string.Join(", ", spellings.Select(name => $"'{name}'"));
			(string laterName, ISchemaElement laterElement) = group.Last(entry => entry.Name != spellings[0]);
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = laterName,
				Message = $"Names {quoted} differ only in case, so their generated files overwrite each other on a case-insensitive file system.",
				Element = laterElement,
			});
		}
	}

	/// <summary>
	/// Reports a name used by more than one kind of type, which the generators would write to the
	/// same file - one silently overwriting the other.
	/// </summary>
	/// <remarks>
	/// Classes, enums, interfaces and semantic types are all emitted as a type named for the element,
	/// one file each, so two of different kinds sharing a name collide in the output even though each
	/// kind's own list is unique. A name repeated within one kind keeps the message above alone.
	/// </remarks>
	private void ReportNamesSharedAcrossKinds(Collection<SchemaValidationIssue> issues)
	{
		IEnumerable<(string Name, string Kind)> types =
		[
			.. ClassesInternal.Select(c => (c.Name.ToString(), "a class")),
			.. EnumsInternal.Select(e => (e.Name.ToString(), "an enum")),
			.. InterfacesInternal.Select(i => (i.Name.ToString(), "an interface")),
			.. SemanticTypesInternal.Select(t => (t.Name.ToString(), "a semantic type")),
		];

		foreach (IGrouping<string, string> shared in types.GroupBy(t => t.Name, t => t.Kind))
		{
			List<string> kinds = [.. shared.Distinct()];
			if (kinds.Count < 2)
			{
				continue;
			}

			string joined = kinds.Count == 2
				? $"both {kinds[0]} and {kinds[1]}"
				: $"{string.Join(", ", kinds.Take(kinds.Count - 1))} and {kinds[^1]}";
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = shared.Key,
				Message = $"Name '{shared.Key}' is used by {joined}; the generated types would overwrite each other.",
			});
		}
	}

	private static void ReportDuplicates(Collection<SchemaValidationIssue> issues, IEnumerable<string> names, string kind)
	{
		foreach (string name in names.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key))
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = name,
				Message = $"Duplicate {kind} name '{name}'.",
			});
		}
	}

	/// <summary>
	/// Renders a name for use in an issue path, standing in for a name that is empty.
	/// </summary>
	private static string PathSegment(string name) => string.IsNullOrEmpty(name) ? "(unnamed)" : name;

	/// <summary>
	/// Reports an element whose name is empty, or is not an identifier. Such an element cannot be
	/// code-generated, and duplicate detection only catches multiple empty names by accident.
	/// </summary>
	private static void ValidateNameNotEmpty(Collection<SchemaValidationIssue> issues, string name, string kind, string path, ISchemaElement? element)
	{
		if (string.IsNullOrEmpty(name))
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = $"{kind} has an empty name.",
				Element = element,
			});
		}
		else if (!IsIdentifier(name))
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = $"{kind} name '{name}' is not an identifier. Use letters, digits and underscores, starting with a letter or an underscore.",
				Element = element,
			});
		}
	}

	/// <summary>
	/// Whether a name can be written as an identifier in every target language, and as a file name
	/// that stays inside the directory it is written to.
	/// </summary>
	/// <remarks>
	/// ASCII only, because that is the set every generator's target accepts. A name with a space, a
	/// hyphen or a leading digit generates code that does not compile, and one with a separator or
	/// <c>..</c> names a file outside the output directory.
	/// </remarks>
	internal static bool IsIdentifier(string name)
	{
		if (string.IsNullOrEmpty(name) || !(char.IsAsciiLetter(name[0]) || name[0] == '_'))
		{
			return false;
		}

		foreach (char character in name)
		{
			if (!(char.IsAsciiLetterOrDigit(character) || character == '_'))
			{
				return false;
			}
		}

		return true;
	}

	private void ValidateClasses(Collection<SchemaValidationIssue> issues)
	{
		foreach (SchemaClass schemaClass in ClassesInternal)
		{
			string classPath = PathSegment(schemaClass.Name);
			ValidateNameNotEmpty(issues, schemaClass.Name, "Class", classPath, schemaClass);

			ReportDuplicates(issues, schemaClass.Members.Select(m => $"{schemaClass.Name}.{m.Name}"), "member");

			foreach (SchemaMember member in schemaClass.Members)
			{
				string memberPath = $"{classPath}.{PathSegment(member.Name)}";
				ValidateNameNotEmpty(issues, member.Name, "Member", memberPath, member);
				ValidateNotNamedAfterItsType(issues, member.Name, schemaClass.Name, $"Member '{member.Name}' has the same name as its class", memberPath, member);

				if (member.Type is None)
				{
					// A valid intermediate editing state, but not a generatable schema.
					issues.Add(new()
					{
						Severity = SchemaValidationSeverity.Warning,
						Path = memberPath,
						Message = "Member does not have a type set.",
						Element = member,
					});
				}

				ValidateType(issues, member.Type, memberPath, member, TypePosition.Declared);
				ValidateMetadata(issues, member, member.Type, memberPath, member, "member");
				ValidateTravelsAsBytes(issues, schemaClass, member, memberPath);
			}
		}

		ValidateContainmentCycles(issues);
	}

	/// <summary>
	/// The member a generated semantic type keeps its value in, which is a name the schema does
	/// not see but the type's own name must not take.
	/// </summary>
	private const string SemanticValueMember = "Value";

	/// <summary>
	/// Reports a member that would be declared with the name of the type declaring it.
	/// </summary>
	/// <remarks>
	/// C# refuses it outright (CS0542), and so does C++ for a member function or a data member of
	/// a class with a constructor, and neither language has an escape for it - a verbatim
	/// <c>@Label</c> is still the name <c>Label</c>. So the schema is refused here, naming both,
	/// rather than validating cleanly and failing when the consumer builds the generated code.
	/// The comparison is ordinal: <c>label</c> in a class <c>Label</c> is a different name.
	/// </remarks>
	private static void ValidateNotNamedAfterItsType(Collection<SchemaValidationIssue> issues, string memberName, string typeName, string what, string path, ISchemaElement element)
	{
		if (!string.IsNullOrEmpty(memberName) && string.Equals(memberName, typeName, StringComparison.Ordinal))
		{
			Report(issues, path, element, $"{what}; a member cannot be named after the type that declares it. Rename one of them.");
		}
	}

	/// <summary>
	/// Reports every class that holds itself by value, directly or through other classes.
	/// </summary>
	/// <remarks>
	/// A class that contains itself has no finite size. Generated C# either constructs one member
	/// inside the next until the stack overflows, which no handler can catch, or fails CS0523 when
	/// the classes are structs; generated C++ declares a field of an incomplete type. So the
	/// schema is refused here rather than at whichever compiler or process meets it first.
	/// <para>
	/// The walk passes through an <see cref="Optional"/> and a <see cref="Result"/>, which hold
	/// what they wrap inline, and stops at an <see cref="Array"/>, a <see cref="Handle"/> and an
	/// <see cref="Interface"/>, each of which reaches its element by indirection and is how a
	/// cycle is meant to be written. Each class is explored once and the classes on the current
	/// path are tracked, so a cycle is one reported issue at the member that closes it, and
	/// validating it cannot hang.
	/// </para>
	/// </remarks>
	private void ValidateContainmentCycles(Collection<SchemaValidationIssue> issues)
	{
		HashSet<SchemaClass> explored = [];
		List<(SchemaClass Class, SchemaMember Member)> path = [];

		foreach (SchemaClass schemaClass in ClassesInternal)
		{
			FindContainmentCycles(issues, schemaClass, explored, path);
		}
	}

	private void FindContainmentCycles(Collection<SchemaValidationIssue> issues, SchemaClass schemaClass, HashSet<SchemaClass> explored, List<(SchemaClass Class, SchemaMember Member)> path)
	{
		if (!explored.Add(schemaClass))
		{
			return;
		}

		foreach (SchemaMember member in schemaClass.Members)
		{
			foreach (SchemaClass held in ClassesHeldByValue(member.Type))
			{
				path.Add((schemaClass, member));

				int start = path.FindIndex(step => ReferenceEquals(step.Class, held));
				if (start >= 0)
				{
					ReportContainmentCycle(issues, [.. path.Skip(start)], held);
				}
				else
				{
					FindContainmentCycles(issues, held, explored, path);
				}

				path.RemoveAt(path.Count - 1);
			}
		}
	}

	private static void ReportContainmentCycle(Collection<SchemaValidationIssue> issues, List<(SchemaClass Class, SchemaMember Member)> cycle, SchemaClass closedOn)
	{
		(SchemaClass closingClass, SchemaMember closingMember) = cycle[^1];
		string route = string.Join(" → ", cycle.Select(step => $"{step.Class.Name}.{step.Member.Name}"));
		Report(
			issues,
			$"{PathSegment(closingClass.Name)}.{PathSegment(closingMember.Name)}",
			closingMember,
			$"Class '{closedOn.Name}' holds itself by value ({route} → {closedOn.Name}), so it has no finite size. Hold one of these through an Array or a Handle instead.");
	}

	/// <summary>
	/// The classes a member's type contains inline, looking through the wrappers that hold what
	/// they wrap in place.
	/// </summary>
	private IEnumerable<SchemaClass> ClassesHeldByValue(BaseType type)
	{
		switch (type)
		{
			case Types.Object objectType when TryGetClass(objectType.ClassName, out SchemaClass? held) && held is not null:
				yield return held;
				break;

			case Optional or Result:
				foreach (SchemaClass held in ClassesHeldByValue(((WrapperType)type).ElementType))
				{
					yield return held;
				}

				break;

			default:
				break;
		}
	}

	/// <summary>
	/// A class that travels as raw bytes may only hold members that travel the same way.
	/// </summary>
	/// <remarks>
	/// The promise is that an instance is copied whole without anyone reading a field on the way,
	/// so a member holding a reference to something elsewhere - text, a collection, a view, a
	/// class that makes no such promise - would arrive as an address that means nothing where it
	/// landed. Reported against the member rather than the class, because the member is what the
	/// author changes.
	/// </remarks>
	private void ValidateTravelsAsBytes(Collection<SchemaValidationIssue> issues, SchemaClass schemaClass, SchemaMember member, string path)
	{
		// A member with no type is already reported as one; saying it cannot travel as bytes as
		// well would be two issues for the same unfinished edit.
		if (!schemaClass.TravelsAsBytes || member.Type is None)
		{
			return;
		}

		string? reason = WhyItCannotTravelAsBytes(member.Type);
		if (reason is not null)
		{
			Report(issues, path, member, $"Class '{schemaClass.Name}' travels as bytes, but member '{member.Name}' {reason}.");
		}
	}

	/// <summary>
	/// Says why a type cannot be copied whole, or nothing when it can.
	/// </summary>
	/// <remarks>
	/// One level deep by design where a class is named: a class either makes the promise or does
	/// not, and it makes it for its own members in turn. So this reads a flag rather than walking
	/// a graph, and two classes holding each other cannot hang it.
	/// </remarks>
	private string? WhyItCannotTravelAsBytes(BaseType type) => type switch
	{
		Types.String => "is text, which is held elsewhere and reached by reference",

		Array => "is a collection, whose elements are held elsewhere",

		Span => "is a view onto memory the class does not own",

		// Trivially copyable in some languages and not in others, and in none of them is the
		// position of what it wraps something the schema can promise.
		Optional or Result => $"is carried by a {type.TypeName}, whose layout is the target language's to choose",

		Interface => "is an interface, which is a reference to whatever implements it",

		Types.Void => "carries no value",

		// A handle is an identifier the holder does not own - an index and a generation - so it
		// travels as bytes whatever it identifies.
		Handle => null,

		// A quantity is so many of its storage and nothing else - a Mass<float> is a float, a
		// Velocity3D<float> is three - so what decides is what it is stored in. Said rather than
		// left to the arm below, because a type added to the vocabulary that quietly travelled as
		// bytes because nobody wrote its case down is the failure this whole switch is against.
		Quantity quantity => WhyItCannotTravelAsBytes(quantity.Storage),

		Vector vectorType => WhyItCannotTravelAsBytes(vectorType.ElementType),

		Semantic { Declaration: SchemaSemanticType declaration } => WhyARepresentationCannotTravelAsBytes(declaration.Representation()),

		Types.Object objectType => WhyANamedClassCannotTravelAsBytes(objectType.ClassName),

		_ => null,
	};

	/// <summary>
	/// Says why what a semantic type is represented as cannot travel as bytes, or nothing when it
	/// can.
	/// </summary>
	/// <remarks>
	/// A representation that is still semantic means the chain of refinement never reached
	/// anything real - a cycle, or a name that does not resolve - both of which
	/// <see cref="ValidateUnderlyingType"/> already reports. Stopping here is what keeps a cycle a
	/// reported error rather than a recursion with no bottom.
	/// </remarks>
	private string? WhyARepresentationCannotTravelAsBytes(BaseType representation) =>
		representation is Semantic ? null : WhyItCannotTravelAsBytes(representation);

	/// <summary>
	/// Says why a named class cannot be held by one that travels as bytes, or nothing when it can.
	/// </summary>
	/// <remarks>
	/// A class that does not resolve is already reported by <see cref="ValidateClassReference"/>,
	/// and is not refused again here.
	/// </remarks>
	private string? WhyANamedClassCannotTravelAsBytes(Names.ClassName className) =>
		TryGetClass(className, out SchemaClass? referenced) && referenced?.TravelsAsBytes == false
			? $"is a '{className}', which does not travel as bytes"
			: null;

	/// <summary>
	/// Checks the semantic metadata on a member: its unit, range, default, interpolation and
	/// network encoding.
	/// </summary>
	/// <remarks>
	/// These are checked here rather than at the point they are set, because most of them are
	/// only wrong in combination — a default is out of range only relative to a range, a wrap
	/// flag means nothing without one — and a schema being edited passes through inconsistent
	/// states that it would be unhelpful to reject one keystroke at a time.
	/// <para>
	/// Every check below reads the <em>representation</em> rather than the declared type. A
	/// member typed <c>Semantic(Kilograms)</c> over a <c>Float</c> holds a number, so a unit, a
	/// range and a default are exactly as meaningful on it as on the bare <c>Float</c> — and the
	/// same metadata on <c>Kilograms</c> itself was already accepted, because
	/// <see cref="ValidateSemanticTypes"/> resolved before it asked. Judging the declared type
	/// here made a member disagree with its own type about what could be said of it.
	/// </para>
	/// </remarks>
	private static void ValidateMetadata(Collection<SchemaValidationIssue> issues, ISchemaMetadataCarrier carrier, BaseType type, string path, ISchemaElement element, string kind)
	{
		// Before the reduction below, which is what loses the quantity: a unit disagreeing with
		// what the member holds is a fact about the declared type, not about the number under it.
		ValidateQuantityUnit(issues, carrier, type, path, element);

		// Before anything that compares these numbers: a NaN bound would otherwise be reported as a
		// backwards range, and an infinite default as outside it - wrong messages for one mistake.
		if (ReportNonFiniteNumbers(issues, carrier, path, element))
		{
			return;
		}

		BaseType represented = Represented(type);

		// A chain that never reached anything real - a name that does not resolve, or a cycle -
		// is already reported by ValidateSemanticReference and ValidateUnderlyingType. Refusing
		// its metadata as well would be two messages for one mistake, and there is nothing left
		// to judge the metadata against anyway.
		if (represented is Semantic)
		{
			return;
		}

		ValidateMemberUnit(issues, carrier, represented, path, element, kind);
		ValidateMemberRange(issues, carrier, represented, path, element, kind);
		ValidateMemberDefault(issues, carrier, represented, BoundingSemanticTypes(carrier, type, represented), path, element, kind);
		ValidateMemberInterpolation(issues, carrier, represented, path, element);
		ValidateMemberNetwork(issues, carrier, represented, path, element);
	}

	/// <summary>
	/// Reports a default, range bound or quantisation step that is NaN or an infinity.
	/// </summary>
	/// <remarks>
	/// JSON has no number for any of them, so a schema holding one cannot be saved: the serializer
	/// throws rather than write it. The editor's number fields used to accept <c>NaN</c>,
	/// <c>Infinity</c> and <c>1e400</c>, and a schema built in code can hold them too, so they are
	/// refused here before a save or a generator - which embeds the serialized schema - finds out.
	/// </remarks>
	/// <returns>True when any value was reported.</returns>
	private static bool ReportNonFiniteNumbers(Collection<SchemaValidationIssue> issues, ISchemaMetadataCarrier carrier, string path, ISchemaElement element)
	{
		int before = issues.Count;

		if (carrier.DefaultValue is NumberDefault number && !double.IsFinite(number.Value))
		{
			Report(issues, path, element, $"The default {Number(number.Value)} is not a finite number, and a schema file cannot hold it.");
		}

		if (carrier.Range is { } range)
		{
			if (!double.IsFinite(range.Minimum))
			{
				Report(issues, path, element, $"The range minimum {Number(range.Minimum)} is not a finite number, and a schema file cannot hold it.");
			}

			if (!double.IsFinite(range.Maximum))
			{
				Report(issues, path, element, $"The range maximum {Number(range.Maximum)} is not a finite number, and a schema file cannot hold it.");
			}
		}

		if (carrier.Network is { } network && !double.IsFinite(network.Quantise))
		{
			Report(issues, path, element, $"The quantisation step {Number(network.Quantise)} is not a finite number, and a schema file cannot hold it.");
		}

		return issues.Count > before;
	}

	/// <summary>
	/// The type a value is ultimately represented as, following a semantic type down to it.
	/// </summary>
	/// <remarks>
	/// A semantic type is a distinct name for something already representable, so what can be
	/// said about its values is what can be said about the representation. Everything that reads
	/// a type to decide what a value *is* rather than what it is *called* asks this first.
	/// </remarks>
	/// <param name="type">The declared type.</param>
	/// <returns>
	/// The representation, or the <see cref="Semantic"/> itself when the chain never reached
	/// anything real. Callers treat that as "already reported elsewhere" rather than recursing:
	/// it is what keeps a refinement cycle a reported error and not a walk with no bottom.
	/// </returns>
	private static BaseType Represented(BaseType type) => type switch
	{
		Semantic { Declaration: SchemaSemanticType declaration } => declaration.Representation(),

		// A quantity is the number it is stored in, under a name that says what the number
		// measures. That is why its storage may only be a bare numeric and never a semantic type
		// or another quantity: this reduces in one step because there is nothing to walk.
		Quantity quantity => quantity.Storage,

		_ => type,
	};

	/// <summary>
	/// A unit has to resolve, and has to be on something that can carry one.
	/// </summary>
	private static void ValidateMemberUnit(Collection<SchemaValidationIssue> issues, ISchemaMetadataCarrier carrier, BaseType type, string path, ISchemaElement element, string kind)
	{
		if (carrier.Unit is null)
		{
			return;
		}

		if (!CanCarryUnit(type))
		{
			Report(issues, path, element, $"A unit is meaningless on a {type.TypeName} {kind}; only numeric and vector members measure something.");
			return;
		}

		if (!UnitRegistry.TryResolve(carrier.Unit, out IUnit? _, out string error))
		{
			Report(issues, path, element, error);
		}
	}

	/// <summary>
	/// A range has to be satisfiable, has to be on something orderable, and a wrap flag needs
	/// a range to wrap into.
	/// </summary>
	private static void ValidateMemberRange(Collection<SchemaValidationIssue> issues, ISchemaMetadataCarrier carrier, BaseType type, string path, ISchemaElement element, string kind)
	{
		if (carrier.Range is null)
		{
			return;
		}

		if (!type.IsNumeric && !IsVector(type))
		{
			Report(issues, path, element, $"A range is meaningless on a {type.TypeName} {kind}.");
			return;
		}

		if (!carrier.Range.IsWellFormed)
		{
			Report(issues, path, element, $"The range minimum ({Number(carrier.Range.Minimum)}) is above its maximum ({Number(carrier.Range.Maximum)}), so no value satisfies it.");

			// A backwards range has no width to ask about, and saying so as well would be two
			// messages for one mistake.
			return;
		}

		// The range is well formed by here, so its maximum is at or above its minimum and this
		// says the two are the same value -- without comparing two doubles for equality, which is
		// brittle enough that the analyzers refuse it.
		if (carrier.Range.Wrap && carrier.Range.Maximum <= carrier.Range.Minimum)
		{
			Report(issues, path, element, "A wrapping range of zero width has no values to wrap into.");
		}
	}

	/// <summary>
	/// The semantic types whose ranges bound a value of the carrier, besides its own range.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Data validation holds a value to the range of every semantic type on its chain, and a
	/// vector's components to the chain of their semantic type, so a default has to be held to the
	/// same ranges. Reading only the carrier's own range let a schema declare a default its own
	/// data validator rejects, and migration then wrote the type default in its place without
	/// saying so (ktsu-dev/Schema#378).
	/// </para>
	/// <para>
	/// A semantic type's own range is the carrier's range and is checked as such, so for one the
	/// chain starts at the type it refines. For a member it starts at the member's semantic type.
	/// A chain that does not resolve, or that cycles, stops where <see cref="SchemaSemanticType.Refines"/>
	/// stops, and is reported elsewhere.
	/// </para>
	/// </remarks>
	private static List<SchemaSemanticType> BoundingSemanticTypes(ISchemaMetadataCarrier carrier, BaseType type, BaseType represented)
	{
		List<SchemaSemanticType> bounding = carrier is SchemaSemanticType self
			? [.. self.Refines()]
			: [.. ChainOf(type)];

		if (represented is Vector vector)
		{
			bounding.AddRange(ChainOf(vector.ElementType));
		}

		return bounding;

		static IEnumerable<SchemaSemanticType> ChainOf(BaseType type) =>
			type is Semantic { Declaration: SchemaSemanticType declaration }
				? [declaration, .. declaration.Refines()]
				: [];
	}

	/// <summary>
	/// A default has to be of the member's own kind, and inside its range and the ranges of the
	/// semantic types that bound it.
	/// </summary>
	private static void ValidateMemberDefault(Collection<SchemaValidationIssue> issues, ISchemaMetadataCarrier carrier, BaseType type, IReadOnlyList<SchemaSemanticType> bounding, string path, ISchemaElement element, string kind)
	{
		switch (carrier.DefaultValue)
		{
			case null:
				return;

			case NumberDefault number:
				ValidateNumberDefault(issues, carrier, number, type, path, element, kind);
				ValidateNumberDefaultAgainstSemanticRanges(issues, number, type, bounding, path, element);
				return;

			case BooleanDefault:
				if (type is not Bool)
				{
					Report(issues, path, element, $"A boolean default does not fit a {type.TypeName} {kind}.");
				}

				return;

			case TextDefault text:
				ValidateTextDefault(issues, type, path, element, kind, text);
				return;

			default:
				Report(issues, path, element, $"Unrecognised default of kind {carrier.DefaultValue.GetType().Name}.");
				return;
		}
	}

	/// <summary>
	/// A numeric default has to fit the member's type, or each component of its vector, and lie
	/// inside its range.
	/// </summary>
	private static void ValidateNumberDefault(Collection<SchemaValidationIssue> issues, ISchemaMetadataCarrier carrier, NumberDefault number, BaseType type, string path, ISchemaElement element, string kind)
	{
		if (!type.IsNumeric && !IsVector(type))
		{
			Report(issues, path, element, $"A numeric default does not fit a {type.TypeName} {kind}.");
			return;
		}

		// A vector's default is written into every component, so it is each component's type
		// it has to fit - a vector is neither integral nor an Int, and asking the vector
		// itself let a fraction or an out-of-range value through to an Int vector.
		BaseType scalar = type is Vector vector ? Represented(vector.ElementType) : type;
		string components = ReferenceEquals(scalar, type) ? string.Empty : $" (each component of the {type.TypeName})";

		// double.IsInteger rather than a comparison against Math.Truncate: it asks the
		// question directly, and it does not compare two doubles for equality. It also
		// answers false for an infinity, which is not a whole number and cannot narrow to
		// one - the comparison called that whole, since truncating an infinity returns it.
		bool isWholeNumber = double.IsInteger(number.Value);
		if (scalar.IsIntegral && !isWholeNumber)
		{
			Report(issues, path, element, $"The default {Number(number.Value)} is not a whole number, but the member is {scalar.TypeName}{components}.");
		}

		if (scalar is Int && isWholeNumber && !FitsInt32(number.Value))
		{
			Report(issues, path, element, $"The default {Number(number.Value)} is outside the 32-bit range of Int ({int.MinValue}..{int.MaxValue}){components}.");
		}

		if (scalar is Long && isWholeNumber && !FitsInt64(number.Value))
		{
			Report(issues, path, element, $"The default {Number(number.Value)} is outside the 64-bit range of Long ({long.MinValue}..{long.MaxValue}){components}.");
		}

		// A literal past float's range is a compile error in both C# and C++, not an
		// infinity, so it is refused here rather than by the compiler of whoever generates.
		if (scalar is Float && !FitsSingle(number.Value))
		{
			Report(issues, path, element, $"The default {Number(number.Value)} is outside the range of Float (±{float.MaxValue.ToString("R", CultureInfo.InvariantCulture)}){components}.");
		}
		else if (scalar is Long && isWholeNumber && !IsExactInDouble(number.Value))
		{
			// A default is read into a double, which holds every integer only up to 2^53: past
			// that the file's 9007199254740993 has already become 9007199254740992 before
			// validation sees it, so the number generated would not be the number written.
			Report(issues, path, element, $"The default {Number(number.Value)} is beyond ±{MaxExactInteger}, so a double cannot hold it exactly, and Long defaults that large are not supported.");
		}

		// A wrapping range is a period rather than a bound, so a value outside it is
		// un-normalised rather than wrong -- the same reading a validator must take of
		// live data, applied here to the default.
		if (carrier.Range is { Wrap: false } range && (number.Value < range.Minimum || number.Value > range.Maximum))
		{
			Report(issues, path, element, $"The default {Number(number.Value)} is outside the member's own range {range}.");
		}
	}

	/// <summary>
	/// A numeric default has to lie inside the range of each semantic type that bounds it, the
	/// reading data validation takes of a value.
	/// </summary>
	/// <remarks>
	/// A numeric default on something that is not a number is already reported by
	/// <see cref="ValidateNumberDefault"/>. A wrapping range is a period rather than a bound, and a
	/// backwards range is already reported against its own type, so neither refuses a default.
	/// </remarks>
	private static void ValidateNumberDefaultAgainstSemanticRanges(Collection<SchemaValidationIssue> issues, NumberDefault number, BaseType type, IReadOnlyList<SchemaSemanticType> bounding, string path, ISchemaElement element)
	{
		if (!type.IsNumeric && !IsVector(type))
		{
			return;
		}

		string components = type is Vector ? $" (each component of the {type.TypeName})" : string.Empty;
		foreach (SchemaSemanticType semantic in bounding)
		{
			if (semantic.Range is { Wrap: false, IsWellFormed: true } range && (number.Value < range.Minimum || number.Value > range.Maximum))
			{
				Report(issues, path, element, $"The default {Number(number.Value)} is outside the range {range} of semantic type '{semantic.Name}'{components}.");
			}
		}
	}

	/// <summary>
	/// A textual default names an enum value or supplies a string; anything else is a mismatch.
	/// </summary>
	private static void ValidateTextDefault(Collection<SchemaValidationIssue> issues, BaseType type, string path, ISchemaElement element, string kind, TextDefault text)
	{
		if (type is Types.String)
		{
			return;
		}

		if (type is not Types.Enum enumType)
		{
			Report(issues, path, element, $"A textual default does not fit a {type.TypeName} {kind}.");
			return;
		}

		// An unresolved enum reference is already reported by ValidateType; saying so again
		// here would be two messages for one problem.
		SchemaEnum? target = enumType.ParentMember?.ParentSchema?.TryGetEnum(enumType.EnumName, out SchemaEnum? found) == true ? found : null;
		if (target is null)
		{
			return;
		}

		if (!target.Values.Any(value => string.Equals(value, text.Value, StringComparison.Ordinal)))
		{
			string known = string.Join(", ", target.Values.Select(value => value.ToString()));
			Report(issues, path, element, $"The default '{text.Value}' is not a value of enum '{enumType.EnumName}'. Its values are: {known}.");
		}
	}

	/// <summary>
	/// Interpolation is a claim that the member has a meaningful midpoint.
	/// </summary>
	private static void ValidateMemberInterpolation(Collection<SchemaValidationIssue> issues, ISchemaMetadataCarrier carrier, BaseType type, string path, ISchemaElement element)
	{
		if (carrier.Interpolation is Interpolation.None)
		{
			return;
		}

		if (!type.IsNumeric && !IsVector(type))
		{
			Report(issues, path, element, $"A {type.TypeName} member has no meaningful value between two states, so it cannot be interpolated.");
			return;
		}

		// Stepping is a scheduling decision, not a geometric one, so it is the one mode that
		// makes sense without an arc.
		if (carrier.Interpolation is Interpolation.Spherical && carrier.Range is { Wrap: false } && !IsVector(type))
		{
			Report(issues, path, element, "Spherical interpolation takes the shortest arc, which needs a cyclic member: give the range wrap = true, or use linear interpolation.", SchemaValidationSeverity.Warning);
		}
	}

	/// <summary>
	/// A quantisation step has to be a step.
	/// </summary>
	private static void ValidateMemberNetwork(Collection<SchemaValidationIssue> issues, ISchemaMetadataCarrier carrier, BaseType type, string path, ISchemaElement element)
	{
		if (carrier.Network is null)
		{
			return;
		}

		if (carrier.Network.Quantise < 0.0)
		{
			Report(issues, path, element, $"A quantisation step must not be negative, but this one is {Number(carrier.Network.Quantise)}.");
		}

		if (carrier.Network.IsQuantised && !type.IsNumeric && !IsVector(type))
		{
			Report(issues, path, element, $"A {type.TypeName} member has no numeric value to quantise.");
		}

		// Quantising more coarsely than the whole range leaves one representable value.
		if (carrier.Network.IsQuantised && carrier.Range is { } bounds && bounds.IsWellFormed &&
			carrier.Network.Quantise > bounds.Maximum - bounds.Minimum)
		{
			Report(issues, path, element, $"The quantisation step {Number(carrier.Network.Quantise)} is wider than the member's whole range {bounds}, so every value would encode the same.", SchemaValidationSeverity.Warning);
		}
	}

	/// <summary>
	/// Only something with a magnitude measures anything.
	/// </summary>
	private static bool CanCarryUnit(BaseType type) => type.IsNumeric || IsVector(type);

	private static bool IsVector(BaseType type) => type is Vector2 or Vector3 or Vector4;

	/// <summary>
	/// Decided by narrowing, as a compiler and the data reader both do: the literal 3.4028235e38,
	/// float.MaxValue's own spelling, is past (double)float.MaxValue but still names float.MaxValue.
	/// </summary>
	private static bool FitsSingle(double value) => !double.IsFinite(value) || float.IsFinite((float)value);

	private static bool FitsInt32(double value) => value is >= int.MinValue and <= int.MaxValue;

	/// <summary>
	/// The upper bound is exclusive because (double)long.MaxValue rounds up to 2^63, which is
	/// already one past the range: an inclusive check would pass the one value it most needs to stop.
	/// </summary>
	/// <summary>
	/// The largest integer a double holds exactly together with every integer below it: 2^53 - 1.
	/// </summary>
	private const long MaxExactInteger = 9007199254740991;

	/// <summary>
	/// Whether every integer of this magnitude is a double, which is what makes a default this large
	/// mean the number written. 2^53 is refused too: it is what 9007199254740993 rounds to on load.
	/// </summary>
	private static bool IsExactInDouble(double value) => Math.Abs(value) <= MaxExactInteger;

	private static bool FitsInt64(double value) => value is >= -9223372036854775808.0 and < 9223372036854775808.0;

	/// <summary>
	/// Formats a number for a message, culture-invariantly: a validation message that says
	/// "0,5" on one machine and "0.5" on another is a support problem.
	/// </summary>
	private static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);

	private static void Report(Collection<SchemaValidationIssue> issues, string path, ISchemaElement element, string message, SchemaValidationSeverity severity = SchemaValidationSeverity.Error) =>
		issues.Add(new()
		{
			Severity = severity,
			Path = path,
			Message = message,
			Element = element,
		});

	/// <summary>
	/// How many values an enum may have. Both generators give an enum a one-byte underlying type,
	/// so that a class holding one is the same bytes in either language, and the 257th value would
	/// be 256, which neither <c>byte</c> nor <c>std::uint8_t</c> can hold.
	/// </summary>
	private const int MaxEnumValues = 256;

	private void ValidateEnums(Collection<SchemaValidationIssue> issues)
	{
		foreach (SchemaEnum schemaEnum in EnumsInternal)
		{
			string enumPath = PathSegment(schemaEnum.Name);
			ValidateNameNotEmpty(issues, schemaEnum.Name, "Enum", enumPath, schemaEnum);

			ReportDuplicates(issues, schemaEnum.Values.Select(v => $"{schemaEnum.Name}.{v}"), "enum value");

			if (schemaEnum.Values.Count > MaxEnumValues)
			{
				Report(issues, enumPath, schemaEnum,
					$"Enum '{schemaEnum.Name}' has {schemaEnum.Values.Count} values, but enums are generated with a one-byte underlying type (byte in C#, std::uint8_t in C++), which holds at most {MaxEnumValues}.");
			}

			foreach (Names.EnumValueName value in schemaEnum.Values)
			{
				string valuePath = $"{enumPath}.{PathSegment(value)}";
				ValidateNameNotEmpty(issues, value, "Enum value", valuePath, schemaEnum);

				if (string.Equals(value, ReservedEnumValueName, StringComparison.Ordinal))
				{
					Report(issues, valuePath, schemaEnum,
						$"Enum value name '{value}' is reserved in C#, which names the field holding an enum's underlying value '{ReservedEnumValueName}', and escaping it as '@{ReservedEnumValueName}' does not help (CS0076). Choose another name.");
				}
			}
		}
	}

	/// <summary>
	/// The one name C# refuses for an enumerator whatever it is written as.
	/// </summary>
	/// <remarks>
	/// The CLR stores an enum's value in an instance field called <c>value__</c>, so C# reserves the
	/// name for enumerators and an <c>@</c> escape does not make it available. It is matched exactly:
	/// C# identifiers are case-sensitive, so <c>Value__</c> is an ordinary name.
	/// </remarks>
	private const string ReservedEnumValueName = "value__";

	/// <summary>
	/// Checks the semantic types: what they shim, that the chain of refinement terminates, and
	/// that their metadata makes sense for what they are represented as.
	/// </summary>
	private void ValidateSemanticTypes(Collection<SchemaValidationIssue> issues)
	{
		foreach (SchemaSemanticType semanticType in SemanticTypesInternal)
		{
			string path = PathSegment(semanticType.Name);
			ValidateNameNotEmpty(issues, semanticType.Name, "Semantic type", path, semanticType);
			ValidateNotNamedAfterItsType(issues, SemanticValueMember, semanticType.Name, $"Semantic type '{semanticType.Name}' has the same name as the '{SemanticValueMember}' member that holds its value", path, semanticType);
			ValidateUnderlyingType(issues, semanticType, path);
			ValidateMetadata(issues, semanticType, semanticType.Representation(), path, semanticType, "semantic type");
		}
	}

	/// <summary>
	/// A semantic type is a distinct name for something already representable. That is only
	/// meaningful over a type whose values would otherwise be interchangeable.
	/// </summary>
	private void ValidateUnderlyingType(Collection<SchemaValidationIssue> issues, SchemaSemanticType semanticType, string path)
	{
		switch (semanticType.UnderlyingType)
		{
			case None:
				Report(issues, path, semanticType, "Semantic type has no underlying type chosen.");
				return;

			// A class, an interface and an enum are already distinct types: naming one again
			// buys nothing and leaves it ambiguous which conversions apply.
			case Object or Interface or Types.Enum:
				Report(issues, path, semanticType, $"Semantic type is declared over a {semanticType.UnderlyingType.TypeName}, which is already a distinct type. A semantic type distinguishes values that share a representation.");
				return;

			// Wrapping a wrapper crosses two orthogonal axes: Span, Handle, Result and Optional
			// describe how a value travels, not what it means.
			case Array or WrapperType or Types.Void:
				Report(issues, path, semanticType, $"Semantic type is declared over a {semanticType.UnderlyingType.TypeName}, which describes how a value is carried rather than what it is.");
				return;

			case Semantic semantic:
				ValidateRefinement(issues, semanticType, semantic, path);
				return;

			default:
				return;
		}
	}

	/// <summary>
	/// A semantic type may refine another, but the chain has to terminate somewhere real.
	/// </summary>
	private void ValidateRefinement(Collection<SchemaValidationIssue> issues, SchemaSemanticType semanticType, Semantic reference, string path)
	{
		if (string.IsNullOrEmpty(reference.SemanticTypeName))
		{
			Report(issues, path, semanticType, "Semantic type refines a semantic type but does not name it.");
			return;
		}

		if (!TryGetSemanticType(reference.SemanticTypeName, out _))
		{
			Report(issues, path, semanticType, $"Semantic type refines '{reference.SemanticTypeName}', which this schema does not declare.");
			return;
		}

		// Asked whether the chain reached anything real, a chain ending at a name the schema does
		// not declare answers the same as a cycle, and the author is sent looking for one that is
		// not there. RefinesItself() asks the question this message makes: whether the chain came
		// back to a type it had already seen. The unresolved tail is reported at the declaration
		// naming it, which is the declaration to fix.
		if (semanticType.RefinesItself())
		{
			Report(issues, path, semanticType, $"Semantic type '{semanticType.Name}' refines itself, directly or through a cycle, so it is represented as nothing.");
		}
	}

	/// <summary>
	/// Checks the interfaces: names, and that every signature is one a generator can emit.
	/// </summary>
	private void ValidateInterfaces(Collection<SchemaValidationIssue> issues)
	{
		foreach (SchemaInterface schemaInterface in InterfacesInternal)
		{
			string interfacePath = PathSegment(schemaInterface.Name);
			ValidateNameNotEmpty(issues, schemaInterface.Name, "Interface", interfacePath, schemaInterface);

			ReportDuplicates(
				issues,
				schemaInterface.Functions.Select(f => $"{schemaInterface.Name}.{f.Name}"),
				"function");

			foreach (SchemaFunction function in schemaInterface.Functions)
			{
				string functionPath = $"{interfacePath}.{PathSegment(function.Name)}";
				ValidateNotNamedAfterItsType(issues, function.Name, schemaInterface.Name, $"Function '{function.Name}' has the same name as its interface", functionPath, function);
				ValidateFunction(issues, function, functionPath);
			}
		}
	}

	/// <summary>
	/// Checks one function's return type and parameters.
	/// </summary>
	private void ValidateFunction(Collection<SchemaValidationIssue> issues, SchemaFunction function, string path)
	{
		ValidateNameNotEmpty(issues, function.Name, "Function", path, function);
		ValidateReturnType(issues, function, path);
		ValidateQueryAnswers(issues, function, path);

		ReportDuplicates(
			issues,
			function.Parameters.Select(p => $"{path}.{p.Name}"),
			"parameter");

		foreach (SchemaParameter parameter in function.Parameters)
		{
			ValidateParameter(issues, parameter, $"{path}({PathSegment(parameter.Name)})", function);
		}
	}

	/// <summary>
	/// A query answers. One that returns nothing changes nothing and says nothing, so calling it
	/// cannot be observed at all.
	/// </summary>
	/// <remarks>
	/// A warning rather than an error, because it is a signature someone is part way through
	/// writing as often as it is one they meant - the return type is usually the half that is
	/// missing. <c>Result&lt;Void&gt;</c> is exempt: it answers whether the call succeeded, which
	/// is something.
	/// </remarks>
	private static void ValidateQueryAnswers(Collection<SchemaValidationIssue> issues, SchemaFunction function, string path)
	{
		if (function.IsQuery && function.ReturnType is Types.Void)
		{
			Report(
				issues,
				path,
				function,
				$"Function '{function.Name}' is a query but returns nothing, so calling it cannot be observed. Give it a return type, or let it be a command.",
				SchemaValidationSeverity.Warning);
		}
	}

	private void ValidateReturnType(Collection<SchemaValidationIssue> issues, SchemaFunction function, string path)
	{
		switch (function.ReturnType)
		{
			case None:
				Report(issues, path, function, "Function has no return type chosen. Use Void for a function that returns nothing.");
				return;

			// Result<Void> is the honest spelling of "can fail, produces nothing", so the
			// element of a Result is exempt from the Void check the parameters get.
			case Result { ElementType: None }:
				Report(issues, path, function, "Function returns Result with no value type chosen. Use Result<Void> for a call that can fail and produces nothing.");
				return;

			default:
				ValidateType(issues, function.ReturnType, path, function, TypePosition.Return);
				return;
		}
	}

	private void ValidateParameter(Collection<SchemaValidationIssue> issues, SchemaParameter parameter, string path, ISchemaElement element)
	{
		ValidateNameNotEmpty(issues, parameter.Name, "Parameter", path, element);

		switch (parameter.Type)
		{
			case None:
				Report(issues, path, element, "Parameter has no type chosen.");
				return;

			case Void:
				Report(issues, path, element, "Parameter is Void, which carries no value. Remove it.");
				return;

			// Fallibility describes the call, not an argument to it.
			case Result:
				Report(issues, path, element, "Parameter is a Result. Only a return type may be fallible.");
				return;

			// An Array is a collection a class owns; a sequence crossing a boundary is a Span,
			// which is a borrow valid for the call. Allowing an Array here would be the first
			// place ownership became ambiguous, which is the thing the conventions exist to
			// prevent.
			case Array:
				Report(issues, path, element, "Parameter is an Array, which is an owned collection. Pass a Span to borrow a sequence for the call.");
				return;

			default:
				ValidateType(issues, parameter.Type, path, element, TypePosition.Declared);
				return;
		}
	}

	/// <summary>
	/// Where a type was written, which is what decides whether <see cref="Types.Void"/> may stand
	/// there and who reports a type that was never chosen.
	/// </summary>
	private enum TypePosition
	{
		/// <summary>
		/// The type of a member or a parameter, as the author wrote it.
		/// </summary>
		/// <remarks>
		/// A <see cref="None"/> here is reported by the caller, in a message that can name what is
		/// unfinished - a member, a parameter - rather than describing the hole it left.
		/// </remarks>
		Declared,

		/// <summary>
		/// A function's return type, which is the one place <see cref="Types.Void"/> is a decision
		/// rather than a gap.
		/// </summary>
		Return,

		/// <summary>
		/// The value a <see cref="Result"/> carries when the call succeeds.
		/// </summary>
		/// <remarks>
		/// <c>Result&lt;Void&gt;</c> is the honest spelling of "can fail, produces nothing", and it
		/// is a type wherever it is written: C++ spells it <c>std::expected&lt;void, E&gt;</c> and
		/// C# the one-argument <c>Result&lt;TError&gt;</c>.
		/// </remarks>
		ResultValue,

		/// <summary>
		/// Inside a wrapper, an array or a vector - somewhere a value has to actually be.
		/// </summary>
		Nested,
	}

	private void ValidateType(Collection<SchemaValidationIssue> issues, BaseType type, string path, ISchemaElement? element, TypePosition position)
	{
		ValidateTypeStandsHere(issues, type, path, element, position);

		switch (type)
		{
			case Enum enumType:
				ValidateEnumReference(issues, enumType, path, element);
				break;

			case Object objectType:
				ValidateClassReference(issues, objectType.ClassName, path, element);
				break;

			case Array arrayType:
				ValidateArray(issues, arrayType, path, element);
				break;

			case Interface interfaceType:
				ValidateInterfaceReference(issues, interfaceType, path, element);
				break;

			case Semantic semanticReference:
				ValidateSemanticReference(issues, semanticReference, path, element);
				break;

			case Quantity quantity:
				ValidateQuantity(issues, quantity, path, element);
				break;

			// A vector's components are a type in their own right, checked as one.
			case Vector vectorType:
				ValidateVectorElement(issues, vectorType, path, element);
				break;

			// Before the wrapper arm below, which would otherwise swallow it: a Result says a
			// call can fail, and what a failure says is the schema's to declare.
			case Result result:
				ValidateResultHasAnErrorType(issues, path, element);
				ValidateType(issues, result.ElementType, path, element, TypePosition.ResultValue);
				break;

			// Every wrapper resolves to whatever it wraps, so a class named inside a Span,
			// Handle, Result or Optional is checked exactly as one named directly is.
			case WrapperType wrapper:
				ValidateType(issues, wrapper.ElementType, path, element, TypePosition.Nested);
				break;

			default:
				break;
		}
	}

	/// <summary>
	/// Two of the types describe the absence of a value rather than a value, and neither can be
	/// generated where one has to be.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Asked on the way down rather than at each call site, because a wrapper is transparent to
	/// everything else here - a class named inside an <see cref="Optional"/> is checked exactly as
	/// one named directly is - and that transparency is what let these two through. A
	/// <see cref="Types.Void"/> was refused as a parameter and nowhere else, so a member typed
	/// <c>Void</c>, or an <c>Optional&lt;Void&gt;</c> or <c>Span&lt;Void&gt;</c> anywhere, validated
	/// cleanly and then emitted <c>void x{};</c>, <c>std::optional&lt;void&gt;</c> or
	/// <c>std::span&lt;void&gt;</c> - none of which are types. The compiler that refused them was
	/// the consumer's, pointing at generated code rather than at the schema that produced it.
	/// </para>
	/// <para>
	/// A <see cref="None"/> is reported here only where the author was not already told: a member,
	/// a parameter and a return type each say what is unfinished in their own words, and a vector
	/// says what its components have to be. Below that there was nobody saying anything, so an
	/// <c>Optional&lt;None&gt;</c> reached the generator and threw.
	/// </para>
	/// </remarks>
	private static void ValidateTypeStandsHere(Collection<SchemaValidationIssue> issues, BaseType type, string path, ISchemaElement? element, TypePosition position)
	{
		switch (type)
		{
			case Types.Void when position is TypePosition.Return or TypePosition.ResultValue:
				return;

			case Types.Void:
				Report(issues, path, element!, "Void carries no value, so nothing can be declared as one. Only a function's return type, or the value a Result carries, may be Void.");
				return;

			case None when position is TypePosition.Nested or TypePosition.ResultValue:
				Report(issues, path, element!, "No type was chosen for what this carries, so there is nothing to generate.");
				return;

			default:
				return;
		}
	}

	/// <summary>
	/// The enum a failure carries has to be one the schema declares.
	/// </summary>
	/// <remarks>
	/// Only checked when one is named. A schema that declares none is reported at the
	/// <see cref="Result"/> that needed it, which is where an author can see what to do about it,
	/// rather than at a root property they may never have set.
	/// </remarks>
	private void ValidateErrorType(Collection<SchemaValidationIssue> issues)
	{
		if (!string.IsNullOrEmpty(ErrorType) && !TryGetEnum(ErrorType, out _))
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = ErrorType.ToString(),
				Message = $"The schema's error type names '{ErrorType}', which it does not declare as an enum.",
			});
		}
	}

	/// <summary>
	/// A call that can fail has to be able to say why.
	/// </summary>
	/// <remarks>
	/// Reported at the signature rather than at the schema root, because that is the declaration
	/// whose meaning is incomplete: a generator reaching this has a <c>Result</c> to emit and
	/// nothing to put in its error position.
	/// </remarks>
	private void ValidateResultHasAnErrorType(Collection<SchemaValidationIssue> issues, string path, ISchemaElement? element)
	{
		if (string.IsNullOrEmpty(ErrorType))
		{
			Report(issues, path, element!, "This can fail, but the schema declares no error type, so a failure has nothing to say. Set the schema's error type to an enum it declares.");
		}
	}

	/// <summary>
	/// A named semantic type has to be one the schema declares, exactly as a named class or
	/// interface does.
	/// </summary>
	private void ValidateSemanticReference(Collection<SchemaValidationIssue> issues, Semantic reference, string path, ISchemaElement? element)
	{
		if (string.IsNullOrEmpty(reference.SemanticTypeName))
		{
			Report(issues, path, element!, "Semantic type reference does not name a semantic type.");
			return;
		}

		if (!TryGetSemanticType(reference.SemanticTypeName, out _))
		{
			Report(issues, path, element!, $"Semantic type reference names '{reference.SemanticTypeName}', which this schema does not declare.");
		}
	}

	/// <summary>
	/// A named quantity has to be one the shared vocabulary has, and has to be stored in a number.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Unlike a class, an interface or a semantic type, the name is not resolved against this
	/// schema - there is nothing here to declare it. It is resolved against
	/// <c>ktsu.Semantics.Quantities</c>, which is the point of the type: the vocabulary is shared,
	/// so naming one reaches a type the target already has rather than a copy this schema asked
	/// for.
	/// </para>
	/// <para>
	/// The storage is held to a bare numeric rather than to "a number or a semantic type over
	/// one", which is the looser rule a vector's components get. A quantity is generic over its
	/// storage under a <c>where T : struct, INumber&lt;T&gt;</c> constraint, and a generated
	/// semantic type is a record struct over a float that implements no such thing - so
	/// <c>Mass&lt;Kilograms&gt;</c> is not a type that exists to be written. Refusing it here is
	/// the schema saying so rather than a generator emitting C# that will not compile.
	/// </para>
	/// </remarks>
	private static void ValidateQuantity(Collection<SchemaValidationIssue> issues, Quantity quantity, string path, ISchemaElement? element)
	{
		if (string.IsNullOrEmpty(quantity.QuantityName))
		{
			Report(issues, path, element!, "Quantity type does not name a quantity.");
		}
		else if (quantity.Resolved is null)
		{
			Report(issues, path, element!, $"Quantity type names '{quantity.QuantityName}', which is not a quantity ktsu.Semantics.Quantities declares.");
		}

		if (!quantity.Storage.IsNumeric)
		{
			Report(issues, path, element!, $"Quantity '{quantity.QuantityName}' is stored in a {quantity.Storage.DisplayName}. A quantity is stored in a number.");
		}
	}

	/// <summary>
	/// A unit on a quantity has to measure what the quantity measures.
	/// </summary>
	/// <remarks>
	/// <para>
	/// This is the one check the <see cref="Quantity"/> type makes possible and the
	/// <see cref="Semantic"/> it replaces never could. A unit is text the schema resolves through
	/// <see cref="UnitRegistry"/>, and a semantic type called <c>Kilograms</c> is a name nothing
	/// reads - so <c>Semantic(Kilograms)</c> carrying <c>unit: "m"</c> was two unrelated strings
	/// and no way to tell they disagreed. A quantity knows its own eight exponents and so does
	/// the unit, so the contradiction is arithmetic.
	/// </para>
	/// <para>
	/// It reads the declared type rather than the representation, which is why it is called from
	/// <see cref="ValidateMetadata"/> instead of living beside the other unit check: by the time
	/// that one runs the quantity has already been reduced to the number it is stored in, which
	/// is exactly the fact this check is not about.
	/// </para>
	/// </remarks>
	private static void ValidateQuantityUnit(Collection<SchemaValidationIssue> issues, ISchemaMetadataCarrier carrier, BaseType type, string path, ISchemaElement element)
	{
		// An unresolved quantity or unit is already reported, and saying they disagree as well
		// would be two messages for one mistake.
		if (type is not Quantity quantity ||
			quantity.Resolved is not QuantityRegistry.QuantityInfo resolved ||
			carrier.Unit is null ||
			!UnitRegistry.TryResolve(carrier.Unit, out IUnit? unit, out _) ||
			unit is null)
		{
			return;
		}

		if (!SameDimension(resolved.Dimension, unit.Dimension))
		{
			Report(
				issues,
				path,
				element,
				$"'{carrier.Unit}' measures {unit.Dimension.Name}, and a {quantity.QuantityName} is {resolved.Dimension.Name}.");
		}
	}

	/// <summary>
	/// Whether two dimensions are the same eight exponents.
	/// </summary>
	/// <remarks>
	/// The exponents rather than the name, because 75 of the vocabulary's dimensions share 64
	/// exponent vectors: <c>Torque</c> and <c>Energy</c> are one vector between two names, and a
	/// newton metre is as good a unit for either. Comparing names would refuse that, and refusing
	/// what the physics allows is worse than not checking.
	/// </remarks>
	private static bool SameDimension(DimensionInfo left, DimensionInfo right)
	{
		Dictionary<string, int> here = left.DimensionalFormula;
		Dictionary<string, int> there = right.DimensionalFormula;

		return DimensionAxes.All(axis =>
			(here.TryGetValue(axis, out int mine) ? mine : 0) == (there.TryGetValue(axis, out int theirs) ? theirs : 0));
	}

	/// <summary>
	/// The axes a dimensional formula is written over.
	/// </summary>
	private static readonly string[] DimensionAxes =
	[
		"length", "mass", "time", "angle", "electricCurrent", "temperature", "amountOfSubstance", "luminousIntensity",
	];

	/// <summary>
	/// A vector is so many of something, and that something has to be a number.
	/// </summary>
	/// <remarks>
	/// Directly, or a semantic type that is represented as one - a <c>Vec3&lt;MetresPerSecond&gt;</c>
	/// is three numbers whatever the name says. Anything else is a collection of things rather
	/// than one value with components, which is what <see cref="Array"/> is for.
	/// </remarks>
	private void ValidateVectorElement(Collection<SchemaValidationIssue> issues, Vector vectorType, string path, ISchemaElement? element)
	{
		// A component that is not a type at all is left to the checks below, which name what a
		// vector's components have to be. Being told instead that Void carries no value is true and
		// less use, and saying both is two messages for one mistake.
		if (vectorType.ElementType is not (None or Types.Void))
		{
			ValidateType(issues, vectorType.ElementType, path, element, TypePosition.Nested);
		}

		// A colour's components are the channels, and every consumer of one - a picker, a
		// shader, a serialiser - reads them as floats. A colour of anything else is a Vector.
		if (vectorType is ColorRGB or ColorRGBA)
		{
			if (vectorType.ElementType is not Float)
			{
				Report(issues, path, element!, $"{vectorType.TypeName} has {vectorType.ElementType.DisplayName} components. A colour's channels are floats; use a vector for anything else.");
			}

			return;
		}

		BaseType component = Represented(vectorType.ElementType);

		// An unresolved reference is already reported above; saying the components are not
		// numbers as well would be two issues for one mistake.
		if (component is Semantic)
		{
			return;
		}

		if (!component.IsNumeric)
		{
			Report(issues, path, element!, $"{vectorType.TypeName} has {vectorType.ElementType.DisplayName} components. A vector's components are numbers, or a semantic type over one.");
		}
	}

	private void ValidateInterfaceReference(Collection<SchemaValidationIssue> issues, Interface interfaceType, string path, ISchemaElement? element)
	{
		if (string.IsNullOrEmpty(interfaceType.InterfaceName))
		{
			Report(issues, path, element!, "Interface type does not specify an interface name.");
			return;
		}

		if (!TryGetInterface(interfaceType.InterfaceName, out _))
		{
			Report(issues, path, element!, $"Interface type references '{interfaceType.InterfaceName}', which this schema does not declare.");
		}
	}

	private void ValidateEnumReference(Collection<SchemaValidationIssue> issues, Enum enumType, string path, ISchemaElement? element)
	{
		if (string.IsNullOrEmpty(enumType.EnumName))
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = "Enum type does not specify an enum name.",
				Element = element,
			});
		}
		else if (!TryGetEnum(enumType.EnumName, out _))
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = $"Enum type references unknown enum '{enumType.EnumName}'.",
				Element = element,
			});
		}
	}

	private void ValidateClassReference(Collection<SchemaValidationIssue> issues, Names.ClassName className, string path, ISchemaElement? element)
	{
		if (string.IsNullOrEmpty(className))
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = "Object type does not specify a class name.",
				Element = element,
			});
		}
		else if (!TryGetClass(className, out _))
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = $"Object type references unknown class '{className}'.",
				Element = element,
			});
		}
	}

	private void ValidateArray(Collection<SchemaValidationIssue> issues, Array arrayType, string path, ISchemaElement? element)
	{
		ValidateType(issues, arrayType.ElementType, path, element, TypePosition.Nested);
		ValidateArrayContainer(issues, arrayType, path, element);
		ValidateArrayKeyType(issues, arrayType, path, element);

		if (string.IsNullOrEmpty(arrayType.Key))
		{
			return;
		}

		if (arrayType.ElementType is not Object elementObject)
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = $"Array specifies key '{arrayType.Key}' but its element type is not an object.",
				Element = element,
			});
			return;
		}

		if (!TryGetClass(elementObject.ClassName, out SchemaClass? elementClass) || elementClass is null)
		{
			// The dangling class reference is already reported by ValidateType above.
			return;
		}

		if (!elementClass.TryGetMember(arrayType.Key, out SchemaMember? keyMember) || keyMember is null)
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = $"Array key '{arrayType.Key}' is not a member of class '{elementClass.Name}'.",
				Element = element,
			});
		}
		else if (!keyMember.Type.IsPrimitive)
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = $"Array key '{arrayType.Key}' on class '{elementClass.Name}' must be a primitive type but is '{keyMember.Type.DisplayName}'.",
				Element = element,
			});
		}
	}

	private static void ValidateArrayContainer(Collection<SchemaValidationIssue> issues, Array arrayType, string path, ISchemaElement? element)
	{
		if (string.IsNullOrEmpty(arrayType.Container))
		{
			// Array.IsKeyed requires a container, and a generator has nothing to map without one.
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Warning,
				Path = path,
				Message = "Array does not specify a container.",
				Element = element,
			});
			return;
		}

		if (!Array.KnownContainers.Contains(arrayType.Container.ToString()))
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Warning,
				Path = path,
				Message = $"Array specifies container '{arrayType.Container}', which is not one of the containers this library understands ({string.Join(", ", Array.KnownContainers)}).",
				Element = element,
			});
			return;
		}

		if (arrayType.Container.ToString() == Array.MapContainer && string.IsNullOrEmpty(arrayType.Key) && arrayType.KeyType is null)
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = $"Array uses the '{Array.MapContainer}' container but specifies neither a key member nor a key type to map by.",
				Element = element,
			});
		}
	}

	/// <summary>
	/// Checks a map that states its key's type rather than naming a member to key by.
	/// </summary>
	/// <remarks>
	/// A key type must be a value a dictionary can be keyed by and a file can write as an object's
	/// property name, which is a primitive or an enum. Stating it alongside a key member says the
	/// same thing twice in two ways that can disagree, so that is refused rather than reconciled.
	/// </remarks>
	private void ValidateArrayKeyType(Collection<SchemaValidationIssue> issues, Array arrayType, string path, ISchemaElement? element)
	{
		if (arrayType.KeyType is not BaseType keyType)
		{
			return;
		}

		if (arrayType.Container.ToString() != Array.MapContainer)
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = $"Array specifies a key type but does not use the '{Array.MapContainer}' container.",
				Element = element,
			});
		}

		if (!string.IsNullOrEmpty(arrayType.Key))
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = $"Array specifies both a key member '{arrayType.Key}' and a key type; a map is keyed by one or the other.",
				Element = element,
			});
		}

		ValidateType(issues, keyType, path, element, TypePosition.Nested);

		if (!keyType.IsPrimitive && keyType is not Types.Enum)
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = path,
				Message = $"Array key type must be a primitive type or an enum but is '{keyType.DisplayName}'.",
				Element = element,
			});
		}
	}

	private void ValidateDataSources(Collection<SchemaValidationIssue> issues)
	{
		foreach (DataSource dataSource in DataSourcesInternal)
		{
			if (string.IsNullOrEmpty(dataSource.ClassName))
			{
				issues.Add(new()
				{
					Severity = SchemaValidationSeverity.Warning,
					Path = dataSource.Name,
					Message = "Data source does not specify a class.",
					Element = dataSource,
				});
			}
			else if (!TryGetClass(dataSource.ClassName, out _))
			{
				issues.Add(new()
				{
					Severity = SchemaValidationSeverity.Error,
					Path = dataSource.Name,
					Message = $"Data source references unknown class '{dataSource.ClassName}'.",
					Element = dataSource,
				});
			}

			if (string.IsNullOrEmpty(dataSource.File))
			{
				issues.Add(new()
				{
					Severity = SchemaValidationSeverity.Warning,
					Path = dataSource.Name,
					Message = "Data source does not specify a file.",
					Element = dataSource,
				});
			}
			else if (CanResolvePaths)
			{
				// Only possible once the schema knows its own location, since the path is relative to it.
				// A schema built in memory has no anchor, and its data sources are left unchecked rather
				// than resolved against whatever the working directory happens to be.
				SchemaEnvironmentValidator.ReportMissingDataSourceFile(issues, dataSource);
			}
		}
	}

	private void ValidateCodeGenerators(Collection<SchemaValidationIssue> issues)
	{
		foreach (SchemaCodeGenerator codeGenerator in CodeGeneratorsInternal)
		{
			if (string.IsNullOrEmpty(codeGenerator.OutputPath))
			{
				issues.Add(new()
				{
					Severity = SchemaValidationSeverity.Warning,
					Path = codeGenerator.Name,
					Message = "Code generator does not specify an output path.",
					Element = codeGenerator,
				});
			}

			if (string.IsNullOrEmpty(codeGenerator.Language))
			{
				issues.Add(new()
				{
					Severity = SchemaValidationSeverity.Warning,
					Path = codeGenerator.Name,
					Message = "Code generator does not specify a target language.",
					Element = codeGenerator,
				});
			}

			if (!string.IsNullOrEmpty(codeGenerator.DataSource)
				&& !DataSourcesInternal.Any(d => d.Name == codeGenerator.DataSource))
			{
				issues.Add(new()
				{
					Severity = SchemaValidationSeverity.Error,
					Path = codeGenerator.Name,
					Message = $"Code generator references unknown data source '{codeGenerator.DataSource}'.",
					Element = codeGenerator,
				});
			}
			ReportMemberNamedAfterItsRecord(issues, codeGenerator);
			SchemaEnvironmentValidator.ReportReservedNames(issues, codeGenerator, GeneratedFileNames());
			SchemaEnvironmentValidator.ReportUnwritableNamespace(issues, codeGenerator);
		}
	}

	/// <summary>
	/// Reports a member of a class bound to a C# generator's data source that is named after the record
	/// type the generator writes for that class, since C# does not allow a member named after its
	/// enclosing type (CS0542) (ktsu-dev/Schema#361).
	/// </summary>
	/// <param name="issues">Where to add the issue.</param>
	/// <param name="codeGenerator">The configured generator.</param>
	private void ReportMemberNamedAfterItsRecord(Collection<SchemaValidationIssue> issues, SchemaCodeGenerator codeGenerator)
	{
		if (codeGenerator.Language.ToString() != Generation.CSharpCodeGenerator.LanguageId
			|| string.IsNullOrEmpty(codeGenerator.DataSource)
			|| GetDataSource(codeGenerator.DataSource) is not { Class: SchemaClass boundClass })
		{
			return;
		}

		string recordName = Generation.CSharpCodeGenerator.RecordTypeName(boundClass.Name.ToString());
		foreach (SchemaMember member in boundClass.Members.Where(m => m.Name.ToString() == recordName))
		{
			issues.Add(new()
			{
				Severity = SchemaValidationSeverity.Error,
				Path = $"{PathSegment(boundClass.Name)}.{PathSegment(member.Name)}",
				Message = $"Member '{member.Name}' has the name of the record type code generator '{codeGenerator.Name}' writes for class '{boundClass.Name}', and a C# member cannot be named after its enclosing type.",
				Element = member,
			});
		}
	}
}
