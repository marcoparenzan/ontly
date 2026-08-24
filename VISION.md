# Vision

## What Ontly is for

Ontly is not, first and foremost, a validator. Validation is what makes the real goal cheap to sustain, not the goal itself.

The goal is this: let a domain be expressed **meaningfully** and **abstractly** — in the vocabulary of the domain, at the level a person actually thinks in, without premature commitment to a specific type system — while guaranteeing that whatever that expression compiles down to is **unambiguous**: deterministic, identical in meaning across every language it targets. A `TemperatureMeasure` means the same thing whether it lands as a generic `record struct` in C# or a frozen `dataclass` in Python — not "similar," not "close enough," the same thing, because both are mechanical projections of the one abstract statement in the contract.

Everything else in this document explains why that split — abstract expression on one side, unambiguous implementation on the other, a cheap mechanical check holding the seam together — is the right place to draw the line, and why getting it wrong (in either direction) has a long, well-documented history of failure.

C# and Python are the two backends that exist today, not the two the format is designed around. `Ontly.Domain` knows nothing about either — validation and the domain model are entirely target-agnostic, and each language is a separate package (`Ontly.CSharp`, `Ontly.Python`) implementing one small interface, `ICodeGenerator`. A third target is a new package, not a redesign.

## What an ontology actually is

The word gets used loosely. The precise version, from Gruber (1993): *an explicit specification of a conceptualization.* Not a database schema, not a class diagram — a formal statement of the concepts in a domain, their properties, how they relate, and the constraints that make an invalid instance unrepresentable.

Read literally, a `.yaml` contract is exactly this:

| Ontological element | Ontly construct |
|---|---|
| Concepts | `scalars`, `quantities`, `types` |
| Properties | `attributes:` |
| Relationships | type references, `list<T>`, `interfaces`/`operations` |
| Axioms | `min`/`max`/`minLength`/`pattern`, dimensional constraints on quantities |

The part that matters most isn't the taxonomy of features, though — it's *why* an ontology is worth having at all: to let two different systems share one conceptualization instead of each inferring their own and hoping they agree. That is the entire point of "no primitive crosses a boundary." C# and Python are different type systems with different defaults, different failure modes, different ideas of what "a string" is allowed to hold. The contract is the one place both are required to agree, and the generators are nothing more than two renderings of that agreement.

## A history worth learning from, not repeating

The ambition of a shared, machine-usable conceptualization is not new, and it did not go well the first time.

Berners-Lee, Hendler, and Lassila's 2001 *Semantic Web* essay imagined a web of RDF triples and OWL ontologies, reasoned over by autonomous agents deriving new facts from axioms, at web scale. It did not happen. Building a correct formal ontology takes expertise almost nobody writing web content has; OWL reasoning is expensive; the open-world semantics are unintuitive to anyone coming from ordinary programming; and real content is too messy for the rigidity the model demands. The cost of the formalism exceeded its payoff for the general case, for two decades running.

The parts that *did* survive are instructive, because they all survived by cutting the same corner:

- **schema.org** (2011) is the most successful artifact to come out of that tradition, and it won by throwing away the reasoner. No Description Logic, no inference — just a shared vocabulary of types and properties, embedded as JSON-LD, useful because search engines could read it without proving anything.
- **SNOMED CT, Gene Ontology, UMLS** are full OWL, axioms and all, and they earn their keep — in domains where getting a term wrong has clinical or scientific consequences, the cost of formal rigor is worth paying. This is the exception that proves the rule: formalism pays for itself precisely where being wrong is expensive, and nowhere else.
- **Knowledge graphs**, from Google's 2012 launch through today's GraphRAG systems, took the graph-of-typed-entities idea and mostly dropped Description Logic reasoning in favor of plain property graphs.

The pattern: lightweight, no-inference, closed-world modeling wins almost everywhere; heavyweight formal reasoning wins only where the domain itself demands it. Ontly sits deliberately on the lightweight side — closer to schema.org than to OWL. No class hierarchies, no reasoner, no inference. A contract is validated and then it generates code; nothing is derived from it that wasn't written down.

## Where the original goal actually landed

Here is the sharper version of the same point: the thing Semantic Web was reaching for — a machine that reads heterogeneous, untyped content and extracts real meaning from it — did eventually happen. Just not through formal axioms in the data. Through a general intelligence capable of comprehension on the *reading* side, applied to whatever mess of unstructured content was already there, with no requirement that anyone had annotated it first.

That is a real inversion, not a footnote. Semantic Web was a supply-side bet: get the world to publish structured data. It required universal cooperation and never got it. Large language models are a demand-side answer to the identical problem: make the reader powerful enough that the world doesn't have to change. The intelligence moved from the axioms to the agent interpreting them.

But it is not the same capability wearing a different mechanism, and the difference is not academic. An OWL reasoner is sound and complete with respect to its axioms: *mammal ⊑ animal*, *dog ⊑ mammal* ⊢ *dog ⊑ animal* is a proof, reproducible, indifferent to how the question is phrased. A language model asked the same question is usually right because it has seen the pattern an enormous number of times — that is pattern completion, not deduction, and unlike a proof it can degrade under rephrasing, adversarial framing, or distribution shift in ways a reasoner structurally cannot. Comprehension and verification are different capabilities. GenAI is extraordinary at the first and does not provide the second.

That gap is exactly where a project like this one still has a job to do. The current synthesis — knowledge graphs paired with retrieval, function calling against typed schemas, agents that read anything but are only trusted to *write* into a contract they cannot violate — is the industry re-deriving the same lesson: let something powerful and unverifiable handle open-ended understanding, and put something narrow and mechanical at the boundary where a mistake would actually cost something. Ontly is built to be that second thing.

## Guess first, verify cheaply

There is an older and more general version of this same shape, and it explains why Ontly's own validation is designed the way it is.

Popper's answer to "how do we arrive at true theories" was: not by deriving them from first principles, but by conjecture and refutation — propose something bold, then try hard to break it. Software engineering, empirically, has voted the same way for decades. Formal program verification — full a priori proof that an implementation matches a specification — is the "cool and formal" option, and it has been largely impractical at industrial scale for the entire history of the field, for the same reason: specifying a domain completely and correctly before touching it costs more than almost any project can afford. Testing — write something, then try to break it, over and over — won instead, not because it's more rigorous (it demonstrably isn't; Dijkstra's line about testing showing the presence of bugs, never their absence, is correct) but because it's cheap enough to actually run on every iteration.

This session's own working method was exactly that loop: draft a contract, build, get a diagnostic, fix, rebuild. Guess, then verify — not derive-then-generate.

Ontly's validation belongs entirely on the "verify" side of that loop, and it is deliberately narrow about it. It does not attempt to prove that a domain model is *right* — nobody can certify that in advance, and Ontly doesn't try. What it checks is mechanical and local: does this reference resolve, does this bound make sense, does this unit belong to the dimension it claims. Cheap enough to run on every single build, which is what makes it possible to iterate on the guess at all, rather than a doomed attempt to eliminate the need to guess.

## Spec-driven, not spec-first

"Spec-driven development" has an older name — Model-Driven Development, OMG's MDA, early 2000s — and it followed the exact trajectory of the Semantic Web: a grand promise of models as the single source of truth with code as a disposable projection, adopted widely nowhere, and genuinely load-bearing in the narrow places where the cost was worth it — avionics and automotive, where a generated-code-from-model pipeline buys certifiable traceability that regulators require.

The term is having a second life now, specifically because of AI coding agents. When generating an implementation is cheap — an agent can produce it in seconds — the bottleneck stops being "can we write the code" and becomes "how do we know the code is right." The spec becomes the artifact worth protecting; the code becomes something regenerated, not maintained by hand.

Ontly already is this, not aspirationally. The YAML is the spec. C# and Python are generated, never hand-edited. The compiler refuses to emit anything from an incoherent spec. The Roslyn generator regenerates on every build, so the code is never a thing you *could* drift from the spec even by accident. An agent — the one that wrote most of this repository's history — edited contracts, not generated types, all session.

## Open directions

Two threads worth naming honestly as open, not as commitments.

**OPC UA.** The industrial automation standard for exposing plant and device data has its own formal information model — `ObjectType`/`VariableType` nodes, typed references between them, and, notably, `EUInformation` for attaching an engineering unit to a value. That is close enough to Ontly's `dimensions`/`units`/`quantities` system, applied to the same domain the telemetry sample in this repository already models, that it deserves real investigation: either generating an OPC UA information model from an Ontly contract, or the reverse. This is concrete and well-scoped enough to plan, not just speculate about.

**Behavior in the contract.** Everything above assumes a contract describes shape: what exists, what it's made of, what it's constrained to. A live question, not yet answered, is whether the ubiquitous language a contract expresses should extend to *behavior* — functions, invariants, transitions — not just structure. That is a different kind of project. A schema language generates types; a language with executable semantics needs an execution or interpretation model, and inherits a much larger set of design problems (what does it mean for a rule to be wrong? who runs it, and when?). Worth thinking about seriously before committing to it, not worth deciding today.
