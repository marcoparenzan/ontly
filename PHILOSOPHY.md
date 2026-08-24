# The Philosophy Behind Ontly

Ontly is an engineering tool, not an implementation of Aristotelian metaphysics. Nevertheless, its domain-first approach has a useful philosophical affinity with Aristotle: it asks what a value **is** before deciding how that value should be represented in memory.

This document explains that relationship as a design metaphor. The analogy helps clarify why Ontly rejects primitive obsession, treats domain types as meaningful definitions, and distinguishes physical quantities from their numerical values and units of measurement.

## From raw data to a defined thing

Conventional software often starts with primitive representations:

```csharp
string name;
decimal amount;
int quantity;
```

These declarations describe storage and permitted machine operations, but reveal little about meaning. Ontly instead encourages declarations such as:

```csharp
CustomerName name;
Money amount;
OrderQuantity quantity;
```

The primitive tells us what the value is made from. The domain type tells us what the value is.

This resembles the Aristotelian distinction between **matter** and **form**:

- the primitive representation is analogous to matter;
- the domain definition is analogous to form;
- the concrete value is the formed instance.

The number `42` may materially be the same sequence of bits in several cases, yet `42 metres`, `42 seconds`, `42 euros`, and `42 orders` are not interchangeable. Form gives otherwise undifferentiated data its intelligible identity.

The analogy is not literal: software values are artifacts rather than natural substances. Its value lies in directing design attention from representation toward meaning.

## Genus and specific difference

Aristotelian definitions often identify a thing through its nearest genus and a specific difference. A Ontly scalar follows a similar pattern:

```yaml
scalars:
  CustomerName:
    base: string
    minLength: 1
    maxLength: 200
```

Here:

- `string` provides a broad representational genus;
- `CustomerName` and its invariants provide the specific difference.

Another type may share the same primitive representation while remaining conceptually distinct:

```yaml
scalars:
  EmailAddress:
    base: string
    pattern: '^[^@]+@[^@]+$'
```

`CustomerName` and `EmailAddress` are both represented as text, but they have different definitions, valid states, operations, and roles. Treating both merely as `string` discards those differences.

## Essence and invariants

A domain type should protect the conditions under which a value counts as an instance of that type. For example, an empty runtime string is still a valid `string`, but it may not qualify as a valid `CustomerName`.

```yaml
CustomerName:
  base: string
  minLength: 1
```

The generated constructor enforces this condition. In the philosophical analogy, the invariant contributes to the type's essence: without it, the value does not satisfy the definition expressed by the contract.

This does not mean that every validation rule is metaphysically essential. Some rules are policies that change over time. The modeler must decide whether a rule defines the concept, belongs to a particular use case, or is merely a temporary operational constraint.

## The categories

Several Aristotelian categories provide a useful vocabulary for understanding the contract model.

### Substance

Models and entities represent the primary subjects discussed by a bounded context:

```yaml
types:
  Customer:
    kind: model
    attributes:
      id: CustomerId
      name: CustomerName
```

`Customer` is not merely a tuple of values. Within the Sales context, it is a recognized kind of thing about which properties and operations may be asserted.

### Quantity

Ontly models physical quantities explicitly:

```yaml
quantities:
  Distance:
    dimension: Length
    canonicalUnit: Metre
```

This answers not only “how much?” but also “how much of what?”. A number without a dimension is insufficient to distinguish distance, duration, mass, money, or count.

### Quality

Types such as `CustomerName`, `ProductDescription`, `Color`, or a domain status characterize a subject. They can be understood as modeled qualities, although some may deserve independent value-object status depending on the domain.

### Relation

Identifiers, references, DTO composition, and service operations express relations:

```text
CustomerId
OrderId
ParentCategoryId
```

An identifier is meaningful because of the kind of thing it identifies. `CustomerId` and `OrderId` may both use UUID storage, but their relations differ, so substituting one for the other is invalid.

## Substance and accident in modeling

Aristotle distinguishes what belongs essentially to a thing from what may vary accidentally. Software design encounters a related question:

- which properties establish identity?
- which invariants define valid existence?
- which attributes may change without changing what the object is?
- which facts belong to the object, and which belong to a process or context?

Ontly cannot answer these questions automatically. It gives the modeler a language in which the answers can be made explicit. A `CustomerId` may express stable identity, while a `CustomerName` may be mutable. Both remain domain types, but they play different ontological and operational roles.

## The four causes as a view of code generation

The Ontly pipeline can be interpreted through Aristotle's four causes.

### Material cause

The material consists of the available representations:

- strings;
- integers and decimals;
- UUIDs;
- dates;
- bytes and runtime memory.

These representations make implementation possible, but do not by themselves explain the domain meaning.

### Formal cause

The YAML contract supplies structure and definition:

```yaml
scalars:
  CustomerName:
    base: string

types:
  Customer:
    attributes:
      name: CustomerName
```

It states which concepts exist, their relationships, and the conditions that characterize them.

### Efficient cause

The compiler and its frontends perform the transformation:

- `Ontly.Domain` parses, resolves, and validates; `Ontly.CSharp` and `Ontly.Python` generate, each behind the same `ICodeGenerator` seam;
- the CLI invokes the pipeline directly, writing files to disk;
- the Roslyn source generator (`Ontly.Generators`) invokes the same pipeline at build time, in memory, with no file ever written to disk.

They are the mechanisms through which a declared contract becomes generated code.

### Final cause

The contract exists for engineering purposes:

- preventing invalid states;
- preserving domain vocabulary;
- preventing accidental substitution of semantically different values;
- communicating contracts across languages;
- making assumptions explicit and reviewable.

The final cause is especially important in domain-first design. A type is not introduced merely to wrap a primitive. It exists to fulfill a role in the domain model.

## Potentiality and actuality

The distinction between potentiality and actuality offers another useful analogy.

An interface describes a capability that may be realized:

```csharp
public interface ICustomerService
{
    Task<Customer> CreateAsync(CreateCustomer input);
}
```

A concrete service implementation actualizes that capability. Likewise:

1. a YAML contract defines a language-independent possibility;
2. generated C# or Python realizes that contract in a target language;
3. runtime objects instantiate the generated definitions with concrete values.

The same formal contract can therefore have multiple technical actualizations without losing its domain identity.

## Bounded contexts and qualified meaning

A name does not necessarily have one universal software meaning. `Customer` may denote different concepts in Sales, Billing, and Support.

A bounded context qualifies the definition:

```text
Sales.Customer
Billing.Customer
Support.Customer
```

This fits the broader Aristotelian concern for saying what kind of thing is under discussion and within which attribute of inquiry. A definition is intelligible only against an appropriate conceptual background.

Ontly therefore avoids pretending that equal names or equal primitive representations imply equal meaning across contexts.

## Non-contradiction and validation

Contract validation has an affinity with the principle of non-contradiction: a model should not simultaneously require incompatible claims.

Examples include:

- a minimum greater than a maximum;
- a time unit assigned to a length quantity;
- one name declared as incompatible kinds of type;
- duplicate definitions imported through includes;
- an unknown domain type used by a field;
- a primitive exposed where a domain concept is required.

The compiler does not prove philosophical consistency. It enforces a limited set of formal consistency rules that keep the declared model coherent.

## Physical dimensions, units, and values

The measurement model makes the distinction between essence and representation particularly clear.

These values describe the same physical length:

```text
1 metre
100 centimetres
3.28084 feet
```

Ontly distinguishes:

- the **dimension**, which identifies the physical kind;
- the **unit**, which defines a conventional representation;
- the **numeric magnitude**, which states the amount in that unit;
- the **quantity type**, which gives the measurement a domain role.

A dimension is represented by the powers of the seven SI bases:

```text
(length, mass, time, electric current,
 temperature, amount of substance, luminous intensity)
```

Examples:

```text
Length       = (1, 0,  0, 0, 0, 0, 0)
Area         = (2, 0,  0, 0, 0, 0, 0)
Speed        = (1, 0, -1, 0, 0, 0, 0)
Acceleration = (1, 0, -2, 0, 0, 0, 0)
Force        = (1, 1, -2, 0, 0, 0, 0)
```

The dimension describes what kind of physical quantity is measured. The unit describes how it is conventionally expressed.

## SI and Imperial units

Imperial units do not require a second physical ontology. A foot and a metre express the same dimension. They differ in scale, symbol, and convention.

Ontly maps units to a canonical SI representation:

```text
canonicalValue = inputValue * scale + offset
```

For example:

```yaml
Foot:
  symbol: ft
  dimension: Length
  scale: 0.3048
  system: Imperial
```

Temperature units require affine conversion:

```yaml
Fahrenheit:
  symbol: °F
  dimension: Temperature
  scale: 0.5555555555555556
  offset: 255.3722222222222
  system: Imperial
```

In the philosophical analogy:

- the dimension identifies the kind of quantity;
- the unit is a conventional mode of expression;
- the number is a particular magnitude;
- SI and Imperial are representational systems rather than different kinds of physical reality.

## Why primitive obsession is a philosophical problem

Primitive obsession is not merely a style issue. It collapses distinctions that the domain considers real.

If all identifiers are `Guid`, all names are `string`, and all measurements are `decimal`, the program retains their matter while discarding their form. Correctness then depends on developers remembering meanings that the type system does not express.

Ontly moves part of that semantic burden into machine-checkable definitions. Its guiding question is:

> What is this value in the domain, not merely how is it stored?

## Limits of the analogy

The analogy must not be overstated.

- Ontly models human-designed concepts, not Aristotle's natural substances.
- SI dimensional analysis comes from modern science, not Aristotelian physics.
- A software invariant may express temporary policy rather than essence.
- Generated types are formal artifacts and do not settle philosophical questions about identity or reality.
- Domain models are intentionally partial and purpose-dependent.

The relationship is therefore methodological rather than historical or doctrinal. Aristotle provides a vocabulary for understanding why classification, definition, form, relation, and purpose matter. Ontly applies a comparable discipline to software contracts.

## Design principle

The philosophical idea behind Ontly can be summarized as follows:

> Data should enter a contract not as undifferentiated primitive material, but as a defined kind of thing within a bounded domain and for an explicit purpose.

Instead of exposing only:

```text
decimal
```

the model should express:

```text
a particular kind of quantity,
within a particular bounded context,
with explicit invariants and compatible units,
used for a particular domain purpose
```

That movement from raw representation to explicit meaning is the strongest Aristotelian theme in the project.
