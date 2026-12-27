# The `.schema.json` format

This is the reference for the file `ktsu.Schema` reads and writes. It describes what the
serializer actually emits, the version field and its migration path, and what may change in a
future release.

The format is JSON, written by `System.Text.Json` with camel-cased property names and indentation.
Nulls are omitted, and a null written by hand reads as if the property were omitted; a null element
in a list is refused, with its path in the message. Round-tripping is the contract: loading a file and saving it again must not
lose information.

A file is usually written by hand, so it is read with `//` and `/* */` comments and trailing commas
allowed, the same dialect as a C++ generator options file. The serializer never writes either, so
comments do not survive being loaded and saved again; they are the one thing in a file that is not
part of the schema.

## Root

```json
{
  "formatVersion": 8,
  "classes": [],
  "enums": [],
  "semanticTypes": [],
  "interfaces": [],
  "codeGenerators": [],
  "dataSources": [],
  "errorType": "ErrorCode",
  "renames": [
    { "kind": "Member", "owner": "Player", "from": "hp", "to": "health" }
  ]
}
```

| Property | Type | Meaning |
| --- | --- | --- |
| `formatVersion` | integer | The format version. Written first so a reader can find it without scanning the document. See [Versioning](#versioning). |
| `classes` | array of [class](#class) | The classes the schema defines. |
| `enums` | array of [enum](#enum) | The enumerations the schema defines. |
| `semanticTypes` | array of [semantic type](#semantic-type) | The semantic types the schema defines. |
| `interfaces` | array of [interface](#interface) | The interfaces the schema defines. See [Declaring behaviour](#declaring-behaviour). |
| `codeGenerators` | array of [code generator](#code-generator) | Code generator configurations. |
| `dataSources` | array of [data source](#data-source) | Bindings from a data file to a class. |
| `errorType` | string | The enum a failed [`Result`](#result) carries. See [The four conventions](#the-four-conventions). Empty until a schema declares one. |
| `renames` | array of [rename](#rename-history) | Every rename that changed a name a data file is bound through, oldest first. Omitted when empty. |

All six collections are always written, empty or not. `renames` is the exception: it is history
rather than definition, and a schema that has never renamed anything is written exactly as it was
before the history existed.

Property names are camelCase and matched exactly. A file whose root holds a property this list does
not name - `Classes` rather than `classes`, say, or anything a hand edit added - is refused rather
than loaded with that property skipped, because loading it would look like a successful load of a
schema with something missing, and saving it would then write the omission back over the file. A
file declaring a newer `formatVersion` is refused as newer before this check runs, so a property a
later version added is reported as a version this build cannot read rather than as an unknown name.

Every named element also carries a `description`, a free-text string that is always written even
when empty. It is the natural source for a doc comment in generated code.

## Class

```json
{
  "members": [ ... ],
  "name": "User",
  "description": "A person with an account"
}
```

| Property | Type | Meaning |
| --- | --- | --- |
| `members` | array of [member](#member) | The class's members, **in declaration order**. |
| `travelsAsBytes` | bool | Whether an instance is copied whole, without anyone reading a field on the way. Omitted when false. See below. |
| `name` | string | The class name. Unique among classes, enums, interfaces and semantic types, since each becomes a generated type. |
| `description` | string | Free text. |

Member order is meaningful: it is preserved through a round trip and is the order generated code
will declare members in.

### `travelsAsBytes` - a promise about representation

```json
{ "members": [ ... ], "travelsAsBytes": true, "name": "RigidBody" }
```

A class that travels as bytes is copied whole - across a language boundary, into a save file, onto
the wire - without anyone reading a field on the way. Two things follow. Its member order stops
being merely meaningful and becomes **load-bearing**: reordering members changes the binary layout
of every saved instance and every packet carrying one, so it is a change to the class rather than a
tidy-up. And a generated type says the promise in whatever way its language can; C++ can assert it
at compile time and does.

The promise constrains the members. A class that travels as bytes may only hold members that travel
the same way, so validation refuses:

| Member type | Why |
| --- | --- |
| `String` | text is held elsewhere and reached by reference |
| `Array` | a collection's elements are held elsewhere |
| `Span` | a view onto memory the class does not own |
| `Optional`, `Result` | trivially copyable in some languages and not others, and in none of them is the position of what it wraps something the schema can promise |
| `Interface` | a reference to whatever implements it |
| `Object` naming a class that makes no such promise | it would arrive with the same problem one level down |

A `Handle` is accepted: an index and the generation its slot had is bytes whatever it identifies,
which is the whole reason a component holds one rather than a reference. A `Vector` is accepted when
its components are, and a `Semantic` when what it is represented as is.

The check reads the flag off a named class rather than walking into it, so two classes holding each
other is a schema that validates rather than one that hangs the validator.

## Member

```json
{
  "type": { "TypeName": "String" },
  "name": "Name",
  "description": "Display name"
}
```

| Property | Type | Meaning |
| --- | --- | --- |
| `type` | [type](#types) | The member's type. |
| `name` | string | The member name. Unique within its class. |
| `description` | string | Free text. |
| `unit` | string | The unit the member's values are measured in. See [Units](#units). |
| `range` | [range](#range) | The values the member may take. |
| `defaultValue` | [default](#default) | The value the member takes when none is supplied. |
| `interpolation` | string | `None`, `Linear`, `Spherical` or `Step`. Absent means `None`. |
| `network` | [network](#network) | How the member should be encoded when sent to a peer. |
| `editor` | string | A hint about how an editor should present the member. Free text. |

All six are optional and omitted when absent. They were added in format version 2.

### Units

A unit is written as its symbol (`"m/s"`) or its name (`"MeterPerSecond"`), and is resolved
against the unit registry in `ktsu.Semantics.Quantities` when the schema is validated.

The symbol is the natural thing to write, and is what a person reads. Names exist because two
symbols in the registry are ambiguous — `g` is both gram and standard gravity, and `rad` is both
radian and *radiation absorbed dose*, which is not even the same dimension. Validation refuses an
ambiguous symbol and names the candidates rather than picking one, so a schema that means radians
must say `"Radian"`.

The text is what the file stores, not a resolved unit: the file stays readable, and the
conversion factors stay owned by `ktsu.Semantics.Quantities` instead of being copied into every
schema that uses them.

A unit is only meaningful on a numeric or vector member.

### Range

```json
{ "minimum": 0.0, "maximum": 6.2831853, "wrap": true }
```

| Property | Type | Meaning |
| --- | --- | --- |
| `minimum` | number | The smallest allowed value, in the member's own unit. |
| `maximum` | number | The largest allowed value, in the member's own unit. |
| `wrap` | boolean | Whether values outside the range wrap into it rather than being invalid. |

`wrap` changes what the range *means*. Without it the range is a bound and a value outside it is
invalid. With it the range is a **period**: an angle of 7 radians on a `[0, 2π)` member is
un-normalised rather than wrong, and clamping it to the maximum would be the one transformation
that is certainly incorrect. A validator should reduce a wrapping value into range and reject a
non-wrapping one — and for the same reason, a default outside a wrapping range is accepted.

`kschema validate`, the generated data editors and data migration all hold data to these bounds. A
vector is bounded component by component. A member's own range and the range of a semantic type it
holds (and of every semantic type that one refines) all apply, so neither takes precedence: a value
has to sit inside each of them, and each one it misses is reported against its owner.

A member's default is held to the same ranges, so schema validation refuses a default the data
validator would refuse: one outside the range of the member's semantic type, of any type that one
refines, or of a vector component's semantic type. A semantic type's own default is likewise held
to the ranges of the types it refines.

### Default

Polymorphic, discriminated by `DefaultKind`, matching the `TypeName` discriminator on types:

```json
{ "DefaultKind": "NumberDefault", "value": 1.0 }
{ "DefaultKind": "BooleanDefault", "value": true }
{ "DefaultKind": "TextDefault", "value": "Dynamic" }
```

`NumberDefault` carries a number for any numeric or vector member; `BooleanDefault` a boolean;
`TextDefault` a string member's contents, or the **name** of an enum value. The name rather than
the ordinal, so that reordering an enum cannot silently change what a default means.

The number is read as a double, which holds every integer only up to ±9007199254740991 (2^53 - 1).
A `Long` default beyond that is refused rather than accepted as a nearby value: by the time the
schema is validated, `9007199254740993` in the file has already become `9007199254740992`.

A default is not the same as a zeroed value. `default(T)` in C# and a value-initialised struct in
C++ are all-zero bytes, which is rarely what a schema means by "the default".

### Network

```json
{ "quantise": 0.01, "delta": true }
```

| Property | Type | Meaning |
| --- | --- | --- |
| `quantise` | number | The smallest change worth transmitting, in the member's own unit. Zero means full precision. |
| `delta` | boolean | Whether to send the member only when it differs from the last acknowledged state. |

Both are advisory: a codec that ignores them is still correct, just larger. A quantised round
trip is accurate to half the step and no better.

## Semantic type

An entity id is a number. So is a texture id. Adding one to the other is nonsense that compiles.

A semantic type is how the schema says the two are different things: both are stored as a `Long`,
and neither is interchangeable with the other or with a bare number.

```json
{
  "underlyingType": { "TypeName": "Float" },
  "unit": "m",
  "interpolation": "Linear",
  "name": "Metres",
  "description": "A distance in metres"
}
```

| Property | Type | Meaning |
| --- | --- | --- |
| `underlyingType` | [type](#types) | What values of this type are represented as. |
| `name` | string | The type name. Unique among classes, enums, interfaces and semantic types. |
| `description` | string | Free text. |
| `unit`, `range`, `defaultValue`, `interpolation`, `network`, `editor` | see [Member](#member) | The same six properties a member may carry, for the cases where they belong to the *type* rather than to a use of it. |

Refer to one with the [`Semantic`](#semantic---a-reference-to-a-semantic-type-in-this-schema) type.

### What it refuses

The point of a semantic type is what it will not let you do, and those rules are conventions of the
schema rather than per-declaration settings:

- **Crossing into or out of the underlying type is always explicit.** A bare number never becomes
  an `EntityId` by accident, and getting the number back out is a named call, never an implicit
  conversion.
- **A semantic type may refine another**, in which case the narrower widens to the broader
  implicitly and narrows back explicitly. A `Weight` is a `ForceMagnitude`; not every force is a
  weight.

### What may be shimmed

| Underlying type | Allowed | Why |
| --- | --- | --- |
| Primitives, vectors, colours | yes | Their values would otherwise be interchangeable. That is the case a semantic type exists for. |
| Another semantic type | yes | Refinement. |
| `Object`, `Interface`, `Enum` | **no** | Already distinct types. Naming one again buys nothing and leaves it ambiguous which conversions apply. |
| `Array`, `Span`, `Handle`, `Result`, `Optional`, `Void` | **no** | These describe how a value is *carried*, not what it *is*. Shimming one crosses two unrelated axes. |
| `None` | **no** | No type was chosen; not generatable. |

A refinement cycle - `A` refines `B` refines `A` - is reported, because it is represented as
nothing.

### Where metadata belongs

Some of the six properties belong to a type and some to a use of it. A `Metres` is metres
everywhere it appears, so declaring the unit once on the type is what stops every member restating
it. A range is more often contextual - one mass is bounded `[0.001, 1e6]` and another is not - so it
usually belongs on the member.

The rules for whether a given combination makes sense are identical either way, and are applied
identically: a unit on something that measures nothing is refused whether it was declared on a
member or on a semantic type.

## Declaring behaviour

A class says what data *is*. An interface says what the program can *do*: a named set of
functions, which a generator turns into the header an implementation is written against — an
abstract type in C++, an interface in C#. The declaration is the contract, so an implementation
cannot drift from it without failing to compile.

### The four conventions

A signature carries no ownership, lifetime, or error annotations, and does not need them. Four
conventions carry that weight instead, and each one is a rule the *program* keeps rather than a
fact every signature restates:

| Question | Answered by | Not by |
| --- | --- | --- |
| Can this call fail? | The return type is [`Result`](#result). | a `throws` clause |
| May the callee keep this? | [`Handle`](#handle) yes, [`Span`](#span) no. | an ownership annotation |
| Who frees it? | Nobody: a handle is an identifier, a span is a borrow. | a lifetime annotation |
| Is this argument read-only? | `direction`. | `const` |
| Does the call change the receiver? | [`isQuery`](#isquery---a-call-that-answers-rather-than-acts). | `const` written by hand |

This is deliberate. Every interface language that let signatures answer these individually grew
annotations until it was a worse version of the language it described. Making them global
conventions keeps the declaration small, and the cost is that a program which wants two error
conventions cannot express the second — which is the point.

**What a failure says is global too.** A `Result` says a call can fail; the root's `errorType` names
the enum it carries, once, for every fallible signature in the schema:

```json
{ "errorType": "ErrorCode", "enums": [ { "name": "ErrorCode", "values": [ "NotFound", "OutOfCapacity" ] } ] }
```

An enum rather than any type, because an error is one of a closed set of reasons — which is what an
enum is — and a caller switching on the reason needs the set to be enumerable.

A schema that never returns a `Result` needs no `errorType`, and declaring none is not a mistake in
itself. A schema that does returns an error from validation, reported **at the signature** rather
than at the root: that is the declaration whose meaning is incomplete, since a generator reaching it
has a `Result` to emit and nothing to put in its error position.

## Interface

```json
{
  "functions": [ ... ],
  "name": "Renderer",
  "description": "Submits work to the GPU"
}
```

| Property | Type | Meaning |
| --- | --- | --- |
| `functions` | array of [function](#function) | The interface's functions, **in declaration order**. |
| `name` | string | The interface name. Unique among classes, enums, interfaces and semantic types. |
| `description` | string | Free text. |

Order is preserved, for the same reason member order is: a generated header that reorders itself
between runs produces a diff nobody can review.

## Function

```json
{
  "parameters": [ ... ],
  "returnType": { "TypeName": "Result", "elementType": { "TypeName": "Void" } },
  "name": "Present",
  "description": "Presents the completed frame"
}
```

| Property | Type | Meaning |
| --- | --- | --- |
| `parameters` | array of [parameter](#parameter) | The parameters, **in declaration order**. Order is the signature. |
| `returnType` | [type](#types) | What the function returns. `Void` for nothing; never `None`. |
| `isQuery` | bool | Whether calling it leaves the receiver unchanged. Omitted when false. See below. |
| `name` | string | The function name, unique within its interface. |
| `description` | string | Free text. |

### `isQuery` - a call that answers rather than acts

```json
{ "returnType": { "TypeName": "Optional", "elementType": { "TypeName": "Object", "className": "RigidBody" } }, "isQuery": true, "name": "Find" }
```

A query answers; a command acts. This is the fifth convention and the one the other four left out:
they say whether a call can fail, whether the callee may keep an argument, who frees what, and
whether an *argument* is read-only — and nothing about the receiver.

Held per function rather than globally, because unlike the other four it genuinely differs from one
signature to the next: it is a property of what the call does rather than a rule the program keeps.
A generated declaration says it in whatever way its language can; C++ writes a trailing `const`.

A query that returns `Void` changes nothing and answers nothing, so calling it cannot be observed.
Validation reports that as a **warning** rather than an error, because it is as often a signature
someone is part way through writing as one they meant. `Result<Void>` is exempt: it answers whether
the call succeeded.

**There is no overloading.** A name identifies a function within its interface. Two functions
differing only in their parameters are one name in some target languages and two in others, so the
schema refuses the case rather than generating something different per language.

## Parameter

```json
{
  "type": { "TypeName": "Span", "elementType": { "TypeName": "Float" } },
  "direction": "Out",
  "name": "samples",
  "description": "Filled with the captured audio"
}
```

| Property | Type | Meaning |
| --- | --- | --- |
| `type` | [type](#types) | The parameter's type. |
| `direction` | string | `In`, `Out` or `InOut`. Absent means `In`. |
| `name` | string | The parameter name, unique within its function. |
| `description` | string | Free text. |

`direction` replaces const-ness, which is one language's spelling of a parameter rather than a
property of the call. A C++ generator emits `In` as a const reference or a by-value copy; a C#
generator emits `in`, `out` and `ref`.

**On a `Span`, direction describes the elements, not the view.** A span is always a borrow the
callee may not retain; `In` makes its elements read-only and `Out` or `InOut` makes them writable.
So `In Span<Velocity>` is `std::span<const Velocity>` and `Out Span<Position>` is
`std::span<Position>` — which is exactly the shape of a system that reads one component and writes
another.

Some things are refused in a signature, and the refusals are what keep the conventions honest:

| Refused | Why |
| --- | --- |
| An `Array` parameter | An array is a collection a class owns. A borrowed sequence is a `Span`. |
| A `Result` parameter | Fallibility describes the call, not an argument to it. |
| A `Void` parameter | It carries no value. |
| A `None` return or parameter | No type was chosen; not generatable. Use `Void` to mean "returns nothing". |

## Enum

```json
{
  "values": [ "Admin", "Member" ],
  "name": "Role",
  "description": "What a user may do"
}
```

`values` is an array of strings, in declaration order. Values are unique within the enum and may
not be empty, and none may be `value__`, which C# reserves for an enum's underlying value and will
not accept even escaped. The enum's own name is unique among classes, enums, interfaces and
semantic types.

## Data source

```json
{
  "file": "data/items.json",
  "className": "Item",
  "name": "Items",
  "description": ""
}
```

| Property | Type | Meaning |
| --- | --- | --- |
| `file` | string | A relative path to the data file. See [Path resolution](#path-resolution). |
| `className` | string | The class the data conforms to. Must name a class in `classes`. |

## Code generator

```json
{
  "outputPath": "generated",
  "language": "csharp",
  "namespace": "My.Game",
  "name": "CSharp",
  "description": ""
}
```

| Property | Type | Meaning |
| --- | --- | --- |
| `outputPath` | string | A relative directory to write generated files into. See [Path resolution](#path-resolution). |
| `language` | string | Which generator handles this configuration. Matched case-insensitively; `csharp` is the only one built in. |
| `namespace` | string | The namespace generated code is emitted into, spelled the way the generator's language spells one: `Game.Core` for `csharp`, `game::core` for `cpp`. Validation reports one the language cannot write. Optional; omitting it emits into the global namespace. |
| `dataSource` | string | A [data source](#data-source) to generate an editor for. Optional, and omitted from the file when unset. Naming a data source the schema does not declare is a validation error. |

See [Code generation](#code-generation) for what a generator does with these.

### `dataSource` - a generated data editor

With `dataSource` set, the C# generator also writes two classes: `<Class>Record`, a typed view
over one record of the bound class, and `<DataSource>Editor`, which loads the data file, lists its
records, adds and removes them, and saves it again. The editor validates through
`SchemaDataValidator`, the same check `kschema validate` runs, so it accepts exactly what that
accepts. Members the schema does not model are kept as they were written, and a record's keys keep
the spelling the file gave them.

## Types

A type is an object with a `TypeName` discriminator. `TypeName` is deliberately not camel-cased -
it is the polymorphic discriminator, not a data property.

### Types with no further properties

`TypeName` alone fully describes these:

| `TypeName` | Meaning |
| --- | --- |
| `None` | No type chosen yet. A valid intermediate editing state, not a generatable one. |
| `Void` | Returns nothing. A decision, unlike `None`. Only valid as a return type, or inside a `Result`. |
| `Bool` | Boolean. |
| `Int` | 32-bit signed integer. |
| `Long` | 64-bit signed integer. |
| `Float` | 32-bit floating point. |
| `Double` | 64-bit floating point. |
| `String` | Text. |
| `DateTime` | A date and time. |
| `TimeSpan` | A duration. |
| `Vector2`, `Vector3`, `Vector4` | Fixed-shape numeric vectors. Carry an optional `elementType`; see below. |
| `ColorRGB`, `ColorRGBA` | Colors. |

```json
{ "TypeName": "ColorRGBA" }
```

The vector and color types are structured but built in: their shape is fixed and known to the
library, so unlike `Object` they carry no class reference.

#### A vector's components

A vector says how many components it has. `elementType` says what each one is:

```json
{
  "TypeName": "Vector3",
  "elementType": { "TypeName": "Semantic", "semanticTypeName": "EntityId" }
}
```

A schema that says only "three floats" leaves the one fact worth knowing about the value to a
comment. This is the argument `Semantic` makes for a single value, applied to three of them.

**For a quantity, use [`Quantity`](#quantity---a-physical-quantity-from-ktsusemanticsquantities)
instead.** A velocity of three components is `Quantity(Velocity3D)`, not a `Vector3` of a semantic
type standing in for metres per second: the vocabulary already names the 3D forms, and saying it
both ways is two spellings of one fact. What is left for `elementType` is a vector of something the
vocabulary has no name for, which is where a schema's own semantic type belongs — a `Vector3` of an
`EntityId` is not a quantity and never will be.

`elementType` is optional and omitted when it is `Float`, which is what a vector has always been -
so a file whose vectors are vectors of floats is written exactly as it was before the property
existed.

The component must be a number - `Int`, `Long`, `Float` or `Double` - or a `Semantic` that is
represented as one. A vector of anything else is a collection of things rather than one value with
components, which is what `Array` is for. `ColorRGB` and `ColorRGBA` are vectors too, but their
components are the channels, which every consumer of a colour reads as floats: an `elementType`
other than `Float` on one is refused.

### `Object` - a reference to a class in this schema

```json
{ "TypeName": "Object", "className": "Item" }
```

`className` must name a class in `classes`.

### `Semantic` - a reference to a semantic type in this schema

```json
{ "TypeName": "Semantic", "semanticTypeName": "EntityId" }
```

`semanticTypeName` must name a semantic type in `semanticTypes`.

### `Quantity` - a physical quantity from `ktsu.Semantics.Quantities`

```json
{ "TypeName": "Quantity", "quantityName": "Velocity3D" }
{ "TypeName": "Quantity", "quantityName": "Mass", "storage": { "TypeName": "Double" } }
```

The one named type here whose name is not resolved against this schema. `quantityName` must be one
of the 220 quantities `ktsu.Semantics.Quantities` declares — `Mass`, `Length`, `Speed`, `Ratio`,
`Heading`, `Radius`, `Velocity3D`, `Force3D`, and the rest. Nothing in `semanticTypes` declares it
and nothing is generated for it: both generators already emit the vocabulary, so naming one
reaches a type the target already has.

That is the difference from `Semantic`, and both are wanted. A semantic type is how a schema says
that its own two numbers are different things — an entity id is not a texture id, and nothing
outside the schema has heard of either. A quantity is the opposite: the vocabulary is shared.

**Name the quantity, not the unit.** A member holding a mass says `Quantity(Mass)` and, if it
matters, `"unit": "kg"` beside it. It does not declare a semantic type called `Kilograms`: the unit
is how the stored number is read, which is a fact about the field, and stating it as the type's
name as well makes the wrong copy load-bearing.

`storage` is the number a value is kept in, because every quantity is generic over one —
`Mass<float>`, `Mass<double>`. It defaults to `Float` and is omitted from the file when it is, the
same arrangement a vector's `elementType` has. It must be `Int`, `Long`, `Float` or `Double`: a
quantity is generic under `where T : struct, INumber<T>`, which a semantic type over a float does
not satisfy, so `Mass<Kilograms>` is not a type anything could write.

A `unit` on a quantity must **measure what the quantity measures**. This is the one check the
semantic type it replaces could never make: a unit is text resolved through `UnitRegistry` and a
type called `Kilograms` is a name nothing reads, so the two had no way to disagree. A quantity
knows its own eight exponents and so does the unit, so the contradiction is arithmetic. The
exponents are compared and not the names, because 75 of the vocabulary's dimensions share 64
exponent vectors — a joule and a newton metre are the same eight numbers, and a torque held in
joules is not something the schema is entitled to refuse.

A logarithmic scale is **not** a quantity and cannot be named as one. A decibel does not add and a
pH does not scale, which is why `ktsu.Semantics` emits those from `logarithmic.json` rather than as
dimensions; they have no dimensional formula and no vector form.

A class that `travelsAsBytes` may hold a quantity, because a quantity is so many of its storage and
nothing else.

A `defaultValue` on a quantity is a number, and every component starts there — the same reading a
numeric default on a built-in vector gets.

### `Interface` - a reference to an interface in this schema

```json
{ "TypeName": "Interface", "interfaceName": "AudioDevice" }
```

`interfaceName` must name an interface in `interfaces`. The counterpart of `Object` for a class.

### Wrappers - types that wrap one other type

Each holds an `elementType` and differs only in what the wrapping *means*:

```json
{ "TypeName": "Span",     "elementType": { "TypeName": "Float" } }
{ "TypeName": "Handle",   "elementType": { "TypeName": "Object", "className": "Texture" } }
{ "TypeName": "Result",   "elementType": { "TypeName": "Int" } }
{ "TypeName": "Optional", "elementType": { "TypeName": "String" } }
```

| `TypeName` | Means |
| --- | --- |
| `Span` | A **borrowed** view over a contiguous sequence, valid for the call and not retained. Contrast `Array`, which is a stored collection a class owns: a span is never a member's type and an array is never a parameter's. |
| `Handle` | An opaque, generation-counted reference to a resource the engine owns. The caller may keep it indefinitely and has nothing to free; a stale handle is detectable rather than undefined. |
| `Result` | The outcome of a call that can fail: the element, or an error. Valid only as a return type. `Result<Void>` is a call that can fail and produces nothing. |
| `Optional` | A value that may be absent. **Absence is not failure** — `Optional` is a lookup that found nothing, `Result` is a call that did not succeed. Using one for the other turns "not found" into an error path, or an error into a silent nothing. |

A reference inside a wrapper resolves exactly as one named directly does, so `Span<Transform>`
finds its class.

### `Enum` - a reference to an enum in this schema

```json
{ "TypeName": "Enum", "enumName": "Role" }
```

`enumName` must name an enum in `enums`.

### `Array` - a collection

```json
{
  "TypeName": "Array",
  "elementType": { "TypeName": "Object", "className": "Item" },
  "container": "map",
  "key": "Id"
}
```

| Property | Type | Meaning |
| --- | --- | --- |
| `elementType` | [type](#types) | The element type. May itself be an array, so arrays nest. |
| `container` | string | The container kind. See [Containers](#containers). |
| `key` | string | For a keyed container, the member of the element class to key by. Empty when unkeyed. |
| `keyType` | [type](#types) | For a `map` whose key is not a member of its elements, the key's type. Omitted when absent. |

## Containers

`container` is an open vocabulary: a consumer may use its own container names, and validation
reports an unrecognised one as a warning rather than an error. The library itself produces and
understands two:

| Container | Meaning | Typical mapping |
| --- | --- | --- |
| `vector` | An ordered sequence. | `List<T>` in C#, `std::vector<T>` in C++ |
| `map` | A lookup keyed by `key`. | `Dictionary<TKey, T>` in C#, `std::map<TKey, T>` in C++ |

A `map` says what it is keyed by in one of two ways, and exactly one:

- `key` names a member of the element class, and that member's type must be a primitive. That
  member's type is also the dictionary's key type. Use it when every element already carries its
  own key.
- `keyType` states the key's type outright, and must be a primitive or an `Enum`. Use it when the
  elements are not a class, or the key is not one of their members:

```json
{
  "TypeName": "Array",
  "elementType": { "TypeName": "String" },
  "container": "map",
  "keyType": { "TypeName": "String" }
}
```

A map with neither, or with both, is reported as an error. Importing a .NET type reads a
`Dictionary<TKey, TValue>` as a map with `keyType` set from `TKey`, unless the member carries the
`SchemaKey` attribute generated code writes for a member-keyed map.

Both forms are keyed by a type in every generator, never by a member: C# writes
`Dictionary<TKey, T>` and C++ writes `std::map<TKey, T>`, `TKey` being `keyType` or the `key`
member's type. C++ uses `std::map` rather than `std::unordered_map` because an enum key has no
`std::hash` of its own.

## Path resolution

`file` on a data source and `outputPath` on a code generator are **relative to the directory
containing the `.schema.json` file**. A schema at `/work/game/game.schema.json` with a data source
`file` of `data/items.json` refers to `/work/game/data/items.json`.

This anchor is what makes a schema and its data movable together: checked out somewhere else, the
relative paths still resolve.

Moving the schema without its data is different, and the editor handles it: **Save As** into
another directory rewrites each `file` and `outputPath` so that it still names the same file from
the new location (`data.json` saved one directory up becomes `sub/data.json`). The rewrite is one
undoable step, and it happens only when the save succeeds. A path that cannot be expressed relative
to the new directory, such as one on another drive, is left as written.

An absolute path is refused. A schema whose `outputPath` is `/tmp/out` loads as
`SchemaLoadStatus.InvalidJson`, with a message naming the property (`codeGenerators[0].outputPath`)
and saying that paths in a schema are relative to the schema file.

The anchor is supplied by whoever read the file, so the serializer itself stays free of the
filesystem:

```csharp
SchemaLoadResult result = SchemaSerializer.Load(json, schemaFilePath);
// result.Schema.CanResolvePaths is now true
dataSource.TryResolveFile(out AbsoluteFilePath dataFile);
codeGenerator.TryResolveOutputPath(out AbsoluteDirectoryPath outputDirectory);
```

A schema built in memory, or parsed with the anchorless `Load(json)`, has no anchor. Resolution
then fails rather than falling back to the process's working directory, which would silently
resolve to somewhere unrelated. `Schema.Validate` likewise only reports a missing data file when
the schema knows where it lives.

## Data files

A data source binds a data file to a class. The file's root is either:

- **a single object** conforming to that class, or
- **an array of objects**, each conforming to it.

Both are validated by the same rules, by `SchemaDataValidator`:

| Type | Expected JSON |
| --- | --- |
| `Int`, `Long` | a whole number |
| `Float`, `Double` | a number |
| `String` | a string |
| `Bool` | `true` or `false` |
| `DateTime`, `TimeSpan` | a string that parses as one |
| `Vector2` / `Vector3` / `Vector4` | an array of 2 / 3 / 4 numbers |
| `ColorRGB` / `ColorRGBA` | an array of 3 / 4 numbers |
| `Enum` | a string that is one of the enum's values |
| `Object` | an object conforming to the named class |
| `Array` with `vector` | an array of the element type |
| `Array` with `map` | an object whose values are the element type, each entry's key matching that entry's `key` member |

The schema has no notion of an optional member, so **every member of a class is required**: a
missing one is an error. A property the class has no member for is a warning rather than an error,
since carrying extra data does not by itself contradict the schema.

Member lookup accepts the casing the serializer would have written, so a data file may use either
the member's declared name or its camel-cased form.

## Rename history

A data file is bound to a schema by name: a record's properties are its members' names, and an enum
member holds one of the enum's value names. So a rename is a change to every data file bound through
the renamed name, and it is the one change that cannot be recovered by comparing two versions of a
schema - a member renamed and a member removed and another added look the same from the outside.
`renames` records which it was.

```json
{ "kind": "Member", "owner": "Player", "from": "hp", "to": "health" }
```

| Property | Type | Meaning |
| --- | --- | --- |
| `kind` | string | `Class`, `Enum`, `Member` or `EnumValue`. Written by name. |
| `owner` | string | The class a member belongs to, or the enum a value belongs to, under the name it had when the rename was made. Absent for a class or an enum. |
| `from` | string | The name before the rename. |
| `to` | string | The name after it. |

Only those four kinds are recorded, because only those names appear in a data file or decide which
class a data file is bound to. Renaming an interface, a semantic type, a data source or a code
generator is not recorded. `Schema.TryRenameClass`, `TryRenameEnum`, `SchemaClass.TryRenameMember`
and `SchemaEnum.TryRenameValue` append to the history; renaming a name straight back removes the
entry it undoes rather than adding a second one, so an edit undone leaves no trace.

### Migrating data between versions

`SchemaDiff.Compare(previous, current)` reads two versions of a schema and reports every change that
affects bound data: a class, member or enum value added, removed or renamed, and a member whose type
changed. Names are matched through the renames the current version recorded after the history it
shares with the previous one, so a rename is reported as a rename. If the two histories have diverged
- the current version is not a continuation of the previous one - the diff says so in `Warnings` and
matches by name alone.

`SchemaDataMigrator.Migrate(diff, previousClass, json, path)` then rewrites a data file written
against the previous version into one the current version accepts:

- a renamed member's property is renamed, in the spelling the data used (exact or camelCase);
- a removed member's property is dropped, with a warning;
- an added member is given its declared default, or the default for its type, with a warning;
- an enum value is mapped through its rename, and a removed value is replaced by the default;
- a value whose member was retyped is kept when it already fits the new type, converted when the
  conversion loses nothing (a number or a flag to its text, numeric or `true`/`false` text back to a
  number or a flag, a `Double` with no fractional part to an `Int`), and otherwise
  replaced by the default, with a warning naming the path;
- a keyed container is re-keyed when its key member was renamed, and an entry whose key is missing
  or duplicated is dropped, with a warning;
- a property the schema does not model is left alone.

Every value it gives up is reported, so `SchemaMigrationResult.Issues` is the list of what the
migration could not carry across. Data migrated without an error validates clean against the current
version.

## Versioning

`formatVersion` is an integer that increases when the shape of the file changes in a way a reader
needs to know about.

| Version | Introduced by | Notes |
| --- | --- | --- |
| *(absent)* | - | Any file written before versioning. Read as version 0 and migrated on load. |
| `1` | The version field itself | A member's description moved from `memberDescription` to the `description` every element shares. |
| `2` | Semantic member metadata | A member may carry `unit`, `range`, `defaultValue`, `interpolation`, `network` and `editor`. All optional and omitted when absent. |
| `3` | Interfaces and semantic types | The root gains `interfaces` and `semanticTypes`, and the type vocabulary gains `Void`, `Interface`, `Semantic`, `Span`, `Handle`, `Result` and `Optional`. Additive: a version 2 file loads as a schema with neither. |
| `4` | Vector component types | `Vector2`, `Vector3` and `Vector4` gain an `elementType`. Omitted when it is `Float`, so a file whose vectors are vectors of floats is unchanged. |
| `5` | Layout promises and the error type | A class may declare that it `travelsAsBytes`, and the root may name the `errorType` a failed `Result` carries. Additive; the class flag is omitted when false. |
| `6` | Query functions | A function may declare `isQuery`, saying a call leaves the receiver unchanged. Omitted when false. |
| `7` | Physical quantities | The type vocabulary gains `Quantity`, which names one of `ktsu.Semantics.Quantities`' quantities. Unlike every step since version 1 this is not something an older reader drops: it fails to deserialize the member at all, on a discriminator it has never heard of. |
| `8` | Rename history | The root gains `renames`, the [rename history](#rename-history) that lets data bound to one version be migrated to the next. Additive and omitted when empty, but an older reader refuses the unknown root property rather than dropping the history on save. |

Version 2 is purely additive: a file that uses none of the new properties is byte-identical to
the version 1 file it would have been. The version still moves, because a version 1 reader
ignores properties it does not recognise — it would load such a file, drop the metadata, and
write it back without it, losing information that the round-trip contract above says must
survive. Refusing to read a version 2 file is the honest outcome, and is what the policy below
already specifies.

### How a reader must behave

- **A version it knows** - read it.
- **An older version** - migrate it forward, then treat it as current. Migrations are cumulative:
  a very old file is carried through each step in turn.
- **No version field** - treat it as version 0 and migrate. Files written before versioning are
  still readable and always will be.
- **A newer version** - refuse it, and say so distinctly. `SchemaSerializer.Load` returns
  `SchemaLoadStatus.UnsupportedFutureVersion` with a message naming both versions, rather than
  reporting a parse failure. A newer writer may have changed the meaning of what is already
  there, so reading it on a guess would silently drop or misinterpret data.

```csharp
SchemaLoadResult result = SchemaSerializer.Load(json);
switch (result.Status)
{
    case SchemaLoadStatus.Success:
        Use(result.Schema!);
        break;
    case SchemaLoadStatus.UnsupportedFutureVersion:
        Report($"Written by a newer version: {result.Message}");
        break;
    case SchemaLoadStatus.InvalidJson:
        Report($"Not a readable schema: {result.Message}");
        break;
}
```

`SchemaSerializer.TryDeserialize` remains for callers that only need to know whether the load
worked.

Saving always writes `formatVersion` at the current version, so opening and saving an old file
upgrades it.

## Code generation

`SchemaGenerator` runs the generators a schema declares:

```csharp
SchemaGenerationResult result = SchemaGenerator.GenerateToDisk(schema, codeGenerator);
```

Generation is **refused for a schema with error-severity validation issues**. Emitting code from a
schema whose references do not resolve would produce either code that does not compile, or code
that compiles into something the schema does not describe - and the resulting error would point at
generated code instead of at the schema mistake behind it. Warnings do not refuse: an incomplete
schema is a legitimate work in progress.

### Generators that are not built in

`SchemaGenerator.Register` adds one, or replaces the one registered for its language. Not every
generator can live in this library: it publishes `net8.0`, and the `cpp` generator is built on an
AST that does not, so it ships as `ktsu.Schema.Cpp` and a host registers it.

```csharp
SchemaGenerator.Register(new CppCodeGenerator(options));
```

`CppGeneratorOptions` carries what the schema cannot: how the target spells a fixed-shape vector, a
colour, a handle, a fallible return and a date, and which semantic types it already declares by hand.
Anything a target has said nothing about is refused by name rather than emitted as a guess.

The built-in `csharp` generator emits one file per class, per enum, per semantic type and per
interface, named `<Name>.g.cs`. Descriptions become XML doc comments, which is what descriptions are
for.

### C# type mapping

| Schema type | C# |
| --- | --- |
| `Bool` | `bool` |
| `Int` | `int` |
| `Long` | `long` |
| `Float` | `float` |
| `Double` | `double` |
| `String` | `string` |
| `DateTime` | `System.DateTime` |
| `TimeSpan` | `System.TimeSpan` |
| `Vector2` / `Vector3` / `Vector4` | `System.Numerics.Vector2` / `3` / `4` when the components are floats - those types hold nothing else - and `ktsu.Schema.Runtime.Vector2<T>` / `3` / `4` otherwise |
| `ColorRGB` / `ColorRGBA` | `ktsu.Schema.Runtime.ColorRgb` / `ColorRgba` |
| `Enum` | the generated enum |
| `Object` | the generated class |
| `Semantic` | the generated semantic type |
| `Interface` | the generated interface |
| `Handle` | `ktsu.Schema.Runtime.Handle<T>`, `T` being what the handle names |
| `Optional` | `ktsu.Schema.Runtime.Optional<T>` |
| `Array` with `vector` | `List<T>` |
| `Array` with `map` | `Dictionary<TKey, T>`, `TKey` being `keyType`, or the `key` member's type |
| `Span` | `System.ReadOnlySpan<T>` for an `In` parameter and `System.Span<T>` otherwise. A parameter only - C# has no field of a `ref struct` |
| `Result` | `ktsu.Schema.Runtime.Result<T, TError>`, or `Result<TError>` for `Result<Void>`. A return type only |
| `Void` | `void`, as a return type. There is no member of one |

The colours, the generic vectors and the handle have no counterpart in the base class library, so
the library provides the types they map to. A generator inventing its own would break the round trip
below.

A handle's type argument is carried and never stored - a `Handle<T>` is an index and a generation
whatever `T` is - which is what makes the schema's rule true in C#: a class that travels as bytes
may hold a handle to a class that makes no such promise.

A semantic type is emitted as a `readonly record struct` holding the one value it is represented as.
C# spells `explicit` and `implicit` on a conversion directly, so the two conventions the schema
holds are the conversions themselves: crossing into or out of the representation is explicit both
ways, and a type refining another widens to it implicitly and narrows back explicitly.

An interface is emitted under the name the schema gave it, with **no `I` prefix**. The compiled name
is what the importer reads back, so a prefix would have to be stripped again - and stripping cannot
tell a prefix from a first letter, which would turn an interface called `Item` into `tem`. The
classes and the enums follow the same rule.

`Optional<T>` is a type this library provides rather than `T?`, which means two different things:
over a value type it is `Nullable<T>`, a type, and over a reference type it is an annotation that is
not part of the type at all. One of the two survives a reimport and the other does not, so a
generator writing `T?` would keep an `Optional<Int>` and lose an `Optional<Item>`.

`Result` carries the schema's error enum - the one named once by the schema's `errorType`, not one
chosen per signature. There are two arities because C# has no `void` type argument: `Result<TError>`
is what a `Result<Void>` becomes, and the arity is what tells the two apart when the code is read
back.

### Signatures

A parameter's direction is the C# parameter modifier, except on a view:

| Direction | C# |
| --- | --- |
| `In` | no modifier - an ordinary by-value parameter is already one the caller supplies and the callee does not modify |
| `Out` | `out` |
| `InOut` | `ref` |
| any, on a `Span` | the direction picks `ReadOnlySpan<T>` or `Span<T>`, because on a view it describes the **elements** rather than the view |

All four read back off the compiled signature, so direction needs no attribute. One thing does:
`isQuery` has no C# syntax at all - C++ writes it as a trailing `const` - so a query carries
`[SchemaQuery]`.

### The round trip

This mapping is the exact inverse of the one `Schema.AddClass(Type)` uses to import CLR types, so
generating C# from a schema and reimporting the compiled result reproduces the schema it started
from. A test compiles the generated source and reimports it, so the two mappings cannot drift
apart unnoticed.

Some things need help to survive that trip, because a C# type says what a value *is* and nothing
about what it means. A `Dictionary<TKey, T>` records the key's *type* but not which member it came
from, and a `float` measured in metres per second is the same `float` as one measured in nothing.
Generated properties therefore carry attributes from `ktsu.Schema.Runtime`, which the importer
reads back:

| Attribute | Carries |
| --- | --- |
| `[SchemaKey("Id")]` | The member a keyed map keys on. |
| `[SchemaUnit("m/s")]` | The member's unit, in the same spelling the file holds. |
| `[SchemaRange(0D, 6.2831853D, Wrap = true)]` | Its bounds, and whether they wrap. |
| `[SchemaDefault(1.5D)]` | Its default. One constructor per kind of value - number, boolean, text - so the overload says which kind it is. |
| `[SchemaInterpolation(Interpolation.Spherical)]` | How two of its states blend. |
| `[SchemaNetwork(0.01D, true)]` | Its quantisation step and delta flag. |
| `[SchemaEditorHint("dial")]` | How an editor should present it. |
| `[SchemaTravelsAsBytes]` | That the class promised to travel as bytes. On the type. |
| `[SchemaSemanticType(Refines = typeof(ForceMagnitude))]` | That the type is a semantic type, and which one it refines. On the type. |
| `[SchemaQuery]` | That the method answers rather than acts. On the method. |

A default is also emitted as the property's initialiser, so a generated instance *starts* at the
default rather than only recording what it should have been:

```csharp
[ktsu.Schema.Runtime.SchemaUnit("m/s")]
[ktsu.Schema.Runtime.SchemaRange(0D, 6.2831853D, Wrap = true)]
[ktsu.Schema.Runtime.SchemaDefault(1.5D)]
[ktsu.Schema.Runtime.SchemaEditorHint("dial")]
public float Ratio { get; set; } = 1.5f;
```

The attribute and the initialiser are not redundant: the initialiser is what makes the object
right, and the attribute is what lets the default be read back off the type.

The last two attributes are on the type rather than on a member, and both say something its shape
cannot. A class that travels as bytes and a semantic type are both emitted as a struct, so the shape
alone cannot tell one from the other, nor either from a struct the importer simply has no mapping
for. And a semantic type that refines another stores the representation the two of them share,
exactly as the one it refines does, so only `Refines` can say that the `float` arrived by way of a
`ForceMagnitude`. The six metadata attributes above target a type as well as a member, because a
semantic type carries them for the same reason a member does.

### Running a generator

From the editor, select a code generator and press **Generate**.

From the command line:

```shell
dotnet run --project Schema.Tool -- generate path/to/game.schema.json
dotnet run --project Schema.Tool -- validate path/to/game.schema.json
```

`validate` exits non-zero when the schema has errors, so it can gate a build. Warnings do not fail
it.

## Compatibility policy

What a release may do to this format:

| Change | Allowed in |
| --- | --- |
| Adding an optional property that older readers can ignore | patch or minor |
| Adding a new `TypeName` | minor - older readers will fail to read files that use it, so `formatVersion` increases with it |
| Adding a top-level collection (as `interfaces` and `semanticTypes` were) | minor, with a `formatVersion` increase - additive, so an older file loads with the collection empty |
| Adding a container name to the known vocabulary | patch or minor - the vocabulary is open, so an unknown name is only a warning |
| Renaming or removing a property, or changing the meaning of an existing one | major, with a migration step and a `formatVersion` increase |
| Changing the discriminator property name (`TypeName`) | major |

Every `formatVersion` increase ships with a migration step from the previous version, and this
document gains a row in the [version table](#versioning). Files that predate versioning remain
readable.
